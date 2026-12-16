using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TuyDefteri.Data;
using TuyDefteri.Models;
using TuyDefteri.ViewModels;

namespace TuyDefteri.Controllers;

// Randevu onay/red, tamamlama ve muayene notu. Admin hepsini, veteriner sadece kendi randevularını görür.
[Authorize(Roles = Roller.Admin + "," + Roller.Veteriner)]
public class RandevuYonetimiController : Controller
{
    // Bir sayfada gösterilecek randevu sayısı.
    private const int SayfaBoyutu = 10;

    private readonly KayitDeposu _depo;
    private readonly UserManager<Kullanici> _kullaniciYoneticisi;

    public RandevuYonetimiController(KayitDeposu depo, UserManager<Kullanici> kullaniciYoneticisi)
    {
        _depo = depo;
        _kullaniciYoneticisi = kullaniciYoneticisi;
    }

    // Admin ise tüm randevular, veteriner ise sadece kendisine alınanlar.
    private IQueryable<Randevu> YetkiliRandevular()
    {
        if (User.IsInRole(Roller.Admin))
        {
            return _depo.Randevular;
        }

        var kullaniciId = _kullaniciYoneticisi.GetUserId(User);
        return _depo.Randevular.Where(r => r.Veteriner!.KullaniciId == kullaniciId);
    }

    // GET /RandevuYonetimi?durum=Bekliyor&sayfa=2
    public async Task<IActionResult> Index(RandevuDurumu? durum, int sayfa = 1)
    {
        var sorgu = YetkiliRandevular();

        // LINQ ile filtre: Durum seçildiyse sorguya Where eklenir. Sorgu henüz çalışmadı (deferred execution, H09).
        if (durum != null)
        {
            sorgu = sorgu.Where(r => r.Durum == durum);
        }

        var toplam = await sorgu.CountAsync();
        var toplamSayfa = Math.Max(1, (int)Math.Ceiling(toplam / (double)SayfaBoyutu));
        sayfa = Math.Clamp(sayfa, 1, toplamSayfa);

        // Skip/Take: Sadece bu sayfadaki 10 kayıt veritabanından gelir (sayfalama, H09).
        var randevular = await sorgu
            .AsNoTracking()
            .Include(r => r.Patili).ThenInclude(p => p!.Bakici)
            .Include(r => r.Bakim)
            .Include(r => r.Veteriner)
            .Include(r => r.HekimGozlemi)
            .OrderBy(r => r.Durum)
            .ThenBy(r => r.Baslangic)
            .Skip((sayfa - 1) * SayfaBoyutu)
            .Take(SayfaBoyutu)
            .ToListAsync();

        ViewBag.Durum = durum;
        ViewBag.Sayfa = sayfa;
        ViewBag.ToplamSayfa = toplamSayfa;
        return View(randevular);
    }

    // POST /RandevuYonetimi/Onayla/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> Onayla(int id) =>
        DurumDegistir(id, RandevuDurumu.Bekliyor, RandevuDurumu.Onaylandi, "Randevu onaylandı.");

    // POST /RandevuYonetimi/Reddet/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> Reddet(int id) =>
        DurumDegistir(id, RandevuDurumu.Bekliyor, RandevuDurumu.Reddedildi, "Randevu reddedildi.");

    // POST /RandevuYonetimi/Tamamla/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> Tamamla(int id) =>
        DurumDegistir(id, RandevuDurumu.Onaylandi, RandevuDurumu.Tamamlandi, "Randevu tamamlandı. Muayene notu yazabilirsiniz.");

    // POST /RandevuYonetimi/Sil/5 → Sadece Admin.
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = Roller.Admin)]
    public async Task<IActionResult> Sil(int id)
    {
        var randevu = await _depo.Randevular.FindAsync(id);
        if (randevu == null)
        {
            return NotFound();
        }

        // Bire-bir bağlı muayene notu da silinir (Cascade).
        _depo.Randevular.Remove(randevu);
        await _depo.SaveChangesAsync();

        TempData["Basari"] = "Randevu silindi.";
        return RedirectToAction(nameof(Index));
    }

    // GET /RandevuYonetimi/Gozlem/5 → Muayene notu formu (sadece tamamlanan randevu).
    public async Task<IActionResult> Gozlem(int id)
    {
        var randevu = await YetkiliRandevular()
            .AsNoTracking()
            .Include(r => r.Patili)
            .Include(r => r.Bakim)
            .Include(r => r.HekimGozlemi)
            .FirstOrDefaultAsync(r => r.Id == id);

        if (randevu == null)
        {
            return NotFound();
        }
        if (randevu.Durum != RandevuDurumu.Tamamlandi)
        {
            TempData["Hata"] = "Muayene notu sadece tamamlanan randevuya yazılabilir.";
            return RedirectToAction(nameof(Index));
        }

        return View(new GozlemViewModel
        {
            RandevuId = randevu.Id,
            Baslik = Baslik(randevu),
            Notlar = randevu.HekimGozlemi?.Notlar ?? string.Empty
        });
    }

    // POST /RandevuYonetimi/Gozlem/5 → Not yoksa ekler, varsa günceller.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Gozlem(int id, GozlemViewModel model)
    {
        var randevu = await YetkiliRandevular()
            .Include(r => r.Patili)
            .Include(r => r.Bakim)
            .Include(r => r.HekimGozlemi)
            .FirstOrDefaultAsync(r => r.Id == id);

        if (randevu == null)
        {
            return NotFound();
        }
        if (randevu.Durum != RandevuDurumu.Tamamlandi)
        {
            return BadRequest();
        }

        if (!ModelState.IsValid)
        {
            model.RandevuId = id;
            model.Baslik = Baslik(randevu);
            return View(model);
        }

        if (randevu.HekimGozlemi == null)
        {
            randevu.HekimGozlemi = new HekimGozlemi { Notlar = model.Notlar };
        }
        else
        {
            randevu.HekimGozlemi.Notlar = model.Notlar;
            randevu.HekimGozlemi.YazilmaZamani = DateTime.Now;
        }
        await _depo.SaveChangesAsync();

        TempData["Basari"] = "Muayene notu kaydedildi.";
        return RedirectToAction(nameof(Index), new { durum = RandevuDurumu.Tamamlandi });
    }

    // Durumu sadece izin verilen adımda değiştirir: Bekliyor → Onay/Red, Onaylandı → Tamamlandı.
    private async Task<IActionResult> DurumDegistir(int id, RandevuDurumu beklenen, RandevuDurumu yeni, string mesaj)
    {
        var randevu = await YetkiliRandevular().FirstOrDefaultAsync(r => r.Id == id);
        if (randevu == null)
        {
            return NotFound();
        }

        if (randevu.Durum != beklenen)
        {
            TempData["Hata"] = "Bu randevunun durumu bu işlem için uygun değil.";
        }
        else
        {
            randevu.Durum = yeni;
            await _depo.SaveChangesAsync();
            TempData["Basari"] = mesaj;
        }

        return RedirectToAction(nameof(Index), new { durum = beklenen });
    }

    private static string Baslik(Randevu randevu) =>
        $"{randevu.Patili?.Ad} · {randevu.Bakim?.Ad} · {randevu.Baslangic:dd.MM.yyyy HH:mm}";
}