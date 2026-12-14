using System.ComponentModel.DataAnnotations;
using TuyDefteri.Models;

namespace TuyDefteri.ViewModels;

// Aşı karnesine satır ekleme/düzenleme formunun alanları.
public class AsiKarnesiViewModel : IValidatableObject
{
    public int Id { get; set; }

    // Gizli alan olarak gelir. Sunucu bu patilinin giriş yapan kişiye ait olduğunu ayrıca kontrol eder.
    public int PatiliId { get; set; }

    // Sadece başlıkta göstermek için.
    public string? PatiliAdi { get; set; }

    [Required(ErrorMessage = "{0} boş bırakılamaz.")]
    [StringLength(60, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Aşı adı")]
    public string AsiAdi { get; set; } = string.Empty;

    [Required(ErrorMessage = "{0} boş bırakılamaz.")]
    [GecmisTarih]
    [Display(Name = "Yapıldığı tarih")]
    public DateOnly? YapildigiTarih { get; set; }

    [Display(Name = "Sonraki doz")]
    public DateOnly? SonrakiDozTarihi { get; set; }

    // Sonraki doz, aşının yapıldığı tarihten sonra olmalı.
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (SonrakiDozTarihi != null && SonrakiDozTarihi <= YapildigiTarih)
        {
            yield return new ValidationResult(
                "Sonraki doz, aşının yapıldığı tarihten sonra olmalı.",
                new[] { nameof(SonrakiDozTarihi) });
        }
    }
}