using System.ComponentModel.DataAnnotations;

namespace TuyDefteri.ViewModels;

// Veterinerin tamamlanan randevu için yazdığı muayene notu formu.
public class GozlemViewModel
{
    public int RandevuId { get; set; }

    // Sadece başlıkta göstermek için (formdan okunmaz).
    public string? Baslik { get; set; }

    [Required(ErrorMessage = "{0} boş bırakılamaz.")]
    [StringLength(2000, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Muayene notu")]
    public string Notlar { get; set; } = string.Empty;
}