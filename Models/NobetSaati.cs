using System.ComponentModel.DataAnnotations;

namespace TuyDefteri.Models;

// Veterinerin müsait olduğu zaman aralığı. Örn: Pazartesi 09:00 - 13:00
public class NobetSaati
{
    public int Id { get; set; }

    [Display(Name = "Veteriner")]
    public int VeterinerId { get; set; }
    public Veteriner? Veteriner { get; set; }

    // DayOfWeek: C#'ın hazır gün listesi (Monday, Tuesday...).
    [Display(Name = "Gün")]
    public DayOfWeek Gun { get; set; }

    [Display(Name = "Başlangıç")]
    public TimeOnly Baslangic { get; set; }

    [Display(Name = "Bitiş")]
    public TimeOnly Bitis { get; set; }
}