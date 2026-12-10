using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace TuyDefteri.Models;

// Sisteme giriş yapan kişi. IdentityUser'dan miras aldığı için
// e-posta, şifre özeti (hash) gibi alanlar hazır gelir; biz sadece AdSoyad ekledik.
public class Kullanici : IdentityUser
{
    [Required]
    [StringLength(80)]
    [Display(Name = "Ad soyad")]
    public string AdSoyad { get; set; } = string.Empty;

    // Bire-çok: Bakıcının kayıtlı patilileri.
    public List<Patili> Patililer { get; set; } = new();
}