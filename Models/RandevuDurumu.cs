using System.ComponentModel.DataAnnotations;

namespace TuyDefteri.Models;

// Randevunun hangi aşamada olduğu. Veritabanında sayı olarak saklanır.
public enum RandevuDurumu
{
    [Display(Name = "Bekliyor")]
    Bekliyor = 0,

    [Display(Name = "Onaylandı")]
    Onaylandi = 1,

    [Display(Name = "Reddedildi")]
    Reddedildi = 2,

    [Display(Name = "Tamamlandı")]
    Tamamlandi = 3
}