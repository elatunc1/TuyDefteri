using Microsoft.EntityFrameworkCore;
using TuyDefteri.Data;
using TuyDefteri.Dtos;
using TuyDefteri.Models;

namespace TuyDefteri.Services;

// Randevu iş kuralları tek yerde: MVC sayfaları, REST API ve MCP araçları hep bu servisi kullanır.
public class RandevuServisi
{
    // Boş saatler kaç dakikada bir listelensin.
    private const int SaatAraligiDakika = 15;

    private readonly KayitDeposu _depo;

    public RandevuServisi(KayitDeposu depo)
    {
        _depo = depo;
    }

    // Çakışma hesabına giren durumlar. Reddedilen randevu saati boşaltır.
    private static readonly RandevuDurumu[] AktifDurumlar = { RandevuDurumu.Bekliyor, RandevuDurumu.Onaylandi };

    // Bu bakımı verebilen veterinerler.
    public Task<List<Veteriner>> BakimiVerenVeterinerlerAsync(int bakimId)
    {
        return _depo.Veterinerler
            .AsNoTracking()
            .Where(v => v.Bakimlar.Any(b => b.Id == bakimId))
            .OrderBy(v => v.AdSoyad)
            .ToListAsync();
    }

    // Seçilen gün, veteriner ve bakım için alınabilecek başlangıç saatleri.
    public async Task<List<TimeOnly>> BosSaatlerAsync(int veterinerId, int bakimId, DateOnly tarih, int haricRandevuId = 0)
    {
        var bakim = await _depo.Bakimlar.AsNoTracking().FirstOrDefaultAsync(b => b.Id == bakimId);
        if (bakim == null)
        {
            return new List<TimeOnly>();
        }

        var nobetler = await _depo.NobetSaatleri
            .AsNoTracking()
            .Where(n => n.VeterinerId == veterinerId && n.Gun == tarih.DayOfWeek)
            .OrderBy(n => n.Baslangic)
            .ToListAsync();

        var doluAraliklar = await DoluAraliklarAsync(veterinerId, tarih, haricRandevuId);
        var simdi = DateTime.Now;
        var saatler = new List<TimeOnly>();

        // Her nöbet aralığını 15 dakikalık adımlarla dolaş, bakım süresi sığıyorsa ve çakışmıyorsa ekle.
        foreach (var nobet in nobetler)
        {
            for (var saat = nobet.Baslangic; saat.AddMinutes(bakim.SureDakika) <= nobet.Bitis; saat = saat.AddMinutes(SaatAraligiDakika))
            {
                var baslangic = tarih.ToDateTime(saat);
                var bitis = baslangic.AddMinutes(bakim.SureDakika);

                if (baslangic > simdi && !doluAraliklar.Any(d => d.Baslangic < bitis && baslangic < d.Bitis))
                {
                    saatler.Add(saat);
                }

                // TimeOnly gece yarısında başa döner; sonsuz döngüye girmesin.
                if (saat.AddMinutes(SaatAraligiDakika) < saat)
                {
                    break;
                }
            }
        }

        return saatler;
    }

    // O gün bu bakımı verebilen ve en az bir boş saati olan veterinerler. REST API ve MCP aracı kullanır.
    public async Task<List<UygunVeterinerDto>> UygunVeterinerlerAsync(int bakimId, DateOnly tarih)
    {
        var sonuc = new List<UygunVeterinerDto>();
        foreach (var veteriner in await BakimiVerenVeterinerlerAsync(bakimId))
        {
            var saatler = await BosSaatlerAsync(veteriner.Id, bakimId, tarih);
            if (saatler.Count > 0)
            {
                sonuc.Add(new UygunVeterinerDto(veteriner.Id, veteriner.AdSoyad, saatler.Select(s => s.ToString("HH:mm")).ToList()));
            }
        }
        return sonuc;
    }

    // Kontrollerden geçerse "Bekliyor" durumunda randevu oluşturur. Geçemezse nedenini döner.
    public async Task<RandevuSonucu> OlusturAsync(string bakiciId, int patiliId, int bakimId, int veterinerId, DateTime baslangic)
    {
        var randevu = new Randevu { Durum = RandevuDurumu.Bekliyor, OlusturulmaZamani = DateTime.Now };

        var hata = await DoldurVeKontrolEtAsync(randevu, bakiciId, patiliId, bakimId, veterinerId, baslangic);
        if (hata != null)
        {
            return RandevuSonucu.Hata(hata);
        }

        _depo.Randevular.Add(randevu);
        await _depo.SaveChangesAsync();
        return RandevuSonucu.Tamam(randevu);
    }

    // Bekleyen randevunun saatini, bakımını ya da veterinerini değiştirir. Aynı kontroller tekrar yapılır.
    public async Task<RandevuSonucu> GuncelleAsync(int randevuId, string bakiciId, int patiliId, int bakimId, int veterinerId, DateTime baslangic)
    {
        var randevu = await _depo.Randevular.FirstOrDefaultAsync(r => r.Id == randevuId && r.Patili!.BakiciId == bakiciId);
        if (randevu == null)
        {
            return RandevuSonucu.Hata("Randevu bulunamadı.");
        }
        if (randevu.Durum != RandevuDurumu.Bekliyor)
        {
            return RandevuSonucu.Hata("Sadece onay bekleyen randevular değiştirilebilir.");
        }

        var hata = await DoldurVeKontrolEtAsync(randevu, bakiciId, patiliId, bakimId, veterinerId, baslangic);
        if (hata != null)
        {
            return RandevuSonucu.Hata(hata);
        }

        await _depo.SaveChangesAsync();
        return RandevuSonucu.Tamam(randevu);
    }

