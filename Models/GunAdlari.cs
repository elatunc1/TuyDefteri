using System.Globalization;

namespace TuyDefteri.Models;

// DayOfWeek İngilizce (Monday...). Ekranda Türkçe gün adı göstermek için yardımcı.
public static class GunAdlari
{
    private static readonly CultureInfo Turkce = new("tr-TR", useUserOverride: false);

    // Örn. DayOfWeek.Monday → "Pazartesi"
    public static string Ad(DayOfWeek gun) => Turkce.DateTimeFormat.GetDayName(gun);

    // C#'ta hafta Pazar'dan başlar; Türkiye'deki gibi Pazartesi'den başlayan sıra.
    public static readonly DayOfWeek[] HaftaSirasi =
    {
        DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday,
        DayOfWeek.Friday, DayOfWeek.Saturday, DayOfWeek.Sunday
    };

    // Sıralama için: Pazartesi = 0 ... Pazar = 6
    public static int SiraNo(DayOfWeek gun) => ((int)gun + 6) % 7;
}