using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Models;

namespace VetKlinik.Data;

// Veritabanı bağlamı. Identity tabloları (kullanıcı, rol...) IdentityDbContext'ten gelir.
public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
    {
    }

    public DbSet<Klinik> Klinikler => Set<Klinik>();
    public DbSet<Hizmet> Hizmetler => Set<Hizmet>();
    public DbSet<Veteriner> Veterinerler => Set<Veteriner>();
    public DbSet<MusaitlikSaati> MusaitlikSaatleri => Set<MusaitlikSaati>();
    public DbSet<EvcilHayvan> EvcilHayvanlar => Set<EvcilHayvan>();
    public DbSet<AsiKaydi> AsiKayitlari => Set<AsiKaydi>();
    public DbSet<Randevu> Randevular => Set<Randevu>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder); // Identity tabloları için şart

        // Para ve kilo alanları için ondalık hassasiyeti
        builder.Entity<Hizmet>().Property(h => h.Ucret).HasPrecision(10, 2);
        builder.Entity<Randevu>().Property(r => r.Ucret).HasPrecision(10, 2);
        builder.Entity<EvcilHayvan>().Property(e => e.Kilo).HasPrecision(6, 2);

        // Veteriner <-> Hizmet çoka-çok: EF ara tabloyu kendisi oluşturur (VeterinerHizmet)
        builder.Entity<Veteriner>()
            .HasMany(v => v.Hizmetler)
            .WithMany(h => h.Veterinerler)
            .UsingEntity(j => j.ToTable("VeterinerHizmet"));

        // Veteriner hesabı silinirse veteriner kaydı kalsın, bağlantı boşalsın
        builder.Entity<Veteriner>()
            .HasOne(v => v.Kullanici)
            .WithMany()
            .HasForeignKey(v => v.KullaniciId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.Entity<MusaitlikSaati>()
            .HasOne(m => m.Veteriner)
            .WithMany(v => v.MusaitlikSaatleri)
            .HasForeignKey(m => m.VeterinerId)
            .OnDelete(DeleteBehavior.Cascade);

        // Üye silinirse hayvanları da silinir
        builder.Entity<EvcilHayvan>()
            .HasOne(e => e.Sahip)
            .WithMany()
            .HasForeignKey(e => e.SahipId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<AsiKaydi>()
            .HasOne(a => a.EvcilHayvan)
            .WithMany(e => e.AsiKayitlari)
            .HasForeignKey(a => a.EvcilHayvanId)
            .OnDelete(DeleteBehavior.Cascade);

        // Randevu: hayvan silinirse randevuları da silinir.
        // Randevusu olan hizmet/veteriner silinemez (Restrict) – geçmiş kayıt korunur.
        builder.Entity<Randevu>()
            .HasOne(r => r.EvcilHayvan)
            .WithMany(e => e.Randevular)
            .HasForeignKey(r => r.EvcilHayvanId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<Randevu>()
            .HasOne(r => r.Veteriner)
            .WithMany(v => v.Randevular)
            .HasForeignKey(r => r.VeterinerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Randevu>()
            .HasOne(r => r.Hizmet)
            .WithMany()
            .HasForeignKey(r => r.HizmetId)
            .OnDelete(DeleteBehavior.Restrict);

        // Çakışma sorgusu hızlı olsun diye veteriner + başlangıç zamanına indeks
        builder.Entity<Randevu>().HasIndex(r => new { r.VeterinerId, r.BaslangicZamani });

        // Başlangıç verileri (seed): klinik ve temel hizmetler
        builder.Entity<Klinik>().HasData(new Klinik
        {
            Id = 1,
            Ad = "PatiKlinik Veteriner Kliniği",
            Adres = "Serdivan / Sakarya",
            Telefon = "0264 000 00 00",
            AcilisSaati = new TimeOnly(9, 0),
            KapanisSaati = new TimeOnly(18, 0)
        });

        builder.Entity<Hizmet>().HasData(
            new Hizmet { Id = 1, Ad = "Genel Muayene", SureDakika = 30, Ucret = 750m, Aciklama = "Genel sağlık kontrolü" },
            new Hizmet { Id = 2, Ad = "Aşı", SureDakika = 15, Ucret = 500m, Aciklama = "Karma, kuduz, iç-dış parazit aşıları" },
            new Hizmet { Id = 3, Ad = "Kısırlaştırma", SureDakika = 120, Ucret = 4500m, Aciklama = "Cerrahi kısırlaştırma operasyonu" },
            new Hizmet { Id = 4, Ad = "Diş Temizliği", SureDakika = 60, Ucret = 2000m, Aciklama = "Diş taşı temizliği" },
            new Hizmet { Id = 5, Ad = "Tıraş ve Bakım", SureDakika = 45, Ucret = 900m, Aciklama = "Tüy kesimi, banyo, tırnak kesimi" }
        );
    }
}
