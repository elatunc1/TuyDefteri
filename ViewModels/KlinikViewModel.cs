using System.ComponentModel.DataAnnotations;

namespace TuyDefteri.ViewModels;

// Klinik ekleme/düzenleme formunun alanları.
// IValidatableObject: Birden fazla alanı birlikte kontrol eden kural yazmamızı sağlar (H06).
public class KlinikViewModel : IValidatableObject
{
    public int Id { get; set; }

    [Required(ErrorMessage = "{0} boş bırakılamaz.")]
    [StringLength(80, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Klinik adı")]
    public string Ad { get; set; } = string.Empty;

    [StringLength(200, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Adres")]
    public string? Adres { get; set; }

    [Phone(ErrorMessage = "Geçerli bir telefon numarası girin.")]
    [Display(Name = "Telefon")]
    public string? Telefon { get; set; }

    // Soru işareti + [Required]: Boş bırakılırsa kendi Türkçe mesajımız çıkar.
    [Required(ErrorMessage = "{0} boş bırakılamaz.")]
    [Display(Name = "Açılış saati")]
    public TimeOnly? AcilisSaati { get; set; }

    [Required(ErrorMessage = "{0} boş bırakılamaz.")]
    [Display(Name = "Kapanış saati")]
    public TimeOnly? KapanisSaati { get; set; }

    // Kapanış saati açılıştan sonra olmalı.
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (AcilisSaati >= KapanisSaati)
        {
            yield return new ValidationResult(
                "Kapanış saati açılış saatinden sonra olmalı.",
                new[] { nameof(KapanisSaati) });
        }
    }
}