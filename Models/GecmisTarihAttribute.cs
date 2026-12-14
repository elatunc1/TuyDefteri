using System.ComponentModel.DataAnnotations;

namespace TuyDefteri.Models;

// Kendi doğrulama attribute'ümüz (H06): Tarih bugünden ileri olamaz.
public class GecmisTarihAttribute : ValidationAttribute
{
    public GecmisTarihAttribute()
    {
        ErrorMessage = "{0} bugünden ileri bir tarih olamaz.";
    }

    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        // Boş değer burada kontrol edilmez, o iş [Required]'ın.
        if (value is DateOnly tarih && tarih > DateOnly.FromDateTime(DateTime.Today))
        {
            return new ValidationResult(FormatErrorMessage(validationContext.DisplayName));
        }

        return ValidationResult.Success;
    }
}