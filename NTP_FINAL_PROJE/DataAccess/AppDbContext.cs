using Microsoft.EntityFrameworkCore;
using NTP_FINAL_PROJE.Models;

namespace NTP_FINAL_PROJE.DataAccess;

public class AppDbContext : DbContext
{
    public DbSet<Kurs> Kurslar => Set<Kurs>();
    public DbSet<Egitmen> Egitmenler => Set<Egitmen>();
    public DbSet<Ogrenci> Ogrenciler => Set<Ogrenci>();
    public DbSet<Kayit> Kayitlar => Set<Kayit>();

    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    protected override void OnModelCreating(ModelBuilder mb)
    {
        mb.Entity<Egitmen>(e =>
        {
            e.ToTable("egitmenler");
            e.Property(x => x.Ad).HasMaxLength(AlanSinirlari.KisiAd).IsRequired();
            e.Property(x => x.Soyad).HasMaxLength(AlanSinirlari.KisiAd).IsRequired();
            e.Property(x => x.Email).HasMaxLength(AlanSinirlari.Email);
            e.Property(x => x.Telefon).HasMaxLength(AlanSinirlari.Telefon);
            e.Property(x => x.Brans).HasMaxLength(AlanSinirlari.Brans);
        });

        mb.Entity<Ogrenci>(e =>
        {
            e.ToTable("ogrenciler");
            e.Property(x => x.Ad).HasMaxLength(AlanSinirlari.KisiAd).IsRequired();
            e.Property(x => x.Soyad).HasMaxLength(AlanSinirlari.KisiAd).IsRequired();
            e.Property(x => x.Email).HasMaxLength(AlanSinirlari.Email);
            e.Property(x => x.Telefon).HasMaxLength(AlanSinirlari.Telefon);
            e.Property(x => x.Sehir).HasMaxLength(AlanSinirlari.Sehir);
            e.Ignore(x => x.Yas);
        });

        mb.Entity<Kurs>(e =>
        {
            e.ToTable("kurslar");
            e.Property(x => x.Ad).HasMaxLength(AlanSinirlari.KursAd).IsRequired();
            e.Property(x => x.Ucret).HasColumnType("numeric(10,2)");
            e.HasOne(x => x.Egitmen)
                .WithMany(x => x.Kurslar)
                .HasForeignKey(x => x.EgitmenId)
                .OnDelete(DeleteBehavior.Restrict);
            e.Ignore(x => x.AktifKayitSayisi);
            e.Ignore(x => x.KalanKontenjan);
        });

        mb.Entity<Kayit>(e =>
        {
            e.ToTable("kayitlar");
            e.Property(x => x.Not).HasColumnName("puan");
            e.HasIndex(x => new { x.OgrenciId, x.KursId }).IsUnique();
            e.HasOne(x => x.Ogrenci)
                .WithMany(x => x.Kayitlar)
                .HasForeignKey(x => x.OgrenciId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Kurs)
                .WithMany(x => x.Kayitlar)
                .HasForeignKey(x => x.KursId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // Kisi soyut sinifi ayri tablo olusturmaz; alanlar alt sinif tablolarina gomulur.
        foreach (var entityType in mb.Model.GetEntityTypes())
        {
            foreach (var prop in entityType.GetProperties())
            {
                if (prop.ClrType == typeof(DateTime) || prop.ClrType == typeof(DateTime?))
                    prop.SetColumnType("timestamp");

                string ad = prop.GetColumnName();
                prop.SetColumnName(SnakeCase(ad));
            }
        }
    }

    private static string SnakeCase(string ad)
    {
        var sb = new System.Text.StringBuilder();
        for (int i = 0; i < ad.Length; i++)
        {
            if (char.IsUpper(ad[i]) && i > 0) sb.Append('_');
            sb.Append(char.ToLowerInvariant(ad[i]));
        }
        return sb.ToString();
    }
}

public static class DbContextFactory
{
    public static AppDbContext Create()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(AppConfig.ConnectionString)
            .Options;
        return new AppDbContext(options);
    }
}