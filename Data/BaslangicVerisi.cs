using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TuyDefteri.Models;

namespace TuyDefteri.Data;

// Uygulama her açıldığında çalışır: eksik olan rolleri ve admin hesabını oluşturur.
public static class BaslangicVerisi
{
    public static async Task HazirlaAsync(IServiceProvider servisler)
    {
        // Uygulanmamış migration varsa veritabanına uygular.
        var depo = servisler.GetRequiredService<KayitDeposu>();
        await depo.Database.MigrateAsync();

        // Üç rolü oluştur (zaten varsa atla).
        var rolYoneticisi = servisler.GetRequiredService<RoleManager<IdentityRole>>();
        foreach (var rol in new[] { Roller.Admin, Roller.Veteriner, Roller.Bakici })
        {
            if (!await rolYoneticisi.RoleExistsAsync(rol))
            {
                await rolYoneticisi.CreateAsync(new IdentityRole(rol));
            }
        }

        // Ödevin istediği admin hesabını oluştur (zaten varsa atla).
        var kullaniciYoneticisi = servisler.GetRequiredService<UserManager<Kullanici>>();
        const string adminEposta = "b241200003@sakarya.edu.tr";

        if (await kullaniciYoneticisi.FindByEmailAsync(adminEposta) == null)
        {
            var admin = new Kullanici
            {
                UserName = adminEposta,
                Email = adminEposta,
                AdSoyad = "Ela Tunç",
                EmailConfirmed = true
            };

            // Şifre veritabanına düz metin olarak değil, özet (hash) olarak kaydedilir.
            await kullaniciYoneticisi.CreateAsync(admin, "sau");
            await kullaniciYoneticisi.AddToRoleAsync(admin, Roller.Admin);
        }
         // Veritabanı boşsa örnek veri ekle.
        await OrnekVeri.EkleAsync(depo, kullaniciYoneticisi);
    }
}