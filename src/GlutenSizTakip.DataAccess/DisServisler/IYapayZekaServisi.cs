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
}

/// <summary>Yapay zekâya gönderilen tek mesaj.</summary>
/// <param name="KullanicidanMi">true: kullanıcının mesajı, false: modelin önceki cevabı.</param>
public record YapayZekaMesaji(bool KullanicidanMi, string Metin);
