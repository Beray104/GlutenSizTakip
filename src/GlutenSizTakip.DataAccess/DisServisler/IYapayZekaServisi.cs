namespace GlutenSizTakip.DataAccess.DisServisler;

/// <summary>
/// Metin üreten bir yapay zekâ servisi (ör. Google Gemini).
/// Business katmanı sadece bu arayüzü bilir; başka bir yapay zekâya geçmek için
/// yalnızca bu arayüzü uygulayan yeni bir sınıf yazmak yeterlidir.
/// </summary>
public interface IYapayZekaServisi
{
    /// <summary>Kullanılan modelin adı (ekranda gösterilir).</summary>
    string ModelAdi { get; }

    /// <summary>API anahtarı ayarlanmış mı? Değilse servis kullanılamaz.</summary>
    bool Hazir { get; }

    /// <summary>
    /// Sistem talimatı ve sohbet geçmişiyle birlikte son mesaja cevap üretir.
    /// Bağlantı, anahtar veya kota sorununda DisServisHatasi fırlatır.
    /// </summary>
    Task<string> SohbetEtAsync(string sistemTalimati, IReadOnlyList<YapayZekaMesaji> mesajlar,
                               CancellationToken iptal = default);

    /// <summary>
    /// Bir görseli (ör. ürün etiketinin fotoğrafı) talimata göre yorumlar ve cevabı JSON metni olarak döner.
    /// </summary>
    /// <param name="mimeTuru">Görselin türü: "image/jpeg", "image/png" veya "image/webp".</param>
    Task<string> GorseliYorumlaAsync(string talimat, byte[] gorsel, string mimeTuru,
                                     CancellationToken iptal = default);
}

/// <summary>Yapay zekâya gönderilen tek mesaj.</summary>
/// <param name="KullanicidanMi">true: kullanıcının mesajı, false: modelin önceki cevabı.</param>
public record YapayZekaMesaji(bool KullanicidanMi, string Metin);
