using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TuyDefteri.Data;
using TuyDefteri.Models;
using TuyDefteri.Services;
using TuyDefteri.ViewModels;

namespace TuyDefteri.Controllers;

// Bakıcının kendi patilileri. Her sorgu giriş yapan kişinin Id'siyle süzülür.
[Authorize(Roles = Roller.Bakici)]
public class PatiliController : Controller
{
    private readonly KayitDeposu _depo;
    private readonly UserManager<Kullanici> _kullaniciYoneticisi;
    private readonly FotografServisi _fotografServisi;

    public PatiliController(KayitDeposu depo, UserManager<Kullanici> kullaniciYoneticisi, FotografServisi fotografServisi)
    {
        _depo = depo;
        _kullaniciYoneticisi = kullaniciYoneticisi;
        _fotografServisi = fotografServisi;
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

    // GET /Patili/Detay/5 → Patilinin bilgileri ve aşı karnesi.
    public async Task<IActionResult> Detay(int id)
    {
        var patili = await BenimPatililerim
            .AsNoTracking()
            .Include(p => p.AsiKayitlari)
            .Include(p => p.Randevular).ThenInclude(r => r.Bakim)
            .Include(p => p.Randevular).ThenInclude(r => r.HekimGozlemi)
            .FirstOrDefaultAsync(p => p.Id == id);

        if (patili == null)
        {
            return NotFound();
        }

        return View(patili);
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
        FotografiKontrolEt(model);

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

        if (model.Fotograf != null)
        {
            patili.FotografYolu = await _fotografServisi.KaydetAsync(model.Fotograf);
        }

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
            Kilo = patili.Kilo,
            MevcutFotograf = patili.FotografYolu
        });
    }

    // POST /Patili/Duzenle/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(int id, PatiliViewModel model)
    {
        var patili = await BenimPatililerim.FirstOrDefaultAsync(p => p.Id == id);
        if (patili == null)
        {
            return NotFound();
        }

        FotografiKontrolEt(model);

        if (!ModelState.IsValid)
        {
            model.MevcutFotograf = patili.FotografYolu;
            return View("Form", model);
        }

        patili.Ad = model.Ad;
        patili.Tur = model.Tur;
        patili.Irk = model.Irk;
        patili.DogumTarihi = model.DogumTarihi!.Value;
        patili.Kilo = model.Kilo!.Value;

        // Yeni fotoğraf seçildiyse eskisini silip yenisini kaydet.
        if (model.Fotograf != null)
        {
            _fotografServisi.Sil(patili.FotografYolu);
            patili.FotografYolu = await _fotografServisi.KaydetAsync(model.Fotograf);
        }

        await _depo.SaveChangesAsync();

        TempData["Basari"] = $"{patili.Ad} güncellendi.";
        return RedirectToAction(nameof(Detay), new { id = patili.Id });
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
        _fotografServisi.Sil(patili.FotografYolu);

        TempData["Basari"] = $"{patili.Ad} silindi.";
        return RedirectToAction(nameof(Index));
    }

    // Fotoğraf seçildiyse uzantı ve boyutunu kontrol eder.
    private void FotografiKontrolEt(PatiliViewModel model)
    {
        if (model.Fotograf == null)
        {
            return;
        }

        var hata = _fotografServisi.Kontrol(model.Fotograf);
        if (hata != null)
        {
            ModelState.AddModelError(nameof(model.Fotograf), hata);
        }
    }
}