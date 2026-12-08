using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace TuyDefteri.Models;

// Bir patilinin, bir veterinerden, bir bakım için aldığı randevu.
public class Randevu
{
    public int Id { get; set; }

    [Display(Name = "Patili")]
    public int PatiliId { get; set; }
    public Patili? Patili { get; set; }

    [Display(Name = "Veteriner")]
    public int VeterinerId { get; set; }
    public Veteriner? Veteriner { get; set; }

    [Display(Name = "Bakım")]
    public int BakimId { get; set; }
    public Bakim? Bakim { get; set; }

    [Display(Name = "Tarih / saat")]
    public DateTime Baslangic { get; set; }

    // Süre ve ücret randevu anında kopyalanır.
    // Böylece bakımın fiyatı sonradan değişse de eski randevu bozulmaz.
    [Display(Name = "Süre (dakika)")]
    public int SureDakika { get; set; }

    [Display(Name = "Ücret (₺)")]
    public decimal Ucret { get; set; }

    // Her randevu "Bekliyor" durumunda başlar.
    public RandevuDurumu Durum { get; set; } = RandevuDurumu.Bekliyor;

    public DateTime OlusturulmaZamani { get; set; } = DateTime.Now;

    // Bire-bir: Tamamlanan randevunun muayene notu (olmayabilir).
    public HekimGozlemi? HekimGozlemi { get; set; }

    // Veritabanına kaydedilmez, her seferinde hesaplanır.
    [NotMapped]
    public DateTime Bitis => Baslangic.AddMinutes(SureDakika);
}