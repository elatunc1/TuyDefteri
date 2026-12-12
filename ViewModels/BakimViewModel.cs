using System.ComponentModel.DataAnnotations;

namespace TuyDefteri.ViewModels;

// Bakım hizmeti ekleme/düzenleme formunun alanları.
public class BakimViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "{0} boş bırakılamaz.")]
    [StringLength(60, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Bakım adı")]
    public string Ad { get; set; } = string.Empty;

    [Required(ErrorMessage = "{0} boş bırakılamaz.")]
    [Range(5, 480, ErrorMessage = "{0} {1} ile {2} dakika arasında olmalı.")]
    [Display(Name = "Süre (dakika)")]
    public int? SureDakika { get; set; }

    [Required(ErrorMessage = "{0} boş bırakılamaz.")]
    [Range(0, 100000, ErrorMessage = "{0} {1} ile {2} arasında olmalı.")]
    [Display(Name = "Ücret (₺)")]
    public decimal? Ucret { get; set; }

    [Required(ErrorMessage = "Bir klinik seçin.")]
    [Display(Name = "Klinik")]
    public int? KlinikId { get; set; }
}