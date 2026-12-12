using System.ComponentModel.DataAnnotations;

namespace TuyDefteri.ViewModels;

// Branş (uzmanlık alanı) ekleme/düzenleme formunun alanları.
public class BransViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "{0} boş bırakılamaz.")]
    [StringLength(50, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Branş adı")]
    public string Ad { get; set; } = string.Empty;
}