using System.ComponentModel.DataAnnotations;

namespace TuyDefteri.Models;

// Veterinerin uzmanlık alanı: küçük hayvan, egzotik, cerrahi, dermatoloji vb.
public class Brans
{
    public int Id { get; set; }

    [Required(ErrorMessage = "{0} boş bırakılamaz.")]
    [StringLength(50, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Branş adı")]
    public string Ad { get; set; } = string.Empty;

    // Çoka-çok: Bir branşta birden fazla veteriner olabilir.
    public List<Veteriner> Veterinerler { get; set; } = new();
}