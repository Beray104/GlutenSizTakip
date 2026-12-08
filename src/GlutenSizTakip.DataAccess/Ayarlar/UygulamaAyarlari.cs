using System.Text.Json;

namespace GlutenSizTakip.DataAccess.Ayarlar;

/// <summary>
/// Uygulama ayarlarını (veritabanı bağlantısı, API anahtarı) okur.
///
/// Ayarlar, programın yanındaki "appsettings.local.json" dosyasından okunur.
/// Bu dosya .gitignore'da olduğu için GitHub'a yüklenmez.
/// Dosya yoksa veritabanı için bilgisayardaki LocalDB varsayılan olarak kullanılır.
/// </summary>
public static class UygulamaAyarlari
{
    public const string DosyaAdi = "appsettings.local.json";

    private const string VarsayilanBaglanti =
        @"Server=(localdb)\MSSQLLocalDB;Database=GlutenSizTakipDb;Trusted_Connection=True;TrustServerCertificate=True;Connect Timeout=60";
    // Connect Timeout=60: LocalDB bir süre kullanılmayınca kendini kapatır; ilk bağlantıda
    // yeniden açılması 15 saniyeden (varsayılan bekleme süresi) uzun sürebilir.

    // Lazy: dosya ilk ihtiyaç duyulduğunda bir kez okunur.
    private static readonly Lazy<Dictionary<string, string>> _degerler = new(DosyadanOku);

    public static string BaglantiCumlesi =>
        _degerler.Value.TryGetValue("BaglantiCumlesi", out var deger) && !string.IsNullOrWhiteSpace(deger)
            ? deger
            : VarsayilanBaglanti;

    /// <summary>Gemini API anahtarı. Ayarlanmamışsa null döner (chatbot devre dışı kalır).</summary>
    public static string? GeminiApiAnahtari =>
        _degerler.Value.TryGetValue("GeminiApiAnahtari", out var deger) && !string.IsNullOrWhiteSpace(deger)
            ? deger
            : null;

    /// <summary>Kullanılacak Gemini modeli. Ayarlanmamışsa hızlı ve ücretsiz katmanda çalışan model kullanılır.</summary>
    public static string GeminiModeli =>
        _degerler.Value.TryGetValue("GeminiModeli", out var deger) && !string.IsNullOrWhiteSpace(deger)
            ? deger.Trim()
            : "gemini-3.5-flash-lite";

    private static Dictionary<string, string> DosyadanOku()
    {
        string yol = Path.Combine(AppContext.BaseDirectory, DosyaAdi);
        if (!File.Exists(yol))
            return new Dictionary<string, string>();

        try
        {
            string json = File.ReadAllText(yol);
            return JsonSerializer.Deserialize<Dictionary<string, string>>(json) ?? new Dictionary<string, string>();
        }
        catch (JsonException ex)
        {
            throw new InvalidOperationException($"{DosyaAdi} dosyası okunamadı. JSON biçimini kontrol edin.", ex);
        }
    }
}
