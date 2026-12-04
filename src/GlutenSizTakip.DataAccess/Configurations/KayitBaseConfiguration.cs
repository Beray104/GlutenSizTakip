using GlutenSizTakip.Entities.Abstract;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GlutenSizTakip.DataAccess.Configurations;

/// <summary>
/// KayitBase'den türeyen tüm tabloların ortak ayarları (Id, Tarih, KullaniciNotu).
/// Generic ve abstract: OgunKaydi, SemptomKaydi, TahlilKaydi ayarları bu sınıftan türer,
/// ortak kısmı tekrar yazmaz, sadece kendine özel alanları EkAyarlar'da tanımlar.
/// </summary>
public abstract class KayitBaseConfiguration<T> : IEntityTypeConfiguration<T> where T : KayitBase
{
    public void Configure(EntityTypeBuilder<T> builder)
    {
        builder.HasKey(k => k.Id);
        builder.Property(k => k.Tarih).IsRequired();
        builder.Property(k => k.KullaniciNotu).HasMaxLength(500);
        builder.HasIndex(k => k.Tarih);

        EkAyarlar(builder);
    }

    /// <summary>Alt sınıfın kendine özel tablo ayarları.</summary>
    protected abstract void EkAyarlar(EntityTypeBuilder<T> builder);
}
