using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TuyDefteri.Data;
using TuyDefteri.Dtos;
using TuyDefteri.Models;

namespace TuyDefteri.Controllers.Api;

// Admin raporları.
[ApiController]
[Route("api/raporlar")]
[Authorize(Roles = Roller.Admin)]
public class RaporApiController : ControllerBase
{
    private readonly KayitDeposu _depo;

    public RaporApiController(KayitDeposu depo)
    {
        _depo = depo;
    }

    // GET /api/raporlar/ciro?baslangic=2026-12-01&bitis=2026-12-31 → Bakım türüne göre randevu sayısı ve ciro.
    [HttpGet("ciro")]
    public async Task<ActionResult<List<CiroSatiriDto>>> Ciro(DateOnly? baslangic, DateOnly? bitis)
    {
        if (baslangic > bitis)
        {
            return BadRequest(new { hata = "Başlangıç tarihi bitişten sonra olamaz." });
        }

        // Sadece onaylanan ve tamamlanan randevular ciroya sayılır.
        var sorgu = _depo.Randevular
            .AsNoTracking()
            .Where(r => r.Durum == RandevuDurumu.Onaylandi || r.Durum == RandevuDurumu.Tamamlandi);

        if (baslangic != null)
        {
            var bas = baslangic.Value.ToDateTime(TimeOnly.MinValue);
            sorgu = sorgu.Where(r => r.Baslangic >= bas);
        }
        if (bitis != null)
        {
            var son = bitis.Value.AddDays(1).ToDateTime(TimeOnly.MinValue);
            sorgu = sorgu.Where(r => r.Baslangic < son);
        }

        var satirlar = await sorgu
            .Select(r => new { Bakim = r.Bakim!.Ad, r.Ucret })
            .ToListAsync();

        // GroupBy: Bakım adına göre grupla, her grubun sayısını ve toplamını al (H09).
        // SQLite decimal toplamayı veritabanında yapamadığı için gruplama bellekte yapılır.
        var rapor = satirlar
            .GroupBy(s => s.Bakim)
            .Select(g => new CiroSatiriDto(g.Key, g.Count(), g.Sum(s => s.Ucret)))
            .OrderByDescending(s => s.ToplamCiro)
            .ToList();

        return Ok(rapor);
    }
}