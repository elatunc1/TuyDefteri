using System.ComponentModel.DataAnnotations;

namespace TuyDefteri.Models;

// Hizmet veren veteriner kliniği.
public class Klinik
{
    // Adı "Id" olduğu için EF Core bunu birincil anahtar (primary key) yapar.
    public int Id { get; set; }

    [Required(ErrorMessage = "{0} boş bırakılamaz.")]
    [StringLength(80, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Klinik adı")]
    public string Ad { get; set; } = string.Empty;

    [StringLength(200)]
    public string? Adres { get; set; }

    [Phone(ErrorMessage = "Geçerli bir telefon numarası girin.")]
    public string? Telefon { get; set; }

    [Display(Name = "Açılış saati")]
    public TimeOnly AcilisSaati { get; set; }

    [Display(Name = "Kapanış saati")]
    public TimeOnly KapanisSaati { get; set; }

    // Bire-çok: Bir klinikte birden fazla bakım hizmeti ve veteriner olur.
    public List<Bakim> Bakimlar { get; set; } = new();
    public List<Veteriner> Veterinerler { get; set; } = new();
}