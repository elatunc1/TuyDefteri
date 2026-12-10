using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using TuyDefteri.Models;
using TuyDefteri.ViewModels;

namespace TuyDefteri.Controllers;

// Kayıt olma, giriş ve çıkış işlemleri.
public class HesapController : Controller
{
    // Kullanıcı oluşturma, rol atama gibi işler için.
    private readonly UserManager<Kullanici> _kullaniciYoneticisi;
    // Giriş ve çıkış (cookie oluşturma/silme) işleri için.
    private readonly SignInManager<Kullanici> _girisYoneticisi;

    // Dependency Injection: İkisini de Program.cs'teki AddIdentity kaydından otomatik alırız.
    public HesapController(UserManager<Kullanici> kullaniciYoneticisi, SignInManager<Kullanici> girisYoneticisi)
    {
        _kullaniciYoneticisi = kullaniciYoneticisi;
        _girisYoneticisi = girisYoneticisi;
    }

    // GET /Hesap/Kayit → Boş kayıt formunu gösterir.
    [HttpGet]
    public IActionResult Kayit()
    {
        return View();
    }

    // POST /Hesap/Kayit → Formdan gelen bilgilerle yeni bakıcı hesabı açar.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Kayit(KayitViewModel model)
    {
        // Doğrulama kurallarından biri bozulduysa formu hatalarla geri göster.
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var kullanici = new Kullanici
        {
            UserName = model.Email,
            Email = model.Email,
            AdSoyad = model.AdSoyad
        };

        var sonuc = await _kullaniciYoneticisi.CreateAsync(kullanici, model.Sifre);

        // Örn. bu e-posta zaten kayıtlıysa Identity'nin hatalarını forma ekle.
        if (!sonuc.Succeeded)
        {
            foreach (var hata in sonuc.Errors)
            {
                ModelState.AddModelError(string.Empty, hata.Description);
            }
            return View(model);
        }

        // Kayıt olan herkes Bakici rolüyle başlar. Rol formdan gelmez, sunucuda verilir.
        await _kullaniciYoneticisi.AddToRoleAsync(kullanici, Roller.Bakici);
        await _girisYoneticisi.SignInAsync(kullanici, isPersistent: false);

        // PRG: POST'tan sonra yönlendir, sayfa yenilenince form tekrar gönderilmesin.
        return RedirectToAction("Index", "Home");
    }

    // GET /Hesap/Giris → Giriş formunu gösterir.
    // returnUrl: Kullanıcı giriş yapmadan korumalı bir sayfaya girmeye çalıştıysa o sayfanın adresi.
    [HttpGet]
    public IActionResult Giris(string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        return View();
    }

    // POST /Hesap/Giris → E-posta ve şifreyi kontrol eder, doğruysa giriş cookie'si oluşturur.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Giris(GirisViewModel model, string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var sonuc = await _girisYoneticisi.PasswordSignInAsync(
            model.Email, model.Sifre, model.BeniHatirla, lockoutOnFailure: false);

        if (!sonuc.Succeeded)
        {
            // Hangisinin yanlış olduğunu söylemiyoruz; böylece kayıtlı e-postalar tahmin edilemez.
            ModelState.AddModelError(string.Empty, "E-posta veya şifre hatalı.");
            return View(model);
        }

        // Sadece kendi sitemizin içindeki bir adrese dön (başka siteye yönlendirme saldırısını önler).
        if (Url.IsLocalUrl(returnUrl))
        {
            return Redirect(returnUrl);
        }
        return RedirectToAction("Index", "Home");
    }

    // POST /Hesap/Cikis → Giriş cookie'sini siler.
    // Çıkış POST ile yapılır; GET olsaydı başka bir site bir resim etiketiyle bizi çıkış yaptırabilirdi.
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize]
    public async Task<IActionResult> Cikis()
    {
        await _girisYoneticisi.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }

    // GET /Hesap/ErisimYok → Giriş yapmış ama yetkisi olmayan kişiye gösterilir.
    [HttpGet]
    public IActionResult ErisimYok()
    {
        return View();
    }
}