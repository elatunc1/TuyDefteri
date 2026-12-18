using System.Globalization;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Localization;
using Microsoft.EntityFrameworkCore;
using TuyDefteri.Data;
using TuyDefteri.Mcp;
using TuyDefteri.Models;
using TuyDefteri.Services;

// Aşama 1: Kurucu
// Ayar dosyalarını (appsettings.json vb.) okur, uygulamayı kurmaya hazırlanır.
var builder = WebApplication.CreateBuilder(args);

// Aşama 2: Servis kaydı
// MVC'yi açar: Controller'lar ve View'lar kullanılabilir olur.
builder.Services.AddControllersWithViews(secenek =>
{
    // Model Binding'in kendi hata mesajlarını Türkçeleştirir (örn. sayı alanına harf yazılınca).
    var mesajlar = secenek.ModelBindingMessageProvider;
    mesajlar.SetValueMustNotBeNullAccessor(_ => "Bu alan boş bırakılamaz.");
    mesajlar.SetAttemptedValueIsInvalidAccessor((deger, alan) => $"'{deger}' değeri {alan} için geçerli değil.");
    mesajlar.SetValueMustBeANumberAccessor(alan => $"{alan} bir sayı olmalı.");
});

// KayitDeposu'nu SQLite ile kaydeder. Bağlantı dizesi appsettings.json'dan okunur.
builder.Services.AddDbContext<KayitDeposu>(secenek =>
    secenek.UseSqlite(builder.Configuration.GetConnectionString("TuyDefteri")));

// Identity: Kullanıcı ve rol sistemini açar, verileri KayitDeposu'nda tutar.
builder.Services.AddIdentity<Kullanici, IdentityRole>(secenek =>
    {
        // Ödevdeki admin şifresi "sau" olduğu için şifre kuralları gevşetildi.
        secenek.Password.RequiredLength = 3;
        secenek.Password.RequireDigit = false;
        secenek.Password.RequireUppercase = false;
        secenek.Password.RequireLowercase = false;
        secenek.Password.RequireNonAlphanumeric = false;

        // Aynı e-postayla iki hesap açılamaz.
        secenek.User.RequireUniqueEmail = true;
    })
    .AddEntityFrameworkStores<KayitDeposu>()
    .AddDefaultTokenProviders();

// Giriş cookie'sinin ayarları.
builder.Services.ConfigureApplicationCookie(secenek =>
{
    // Giriş yapmamış kişi korumalı sayfaya girerse buraya yönlendirilir.
    secenek.LoginPath = "/Hesap/Giris";
    // Giriş yapmış ama yetkisi olmayan kişi buraya yönlendirilir.
    secenek.AccessDeniedPath = "/Hesap/ErisimYok";
    secenek.Cookie.Name = "TuyDefteri.Oturum";
    // JavaScript cookie'yi okuyamaz (XSS ile çalınmasını zorlaştırır).
    secenek.Cookie.HttpOnly = true;

    // API isteklerinde giriş sayfasına yönlendirme (302) yerine doğru durum kodu dönülür: 401 / 403.
    secenek.Events.OnRedirectToLogin = baglam =>
    {
        if (baglam.Request.Path.StartsWithSegments("/api"))
        {
            baglam.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return Task.CompletedTask;
        }
        baglam.Response.Redirect(baglam.RedirectUri);
        return Task.CompletedTask;
    };
    secenek.Events.OnRedirectToAccessDenied = baglam =>
    {
        if (baglam.Request.Path.StartsWithSegments("/api"))
        {
            baglam.Response.StatusCode = StatusCodes.Status403Forbidden;
            return Task.CompletedTask;
        }
        baglam.Response.Redirect(baglam.RedirectUri);
        return Task.CompletedTask;
    };
});

// Kendi servisimiz. Scoped: Her HTTP isteği için bir tane oluşturulur (H02).
builder.Services.AddScoped<FotografServisi>();
builder.Services.AddScoped<RandevuServisi>();
builder.Services.AddScoped<KarneServisi>();
builder.Services.AddScoped<McpAnahtarServisi>();

// MCP istemcileri cookie değil "Bearer <anahtar>" başlığıyla gelir; bunun için ikinci bir kimlik doğrulama şeması.
builder.Services.AddAuthentication()
    .AddScheme<AuthenticationSchemeOptions, McpAnahtarDogrulayici>(McpAnahtarDogrulayici.Sema, null);

// MCP sunucusu: TuyDefteriAraclari sınıfındaki araçlar /mcp adresinden sunulur.
// Stateless: Her istek kendi HTTP isteği içinde işlenir, böylece araçlar o isteğin kullanıcısını görür.
builder.Services.AddHttpContextAccessor();
builder.Services.AddMcpServer()
    .WithHttpTransport(secenek => secenek.Stateless = true)
    .WithTools<TuyDefteriAraclari>();

// Aşama 3: İnşa
// Uygulama nesnesi oluşur. Bu satırdan sonra servis eklenemez.
var app = builder.Build();

// Rolleri ve admin hesabını hazırla.
using (var kapsam = app.Services.CreateScope())
{
    await BaslangicVerisi.HazirlaAsync(kapsam.ServiceProvider);
}

// Aşama 4: Pipeline
// Gelen her istek aşağıdaki ara katmanlardan (middleware) sırayla geçer.

// Geliştirme modunda değilsek (gerçek kullanıcılar varsa):
if (!app.Environment.IsDevelopment())
{
    // Hata olursa kullanıcıya sade bir hata sayfası göster.
    app.UseExceptionHandler("/Home/Error");
    // Tarayıcıya "bu siteye hep https ile gel" der.
    app.UseHsts();
}

// http ile gelen isteği https'e yönlendirir.
app.UseHttpsRedirection();

// Kültürü Türkçe'ye sabitler: "150,50" gibi sayılar ve tarihler her bilgisayarda aynı okunur.
// Model Binding'den önce çalışmalı, bu yüzden UseRouting'den önce (H06).
// useUserOverride: false → Windows'taki kişisel bölge ayarları (örn. ondalık ayırıcının nokta yapılması) yok sayılır.
var turkce = new CultureInfo("tr-TR", useUserOverride: false);
app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture(turkce),
    SupportedCultures = new[] { turkce },
    SupportedUICultures = new[] { turkce }
});

// Adrese bakıp hangi Controller'ın hangi metoduna gideceğini bulur.
app.UseRouting();

// "Bu kişi kim?" sorusunu cevaplar (cookie'yi okur).
// Sıra önemli: Kim olduğunu bilmeden izin kontrolü yapılamaz, bu yüzden Authorization'dan önce.
app.UseAuthentication();

// "Bu kişinin bu sayfaya izni var mı?" kontrolü.
app.UseAuthorization();

// wwwroot'taki CSS, JS ve resim dosyalarını sunar.
app.MapStaticAssets();

// Varsayılan rota: /Controller/Action/id (id isteğe bağlı).
// Boş adres gelirse HomeController.Index() çalışır.
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

// MCP ucu: Sadece geçerli MCP anahtarı olan bakıcılar girebilir. Anahtarsız 401, başka rol 403.
app.MapMcp("/mcp").RequireAuthorization(new AuthorizeAttribute
{
    AuthenticationSchemes = McpAnahtarDogrulayici.Sema,
    Roles = Roller.Bakici
});

// Uygulamayı başlatır ve istekleri dinlemeye başlar.
app.Run();