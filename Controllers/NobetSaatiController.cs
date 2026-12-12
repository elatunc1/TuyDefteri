using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using TuyDefteri.Data;
using TuyDefteri.Models;
using TuyDefteri.ViewModels;

namespace TuyDefteri.Controllers;

// Veterinerlerin haftalık müsaitlik (nöbet) saatleri. Sadece Admin.
[Authorize(Roles = Roller.Admin)]
public class NobetSaatiController : Controller
{
    private readonly KayitDeposu _depo;

    public NobetSaatiController(KayitDeposu depo)
    {
        _depo = depo;
    }

    // GET /NobetSaati → Nöbetleri veteriner, gün ve saate göre sıralı listeler.
    public async Task<IActionResult> Index()
    {
        var nobetler = await _depo.NobetSaatleri
            .AsNoTracking()
            .Include(n => n.Veteriner)
            .ToListAsync();

        // Gün sırasını (Pazartesi önce) C# hesapladığı için sıralama bellekte yapılır.
        var sirali = nobetler
            .OrderBy(n => n.Veteriner!.AdSoyad)
            .ThenBy(n => GunAdlari.SiraNo(n.Gun))
            .ThenBy(n => n.Baslangic)
            .ToList();

        return View(sirali);
    }

    // GET /NobetSaati/Ekle
    public async Task<IActionResult> Ekle()
    {
        await SecenekleriHazirla();
        return View("Form", new NobetSaatiViewModel());
    }

    // POST /NobetSaati/Ekle
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Ekle(NobetSaatiViewModel model)
    {
        if (ModelState.IsValid)
        {
            await CakismayiKontrolEt(model, haricId: 0);
        }

        if (!ModelState.IsValid)
        {
            await SecenekleriHazirla();
            return View("Form", model);
        }

        _depo.NobetSaatleri.Add(new NobetSaati
        {
            VeterinerId = model.VeterinerId!.Value,
            Gun = model.Gun!.Value,
            Baslangic = model.Baslangic!.Value,
            Bitis = model.Bitis!.Value
        });
        await _depo.SaveChangesAsync();

        TempData["Basari"] = "Nöbet saati eklendi.";
        return RedirectToAction(nameof(Index));
    }

    // GET /NobetSaati/Duzenle/5
    public async Task<IActionResult> Duzenle(int id)
    {
        var nobet = await _depo.NobetSaatleri.FindAsync(id);
        if (nobet == null)
        {
            return NotFound();
        }

        await SecenekleriHazirla();
        return View("Form", new NobetSaatiViewModel
        {
            Id = nobet.Id,
            VeterinerId = nobet.VeterinerId,
            Gun = nobet.Gun,
            Baslangic = nobet.Baslangic,
            Bitis = nobet.Bitis
        });
    }

    // POST /NobetSaati/Duzenle/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(int id, NobetSaatiViewModel model)
    {
        if (ModelState.IsValid)
        {
            await CakismayiKontrolEt(model, haricId: id);
        }

        if (!ModelState.IsValid)
        {
            await SecenekleriHazirla();
            return View("Form", model);
        }

        var nobet = await _depo.NobetSaatleri.FindAsync(id);
        if (nobet == null)
        {
            return NotFound();
        }

        nobet.VeterinerId = model.VeterinerId!.Value;
        nobet.Gun = model.Gun!.Value;
        nobet.Baslangic = model.Baslangic!.Value;
        nobet.Bitis = model.Bitis!.Value;
        await _depo.SaveChangesAsync();

        TempData["Basari"] = "Nöbet saati güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    // POST /NobetSaati/Sil/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Sil(int id)
    {
        var nobet = await _depo.NobetSaatleri.FindAsync(id);
        if (nobet == null)
        {
            return NotFound();
        }

        _depo.NobetSaatleri.Remove(nobet);
        await _depo.SaveChangesAsync();

        TempData["Basari"] = "Nöbet saati silindi.";
        return RedirectToAction(nameof(Index));
    }

    // Aynı veterinerin aynı gündeki başka bir nöbetiyle saat çakışıyor mu?
    // İki aralık çakışır: (A başı < B sonu) VE (B başı < A sonu)
    private async Task CakismayiKontrolEt(NobetSaatiViewModel model, int haricId)
    {
        var ayniGunNobetler = await _depo.NobetSaatleri
            .AsNoTracking()
            .Where(n => n.VeterinerId == model.VeterinerId && n.Gun == model.Gun && n.Id != haricId)
            .ToListAsync();

        var cakisan = ayniGunNobetler.FirstOrDefault(n =>
            n.Baslangic < model.Bitis && model.Baslangic < n.Bitis);

        if (cakisan != null)
        {
            ModelState.AddModelError(string.Empty,
                $"Bu veterinerin aynı gün {cakisan.Baslangic:HH\\:mm} - {cakisan.Bitis:HH\\:mm} arasında başka bir nöbeti var.");
        }
    }

    // Veteriner ve gün açılır listeleri.
    private async Task SecenekleriHazirla()
    {
        var veterinerler = await _depo.Veterinerler.AsNoTracking().OrderBy(v => v.AdSoyad).ToListAsync();
        ViewBag.Veterinerler = new SelectList(veterinerler, nameof(Veteriner.Id), nameof(Veteriner.AdSoyad));
        ViewBag.Gunler = GunAdlari.HaftaSirasi
            .Select(g => new SelectListItem(GunAdlari.Ad(g), ((int)g).ToString()))
            .ToList();
    }
}