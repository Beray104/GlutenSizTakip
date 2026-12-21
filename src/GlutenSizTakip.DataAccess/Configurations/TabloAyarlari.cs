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

public class TakviyeConfiguration : IEntityTypeConfiguration<Takviye>
{
    public void Configure(EntityTypeBuilder<Takviye> builder)
    {
        builder.ToTable("Takviyeler");
        builder.HasKey(t => t.Id);
        builder.Property(t => t.Ad).IsRequired().HasMaxLength(Takviye.AdUzunlugu);
        builder.Property(t => t.Doz).HasMaxLength(Takviye.DozUzunlugu);
        builder.Property(t => t.Not).HasMaxLength(500);
        builder.Property(t => t.BaslangicTarihi).HasColumnType("date");
        builder.Ignore(t => t.Ozet);           // hesaplanan özellik, tabloda sütunu yok
        builder.Ignore(t => t.RaporBolumu);

        // Bir takviyenin çok sayıda alım kaydı olur (bire-çok).
        // Takviye silinirse alım geçmişi de silinir.
        builder.HasMany(t => t.Alimlar)
               .WithOne(a => a.Takviye)
               .HasForeignKey(a => a.TakviyeId)
               .OnDelete(DeleteBehavior.Cascade);
    }
}

public class TakviyeAlimiConfiguration : IEntityTypeConfiguration<TakviyeAlimi>
{
    public void Configure(EntityTypeBuilder<TakviyeAlimi> builder)
    {
        builder.ToTable("TakviyeAlimlari");
        builder.HasKey(a => a.Id);
        builder.HasIndex(a => new { a.TakviyeId, a.Tarih });   // "bugün alındı mı" sorgusu hızlı olsun
    }
}

public class RandevuConfiguration : IEntityTypeConfiguration<Randevu>
{
    public void Configure(EntityTypeBuilder<Randevu> builder)
    {
        builder.ToTable("Randevular", t =>
            t.HasCheckConstraint("CK_Randevular_Zaman", "[Bitis] > [Baslangic]"));
        builder.HasKey(r => r.Id);
        builder.Property(r => r.Baslik).IsRequired().HasMaxLength(Randevu.BaslikUzunlugu);
        builder.Property(r => r.Yer).HasMaxLength(Randevu.YerUzunlugu);
        builder.Property(r => r.Doktor).HasMaxLength(Randevu.DoktorUzunlugu);
        builder.Property(r => r.Not).HasMaxLength(500);
        builder.Ignore(r => r.Sure);
        builder.Ignore(r => r.GectiMi);
        builder.Ignore(r => r.Ozet);
        builder.Ignore(r => r.RaporBolumu);
        builder.HasIndex(r => r.Baslangic);   // takvim tarih aralığıyla sorgular
    }
}

public class RestoranConfiguration : IEntityTypeConfiguration<Restoran>
{
    public void Configure(EntityTypeBuilder<Restoran> builder)
    {
        builder.ToTable("Restoranlar");
        builder.HasKey(r => r.Id);
        builder.Property(r => r.Ad).IsRequired().HasMaxLength(Restoran.AdUzunlugu);
        builder.Property(r => r.Semt).HasMaxLength(Restoran.KisaMetinUzunlugu);
        builder.Property(r => r.MutfakTuru).HasMaxLength(Restoran.KisaMetinUzunlugu);
        builder.Property(r => r.Not).HasMaxLength(500);

        // Bir restoranın çok sayıda yorumu olur (bire-çok); restoran silinince yorumları da silinir.
        builder.HasMany(r => r.Yorumlar)
               .WithOne(y => y.Restoran)
               .HasForeignKey(y => y.RestoranId)
               .OnDelete(DeleteBehavior.Cascade);
    }
}

public class RestoranYorumuConfiguration : IEntityTypeConfiguration<RestoranYorumu>
{
    public void Configure(EntityTypeBuilder<RestoranYorumu> builder)
    {
        builder.ToTable("RestoranYorumlari", t =>
            t.HasCheckConstraint("CK_RestoranYorumlari_Puan", "[Puan] BETWEEN 1 AND 5"));
        builder.HasKey(y => y.Id);
        builder.Property(y => y.Yazar).IsRequired().HasMaxLength(RestoranYorumu.YazarUzunlugu);
        builder.Property(y => y.Metin).IsRequired().HasMaxLength(RestoranYorumu.MetinUzunlugu);
        builder.Property(y => y.Tarih).HasColumnType("date");
    }
}

public class MakaleDurumuConfiguration : IEntityTypeConfiguration<MakaleDurumu>
{
    public void Configure(EntityTypeBuilder<MakaleDurumu> builder)
    {
        builder.ToTable("MakaleDurumlari");
        builder.HasKey(m => m.Id);
        builder.Property(m => m.MakaleKodu).IsRequired().HasMaxLength(MakaleDurumu.KodUzunlugu);
        builder.HasIndex(m => m.MakaleKodu).IsUnique();   // her makale için tek durum kaydı
    }
}

public class KullaniciConfiguration : IEntityTypeConfiguration<Kullanici>
{
    public void Configure(EntityTypeBuilder<Kullanici> builder)
    {
        builder.ToTable("Kullanicilar");
        builder.HasKey(k => k.Id);
        builder.Property(k => k.Ad).IsRequired().HasMaxLength(Kullanici.AdUzunlugu);
        builder.HasIndex(k => k.Ad).IsUnique();
        // Sabit uzunluklu ikili veri: 32 baytlık özet, 16 baytlık tuz.
        builder.Property(k => k.SifreOzeti).IsRequired().HasColumnType("binary(32)");
        builder.Property(k => k.SifreTuzu).IsRequired().HasColumnType("binary(16)");
    }
}
