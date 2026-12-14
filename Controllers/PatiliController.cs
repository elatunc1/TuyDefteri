using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TuyDefteri.Data;
using TuyDefteri.Models;
using TuyDefteri.ViewModels;

namespace TuyDefteri.Controllers;

// Bakıcının kendi patilileri. Her sorgu giriş yapan kişinin Id'siyle süzülür.
[Authorize(Roles = Roller.Bakici)]
public class PatiliController : Controller
{
    private readonly KayitDeposu _depo;
    private readonly UserManager<Kullanici> _kullaniciYoneticisi;

    public PatiliController(KayitDeposu depo, UserManager<Kullanici> kullaniciYoneticisi)
    {
        _depo = depo;
        _kullaniciYoneticisi = kullaniciYoneticisi;
    }

    // Giriş yapan kişinin Id'si cookie'den okunur, formdan değil.
    private string BakiciId => _kullaniciYoneticisi.GetUserId(User)!;

    // Sadece bu bakıcıya ait patilileri getiren temel sorgu.
    private IQueryable<Patili> BenimPatililerim => _depo.Patililer.Where(p => p.BakiciId == BakiciId);

    // GET /Patili → Patililerim
    public async Task<IActionResult> Index()
    {
        var patililer = await BenimPatililerim
            .AsNoTracking()
            .OrderBy(p => p.Ad)
            .ToListAsync();

        return View(patililer);
    }

    // GET /Patili/Ekle
    public IActionResult Ekle()
    {
        return View("Form", new PatiliViewModel());
    }

    // POST /Patili/Ekle
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Ekle(PatiliViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View("Form", model);
        }

        var patili = new Patili
        {
            Ad = model.Ad,
            Tur = model.Tur,
            Irk = model.Irk,
            DogumTarihi = model.DogumTarihi!.Value,
            Kilo = model.Kilo!.Value,
            // Sahibi her zaman giriş yapan kişi. Formdan gelse bile dikkate alınmaz.
            BakiciId = BakiciId
        };

        _depo.Patililer.Add(patili);
        await _depo.SaveChangesAsync();

        TempData["Basari"] = $"{patili.Ad} eklendi.";
        return RedirectToAction(nameof(Index));
    }

    // GET /Patili/Duzenle/5
    public async Task<IActionResult> Duzenle(int id)
    {
        // Başkasının patilisinin Id'si yazılırsa kayıt bulunamaz → 404.
        var patili = await BenimPatililerim.FirstOrDefaultAsync(p => p.Id == id);
        if (patili == null)
        {
            return NotFound();
        }

        return View("Form", new PatiliViewModel
        {
            Id = patili.Id,
            Ad = patili.Ad,
            Tur = patili.Tur,
            Irk = patili.Irk,
            DogumTarihi = patili.DogumTarihi,
            Kilo = patili.Kilo
        });
    }

    // POST /Patili/Duzenle/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(int id, PatiliViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View("Form", model);
        }

        var patili = await BenimPatililerim.FirstOrDefaultAsync(p => p.Id == id);
        if (patili == null)
        {
            return NotFound();
        }

        patili.Ad = model.Ad;
        patili.Tur = model.Tur;
        patili.Irk = model.Irk;
        patili.DogumTarihi = model.DogumTarihi!.Value;
        patili.Kilo = model.Kilo!.Value;
        await _depo.SaveChangesAsync();

        TempData["Basari"] = $"{patili.Ad} güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    // POST /Patili/Sil/5 → Aşı kayıtları ve randevuları da silinir (Cascade).
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Sil(int id)
    {
        var patili = await BenimPatililerim.FirstOrDefaultAsync(p => p.Id == id);
        if (patili == null)
        {
            return NotFound();
        }

        _depo.Patililer.Remove(patili);
        await _depo.SaveChangesAsync();

        TempData["Basari"] = $"{patili.Ad} silindi.";
        return RedirectToAction(nameof(Index));
    }
}