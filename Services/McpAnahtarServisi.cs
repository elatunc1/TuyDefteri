using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TuyDefteri.Data;
using TuyDefteri.Models;

namespace TuyDefteri.Services;

// Bakıcının MCP istemcisine (Claude Desktop, MCP Inspector) gireceği kişisel anahtar.
// Anahtarın kendisi değil SHA-256 özeti saklanır; veritabanı ele geçse bile anahtar okunamaz.
public class McpAnahtarServisi
{
    // Identity'nin hazır AspNetUserTokens tablosu kullanılır, yeni migration gerekmez.
    private const string Saglayici = "TuyDefteri";
    private const string TokenAdi = "McpAnahtari";

    private readonly KayitDeposu _depo;
    private readonly UserManager<Kullanici> _kullaniciYoneticisi;

    public McpAnahtarServisi(KayitDeposu depo, UserManager<Kullanici> kullaniciYoneticisi)
    {
        _depo = depo;
        _kullaniciYoneticisi = kullaniciYoneticisi;
    }

    // Yeni anahtar üretir, eskisini geçersiz kılar. Anahtar sadece bu an bir kez gösterilir.
    public async Task<string> YeniAnahtarAsync(Kullanici kullanici)
    {
        var anahtar = Convert.ToHexString(RandomNumberGenerator.GetBytes(32)).ToLower();
        await _kullaniciYoneticisi.SetAuthenticationTokenAsync(kullanici, Saglayici, TokenAdi, Ozet(anahtar));
        return anahtar;
    }

    // Bakıcının daha önce anahtar üretip üretmediği.
    public async Task<bool> AnahtariVarMiAsync(Kullanici kullanici)
    {
        return await _kullaniciYoneticisi.GetAuthenticationTokenAsync(kullanici, Saglayici, TokenAdi) != null;
    }

    // Gelen anahtarın sahibini bulur; yanlışsa null.
    public async Task<Kullanici?> SahibiniBulAsync(string anahtar)
    {
        var ozet = Ozet(anahtar);
        var kayit = await _depo.UserTokens
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.LoginProvider == Saglayici && t.Name == TokenAdi && t.Value == ozet);

        return kayit == null ? null : await _kullaniciYoneticisi.FindByIdAsync(kayit.UserId);
    }

    private static string Ozet(string anahtar)
    {
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(anahtar)));
    }
}