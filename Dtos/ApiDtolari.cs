namespace TuyDefteri.Dtos;

// API'nin döndürdüğü veri kalıpları (DTO = Data Transfer Object).
// Entity yerine DTO: Sadece gereken alanlar gider, şifre/Id gibi iç bilgiler ve döngüsel ilişkiler dışarı sızmaz.

public record VeterinerDto(int Id, string AdSoyad, string Klinik, List<string> Branslar, List<string> Bakimlar);

public record UygunVeterinerDto(int VeterinerId, string AdSoyad, List<string> BosSaatler);

public record AsiDto(string AsiAdi, DateOnly YapildigiTarih, DateOnly? SonrakiDozTarihi);

public record AsiTakvimiDto(string PatiliAdi, List<AsiDto> Gecmis, List<AsiDto> Yaklasan);

public record RandevuDto(int Id, string Patili, string Bakim, string Veteriner, DateTime Baslangic, DateTime Bitis,
    decimal Ucret, string Durum);

// Randevu oluşturma isteğinin gövdesi (POST /api/randevular).
public record RandevuOlusturDto(int PatiliId, int BakimId, int VeterinerId, DateTime Baslangic);

public record CiroSatiriDto(string Bakim, int RandevuSayisi, decimal ToplamCiro);