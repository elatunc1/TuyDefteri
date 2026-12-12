using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TuyDefteri.Data;
using TuyDefteri.Models;
using TuyDefteri.ViewModels;

namespace TuyDefteri.Controllers;

// Klinik CRUD işlemleri. Sadece Admin rolü girebilir.
[Authorize(Roles = Roller.Admin)]
public class KlinikController : Controller
{
    private readonly KayitDeposu _depo;

    public KlinikController(KayitDeposu depo)
    {
        _depo = depo;
    }

    // GET /Klinik → Tüm klinikleri listeler.
    public async Task<IActionResult> Index()
    {
        // AsNoTracking: Sadece göstereceğimiz için EF Core'un değişiklik takibine gerek yok.
        var klinikler = await _depo.Klinikler
            .AsNoTracking()
            .Include(k => k.Veterinerler)
            .Include(k => k.Bakimlar)
            .OrderBy(k => k.Ad)
            .ToListAsync();

        return View(klinikler);
    }

    // GET /Klinik/Ekle → Boş form.
    public IActionResult Ekle()
    {
        return View("Form", new KlinikViewModel());
    }

    // POST /Klinik/Ekle → Yeni klinik kaydeder.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Ekle(KlinikViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View("Form", model);
        }

        // Entity'yi formdaki alanlardan biz oluşturuyoruz (over-posting önlemi).
        var klinik = new Klinik
        {
            Ad = model.Ad,
            Adres = model.Adres,
            Telefon = model.Telefon,
            AcilisSaati = model.AcilisSaati!.Value,
            KapanisSaati = model.KapanisSaati!.Value
        };

        _depo.Klinikler.Add(klinik);
        await _depo.SaveChangesAsync();

        TempData["Basari"] = $"{klinik.Ad} eklendi.";
        return RedirectToAction(nameof(Index));
    }

    // GET /Klinik/Duzenle/5 → Mevcut bilgilerle dolu form.
    public async Task<IActionResult> Duzenle(int id)
    {
        var klinik = await _depo.Klinikler.FindAsync(id);
        if (klinik == null)
        {
            return NotFound();
        }

        var model = new KlinikViewModel
        {
            Id = klinik.Id,
            Ad = klinik.Ad,
            Adres = klinik.Adres,
            Telefon = klinik.Telefon,
            AcilisSaati = klinik.AcilisSaati,
            KapanisSaati = klinik.KapanisSaati
        };
        return View("Form", model);
    }

    // POST /Klinik/Duzenle/5 → Değişiklikleri kaydeder.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(int id, KlinikViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View("Form", model);
        }

        var klinik = await _depo.Klinikler.FindAsync(id);
        if (klinik == null)
        {
            return NotFound();
        }

        // Change tracking: Alanları değiştirip SaveChanges demek yeterli, Update() gerekmez (H10).
        klinik.Ad = model.Ad;
        klinik.Adres = model.Adres;
        klinik.Telefon = model.Telefon;
        klinik.AcilisSaati = model.AcilisSaati!.Value;
        klinik.KapanisSaati = model.KapanisSaati!.Value;
        await _depo.SaveChangesAsync();

        TempData["Basari"] = $"{klinik.Ad} güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    // POST /Klinik/Sil/5 → Kliniği siler. Silme her zaman POST ile yapılır.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Sil(int id)
    {
        var klinik = await _depo.Klinikler.FindAsync(id);
        if (klinik == null)
        {
            return NotFound();
        }

        try
        {
            _depo.Klinikler.Remove(klinik);
            await _depo.SaveChangesAsync();
            TempData["Basari"] = $"{klinik.Ad} silindi.";
        }
        catch (DbUpdateException)
        {
            // Restrict: İçinde veteriner veya bakım varsa veritabanı silmeye izin vermez.
            TempData["Hata"] = $"{klinik.Ad} silinemedi. Önce bu klinikteki veterinerleri ve bakımları silin.";
        }

        return RedirectToAction(nameof(Index));
    }
}