using Microsoft.EntityFrameworkCore;
using TuyDefteri.Data;
using TuyDefteri.Dtos;

namespace TuyDefteri.Services;

// Aşı karnesi sorguları. REST API ve MCP aracı aynı metodu kullanır.
public class KarneServisi
{
    private readonly KayitDeposu _depo;

    public KarneServisi(KayitDeposu depo)
    {
        _depo = depo;
    }

    // Bakıcının patilisinin aşı geçmişi ve yaklaşan dozları. Patili Id'si ya da adıyla aranır; bulunamazsa null.
    public async Task<AsiTakvimiDto?> AsiTakvimiAsync(string bakiciId, int? patiliId = null, string? patiliAdi = null)
    {
        // Sadece bu bakıcının patilileri arasında aranır (başkasının verisi dönmez).
        var sorgu = _depo.Patililer.AsNoTracking().Where(p => p.BakiciId == bakiciId);

        if (patiliId != null)
        {
            sorgu = sorgu.Where(p => p.Id == patiliId);
        }
        else if (!string.IsNullOrWhiteSpace(patiliAdi))
        {
            sorgu = sorgu.Where(p => p.Ad.ToLower() == patiliAdi.Trim().ToLower());
        }
        else
        {
            return null;
        }

        var patili = await sorgu.Include(p => p.AsiKayitlari).FirstOrDefaultAsync();
        if (patili == null)
        {
            return null;
        }

        var bugun = DateOnly.FromDateTime(DateTime.Today);

        var gecmis = patili.AsiKayitlari
            .OrderByDescending(a => a.YapildigiTarih)
            .Select(a => new AsiDto(a.AsiAdi, a.YapildigiTarih, a.SonrakiDozTarihi))
            .ToList();

        // Yaklaşan: Sonraki doz tarihi bugün ya da sonrası olanlar, en yakını önce.
        var yaklasan = patili.AsiKayitlari
            .Where(a => a.SonrakiDozTarihi >= bugun)
            .OrderBy(a => a.SonrakiDozTarihi)
            .Select(a => new AsiDto(a.AsiAdi, a.YapildigiTarih, a.SonrakiDozTarihi))
            .ToList();

        return new AsiTakvimiDto(patili.Ad, gecmis, yaklasan);
    }
}