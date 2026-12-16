using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using TuyDefteri.Data;
using TuyDefteri.Models;
using TuyDefteri.Services;
using TuyDefteri.ViewModels;

namespace TuyDefteri.Controllers;

// Bakıcının randevuları: alma, değiştirme, iptal. Kurallar RandevuServisi'nde.
[Authorize(Roles = Roller.Bakici)]
public class RandevuController : Controller
{
    private readonly KayitDeposu _depo;
    private readonly UserManager<Kullanici> _kullaniciYoneticisi;
    private readonly RandevuServisi _randevuServisi;

    public RandevuController(KayitDeposu depo, UserManager<Kullanici> kullaniciYoneticisi, RandevuServisi randevuServisi)
    {
        _depo = depo;
        _kullaniciYoneticisi = kullaniciYoneticisi;
        _randevuServisi = randevuServisi;
    }

    private string BakiciId => _kullaniciYoneticisi.GetUserId(User)!;

    // Sadece bu bakıcının patililerine ait randevular.
    private IQueryable<Randevu> BenimRandevularim => _depo.Randevular.Where(r => r.Patili!.BakiciId == BakiciId);

    // GET /Randevu → Randevularım (en yakın tarih üstte)
    public async Task<IActionResult> Index()
    {
        var randevular = await BenimRandevularim
            .AsNoTracking()
            .Include(r => r.Patili)
            .Include(r => r.Bakim)
            .Include(r => r.Veteriner)
            .Include(r => r.HekimGozlemi)
            .OrderByDescending(r => r.Baslangic)
            .ToListAsync();

        return View(randevular);
    }

    // GET /Randevu/Al
    public async Task<IActionResult> Al()
    {
        await SecenekleriHazirla(new RandevuViewModel());
        return View("Form", new RandevuViewModel());
    }

    // POST /Randevu/Al
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Al(RandevuViewModel model)
    {
        if (ModelState.IsValid)
        {
            var sonuc = await _randevuServisi.OlusturAsync(BakiciId, model.PatiliId!.Value, model.BakimId!.Value,
                model.VeterinerId!.Value, model.Tarih!.Value.ToDateTime(model.Saat!.Value));

            if (sonuc.Basarili)
            {
                TempData["Basari"] = "Randevu talebin alındı. Veteriner onaylayınca durumu değişecek.";
                return RedirectToAction(nameof(Index));
            }

            // Servisin verdiği neden (çakışma, nöbet dışı...) formun üstünde gösterilir.
            ModelState.AddModelError(string.Empty, sonuc.HataMesaji!);
        }

        await SecenekleriHazirla(model);
        return View("Form", model);
    }

    // GET /Randevu/Duzenle/5 → Sadece onay bekleyen randevu değiştirilebilir.
    public async Task<IActionResult> Duzenle(int id)
    {
        var randevu = await BenimRandevularim.AsNoTracking().FirstOrDefaultAsync(r => r.Id == id);
        if (randevu == null)
        {
            return NotFound();
        }
        if (randevu.Durum != RandevuDurumu.Bekliyor)
        {
            TempData["Hata"] = "Sadece onay bekleyen randevular değiştirilebilir.";
            return RedirectToAction(nameof(Index));
        }

        var model = new RandevuViewModel
        {
            Id = randevu.Id,
            PatiliId = randevu.PatiliId,
            BakimId = randevu.BakimId,
            VeterinerId = randevu.VeterinerId,
            Tarih = DateOnly.FromDateTime(randevu.Baslangic),
            Saat = TimeOnly.FromDateTime(randevu.Baslangic)
        };
        await SecenekleriHazirla(model);
        return View("Form", model);
    }

    // POST /Randevu/Duzenle/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(int id, RandevuViewModel model)
    {
        if (!await BenimRandevularim.AnyAsync(r => r.Id == id))
        {
            return NotFound();
        }

        if (ModelState.IsValid)
        {
            var sonuc = await _randevuServisi.GuncelleAsync(id, BakiciId, model.PatiliId!.Value, model.BakimId!.Value,
                model.VeterinerId!.Value, model.Tarih!.Value.ToDateTime(model.Saat!.Value));

            if (sonuc.Basarili)
            {
                TempData["Basari"] = "Randevu güncellendi.";
                return RedirectToAction(nameof(Index));
            }
            ModelState.AddModelError(string.Empty, sonuc.HataMesaji!);
        }

        model.Id = id;
        await SecenekleriHazirla(model);
        return View("Form", model);
    }

    // POST /Randevu/Iptal/5 → Henüz gerçekleşmemiş randevu silinir.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Iptal(int id)
    {
        var randevu = await BenimRandevularim.FirstOrDefaultAsync(r => r.Id == id);
        if (randevu == null)
        {
            return NotFound();
        }

        if (randevu.Durum is RandevuDurumu.Tamamlandi || randevu.Baslangic <= DateTime.Now)
        {
            TempData["Hata"] = "Geçmiş veya tamamlanmış randevu iptal edilemez.";
            return RedirectToAction(nameof(Index));
        }

        _depo.Randevular.Remove(randevu);
        await _depo.SaveChangesAsync();

        TempData["Basari"] = "Randevu iptal edildi.";
        return RedirectToAction(nameof(Index));
    }

    // GET /Randevu/Veterinerler?bakimId=3 → jQuery bu listeyi JSON olarak alır.
    public async Task<IActionResult> Veterinerler(int bakimId)
    {
        var veterinerler = await _randevuServisi.BakimiVerenVeterinerlerAsync(bakimId);
        return Json(veterinerler.Select(v => new { id = v.Id, ad = v.AdSoyad }));
    }

    // GET /Randevu/BosSaatler?veterinerId=1&bakimId=3&tarih=2026-12-21&haricId=0
    public async Task<IActionResult> BosSaatler(int veterinerId, int bakimId, DateOnly tarih, int haricId = 0)
    {
        // Düzenlemede randevunun kendi saati de seçilebilsin diye haricId; başkasının randevusu olamaz.
        if (haricId != 0 && !await BenimRandevularim.AnyAsync(r => r.Id == haricId))
        {
            haricId = 0;
        }

        var saatler = await _randevuServisi.BosSaatlerAsync(veterinerId, bakimId, tarih, haricId);
        return Json(saatler.Select(s => s.ToString("HH:mm")));
    }

    // Açılır listeler: Bakıcının patilileri, bakımlar, seçili bakımı veren veterinerler.
    private async Task SecenekleriHazirla(RandevuViewModel model)
    {
        var patililer = await _depo.Patililer.AsNoTracking()
            .Where(p => p.BakiciId == BakiciId).OrderBy(p => p.Ad).ToListAsync();
        ViewBag.Patililer = new SelectList(patililer, nameof(Patili.Id), nameof(Patili.Ad));

        var bakimlar = await _depo.Bakimlar.AsNoTracking().Include(b => b.Klinik)
            .OrderBy(b => b.Ad).ToListAsync();
        ViewBag.Bakimlar = bakimlar
            .Select(b => new SelectListItem($"{b.Ad} ({b.SureDakika} dk, {b.Ucret:C}) - {b.Klinik!.Ad}", b.Id.ToString()))
            .ToList();

        var veterinerler = model.BakimId == null
            ? new List<Veteriner>()
            : await _randevuServisi.BakimiVerenVeterinerlerAsync(model.BakimId.Value);
        ViewBag.Veterinerler = new SelectList(veterinerler, nameof(Veteriner.Id), nameof(Veteriner.AdSoyad));
    }
}