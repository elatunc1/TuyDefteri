using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TuyDefteri.Models;

namespace TuyDefteri.Data;

// Veritabanı boşsa örnek klinik, bakım, veteriner ve nöbet saatleri ekler (deneme ve sunum için).
public static class OrnekVeri
{
    public static async Task EkleAsync(KayitDeposu depo, UserManager<Kullanici> kullaniciYoneticisi)
    {
        // Daha önce klinik eklendiyse hiçbir şey yapma.
        if (await depo.Klinikler.AnyAsync())
        {
            return;
        }

        var klinik = new Klinik
        {
            Ad = "Tüylü Dostlar Kliniği",
            Adres = "Serdivan / Sakarya",
            Telefon = "0264 000 00 00",
            AcilisSaati = new TimeOnly(9, 0),
            KapanisSaati = new TimeOnly(19, 0)
        };

        var muayene = new Bakim { Ad = "Genel muayene", SureDakika = 30, Ucret = 450, Klinik = klinik };
        var karma = new Bakim { Ad = "Karma aşı", SureDakika = 20, Ucret = 600, Klinik = klinik };
        var kuduz = new Bakim { Ad = "Kuduz aşısı", SureDakika = 15, Ucret = 400, Klinik = klinik };
        var tiras = new Bakim { Ad = "Tıraş ve bakım", SureDakika = 60, Ucret = 750, Klinik = klinik };
        var dis = new Bakim { Ad = "Diş temizliği", SureDakika = 45, Ucret = 1200, Klinik = klinik };
        var kisir = new Bakim { Ad = "Kısırlaştırma", SureDakika = 120, Ucret = 3500, Klinik = klinik };

        var kucukHayvan = new Brans { Ad = "Küçük hayvan" };
        var egzotik = new Brans { Ad = "Egzotik hayvan" };
        var cerrahi = new Brans { Ad = "Cerrahi" };
        var dermatoloji = new Brans { Ad = "Dermatoloji" };

        var deniz = new Veteriner
        {
            AdSoyad = "Dr. Deniz Aksoy",
            Klinik = klinik,
            Branslar = { kucukHayvan, dermatoloji },
            Bakimlar = { muayene, karma, kuduz, tiras },
            KullaniciId = await HesapAcAsync(kullaniciYoneticisi, "deniz@tuydefteri.com", "Dr. Deniz Aksoy", Roller.Veteriner)
        };

        var kerem = new Veteriner
        {
            AdSoyad = "Dr. Kerem Yalın",
            Klinik = klinik,
            Branslar = { cerrahi, egzotik },
            Bakimlar = { muayene, dis, kisir },
            KullaniciId = await HesapAcAsync(kullaniciYoneticisi, "kerem@tuydefteri.com", "Dr. Kerem Yalın", Roller.Veteriner)
        };

        // Deniz hafta içi öğleden önce ve sonra, Kerem salı-perşembe-cumartesi nöbetçi.
        foreach (var gun in new[] { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday })
        {
            deniz.NobetSaatleri.Add(new NobetSaati { Gun = gun, Baslangic = new TimeOnly(9, 0), Bitis = new TimeOnly(13, 0) });
            deniz.NobetSaatleri.Add(new NobetSaati { Gun = gun, Baslangic = new TimeOnly(14, 0), Bitis = new TimeOnly(18, 0) });
        }
        foreach (var gun in new[] { DayOfWeek.Tuesday, DayOfWeek.Thursday, DayOfWeek.Saturday })
        {
            kerem.NobetSaatleri.Add(new NobetSaati { Gun = gun, Baslangic = new TimeOnly(10, 0), Bitis = new TimeOnly(17, 0) });
        }

        // Deneme bakıcısı ve patilisi Pamuk.
        var bakiciId = await HesapAcAsync(kullaniciYoneticisi, "bakici@tuydefteri.com", "Deneme Bakıcı", Roller.Bakici);
        var pamuk = new Patili
        {
            Ad = "Pamuk",
            Tur = "Kedi",
            Irk = "Tekir",
            DogumTarihi = new DateOnly(2023, 4, 10),
            Kilo = 4.5,
            BakiciId = bakiciId!,
            AsiKayitlari =
            {
                new AsiKarnesi { AsiAdi = "Kuduz", YapildigiTarih = new DateOnly(2026, 1, 15), SonrakiDozTarihi = new DateOnly(2027, 1, 15) }
            }
        };

        // Sadece en üstteki nesneleri eklemek yeter; bağlı nesneleri EF Core kendisi ekler.
        depo.AddRange(deniz, kerem, pamuk);
        await depo.SaveChangesAsync();
    }

    // Hesap yoksa açar ve rol verir. Kullanıcının Id'sini döner.
    private static async Task<string?> HesapAcAsync(UserManager<Kullanici> kullaniciYoneticisi, string eposta, string adSoyad, string rol)
    {
        var hesap = await kullaniciYoneticisi.FindByEmailAsync(eposta);
        if (hesap == null)
        {
            hesap = new Kullanici { UserName = eposta, Email = eposta, AdSoyad = adSoyad, EmailConfirmed = true };
            await kullaniciYoneticisi.CreateAsync(hesap, "123");
            await kullaniciYoneticisi.AddToRoleAsync(hesap, rol);
        }
        return hesap.Id;
    }
}