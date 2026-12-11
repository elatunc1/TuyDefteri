using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using TuyDefteri.Models;

namespace TuyDefteri.Data;

// Veritabanının koddaki karşılığı (DbContext).
// IdentityDbContext'ten miras aldığı için kullanıcı ve rol tabloları (AspNetUsers, AspNetRoles...) da burada.
public class KayitDeposu : IdentityDbContext<Kullanici>
{
    // Hangi veritabanı ve bağlantı dizesi kullanılacağı Program.cs'ten gelir.
    public KayitDeposu(DbContextOptions<KayitDeposu> options) : base(options)
    {
    }

    // Her DbSet veritabanında bir tabloya karşılık gelir. Tablo adı = özellik adı.
    public DbSet<Klinik> Klinikler { get; set; }
    public DbSet<Bakim> Bakimlar { get; set; }
    public DbSet<Brans> Branslar { get; set; }
    public DbSet<Veteriner> Veterinerler { get; set; }
    public DbSet<NobetSaati> NobetSaatleri { get; set; }
    public DbSet<Patili> Patililer { get; set; }
    public DbSet<AsiKarnesi> AsiKarneleri { get; set; }
    public DbSet<Randevu> Randevular { get; set; }
    public DbSet<HekimGozlemi> HekimGozlemleri { get; set; }

    // Fluent API: Attribute ile yazılamayan ilişki ayarları burada yapılır.
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // İçinde veteriner veya bakım olan klinik silinemez (Restrict).
        modelBuilder.Entity<Veteriner>()
            .HasOne(v => v.Klinik)
            .WithMany(k => k.Veterinerler)
            .HasForeignKey(v => v.KlinikId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Bakim>()
            .HasOne(b => b.Klinik)
            .WithMany(k => k.Bakimlar)
            .HasForeignKey(b => b.KlinikId)
            .OnDelete(DeleteBehavior.Restrict);

        // Randevusu olan veteriner veya bakım silinemez, geçmiş kayıtlar korunur.
        modelBuilder.Entity<Randevu>()
            .HasOne(r => r.Veteriner)
            .WithMany(v => v.Randevular)
            .HasForeignKey(r => r.VeterinerId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Randevu>()
            .HasOne(r => r.Bakim)
            .WithMany()
            .HasForeignKey(r => r.BakimId)
            .OnDelete(DeleteBehavior.Restrict);

        // Patili silinirse randevuları da silinir (Cascade).
        modelBuilder.Entity<Randevu>()
            .HasOne(r => r.Patili)
            .WithMany(p => p.Randevular)
            .HasForeignKey(r => r.PatiliId)
            .OnDelete(DeleteBehavior.Cascade);

        // Bire-bir: Her randevunun en fazla bir hekim gözlemi olur.
        modelBuilder.Entity<HekimGozlemi>()
            .HasOne(g => g.Randevu)
            .WithOne(r => r.HekimGozlemi)
            .HasForeignKey<HekimGozlemi>(g => g.RandevuId);

        // Bakıcı hesabı silinirse patilileri de silinir.
        modelBuilder.Entity<Patili>()
            .HasOne(p => p.Bakici)
            .WithMany(k => k.Patililer)
            .HasForeignKey(p => p.BakiciId)
            .OnDelete(DeleteBehavior.Cascade);

        // Kullanıcı hesabı silinirse veteriner kaydı kalır, sadece bağlantı boşalır.
        modelBuilder.Entity<Veteriner>()
            .HasOne(v => v.Kullanici)
            .WithMany()
            .HasForeignKey(v => v.KullaniciId)
            .OnDelete(DeleteBehavior.SetNull);

        // Bir kullanıcı hesabı en fazla bir veterinere bağlanabilir.
        modelBuilder.Entity<Veteriner>()
            .HasIndex(v => v.KullaniciId)
            .IsUnique();
    }
}