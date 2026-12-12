using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TuyDefteri.Data;
using TuyDefteri.Models;
using TuyDefteri.ViewModels;

namespace TuyDefteri.Controllers;

// Branş (küçük hayvan, egzotik, cerrahi...) CRUD işlemleri. Sadece Admin.
[Authorize(Roles = Roller.Admin)]
public class BransController : Controller
{
    private readonly KayitDeposu _depo;

    public BransController(KayitDeposu depo)
    {
        _depo = depo;
    }

    // GET /Brans
    public async Task<IActionResult> Index()
    {
        var branslar = await _depo.Branslar
            .AsNoTracking()
            .Include(b => b.Veterinerler)
            .OrderBy(b => b.Ad)
            .ToListAsync();

        return View(branslar);
    }

    // GET /Brans/Ekle
    public IActionResult Ekle()
    {
        return View("Form", new BransViewModel());
    }

    // POST /Brans/Ekle
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Ekle(BransViewModel model)
    {
        // Aynı adda ikinci bir branş eklenmesin.
        if (await _depo.Branslar.AnyAsync(b => b.Ad == model.Ad))
        {
            ModelState.AddModelError(nameof(model.Ad), "Bu adda bir branş zaten var.");
        }

        if (!ModelState.IsValid)
        {
            return View("Form", model);
        }

        _depo.Branslar.Add(new Brans { Ad = model.Ad });
        await _depo.SaveChangesAsync();

        TempData["Basari"] = $"{model.Ad} eklendi.";
        return RedirectToAction(nameof(Index));
    }

    // GET /Brans/Duzenle/5
    public async Task<IActionResult> Duzenle(int id)
    {
        var brans = await _depo.Branslar.FindAsync(id);
        if (brans == null)
        {
            return NotFound();
        }

        return View("Form", new BransViewModel { Id = brans.Id, Ad = brans.Ad });
    }

    // POST /Brans/Duzenle/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(int id, BransViewModel model)
    {
        if (await _depo.Branslar.AnyAsync(b => b.Ad == model.Ad && b.Id != id))
        {
            ModelState.AddModelError(nameof(model.Ad), "Bu adda bir branş zaten var.");
        }

        if (!ModelState.IsValid)
        {
            return View("Form", model);
        }

        var brans = await _depo.Branslar.FindAsync(id);
        if (brans == null)
        {
            return NotFound();
        }

        brans.Ad = model.Ad;
        await _depo.SaveChangesAsync();

        TempData["Basari"] = $"{brans.Ad} güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    // POST /Brans/Sil/5 → Branş silinince veterinerlerle bağlantısı da silinir, veterinerler kalır.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Sil(int id)
    {
        var brans = await _depo.Branslar.FindAsync(id);
        if (brans == null)
        {
            return NotFound();
        }

        _depo.Branslar.Remove(brans);
        await _depo.SaveChangesAsync();

        TempData["Basari"] = $"{brans.Ad} silindi.";
        return RedirectToAction(nameof(Index));
    }
}