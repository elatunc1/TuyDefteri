using Microsoft.EntityFrameworkCore;
using TuyDefteri.Data;

// Aşama 1: Kurucu
// Ayar dosyalarını (appsettings.json vb.) okur, uygulamayı kurmaya hazırlanır.
var builder = WebApplication.CreateBuilder(args);

// Aşama 2: Servis kaydı
// MVC'yi açar: Controller'lar ve View'lar kullanılabilir olur.
builder.Services.AddControllersWithViews();

// KayitDeposu'nu SQLite ile kaydeder. Bağlantı dizesi appsettings.json'dan okunur.
builder.Services.AddDbContext<KayitDeposu>(secenek =>
    secenek.UseSqlite(builder.Configuration.GetConnectionString("TuyDefteri")));

// Aşama 3: İnşa
// Uygulama nesnesi oluşur. Bu satırdan sonra servis eklenemez.
var app = builder.Build();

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

// Adrese bakıp hangi Controller'ın hangi metoduna gideceğini bulur.
app.UseRouting();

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

// Uygulamayı başlatır ve istekleri dinlemeye başlar.
app.Run();