    // Tüm kurallar: sahiplik, bakımı verme, gelecek zaman, nöbet saati, veteriner ve patili çakışması.
    private async Task<string?> DoldurVeKontrolEtAsync(Randevu randevu, string bakiciId, int patiliId, int bakimId, int veterinerId, DateTime baslangic)
    {
        var patili = await _depo.Patililer.AsNoTracking().FirstOrDefaultAsync(p => p.Id == patiliId && p.BakiciId == bakiciId);
        if (patili == null)
        {
            return "Patili bulunamadı.";
        }

        var bakim = await _depo.Bakimlar.AsNoTracking().FirstOrDefaultAsync(b => b.Id == bakimId);
        if (bakim == null)
        {
            return "Bakım bulunamadı.";
        }

        var veteriner = await _depo.Veterinerler.AsNoTracking()
            .FirstOrDefaultAsync(v => v.Id == veterinerId && v.Bakimlar.Any(b => b.Id == bakimId));
        if (veteriner == null)
        {
            return "Seçilen veteriner bu bakımı vermiyor.";
        }

        if (baslangic <= DateTime.Now)
        {
            return "Geçmiş bir saate randevu alınamaz.";
        }

        // Hizmet süresi hesaba katılır: randevunun bitişi de nöbet aralığının içinde olmalı.
        var bitis = baslangic.AddMinutes(bakim.SureDakika);
        var tarih = DateOnly.FromDateTime(baslangic);
        var basSaat = TimeOnly.FromDateTime(baslangic);
        var bitisSaat = TimeOnly.FromDateTime(bitis);

        var nobetIcinde = await _depo.NobetSaatleri.AnyAsync(n =>
            n.VeterinerId == veterinerId && n.Gun == tarih.DayOfWeek &&
            n.Baslangic <= basSaat && bitisSaat <= n.Bitis && basSaat < bitisSaat);
        if (!nobetIcinde)
        {
            return $"{veteriner.AdSoyad} bu saatte nöbette değil ({bakim.SureDakika} dakikalık bakım nöbet saatine sığmalı).";
        }

        // İki aralık çakışır: (A başı < B sonu) VE (B başı < A sonu)
        var doluAraliklar = await DoluAraliklarAsync(veterinerId, tarih, randevu.Id);
        var cakisan = doluAraliklar.FirstOrDefault(d => d.Baslangic < bitis && baslangic < d.Bitis);
        if (cakisan != default)
        {
            return $"{veteriner.AdSoyad} {cakisan.Baslangic:HH:mm} - {cakisan.Bitis:HH:mm} arasında dolu.";
        }

        // Aynı patili aynı anda iki yerde olamaz.
        var patiliRandevulari = await _depo.Randevular.AsNoTracking()
            .Where(r => r.PatiliId == patiliId && r.Id != randevu.Id && AktifDurumlar.Contains(r.Durum)
                        && r.Baslangic.Date == baslangic.Date)
            .ToListAsync();
        if (patiliRandevulari.Any(r => r.Baslangic < bitis && baslangic < r.Bitis))
        {
            return $"{patili.Ad} için bu saatte başka bir randevu var.";
        }

        // Süre ve ücret bakımdan kopyalanır, sonradan fiyat değişse de randevu bozulmaz.
        randevu.PatiliId = patili.Id;
        randevu.BakimId = bakim.Id;
        randevu.VeterinerId = veteriner.Id;
        randevu.Baslangic = baslangic;
        randevu.SureDakika = bakim.SureDakika;
        randevu.Ucret = bakim.Ucret;
        return null;
    }

    // Veterinerin o günkü aktif randevularının başlangıç-bitiş aralıkları.
    private async Task<List<(DateTime Baslangic, DateTime Bitis)>> DoluAraliklarAsync(int veterinerId, DateOnly tarih, int haricRandevuId)
    {
        var gunBasi = tarih.ToDateTime(TimeOnly.MinValue);
        var gunSonu = gunBasi.AddDays(1);

        var randevular = await _depo.Randevular
            .AsNoTracking()
            .Where(r => r.VeterinerId == veterinerId && r.Id != haricRandevuId && AktifDurumlar.Contains(r.Durum)
                        && r.Baslangic >= gunBasi && r.Baslangic < gunSonu)
            .ToListAsync();

        // Bitis veritabanında yok ([NotMapped]); listeyi aldıktan sonra bellekte hesaplanır.
        return randevular.Select(r => (r.Baslangic, r.Bitis)).ToList();
    }
}

// Servisin cevabı: Başarılıysa randevu, değilse hata mesajı.
public record RandevuSonucu(bool Basarili, string? HataMesaji, Randevu? Randevu)
{
    public static RandevuSonucu Tamam(Randevu randevu) => new(true, null, randevu);
    public static RandevuSonucu Hata(string mesaj) => new(false, mesaj, null);
}