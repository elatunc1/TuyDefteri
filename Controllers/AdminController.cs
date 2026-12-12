using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TuyDefteri.Data;
using TuyDefteri.Models;

namespace TuyDefteri.Controllers;

// Admin panelinin özet sayfası. Sadece Admin.
[Authorize(Roles = Roller.Admin)]
public class AdminController : Controller
{
    private readonly KayitDeposu _depo;

    public AdminController(KayitDeposu depo)
    {
        _depo = depo;
    }

    // GET /Admin → Sistemdeki kayıt sayılarını gösterir.
    public async Task<IActionResult> Index()
    {
        // CountAsync: Satırları belleğe almadan, sayımı veritabanına yaptırır (H11).
        ViewBag.KlinikSayisi = await _depo.Klinikler.CountAsync();
        ViewBag.BakimSayisi = await _depo.Bakimlar.CountAsync();
        ViewBag.BransSayisi = await _depo.Branslar.CountAsync();
        ViewBag.VeterinerSayisi = await _depo.Veterinerler.CountAsync();
        ViewBag.PatiliSayisi = await _depo.Patililer.CountAsync();
        ViewBag.BekleyenRandevu = await _depo.Randevular.CountAsync(r => r.Durum == RandevuDurumu.Bekliyor);

        return View();
    }
}