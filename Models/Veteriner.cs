using System.ComponentModel.DataAnnotations;

namespace TuyDefteri.Models;

// Klinikte görev yapan veteriner hekim.
public class Veteriner
{
    public int Id { get; set; }

    [Required(ErrorMessage = "{0} boş bırakılamaz.")]
    [StringLength(80, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Ad soyad")]
    public string AdSoyad { get; set; } = string.Empty;

    // Bu veteriner hangi klinikte çalışıyor?
    [Display(Name = "Klinik")]
    public int KlinikId { get; set; }
    public Klinik? Klinik { get; set; }
    
    // Veterinerin giriş yaptığı kullanıcı hesabı. Admin sonradan bağlayabilir, bu yüzden boş olabilir.
    public string? KullaniciId { get; set; }
    public Kullanici? Kullanici { get; set; }

    // Çoka-çok: Bir veterinerin birden fazla branşı olabilir.
    public List<Brans> Branslar { get; set; } = new();

    // Çoka-çok: Veterinerin verebildiği bakım hizmetleri.
    public List<Bakim> Bakimlar { get; set; } = new();

    // Bire-çok: Haftalık müsaitlik saatleri.
    public List<NobetSaati> NobetSaatleri { get; set; } = new();

    // Bire-çok: Bu veterinere alınmış randevular.
    public List<Randevu> Randevular { get; set; } = new();
}