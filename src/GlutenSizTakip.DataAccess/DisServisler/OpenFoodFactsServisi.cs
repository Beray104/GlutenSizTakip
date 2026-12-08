using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;

namespace GlutenSizTakip.DataAccess.DisServisler;

/// <summary>
/// Open Food Facts (açık ve ücretsiz dünya gıda veritabanı) üzerinden barkodla ürün arar.
/// API anahtarı gerekmez. Sadece ihtiyaç duyulan alanlar istenir (fields=...).
/// https://world.openfoodfacts.org/data
/// </summary>
public class OpenFoodFactsServisi : IUrunBilgiServisi
{
    private const string AdresSablonu =
        "https://world.openfoodfacts.org/api/v2/product/{0}.json" +
        "?fields=product_name,product_name_tr,brands,ingredients_text,ingredients_text_tr," +
        "allergens_tags,traces_tags,labels_tags";

    // HttpClient tek örnek olarak paylaşılır (her istekte yenisini açmak bağlantıları tüketir).
    private static readonly HttpClient Istemci = IstemciOlustur();

    public string KaynakAdi => "Open Food Facts";

    private static HttpClient IstemciOlustur()
    {
        var istemci = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
        // Open Food Facts, uygulamanın kendini User-Agent ile tanıtmasını istiyor.
        istemci.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("GlutenSizTakip", "1.0"));
        istemci.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("(ogrenci-projesi)"));
        return istemci;
    }

    public async Task<DisUrunBilgisi?> BarkodlaAraAsync(string barkod, CancellationToken iptal = default)
    {
        string temiz = barkod?.Trim() ?? string.Empty;
        if (temiz.Length == 0 || !temiz.All(char.IsDigit))
            return null;

        string json;
        try
        {
            using HttpResponseMessage cevap = await Istemci.GetAsync(string.Format(AdresSablonu, temiz), iptal);
            if (cevap.StatusCode == HttpStatusCode.NotFound)
                return null;                       // ürün Open Food Facts'te yok
            cevap.EnsureSuccessStatusCode();
            json = await cevap.Content.ReadAsStringAsync(iptal);
        }
        catch (TaskCanceledException ex) when (!iptal.IsCancellationRequested)
        {
            throw new DisServisHatasi("Open Food Facts zamanında cevap vermedi. Biraz sonra tekrar deneyin.", ex);
        }
        catch (HttpRequestException ex)
        {
            throw new DisServisHatasi("Open Food Facts'e ulaşılamadı. İnternet bağlantınızı kontrol edin.", ex);
        }

        return Coz(temiz, json);
    }

    /// <summary>API cevabını (JSON) DisUrunBilgisi'ne çevirir. "status": 0 ise ürün yoktur.</summary>
    private static DisUrunBilgisi? Coz(string barkod, string json)
    {
        try
        {
            using JsonDocument belge = JsonDocument.Parse(json);
            JsonElement kok = belge.RootElement;
            if (!kok.TryGetProperty("status", out JsonElement durum) || durum.GetInt32() != 1
                || !kok.TryGetProperty("product", out JsonElement urun))
                return null;

            return new DisUrunBilgisi(
                Barkod: barkod,
                Ad: IlkDolu(Metin(urun, "product_name_tr"), Metin(urun, "product_name")),
                Marka: Metin(urun, "brands")?.Split(',')[0].Trim(),     // "Marka1, Marka2" → ilki
                Icindekiler: IlkDolu(Metin(urun, "ingredients_text_tr"), Metin(urun, "ingredients_text")),
                Alerjenler: Liste(urun, "allergens_tags"),
                IzMiktarlari: Liste(urun, "traces_tags"),
                Etiketler: Liste(urun, "labels_tags"));
        }
        catch (Exception ex) when (ex is JsonException or InvalidOperationException or FormatException)
        {
            throw new DisServisHatasi("Open Food Facts'ten gelen cevap okunamadı.", ex);
        }
    }

    private static string? Metin(JsonElement nesne, string alan) =>
        nesne.TryGetProperty(alan, out JsonElement deger) && deger.ValueKind == JsonValueKind.String
            ? deger.GetString()
            : null;

    private static IReadOnlyList<string> Liste(JsonElement nesne, string alan) =>
        nesne.TryGetProperty(alan, out JsonElement dizi) && dizi.ValueKind == JsonValueKind.Array
            ? dizi.EnumerateArray().Where(e => e.ValueKind == JsonValueKind.String).Select(e => e.GetString()!).ToList()
            : Array.Empty<string>();

    private static string? IlkDolu(params string?[] degerler) =>
        degerler.FirstOrDefault(d => !string.IsNullOrWhiteSpace(d))?.Trim();
}
