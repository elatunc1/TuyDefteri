using System.ComponentModel.DataAnnotations;

namespace TuyDefteri.Models;

// Sisteme kayıtlı evcil hayvan.
public class Patili
{
    public int Id { get; set; }

    [Required(ErrorMessage = "{0} boş bırakılamaz.")]
    [StringLength(40, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Adı")]
    public string Ad { get; set; } = string.Empty;

    [Required(ErrorMessage = "{0} boş bırakılamaz.")]
    [StringLength(30)]
    [Display(Name = "Türü")]
    public string Tur { get; set; } = string.Empty;

    [StringLength(40)]
    [Display(Name = "Irkı")]
    public string? Irk { get; set; }

    [Display(Name = "Doğum tarihi")]
    public DateOnly DogumTarihi { get; set; }

    [Range(0.05, 150, ErrorMessage = "{0} {1} ile {2} kg arasında olmalı.")]
    [Display(Name = "Kilo (kg)")]
    public double Kilo { get; set; }

    // İsteğe bağlı fotoğrafın wwwroot içindeki yolu.
    public string? FotografYolu { get; set; }

    
    // Patilinin sahibi (giriş yapan bakıcı). Formdan değil, sunucuda doldurulur.
    public string BakiciId { get; set; } = string.Empty;
    public Kullanici? Bakici { get; set; }

    // Bire-çok: Patilinin aşı kayıtları ve randevuları.
    public List<AsiKarnesi> AsiKayitlari { get; set; } = new();
    public List<Randevu> Randevular { get; set; } = new();
}