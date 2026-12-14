using System.ComponentModel.DataAnnotations;
using TuyDefteri.Models;

namespace TuyDefteri.ViewModels;

// Patili ekleme/düzenleme formunun alanları. BakiciId burada yok, sunucuda doldurulur.
public class PatiliViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "{0} boş bırakılamaz.")]
    [StringLength(40, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Adı")]
    public string Ad { get; set; } = string.Empty;

    [Required(ErrorMessage = "{0} boş bırakılamaz.")]
    [StringLength(30, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Türü")]
    public string Tur { get; set; } = string.Empty;

    [StringLength(40, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Irkı")]
    public string? Irk { get; set; }

    [Required(ErrorMessage = "{0} boş bırakılamaz.")]
    [GecmisTarih]
    [Display(Name = "Doğum tarihi")]
    public DateOnly? DogumTarihi { get; set; }

    [Required(ErrorMessage = "{0} boş bırakılamaz.")]
    [Range(0.05, 150, ErrorMessage = "{0} {1} ile {2} kg arasında olmalı.")]
    [Display(Name = "Kilo (kg)")]
    public double? Kilo { get; set; }
    
    // İsteğe bağlı fotoğraf. IFormFile: Formdan yüklenen dosya (enctype="multipart/form-data" ile gelir).
    [Display(Name = "Fotoğraf")]
    public IFormFile? Fotograf { get; set; }

    // Sadece ekranda göstermek için: Kayıtlı fotoğrafın yolu (formdan okunmaz).
    public string? MevcutFotograf { get; set; }
}