using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using TuyDefteri.Data;
using TuyDefteri.Models;
using TuyDefteri.ViewModels;

namespace TuyDefteri.Controllers;

// Bakım hizmeti (muayene, aşı, tıraş...) CRUD işlemleri. Sadece Admin.
[Authorize(Roles = Roller.Admin)]
public class BakimController : Controller
{
    private readonly KayitDeposu _depo;

    public BakimController(KayitDeposu depo)
    {
        _depo = depo;
    }

    // GET /Bakim → Tüm bakımları klinikleriyle birlikte listeler.
    public async Task<IActionResult> Index()
    {
        var bakimlar = await _depo.Bakimlar
            .AsNoTracking()
            .Include(b => b.Klinik)
            .OrderBy(b => b.Klinik!.Ad)
            .ThenBy(b => b.Ad)
            .ToListAsync();

        return View(bakimlar);
    }

    // GET /Bakim/Ekle
    public async Task<IActionResult> Ekle()
    {
        await KlinikListesiniHazirla();
        return View("Form", new BakimViewModel());
    }

    // POST /Bakim/Ekle
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Ekle(BakimViewModel model)
    {
        if (!ModelState.IsValid)
        {
            await KlinikListesiniHazirla();
            return View("Form", model);
        }

        var bakim = new Bakim
        {
            Ad = model.Ad,
            SureDakika = model.SureDakika!.Value,
            Ucret = model.Ucret!.Value,
            KlinikId = model.KlinikId!.Value
        };

        _depo.Bakimlar.Add(bakim);
        await _depo.SaveChangesAsync();

        TempData["Basari"] = $"{bakim.Ad} eklendi.";
        return RedirectToAction(nameof(Index));
    }

    // GET /Bakim/Duzenle/5
    public async Task<IActionResult> Duzenle(int id)
    {
        var bakim = await _depo.Bakimlar.FindAsync(id);
        if (bakim == null)
        {
            return NotFound();
        }

        await KlinikListesiniHazirla();
        return View("Form", new BakimViewModel
        {
            Id = bakim.Id,
            Ad = bakim.Ad,
            SureDakika = bakim.SureDakika,
            Ucret = bakim.Ucret,
            KlinikId = bakim.KlinikId
        });
    }

    // POST /Bakim/Duzenle/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(int id, BakimViewModel model)
    {
        if (!ModelState.IsValid)
        {
            await KlinikListesiniHazirla();
            return View("Form", model);
        }

        var bakim = await _depo.Bakimlar.FindAsync(id);
        if (bakim == null)
        {
            return NotFound();
        }

        // Not: Ücret değişse de eski randevular etkilenmez, çünkü randevu kendi ücretini saklar.
        bakim.Ad = model.Ad;
        bakim.SureDakika = model.SureDakika!.Value;
        bakim.Ucret = model.Ucret!.Value;
        bakim.KlinikId = model.KlinikId!.Value;
        await _depo.SaveChangesAsync();

        TempData["Basari"] = $"{bakim.Ad} güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    // POST /Bakim/Sil/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Sil(int id)
    {
        var bakim = await _depo.Bakimlar.FindAsync(id);
        if (bakim == null)
        {
            return NotFound();
        }

        try
        {
            _depo.Bakimlar.Remove(bakim);
            await _depo.SaveChangesAsync();
            TempData["Basari"] = $"{bakim.Ad} silindi.";
        }
        catch (DbUpdateException)
        {
            TempData["Hata"] = $"{bakim.Ad} silinemedi, bu bakıma ait randevular var.";
        }

        return RedirectToAction(nameof(Index));
    }

    // Formdaki klinik açılır listesi için seçenekleri ViewBag'e koyar.
    private async Task KlinikListesiniHazirla()
    {
        var klinikler = await _depo.Klinikler.AsNoTracking().OrderBy(k => k.Ad).ToListAsync();
        ViewBag.Klinikler = new SelectList(klinikler, nameof(Klinik.Id), nameof(Klinik.Ad));
    }
}