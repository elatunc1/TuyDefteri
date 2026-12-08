using System.ComponentModel.DataAnnotations;

namespace TuyDefteri.Models;

// Veterinerin tamamlanan randevu için yazdığı muayene notu.
public class HekimGozlemi
{
    public int Id { get; set; }

    // Bire-bir: Her gözlem tek bir randevuya aittir.
    public int RandevuId { get; set; }
    public Randevu? Randevu { get; set; }

    [Required(ErrorMessage = "{0} boş bırakılamaz.")]
    [StringLength(2000, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Muayene notu")]
    public string Notlar { get; set; } = string.Empty;

    public DateTime YazilmaZamani { get; set; } = DateTime.Now;
}