using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TuyDefteri.Data;
using TuyDefteri.Dtos;
using TuyDefteri.Models;
using TuyDefteri.Services;

namespace TuyDefteri.Controllers.Api;

// Giriş yapmış bakıcıya ait REST API uçları. Sadece kendi patilileri ve randevuları döner.
[ApiController]
[Route("api")]
[Authorize(Roles = Roller.Bakici)]
public class BakiciApiController : ControllerBase
{
    private readonly KayitDeposu _depo;
    private readonly UserManager<Kullanici> _kullaniciYoneticisi;
    private readonly RandevuServisi _randevuServisi;
    private readonly KarneServisi _karneServisi;

    public BakiciApiController(KayitDeposu depo, UserManager<Kullanici> kullaniciYoneticisi,
        RandevuServisi randevuServisi, KarneServisi karneServisi)
    {
        _depo = depo;
        _kullaniciYoneticisi = kullaniciYoneticisi;
        _randevuServisi = randevuServisi;
        _karneServisi = karneServisi;
    }

    private string BakiciId => _kullaniciYoneticisi.GetUserId(User)!;

    // GET /api/patililer/5/asilar → 200 ya da 404
    [HttpGet("patililer/{id:int}/asilar")]
    public async Task<ActionResult<AsiTakvimiDto>> AsiTakvimi(int id)
    {
        var takvim = await _karneServisi.AsiTakvimiAsync(BakiciId, patiliId: id);
        if (takvim == null)
        {
            return NotFound(new { hata = "Patili bulunamadı." });
        }
        return Ok(takvim);
    }

    // GET /api/randevular/5 → 200 ya da 404
    [HttpGet("randevular/{id:int}")]
    public async Task<ActionResult<RandevuDto>> Randevu(int id)
    {
        var randevu = await RandevuDtoGetir(id);
        if (randevu == null)
        {
            return NotFound(new { hata = "Randevu bulunamadı." });
        }
        return Ok(randevu);
    }

    // POST /api/randevular → Başarılıysa 201 Created, kural ihlalinde 400.
    // Consumes: Sadece JSON kabul edilir. Başka sitedeki bir form bu adrese istek gönderemez (CSRF önlemi).
    [HttpPost("randevular")]
    [Consumes("application/json")]
    public async Task<ActionResult<RandevuDto>> RandevuOlustur(RandevuOlusturDto istek)
    {
        var sonuc = await _randevuServisi.OlusturAsync(BakiciId, istek.PatiliId, istek.BakimId, istek.VeterinerId, istek.Baslangic);
        if (!sonuc.Basarili)
        {
            return BadRequest(new { hata = sonuc.HataMesaji });
        }

        var dto = await RandevuDtoGetir(sonuc.Randevu!.Id);

        // 201 + Location başlığı: Yeni kaydın adresi /api/randevular/{id}
        return CreatedAtAction(nameof(Randevu), new { id = dto!.Id }, dto);
    }

    // Randevuyu sahiplik kontrolüyle DTO olarak getirir.
    private Task<RandevuDto?> RandevuDtoGetir(int id)
    {
        return _depo.Randevular
            .AsNoTracking()
            .Where(r => r.Id == id && r.Patili!.BakiciId == BakiciId)
            .Select(r => new RandevuDto(r.Id, r.Patili!.Ad, r.Bakim!.Ad, r.Veteriner!.AdSoyad,
                r.Baslangic, r.Baslangic.AddMinutes(r.SureDakika), r.Ucret, r.Durum.ToString()))
            .FirstOrDefaultAsync();
    }
}