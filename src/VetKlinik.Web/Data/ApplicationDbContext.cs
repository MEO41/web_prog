using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Models;

namespace VetKlinik.Web.Data;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
    : IdentityDbContext<ApplicationUser>(options)
{
    public DbSet<Klinik> Klinikler => Set<Klinik>();
    public DbSet<KlinikCalismaSaati> KlinikCalismaSaatleri => Set<KlinikCalismaSaati>();
    public DbSet<Hizmet> Hizmetler => Set<Hizmet>();
    public DbSet<Uzmanlik> Uzmanliklar => Set<Uzmanlik>();
    public DbSet<Veteriner> Veterinerler => Set<Veteriner>();
    public DbSet<MusaitlikSaati> MusaitlikSaatleri => Set<MusaitlikSaati>();
    public DbSet<EvcilHayvan> EvcilHayvanlar => Set<EvcilHayvan>();
    public DbSet<AsiKaydi> AsiKayitlari => Set<AsiKaydi>();
    public DbSet<Randevu> Randevular => Set<Randevu>();
    public DbSet<MuayeneNotu> MuayeneNotlari => Set<MuayeneNotu>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        // Identity tablolarını kurar; mutlaka önce çağrılmalı.
        base.OnModelCreating(builder);

        // Para ve kilo alanları: SQL Server'a geçilirse de doğru hassasiyette tutulsun.
        builder.Entity<Hizmet>().Property(h => h.Ucret).HasPrecision(10, 2);
        builder.Entity<Randevu>().Property(r => r.Ucret).HasPrecision(10, 2);
        builder.Entity<EvcilHayvan>().Property(e => e.Kilo).HasPrecision(6, 2);

        // Enum'lar veritabanında okunabilir olsun diye metin olarak saklanır ("Bekliyor", "Kedi").
        builder.Entity<Randevu>().Property(r => r.Durum).HasConversion<string>().HasMaxLength(20);
        builder.Entity<EvcilHayvan>().Property(e => e.Tur).HasConversion<string>().HasMaxLength(20);

        // Klinik silinirse çalışma saatleri de silinir; ama hizmeti veya hekimi olan klinik silinemez.
        builder.Entity<KlinikCalismaSaati>()
            .HasOne(c => c.Klinik).WithMany(k => k.CalismaSaatleri)
            .HasForeignKey(c => c.KlinikId).OnDelete(DeleteBehavior.Cascade);
        builder.Entity<Hizmet>()
            .HasOne(h => h.Klinik).WithMany(k => k.Hizmetler)
            .HasForeignKey(h => h.KlinikId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<Veteriner>()
            .HasOne(v => v.Klinik).WithMany(k => k.Veterinerler)
            .HasForeignKey(v => v.KlinikId).OnDelete(DeleteBehavior.Restrict);

        // Bir Identity hesabı en fazla bir veteriner kaydına bağlanabilir.
        builder.Entity<Veteriner>()
            .HasOne(v => v.Kullanici).WithOne()
            .HasForeignKey<Veteriner>(v => v.KullaniciId).OnDelete(DeleteBehavior.SetNull);

        // Çoka-çok ilişkiler; EF ara tabloları kendisi oluşturur, isimlerini biz veriyoruz.
        builder.Entity<Veteriner>()
            .HasMany(v => v.Uzmanliklar).WithMany(u => u.Veterinerler)
            .UsingEntity(j => j.ToTable("VeterinerUzmanliklari"));
        builder.Entity<Veteriner>()
            .HasMany(v => v.Hizmetler).WithMany(h => h.Veterinerler)
            .UsingEntity(j => j.ToTable("VeterinerHizmetleri"));

        builder.Entity<Uzmanlik>().HasIndex(u => u.Ad).IsUnique();

        builder.Entity<MusaitlikSaati>()
            .HasOne(m => m.Veteriner).WithMany(v => v.MusaitlikSaatleri)
            .HasForeignKey(m => m.VeterinerId).OnDelete(DeleteBehavior.Cascade);

        // Sahip silinirse hayvanları, hayvan silinirse aşı kayıtları da silinir.
        builder.Entity<EvcilHayvan>()
            .HasOne(e => e.Sahip).WithMany(u => u.EvcilHayvanlar)
            .HasForeignKey(e => e.SahipId).OnDelete(DeleteBehavior.Cascade);
        builder.Entity<AsiKaydi>()
            .HasOne(a => a.EvcilHayvan).WithMany(e => e.AsiKayitlari)
            .HasForeignKey(a => a.EvcilHayvanId).OnDelete(DeleteBehavior.Cascade);

        // Randevu geçmişi korunmalı: randevusu olan hayvan, hekim veya hizmet silinemez.
        builder.Entity<Randevu>(r =>
        {
            r.HasOne(x => x.EvcilHayvan).WithMany(e => e.Randevular)
                .HasForeignKey(x => x.EvcilHayvanId).OnDelete(DeleteBehavior.Restrict);
            r.HasOne(x => x.Veteriner).WithMany(v => v.Randevular)
                .HasForeignKey(x => x.VeterinerId).OnDelete(DeleteBehavior.Restrict);
            r.HasOne(x => x.Hizmet).WithMany()
                .HasForeignKey(x => x.HizmetId).OnDelete(DeleteBehavior.Restrict);

            // Çakışma sorgusu "bu hekimin bu aralıktaki randevuları" diye arar.
            r.HasIndex(x => new { x.VeterinerId, x.BaslangicZamani });
        });

        builder.Entity<MuayeneNotu>()
            .HasOne(m => m.Randevu).WithOne(r => r.MuayeneNotu)
            .HasForeignKey<MuayeneNotu>(m => m.RandevuId).OnDelete(DeleteBehavior.Cascade);
    }
}
