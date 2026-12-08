using GlutenSizTakip.Entities.Concrete;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GlutenSizTakip.DataAccess.Configurations;

public class OgunKaydiConfiguration : KayitBaseConfiguration<OgunKaydi>
{
    protected override void EkAyarlar(EntityTypeBuilder<OgunKaydi> builder)
    {
        builder.ToTable("Ogunler");
        builder.Property(o => o.Aciklama).IsRequired().HasMaxLength(1000);
    }
}

public class SemptomKaydiConfiguration : KayitBaseConfiguration<SemptomKaydi>
{
    protected override void EkAyarlar(EntityTypeBuilder<SemptomKaydi> builder)
    {
        builder.ToTable("Semptomlar", t =>
            t.HasCheckConstraint("CK_Semptomlar_Siddet", "[Siddet] BETWEEN 1 AND 5"));

        // Bir öğünün birden çok semptomu olabilir (bire-çok).
        // Öğün silinirse semptom silinmez, sadece öğünle bağlantısı kalkar.
        builder.HasOne(s => s.Ogun)
               .WithMany(o => o.Semptomlar)
               .HasForeignKey(s => s.OgunId)
               .OnDelete(DeleteBehavior.SetNull);
    }
}

public class TahlilKaydiConfiguration : KayitBaseConfiguration<TahlilKaydi>
{
    protected override void EkAyarlar(EntityTypeBuilder<TahlilKaydi> builder)
    {
        builder.ToTable("Tahliller");
        builder.Property(t => t.TestAdi).IsRequired().HasMaxLength(100);
        builder.Property(t => t.Birim).HasMaxLength(30);
        builder.Property(t => t.Deger).HasPrecision(12, 3);
        builder.Property(t => t.RefAlt).HasPrecision(12, 3);
        builder.Property(t => t.RefUst).HasPrecision(12, 3);
    }
}

public class UrunConfiguration : IEntityTypeConfiguration<Urun>
{
    public void Configure(EntityTypeBuilder<Urun> builder)
    {
        builder.ToTable("Urunler");
        builder.HasKey(u => u.Id);
        builder.Property(u => u.Barkod).IsRequired().HasMaxLength(14);
        builder.HasIndex(u => u.Barkod).IsUnique();   // aynı barkod iki kez eklenemez
        builder.Property(u => u.Ad).IsRequired().HasMaxLength(200);
        builder.Property(u => u.Marka).HasMaxLength(100);
        builder.Property(u => u.Icindekiler).HasMaxLength(4000);
    }
}

public class SohbetMesajiConfiguration : IEntityTypeConfiguration<SohbetMesaji>
{
    public void Configure(EntityTypeBuilder<SohbetMesaji> builder)
    {
        builder.ToTable("SohbetMesajlari");
        builder.HasKey(m => m.Id);
        builder.Property(m => m.Icerik).IsRequired().HasMaxLength(SohbetMesaji.EnFazlaUzunluk);
        builder.Property(m => m.Rol).IsRequired();
        builder.HasIndex(m => m.Tarih);   // geçmiş tarihe göre sıralı okunur
    }
}
