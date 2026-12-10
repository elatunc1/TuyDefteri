namespace TuyDefteri.Models;

// Rol adları tek yerde tutulur; her yerde "Admin" diye elle yazıp
// yazım hatası yapmak yerine Roller.Admin kullanılır.
public static class Roller
{
    public const string Admin = "Admin";
    public const string Veteriner = "Veteriner";
    public const string Bakici = "Bakici";
}