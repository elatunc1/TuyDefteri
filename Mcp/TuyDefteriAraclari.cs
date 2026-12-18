using System.ComponentModel;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using ModelContextProtocol.Server;
using TuyDefteri.Data;
using TuyDefteri.Models;
using TuyDefteri.Services;

namespace TuyDefteri.Mcp;

// Yapay zekâ asistanının çağırabileceği araçlar. MVC ve REST API ile aynı servisleri kullanır.
// Araçlar sadece anahtarın sahibi olan bakıcının verisiyle çalışır.
[McpServerToolType]
public class TuyDefteriAraclari
{
    private readonly KayitDeposu _depo;
    private readonly RandevuServisi _randevuServisi;
    private readonly KarneServisi _karneServisi;
    private readonly IHttpContextAccessor _httpBaglami;
    private readonly UserManager<Kullanici> _kullaniciYoneticisi;

    public TuyDefteriAraclari(KayitDeposu depo, RandevuServisi randevuServisi, KarneServisi karneServisi,
        IHttpContextAccessor httpBaglami, UserManager<Kullanici> kullaniciYoneticisi)
    {
        _depo = depo;
        _randevuServisi = randevuServisi;
        _karneServisi = karneServisi;
        _httpBaglami = httpBaglami;
        _kullaniciYoneticisi = kullaniciYoneticisi;
    }

    // Kimlik McpAnahtarDogrulayici'nın oluşturduğu kullanıcıdan okunur, araç parametresinden değil.
    private string BakiciId => _kullaniciYoneticisi.GetUserId(_httpBaglami.HttpContext!.User)!;

    [McpServerTool(Name = "bos_nobetler", ReadOnly = true)]
    [Description("Seçilen gün, bir bakım hizmeti için boş olan veterinerleri ve saatlerini listeler.")]
    public async Task<string> BosNobetler(
        [Description("Bakım hizmetinin adı ya da bir kısmı, örn. 'Kuduz', 'Genel muayene'")] string bakimAdi,
        [Description("Tarih, yyyy-MM-dd biçiminde")] DateOnly tarih)
    {
        var bakim = await BakimBulAsync(bakimAdi);
        if (bakim == null)
        {
            var hepsi = await _depo.Bakimlar.AsNoTracking().OrderBy(b => b.Ad).Select(b => b.Ad).ToListAsync();
            return $"'{bakimAdi}' adında bir bakım bulunamadı. Mevcut bakımlar: {string.Join(", ", hepsi)}";
        }
        if (tarih < DateOnly.FromDateTime(DateTime.Today))
        {
            return "Geçmiş bir tarih için boş saat aranamaz.";
        }

        var uygunlar = await _randevuServisi.UygunVeterinerlerAsync(bakim.Id, tarih);
        if (uygunlar.Count == 0)
        {
            return $"{tarih:dd.MM.yyyy} günü {bakim.Ad} için boş saat yok.";
        }

        var metin = new StringBuilder();
        metin.AppendLine($"{tarih:dd.MM.yyyy} · {bakim.Ad} (bakimId: {bakim.Id}, {bakim.SureDakika} dk, {bakim.Ucret:0.##} TL)");
        foreach (var veteriner in uygunlar)
        {
            metin.AppendLine($"- {veteriner.AdSoyad} (veterinerId: {veteriner.VeterinerId}): {string.Join(", ", veteriner.BosSaatler)}");
        }
        return metin.ToString();
    }

    [McpServerTool(Name = "karne_oku", ReadOnly = true)]
    [Description("Bakıcının patilisinin aşı geçmişini ve yaklaşan aşılarını döner.")]
    public async Task<string> KarneOku([Description("Patilinin adı, örn. 'Pamuk'")] string patiliAdi)
    {
        var takvim = await _karneServisi.AsiTakvimiAsync(BakiciId, patiliAdi: patiliAdi);
        if (takvim == null)
        {
            return $"'{patiliAdi}' adında bir patiliniz bulunamadı.";
        }

        var metin = new StringBuilder();
        metin.AppendLine($"{takvim.PatiliAdi} aşı karnesi");

        metin.AppendLine("Yaklaşan dozlar:");
        if (takvim.Yaklasan.Count == 0)
        {
            metin.AppendLine("- Yok");
        }
        foreach (var asi in takvim.Yaklasan)
        {
            metin.AppendLine($"- {asi.AsiAdi}: {asi.SonrakiDozTarihi:dd.MM.yyyy}");
        }

        metin.AppendLine("Geçmiş aşılar:");
        if (takvim.Gecmis.Count == 0)
        {
            metin.AppendLine("- Yok");
        }
        foreach (var asi in takvim.Gecmis)
        {
            metin.AppendLine($"- {asi.AsiAdi}: {asi.YapildigiTarih:dd.MM.yyyy}");
        }
        return metin.ToString();
    }

    [McpServerTool(Name = "randevu_planla", Destructive = false)]
    [Description("Patili için 'Bekliyor' durumunda randevu oluşturur. Saat uygun değilse nedenini açıklar. Önce bos_nobetler ile bakimId ve veterinerId öğrenilmeli.")]
    public async Task<string> RandevuPlanla(
        [Description("Patilinin adı, örn. 'Pamuk'")] string patiliAdi,
        [Description("bos_nobetler çıktısındaki bakimId")] int bakimId,
        [Description("bos_nobetler çıktısındaki veterinerId")] int veterinerId,
        [Description("Randevu başlangıcı, yyyy-MM-ddTHH:mm biçiminde, örn. 2026-12-21T10:00")] DateTime baslangic)
    {
        // Sadece bu bakıcının patilileri arasında aranır.
        var patiliId = await _depo.Patililer
            .Where(p => p.BakiciId == BakiciId && p.Ad.ToLower() == patiliAdi.Trim().ToLower())
            .Select(p => (int?)p.Id)
            .FirstOrDefaultAsync();
        if (patiliId == null)
        {
            return $"'{patiliAdi}' adında bir patiliniz bulunamadı.";
        }

        // Çakışma, nöbet saati, geçmiş tarih gibi kurallar MVC ve API ile aynı metotta kontrol edilir.
        var sonuc = await _randevuServisi.OlusturAsync(BakiciId, patiliId.Value, bakimId, veterinerId, baslangic);
        if (!sonuc.Basarili)
        {
            return $"Randevu oluşturulamadı: {sonuc.HataMesaji}";
        }

        var randevu = sonuc.Randevu!;
        return $"Randevu oluşturuldu (no: {randevu.Id}). {baslangic:dd.MM.yyyy HH:mm}, {randevu.SureDakika} dk, {randevu.Ucret:0.##} TL. Durum: Bekliyor, veterinerin onayı bekleniyor.";
    }

    // Bakımı adına göre bulur (büyük/küçük harf duyarsız).
    private async Task<Bakim?> BakimBulAsync(string bakimAdi)
    {
        var bakimlar = await _depo.Bakimlar.AsNoTracking().ToListAsync();
        return bakimlar.FirstOrDefault(b => b.Ad.Equals(bakimAdi.Trim(), StringComparison.CurrentCultureIgnoreCase))
            ?? bakimlar.FirstOrDefault(b => b.Ad.Contains(bakimAdi.Trim(), StringComparison.CurrentCultureIgnoreCase));
    }
}