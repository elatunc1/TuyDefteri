using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using TuyDefteri.Models;
using TuyDefteri.Services;

namespace TuyDefteri.Mcp;

// MCP ucu için kimlik doğrulama. İstemci her istekte "Authorization: Bearer <anahtar>" başlığı gönderir.
// Cookie yerine anahtar: MCP istemcisi tarayıcı değildir, giriş formu dolduramaz.
public class McpAnahtarDogrulayici : AuthenticationHandler<AuthenticationSchemeOptions>
{
    public const string Sema = "McpAnahtari";

    private readonly McpAnahtarServisi _anahtarServisi;
    private readonly IUserClaimsPrincipalFactory<Kullanici> _kimlikFabrikasi;

    public McpAnahtarDogrulayici(IOptionsMonitor<AuthenticationSchemeOptions> secenekler, ILoggerFactory gunluk,
        UrlEncoder kodlayici, McpAnahtarServisi anahtarServisi, IUserClaimsPrincipalFactory<Kullanici> kimlikFabrikasi)
        : base(secenekler, gunluk, kodlayici)
    {
        _anahtarServisi = anahtarServisi;
        _kimlikFabrikasi = kimlikFabrikasi;
    }

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        string? baslik = Request.Headers.Authorization;
        if (baslik == null || !baslik.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
        {
            return AuthenticateResult.NoResult();
        }

        var kullanici = await _anahtarServisi.SahibiniBulAsync(baslik["Bearer ".Length..].Trim());
        if (kullanici == null)
        {
            return AuthenticateResult.Fail("MCP anahtarı geçersiz.");
        }

        // Identity'nin giriş cookie'sindeki bilgilerin aynısı (Id, e-posta, roller) üretilir.
        var kimlik = await _kimlikFabrikasi.CreateAsync(kullanici);
        return AuthenticateResult.Success(new AuthenticationTicket(kimlik, Sema));
    }
}