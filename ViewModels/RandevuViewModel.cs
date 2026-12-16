using System.ComponentModel.DataAnnotations;

namespace TuyDefteri.ViewModels;

// Randevu alma/değiştirme formunun alanları. Süre, ücret ve durum formdan alınmaz.
public class RandevuViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Bir patili seçin.")]
    [Display(Name = "Patili")]
    public int? PatiliId { get; set; }

    [Required(ErrorMessage = "Bir bakım seçin.")]
    [Display(Name = "Bakım")]
    public int? BakimId { get; set; }

    [Required(ErrorMessage = "Bir veteriner seçin.")]
    [Display(Name = "Veteriner")]
    public int? VeterinerId { get; set; }

    [Required(ErrorMessage = "{0} boş bırakılamaz.")]
    [Display(Name = "Tarih")]
    public DateOnly? Tarih { get; set; }

    [Required(ErrorMessage = "Bir saat seçin.")]
    [Display(Name = "Saat")]
    public TimeOnly? Saat { get; set; }
}