namespace GlutenSizTakip.DataAccess.DisServisler;

/// <summary>
/// İnternetteki bir ürün veritabanından barkodla bilgi getiren servis.
/// Business katmanı sadece bu arayüzü bilir; Open Food Facts yerine başka bir kaynak
/// (veya testlerde sahte bir servis) kullanılmak istenirse sadece yeni bir sınıf yazılır.
/// </summary>
public interface IUrunBilgiServisi
{
    /// <summary>Kaynağın ekranda gösterilecek adı (ör. "Open Food Facts").</summary>
    string KaynakAdi { get; }

    /// <summary>Barkodu arar; ürün bulunamazsa null döner. Bağlantı sorununda DisServisHatasi fırlatır.</summary>
    Task<DisUrunBilgisi?> BarkodlaAraAsync(string barkod, CancellationToken iptal = default);
}

/// <summary>Dış kaynaktan gelen ham ürün bilgisi (henüz veritabanına kaydedilmemiş).</summary>
/// <param name="Alerjenler">Kaynağın alerjen etiketleri (ör. "en:gluten").</param>
/// <param name="IzMiktarlari">"Eser miktarda içerebilir" alerjenleri (ör. "en:gluten").</param>
/// <param name="Etiketler">Ürün etiketleri (ör. "en:no-gluten" = glutensiz logosu).</param>
public record DisUrunBilgisi(
    string Barkod,
    string? Ad,
    string? Marka,
    string? Icindekiler,
    IReadOnlyList<string> Alerjenler,
    IReadOnlyList<string> IzMiktarlari,
    IReadOnlyList<string> Etiketler);

/// <summary>İnternet servisine ulaşılamadığında veya cevap okunamadığında fırlatılır.</summary>
public class DisServisHatasi : Exception
{
    public DisServisHatasi(string mesaj, Exception? icHata = null) : base(mesaj, icHata)
    {
    }
}
