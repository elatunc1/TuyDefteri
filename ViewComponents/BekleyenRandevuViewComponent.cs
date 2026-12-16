using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TuyDefteri.Data;
using TuyDefteri.Models;

namespace TuyDefteri.ViewComponents;

// Menüdeki "onay bekleyen randevu" sayacı (H03).
// Partial View'dan farkı: Kendi C# kodu var, veritabanından veriyi kendisi çeker.
public class BekleyenRandevuViewComponent : ViewComponent
{
    private readonly KayitDeposu _depo;
    private readonly UserManager<Kullanici> _kullaniciYoneticisi;

    public BekleyenRandevuViewComponent(KayitDeposu depo, UserManager<Kullanici> kullaniciYoneticisi)
    {
        _depo = depo;
        _kullaniciYoneticisi = kullaniciYoneticisi;
    }

    public async Task<IViewComponentResult> InvokeAsync()
    {
        var sorgu = _depo.Randevular.Where(r => r.Durum == RandevuDurumu.Bekliyor);

        // Veteriner sadece kendine gelen talepleri sayar.
        if (!UserClaimsPrincipal.IsInRole(Roller.Admin))
        {
            var kullaniciId = _kullaniciYoneticisi.GetUserId(UserClaimsPrincipal);
            sorgu = sorgu.Where(r => r.Veteriner!.KullaniciId == kullaniciId);
        }

        var sayi = await sorgu.CountAsync();
        return View(sayi);
    }
}