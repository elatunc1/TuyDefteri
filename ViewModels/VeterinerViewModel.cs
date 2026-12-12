using System.ComponentModel.DataAnnotations;

namespace TuyDefteri.ViewModels;

// Veteriner ekleme/düzenleme formunun alanları.
public class VeterinerViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "{0} boş bırakılamaz.")]
    [StringLength(80, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Ad soyad")]
    public string AdSoyad { get; set; } = string.Empty;

    [Required(ErrorMessage = "Bir klinik seçin.")]
    [Display(Name = "Klinik")]
    public int? KlinikId { get; set; }

    // İşaretlenen kutuların Id'leri liste olarak gelir (çoka-çok ilişki).
    [Display(Name = "Branşlar")]
    public List<int> SeciliBransIdleri { get; set; } = new();

    [Display(Name = "Verebildiği bakımlar")]
    public List<int> SeciliBakimIdleri { get; set; } = new();

    // İsteğe bağlı: Veterinerin sisteme giriş yapacağı hesap.
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi girin.")]
    [Display(Name = "Giriş e-postası")]
    public string? HesapEposta { get; set; }

    [StringLength(100, MinimumLength = 3, ErrorMessage = "{0} en az {2} karakter olmalı.")]
    [DataType(DataType.Password)]
    [Display(Name = "Giriş şifresi")]
    public string? HesapSifre { get; set; }

    // Sadece ekranda göstermek için: Bağlı hesabın e-postası (formdan okunmaz).
    public string? BagliHesap { get; set; }
}