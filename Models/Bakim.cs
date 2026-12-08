using System.ComponentModel.DataAnnotations;

namespace TuyDefteri.Models;

// Klinikte verilen hizmet: muayene, aşı, kısırlaştırma, tıraş vb.
public class Bakim
{
    public int Id { get; set; }

    [Required(ErrorMessage = "{0} boş bırakılamaz.")]
    [StringLength(60, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Bakım adı")]
    public string Ad { get; set; } = string.Empty;

    // Randevu çakışma hesabında bu süre kullanılacak.
    [Range(5, 480, ErrorMessage = "{0} {1} ile {2} dakika arasında olmalı.")]
    [Display(Name = "Süre (dakika)")]
    public int SureDakika { get; set; }

    [Range(0, 100000, ErrorMessage = "{0} {1} ile {2} arasında olmalı.")]
    [Display(Name = "Ücret (₺)")]
    public decimal Ucret { get; set; }

    // Yabancı anahtar (foreign key): Bu bakım hangi kliniğe ait?
    [Display(Name = "Klinik")]
    public int KlinikId { get; set; }
    // Navigation property: Klinik nesnesinin kendisine ulaşmamızı sağlar.
    public Klinik? Klinik { get; set; }

    // Çoka-çok: Bu bakımı verebilen veterinerler.
    public List<Veteriner> Veterinerler { get; set; } = new();
}