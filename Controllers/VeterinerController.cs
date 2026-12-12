using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using TuyDefteri.Data;
using TuyDefteri.Models;
using TuyDefteri.ViewModels;

namespace TuyDefteri.Controllers;

// Veteriner CRUD işlemleri. Sadece Admin.
[Authorize(Roles = Roller.Admin)]
public class VeterinerController : Controller
{
    private readonly KayitDeposu _depo;
    private readonly UserManager<Kullanici> _kullaniciYoneticisi;

    public VeterinerController(KayitDeposu depo, UserManager<Kullanici> kullaniciYoneticisi)
    {
        _depo = depo;
        _kullaniciYoneticisi = kullaniciYoneticisi;
    }

    // GET /Veteriner → Veterinerleri kliniği, branşları ve hesabıyla listeler.
    public async Task<IActionResult> Index()
    {
        // Include: İlişkili tabloları tek sorguda getirir (N+1 sorununu önler, H11).
        var veterinerler = await _depo.Veterinerler
            .AsNoTracking()
            .Include(v => v.Klinik)
            .Include(v => v.Branslar)
            .Include(v => v.Bakimlar)
            .Include(v => v.Kullanici)
            .OrderBy(v => v.AdSoyad)
            .ToListAsync();

        return View(veterinerler);
    }

    // GET /Veteriner/Ekle
    public async Task<IActionResult> Ekle()
    {
        await SecenekleriHazirla();
        return View("Form", new VeterinerViewModel());
    }

    // POST /Veteriner/Ekle
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Ekle(VeterinerViewModel model)
    {
        HesapAlanlariniKontrolEt(model);

        if (!ModelState.IsValid)
        {
            await SecenekleriHazirla();
            return View("Form", model);
        }

        var veteriner = new Veteriner
        {
            AdSoyad = model.AdSoyad,
            KlinikId = model.KlinikId!.Value
        };
        await IliskileriGuncelle(veteriner, model);

        // E-posta girildiyse veteriner için giriş hesabı aç.
        if (!string.IsNullOrWhiteSpace(model.HesapEposta))
        {
            var hesap = await HesapOlustur(model);
            if (hesap == null)
            {
                await SecenekleriHazirla();
                return View("Form", model);
            }
            veteriner.KullaniciId = hesap.Id;
        }

        _depo.Veterinerler.Add(veteriner);
        await _depo.SaveChangesAsync();

        TempData["Basari"] = $"{veteriner.AdSoyad} eklendi.";
        return RedirectToAction(nameof(Index));
    }

    // GET /Veteriner/Duzenle/5
    public async Task<IActionResult> Duzenle(int id)
    {
        var veteriner = await _depo.Veterinerler
            .Include(v => v.Branslar)
            .Include(v => v.Bakimlar)
            .Include(v => v.Kullanici)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (veteriner == null)
        {
            return NotFound();
        }

        await SecenekleriHazirla();
        return View("Form", new VeterinerViewModel
        {
            Id = veteriner.Id,
            AdSoyad = veteriner.AdSoyad,
            KlinikId = veteriner.KlinikId,
            SeciliBransIdleri = veteriner.Branslar.Select(b => b.Id).ToList(),
            SeciliBakimIdleri = veteriner.Bakimlar.Select(b => b.Id).ToList(),
            BagliHesap = veteriner.Kullanici?.Email
        });
    }

