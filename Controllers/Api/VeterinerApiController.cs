using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TuyDefteri.Data;
using TuyDefteri.Dtos;
using TuyDefteri.Services;

namespace TuyDefteri.Controllers.Api;

// Herkese açık REST API: veteriner listesi ve uygun saatler. View değil JSON döner.
// [ApiController]: Model doğrulaması otomatik yapılır, hatalı istekte 400 döner.
[ApiController]
[Route("api")]
public class VeterinerApiController : ControllerBase
{
    private readonly KayitDeposu _depo;
    private readonly RandevuServisi _randevuServisi;

    public VeterinerApiController(KayitDeposu depo, RandevuServisi randevuServisi)
    {
        _depo = depo;
        _randevuServisi = randevuServisi;
    }

    // GET /api/veterinerler?brans=cerrahi&bakimId=1 → 200
    [HttpGet("veterinerler")]
    public async Task<ActionResult<List<VeterinerDto>>> Veterinerler(string? brans, int? bakimId)
    {
        var sorgu = _depo.Veterinerler.AsNoTracking();

        // LINQ ile isteğe bağlı filtreler: Parametre geldiyse sorguya Where eklenir.
        if (!string.IsNullOrWhiteSpace(brans))
        {
            sorgu = sorgu.Where(v => v.Branslar.Any(b => b.Ad.ToLower().Contains(brans.ToLower())));
        }
        if (bakimId != null)
        {
            sorgu = sorgu.Where(v => v.Bakimlar.Any(b => b.Id == bakimId));
        }

        // Select ile entity'den DTO'ya: Sadece gereken sütunlar veritabanından okunur.
        var liste = await sorgu
            .OrderBy(v => v.AdSoyad)
            .Select(v => new VeterinerDto(
                v.Id,
                v.AdSoyad,
                v.Klinik!.Ad,
                v.Branslar.Select(b => b.Ad).ToList(),
                v.Bakimlar.Select(b => b.Ad).ToList()))
            .ToListAsync();

        return Ok(liste);
    }

    // GET /api/veterinerler/5 → 200 ya da 404
    [HttpGet("veterinerler/{id:int}")]
    public async Task<ActionResult<VeterinerDto>> Veteriner(int id)
    {
        var veteriner = await _depo.Veterinerler
            .AsNoTracking()
            .Where(v => v.Id == id)
            .Select(v => new VeterinerDto(
                v.Id,
                v.AdSoyad,
                v.Klinik!.Ad,
                v.Branslar.Select(b => b.Ad).ToList(),
                v.Bakimlar.Select(b => b.Ad).ToList()))
            .FirstOrDefaultAsync();

        if (veteriner == null)
        {
            return NotFound(new { hata = "Veteriner bulunamadı." });
        }
        return Ok(veteriner);
    }

    // GET /api/uygun-saatler?bakimId=1&tarih=2026-12-21 → O gün bu bakımı verebilen veterinerler ve boş saatleri.
    [HttpGet("uygun-saatler")]
    public async Task<ActionResult<List<UygunVeterinerDto>>> UygunSaatler(int bakimId, DateOnly tarih)
    {
        if (!await _depo.Bakimlar.AnyAsync(b => b.Id == bakimId))
        {
            return NotFound(new { hata = "Bakım bulunamadı." });
        }
        if (tarih < DateOnly.FromDateTime(DateTime.Today))
        {
            return BadRequest(new { hata = "Geçmiş bir tarih için uygun saat aranamaz." });
        }

        var sonuc = new List<UygunVeterinerDto>();
        foreach (var veteriner in await _randevuServisi.BakimiVerenVeterinerlerAsync(bakimId))
        {
            var saatler = await _randevuServisi.BosSaatlerAsync(veteriner.Id, bakimId, tarih);
            if (saatler.Count > 0)
            {
                sonuc.Add(new UygunVeterinerDto(veteriner.Id, veteriner.AdSoyad, saatler.Select(s => s.ToString("HH:mm")).ToList()));
            }
        }

        return Ok(sonuc);
    }
}