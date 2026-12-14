namespace TuyDefteri.Services;

// Patili fotoğraflarını wwwroot/uploads/patili klasörüne kaydeder ve siler.
public class FotografServisi
{
    // Sadece bu uzantılara ve en fazla 2 MB'a izin verilir.
    private static readonly string[] IzinliUzantilar = { ".jpg", ".jpeg", ".png", ".webp" };
    public const long EnBuyukBoyut = 2 * 1024 * 1024;

    private readonly string _klasor;

    // IWebHostEnvironment: wwwroot klasörünün diskteki yerini verir (DI ile gelir).
    public FotografServisi(IWebHostEnvironment ortam)
    {
        _klasor = Path.Combine(ortam.WebRootPath, "uploads", "patili");
    }

    // Dosya uygunsa null, değilse hata mesajı döner.
    public string? Kontrol(IFormFile dosya)
    {
        var uzanti = Path.GetExtension(dosya.FileName).ToLowerInvariant();
        if (!IzinliUzantilar.Contains(uzanti))
        {
            return "Sadece .jpg, .jpeg, .png veya .webp yükleyebilirsiniz.";
        }
        if (dosya.Length > EnBuyukBoyut)
        {
            return "Fotoğraf en fazla 2 MB olabilir.";
        }
        return null;
    }

    // Dosyayı rastgele bir adla kaydeder, tarayıcıda kullanılacak yolu döner (örn. /uploads/patili/abc.jpg).
    public async Task<string> KaydetAsync(IFormFile dosya)
    {
        Directory.CreateDirectory(_klasor);

        // Kullanıcının verdiği dosya adını kullanmıyoruz: "../" gibi hileler ve aynı ad çakışması olmasın.
        var yeniAd = $"{Guid.NewGuid():N}{Path.GetExtension(dosya.FileName).ToLowerInvariant()}";

        using var akis = new FileStream(Path.Combine(_klasor, yeniAd), FileMode.Create);
        await dosya.CopyToAsync(akis);

        return $"/uploads/patili/{yeniAd}";
    }

    // Eski fotoğrafı diskten siler.
    public void Sil(string? yol)
    {
        if (string.IsNullOrEmpty(yol))
        {
            return;
        }

        // Yoldan sadece dosya adını alıyoruz, klasör dışına çıkılamasın.
        var tamYol = Path.Combine(_klasor, Path.GetFileName(yol));
        if (File.Exists(tamYol))
        {
            File.Delete(tamYol);
        }
    }
}