    // POST /Veteriner/Duzenle/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(int id, VeterinerViewModel model)
    {
        var veteriner = await _depo.Veterinerler
            .Include(v => v.Branslar)
            .Include(v => v.Bakimlar)
            .Include(v => v.Kullanici)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (veteriner == null)
        {
            return NotFound();
        }

        // Hesabı zaten varsa hesap alanları dikkate alınmaz.
        if (veteriner.KullaniciId == null)
        {
            HesapAlanlariniKontrolEt(model);
        }

        if (!ModelState.IsValid)
        {
            model.BagliHesap = veteriner.Kullanici?.Email;
            await SecenekleriHazirla();
            return View("Form", model);
        }

        veteriner.AdSoyad = model.AdSoyad;
        veteriner.KlinikId = model.KlinikId!.Value;
        await IliskileriGuncelle(veteriner, model);

        if (veteriner.KullaniciId == null && !string.IsNullOrWhiteSpace(model.HesapEposta))
        {
            var hesap = await HesapOlustur(model);
            if (hesap == null)
            {
                await SecenekleriHazirla();
                return View("Form", model);
            }
            veteriner.KullaniciId = hesap.Id;
        }

        await _depo.SaveChangesAsync();

        TempData["Basari"] = $"{veteriner.AdSoyad} güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    // POST /Veteriner/Sil/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Sil(int id)
    {
        var veteriner = await _depo.Veterinerler.Include(v => v.Kullanici).FirstOrDefaultAsync(v => v.Id == id);
        if (veteriner == null)
        {
            return NotFound();
        }

        try
        {
            _depo.Veterinerler.Remove(veteriner);
            await _depo.SaveChangesAsync();

            // Hesabı silmiyoruz, sadece Veteriner rolünü geri alıyoruz.
            if (veteriner.Kullanici != null)
            {
                await _kullaniciYoneticisi.RemoveFromRoleAsync(veteriner.Kullanici, Roller.Veteriner);
            }

            TempData["Basari"] = $"{veteriner.AdSoyad} silindi.";
        }
        catch (DbUpdateException)
        {
            TempData["Hata"] = $"{veteriner.AdSoyad} silinemedi, bu veterinere ait randevular var.";
        }

        return RedirectToAction(nameof(Index));
    }

    // Seçilen branş ve bakımları veterinere bağlar. Bakımlardan sadece veterinerin kliniğine ait olanlar kabul edilir.
    private async Task IliskileriGuncelle(Veteriner veteriner, VeterinerViewModel model)
    {
        var branslar = await _depo.Branslar
            .Where(b => model.SeciliBransIdleri.Contains(b.Id))
            .ToListAsync();

        var bakimlar = await _depo.Bakimlar
            .Where(b => model.SeciliBakimIdleri.Contains(b.Id) && b.KlinikId == veteriner.KlinikId)
            .ToListAsync();

        // Eski bağlantıları temizle, yenilerini ekle. EF Core ara tabloyu kendisi günceller.
        veteriner.Branslar.Clear();
        veteriner.Branslar.AddRange(branslar);
        veteriner.Bakimlar.Clear();
        veteriner.Bakimlar.AddRange(bakimlar);
    }

    // E-posta girilip şifre girilmediyse hata ekler.
    private void HesapAlanlariniKontrolEt(VeterinerViewModel model)
    {
        if (!string.IsNullOrWhiteSpace(model.HesapEposta) && string.IsNullOrWhiteSpace(model.HesapSifre))
        {
            ModelState.AddModelError(nameof(model.HesapSifre), "Hesap açmak için şifre de girin.");
        }
    }

    // Veteriner rolünde yeni bir kullanıcı hesabı açar. Başarısız olursa hataları forma ekleyip null döner.
    private async Task<Kullanici?> HesapOlustur(VeterinerViewModel model)
    {
        var hesap = new Kullanici
        {
            UserName = model.HesapEposta,
            Email = model.HesapEposta,
            AdSoyad = model.AdSoyad,
            EmailConfirmed = true
        };

        var sonuc = await _kullaniciYoneticisi.CreateAsync(hesap, model.HesapSifre!);
        if (!sonuc.Succeeded)
        {
            foreach (var hata in sonuc.Errors)
            {
                ModelState.AddModelError(nameof(model.HesapEposta), hata.Description);
            }
            return null;
        }

        await _kullaniciYoneticisi.AddToRoleAsync(hesap, Roller.Veteriner);
        return hesap;
    }

    // Formdaki klinik listesi ile branş/bakım kutucukları için verileri hazırlar.
    private async Task SecenekleriHazirla()
    {
        var klinikler = await _depo.Klinikler.AsNoTracking().OrderBy(k => k.Ad).ToListAsync();
        ViewBag.Klinikler = new SelectList(klinikler, nameof(Klinik.Id), nameof(Klinik.Ad));
        ViewBag.Branslar = await _depo.Branslar.AsNoTracking().OrderBy(b => b.Ad).ToListAsync();
        ViewBag.Bakimlar = await _depo.Bakimlar.AsNoTracking().Include(b => b.Klinik)
            .OrderBy(b => b.Klinik!.Ad).ThenBy(b => b.Ad).ToListAsync();
    }
}