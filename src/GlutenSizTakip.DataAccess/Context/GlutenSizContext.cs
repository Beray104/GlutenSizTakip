using GlutenSizTakip.DataAccess.Ayarlar;
using GlutenSizTakip.Entities.Concrete;
using Microsoft.EntityFrameworkCore;

namespace GlutenSizTakip.DataAccess.Context;

/// <summary>
/// Veritabanının C# tarafındaki karşılığı. Her DbSet bir tabloyu temsil eder.
/// EF Core bu sınıfa bakarak tabloları oluşturur ve sorguları SQL'e çevirir.
/// </summary>
public class GlutenSizContext : DbContext
{
    public DbSet<Urun> Urunler => Set<Urun>();
    public DbSet<OgunKaydi> Ogunler => Set<OgunKaydi>();
    public DbSet<SemptomKaydi> Semptomlar => Set<SemptomKaydi>();
    public DbSet<TahlilKaydi> Tahliller => Set<TahlilKaydi>();
    public DbSet<SohbetMesaji> SohbetMesajlari => Set<SohbetMesaji>();
    public DbSet<Takviye> Takviyeler => Set<Takviye>();
    public DbSet<TakviyeAlimi> TakviyeAlimlari => Set<TakviyeAlimi>();
    public DbSet<Randevu> Randevular => Set<Randevu>();
    public DbSet<Restoran> Restoranlar => Set<Restoran>();
    public DbSet<RestoranYorumu> RestoranYorumlari => Set<RestoranYorumu>();
    public DbSet<MakaleDurumu> MakaleDurumlari => Set<MakaleDurumu>();
    public DbSet<Kullanici> Kullanicilar => Set<Kullanici>();

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        if (!optionsBuilder.IsConfigured)
            optionsBuilder.UseSqlServer(UygulamaAyarlari.BaglantiCumlesi);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Configurations klasöründeki tüm IEntityTypeConfiguration sınıflarını uygular.
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(GlutenSizContext).Assembly);
    }
}
