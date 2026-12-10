using System.ComponentModel.DataAnnotations;

namespace TuyDefteri.ViewModels;

// Kayıt formunun taşıdığı alanlar. Kullanici sınıfını doğrudan forma bağlamıyoruz;
// böylece kullanıcı forma gizli alan ekleyip rolünü değiştiremez (over-posting).
public class KayitViewModel
{
    [Required(ErrorMessage = "{0} boş bırakılamaz.")]
    [StringLength(80, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Ad soyad")]
    public string AdSoyad { get; set; } = string.Empty;

    [Required(ErrorMessage = "{0} boş bırakılamaz.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi girin.")]
    [Display(Name = "E-posta")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "{0} boş bırakılamaz.")]
    [StringLength(100, MinimumLength = 3, ErrorMessage = "{0} en az {2} karakter olmalı.")]
    [DataType(DataType.Password)]
    [Display(Name = "Şifre")]
    public string Sifre { get; set; } = string.Empty;

    // İki şifre alanı aynı değilse form geçersiz olur.
    [Compare(nameof(Sifre), ErrorMessage = "Şifreler eşleşmiyor.")]
    [DataType(DataType.Password)]
    [Display(Name = "Şifre (tekrar)")]
    public string SifreTekrar { get; set; } = string.Empty;
}