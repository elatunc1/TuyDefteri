using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TuyDefteri.Data;
using TuyDefteri.Models;
using TuyDefteri.ViewModels;

namespace TuyDefteri.Controllers;

// Patilinin aşı karnesi satırları. Bakıcı sadece kendi patilisinin karnesini değiştirebilir.
[Authorize(Roles = Roller.Bakici)]
public class AsiKarnesiController : Controller
{
    private readonly KayitDeposu _depo;
    private readonly UserManager<Kullanici> _kullaniciYoneticisi;

    public AsiKarnesiController(KayitDeposu depo, UserManager<Kullanici> kullaniciYoneticisi)
    {
        _depo = depo;
        _kullaniciYoneticisi = kullaniciYoneticisi;
    }

    private string BakiciId => _kullaniciYoneticisi.GetUserId(User)!;

    // Sadece bu bakıcının patililerine ait aşı kayıtları. Patili üzerinden sahibine bakılır.
    private IQueryable<AsiKarnesi> BenimKayitlarim => _depo.AsiKarneleri.Where(a => a.Patili!.BakiciId == BakiciId);

    // GET /AsiKarnesi/Ekle?patiliId=5
    public async Task<IActionResult> Ekle(int patiliId)
    {
        var patili = await BenimPatilimiGetir(patiliId);
        if (patili == null)
        {
            return NotFound();
        }

        return View("Form", new AsiKarnesiViewModel { PatiliId = patili.Id, PatiliAdi = patili.Ad });
    }

    // POST /AsiKarnesi/Ekle
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Ekle(AsiKarnesiViewModel model)
    {
        // Gizli alandaki PatiliId değiştirilmiş olabilir: Patili gerçekten bu bakıcının mı?
        var patili = await BenimPatilimiGetir(model.PatiliId);
        if (patili == null)
        {
            return NotFound();
        }

        if (!ModelState.IsValid)
        {
            model.PatiliAdi = patili.Ad;
            return View("Form", model);
        }

        _depo.AsiKarneleri.Add(new AsiKarnesi
        {
            PatiliId = patili.Id,
            AsiAdi = model.AsiAdi,
            YapildigiTarih = model.YapildigiTarih!.Value,
            SonrakiDozTarihi = model.SonrakiDozTarihi
        });
        await _depo.SaveChangesAsync();

        TempData["Basari"] = $"{model.AsiAdi} aşısı karneye eklendi.";
        return RedirectToAction("Detay", "Patili", new { id = patili.Id });
    }

    // GET /AsiKarnesi/Duzenle/5
    public async Task<IActionResult> Duzenle(int id)
    {
        var kayit = await BenimKayitlarim.Include(a => a.Patili).FirstOrDefaultAsync(a => a.Id == id);
        if (kayit == null)
        {
            return NotFound();
        }

        return View("Form", new AsiKarnesiViewModel
        {
            Id = kayit.Id,
            PatiliId = kayit.PatiliId,
            PatiliAdi = kayit.Patili!.Ad,
            AsiAdi = kayit.AsiAdi,
            YapildigiTarih = kayit.YapildigiTarih,
            SonrakiDozTarihi = kayit.SonrakiDozTarihi
        });
    }

    // POST /AsiKarnesi/Duzenle/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(int id, AsiKarnesiViewModel model)
    {
        var kayit = await BenimKayitlarim.Include(a => a.Patili).FirstOrDefaultAsync(a => a.Id == id);
        if (kayit == null)
        {
            return NotFound();
        }

        if (!ModelState.IsValid)
        {
            model.PatiliAdi = kayit.Patili!.Ad;
            return View("Form", model);
        }

        // Kaydın hangi patiliye ait olduğu değiştirilmez, formdaki PatiliId dikkate alınmaz.
        kayit.AsiAdi = model.AsiAdi;
        kayit.YapildigiTarih = model.YapildigiTarih!.Value;
        kayit.SonrakiDozTarihi = model.SonrakiDozTarihi;
        await _depo.SaveChangesAsync();

        TempData["Basari"] = $"{kayit.AsiAdi} kaydı güncellendi.";
        return RedirectToAction("Detay", "Patili", new { id = kayit.PatiliId });
    }

    // POST /AsiKarnesi/Sil/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Sil(int id)
    {
        var kayit = await BenimKayitlarim.FirstOrDefaultAsync(a => a.Id == id);
        if (kayit == null)
        {
            return NotFound();
        }

        _depo.AsiKarneleri.Remove(kayit);
        await _depo.SaveChangesAsync();

        TempData["Basari"] = $"{kayit.AsiAdi} kaydı silindi.";
        return RedirectToAction("Detay", "Patili", new { id = kayit.PatiliId });
    }

    // Patili bu bakıcıya aitse getirir, değilse null.
    private Task<Patili?> BenimPatilimiGetir(int patiliId)
    {
        return _depo.Patililer.FirstOrDefaultAsync(p => p.Id == patiliId && p.BakiciId == BakiciId);
    }
}