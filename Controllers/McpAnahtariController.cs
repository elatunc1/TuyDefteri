using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using TuyDefteri.Models;
using TuyDefteri.Services;

namespace TuyDefteri.Controllers;

// Bakıcının yapay zekâ asistanına bağlanmak için kullanacağı MCP anahtarı.
[Authorize(Roles = Roller.Bakici)]
public class McpAnahtariController : Controller
{
    private readonly UserManager<Kullanici> _kullaniciYoneticisi;
    private readonly McpAnahtarServisi _anahtarServisi;

    public McpAnahtariController(UserManager<Kullanici> kullaniciYoneticisi, McpAnahtarServisi anahtarServisi)
    {
        _kullaniciYoneticisi = kullaniciYoneticisi;
        _anahtarServisi = anahtarServisi;
    }

    // GET /McpAnahtari
    public async Task<IActionResult> Index()
    {
        var kullanici = await _kullaniciYoneticisi.GetUserAsync(User);
        ViewData["AnahtarVar"] = await _anahtarServisi.AnahtariVarMiAsync(kullanici!);
        return View();
    }

    // POST /McpAnahtari/Uret → Yeni anahtar üretir ve bir kez gösterir.
    // PRG yapılmaz: Anahtar TempData'ya (cookie) yazılmasın diye doğrudan View'a verilir.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Uret()
    {
        var kullanici = await _kullaniciYoneticisi.GetUserAsync(User);
        ViewData["YeniAnahtar"] = await _anahtarServisi.YeniAnahtarAsync(kullanici!);
        ViewData["AnahtarVar"] = true;
        return View("Index");
    }
}