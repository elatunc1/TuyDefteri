using System.ComponentModel.DataAnnotations;

namespace TuyDefteri.Models;

// Patilinin aşı karnesindeki tek bir satır.
public class AsiKarnesi
{
    public int Id { get; set; }

    public int PatiliId { get; set; }
    public Patili? Patili { get; set; }

    [Required(ErrorMessage = "{0} boş bırakılamaz.")]
    [StringLength(60)]
    [Display(Name = "Aşı adı")]
    public string AsiAdi { get; set; } = string.Empty;

    [Display(Name = "Yapıldığı tarih")]
    public DateOnly YapildigiTarih { get; set; }

    // Soru işareti: Tek dozluk aşılarda bir sonraki doz olmayabilir.
    [Display(Name = "Sonraki doz")]
    public DateOnly? SonrakiDozTarihi { get; set; }
}