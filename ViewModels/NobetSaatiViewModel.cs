using System.ComponentModel.DataAnnotations;

namespace TuyDefteri.ViewModels;

// Nöbet saati (veterinerin müsait olduğu aralık) formunun alanları.
public class NobetSaatiViewModel : IValidatableObject
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Bir veteriner seçin.")]
    [Display(Name = "Veteriner")]
    public int? VeterinerId { get; set; }

    [Required(ErrorMessage = "Bir gün seçin.")]
    [Display(Name = "Gün")]
    public DayOfWeek? Gun { get; set; }

    [Required(ErrorMessage = "{0} boş bırakılamaz.")]
    [Display(Name = "Başlangıç")]
    public TimeOnly? Baslangic { get; set; }

    [Required(ErrorMessage = "{0} boş bırakılamaz.")]
    [Display(Name = "Bitiş")]
    public TimeOnly? Bitis { get; set; }

    // Bitiş saati başlangıçtan sonra olmalı.
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Baslangic >= Bitis)
        {
            yield return new ValidationResult(
                "Bitiş saati başlangıç saatinden sonra olmalı.",
                new[] { nameof(Bitis) });
        }
    }
}