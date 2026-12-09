using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using GlutenSizTakip.DataAccess.Ayarlar;

namespace GlutenSizTakip.DataAccess.DisServisler;

/// <summary>
/// Google Gemini API'si (ücretsiz katman) ile konuşan servis. REST isteği HttpClient ile gönderilir.
/// API anahtarı koda yazılmaz; appsettings.local.json dosyasından okunur ve
/// adres satırına değil, istek başlığına (x-goog-api-key) konur.
/// </summary>
public class GeminiServisi : IYapayZekaServisi
{
    private const string AdresSablonu = "https://generativelanguage.googleapis.com/v1beta/models/{0}:generateContent";

    private static readonly HttpClient Istemci = new() { Timeout = TimeSpan.FromSeconds(60) };

    /// <summary>Ana model yoğunsa denenecek yedek model.</summary>
    public const string YedekModel = "gemini-3.1-flash-lite";

    /// <summary>Tek bir denemede cevap için en fazla beklenecek süre (takılırsa yedek modele geçilir).</summary>
    private static readonly TimeSpan DenemeSuresi = TimeSpan.FromSeconds(20);

    private readonly string? _anahtar;

    public string ModelAdi { get; }

    public bool Hazir => !string.IsNullOrWhiteSpace(_anahtar);

    public GeminiServisi() : this(UygulamaAyarlari.GeminiApiAnahtari, UygulamaAyarlari.GeminiModeli) { }

    public GeminiServisi(string? anahtar, string model)
    {
        _anahtar = anahtar;
        ModelAdi = model;
    }

    public async Task<string> SohbetEtAsync(string sistemTalimati, IReadOnlyList<YapayZekaMesaji> mesajlar,
                                            CancellationToken iptal = default)
    {
        if (mesajlar.Count == 0)
            throw new ArgumentException("En az bir mesaj gönderilmelidir.", nameof(mesajlar));

        // Gemini'nin beklediği JSON: sistem talimatı + sırayla kullanıcı/model mesajları.
        var govde = new
        {
            system_instruction = new { parts = new[] { new { text = sistemTalimati } } },
            contents = mesajlar.Select(m => new
            {
                role = m.KullanicidanMi ? "user" : "model",
                parts = new[] { new { text = m.Metin } }
            }),
            generationConfig = new { temperature = 0.4, maxOutputTokens = 1500 }
        };
        return await DenemeliGonderAsync(govde, iptal);
    }

    public async Task<string> GorseliYorumlaAsync(string talimat, byte[] gorsel, string mimeTuru,
                                                  CancellationToken iptal = default)
    {
        if (gorsel.Length == 0)
            throw new ArgumentException("Görsel boş.", nameof(gorsel));

        // Görsel, metinle aynı mesajın içinde base64 olarak gönderilir (inline_data).
        // responseMimeType: model cevabı düz yazı değil, programın okuyabileceği JSON olarak verir.
        var govde = new
        {
            contents = new[]
            {
                new
                {
                    role = "user",
                    parts = new object[]
                    {
                        new { inline_data = new { mime_type = mimeTuru, data = Convert.ToBase64String(gorsel) } },
                        new { text = talimat }
                    }
                }
            },
            generationConfig = new { temperature = 0.1, maxOutputTokens = 2000, responseMimeType = "application/json" }
        };
        return await DenemeliGonderAsync(govde, iptal);
    }

    /// <summary>İsteği gönderir; geçici hatalarda tekrar dener ve gerekirse yedek modele geçer.</summary>
    private async Task<string> DenemeliGonderAsync(object govde, CancellationToken iptal)
    {
        if (!Hazir)
            throw new DisServisHatasi(
                "Gemini API anahtarı ayarlanmamış. appsettings.local.json dosyasına \"GeminiApiAnahtari\" ekleyin.");

        // Geçici hatalarda (503 yoğun, 500, 429 kota, zaman aşımı) beklemeden yedek modele geçilir,
        // o da olmazsa kısa bir beklemeden sonra ana model bir kez daha denenir.
        // Kalıcı hatalar (geçersiz anahtar vb.) hemen bildirilir.
        // Deneme planı: 1) ana model  2) yedek model  3) 2 sn sonra ana model
        (string Model, TimeSpan Bekleme)[] denemeler =
        {
            (ModelAdi, TimeSpan.Zero),
            (YedekModel, TimeSpan.Zero),
            (ModelAdi, TimeSpan.FromSeconds(2))
        };

        GeciciHata? sonHata = null;
        foreach (var (model, bekleme) in denemeler)
        {
            await Task.Delay(bekleme, iptal);

            // Her deneme en fazla DenemeSuresi kadar beklenir; takılan model yüzünden dakikalarca beklenmez.
            using var denemeIptali = CancellationTokenSource.CreateLinkedTokenSource(iptal);
            denemeIptali.CancelAfter(DenemeSuresi);
            try
            {
                return await IstekGonderAsync(model, govde, denemeIptali.Token);
            }
            catch (GeciciHata ex)
            {
                sonHata = ex;
            }
            catch (OperationCanceledException ex) when (!iptal.IsCancellationRequested)
            {
                sonHata = new GeciciHata("Gemini zamanında cevap vermedi. Biraz sonra tekrar deneyin.", ex);
            }
        }
        throw new DisServisHatasi(sonHata!.Message);
    }

    /// <summary>Tekrar denemeye değer, geçici bir Gemini hatası (yoğunluk, kota, zaman aşımı).</summary>
    private class GeciciHata : Exception
    {
        public GeciciHata(string mesaj, Exception? ic = null) : base(mesaj, ic) { }
    }

    private async Task<string> IstekGonderAsync(string model, object govde, CancellationToken iptal)
    {
        using var istek = new HttpRequestMessage(HttpMethod.Post, string.Format(AdresSablonu, model))
        {
            Content = JsonContent.Create(govde, govde.GetType())
        };
        istek.Headers.Add("x-goog-api-key", _anahtar);

        string json;
        HttpStatusCode durum;
        try
        {
            using HttpResponseMessage cevap = await Istemci.SendAsync(istek, iptal);
            durum = cevap.StatusCode;
            json = await cevap.Content.ReadAsStringAsync(iptal);
        }
        catch (TaskCanceledException ex) when (!iptal.IsCancellationRequested)
        {
            throw new GeciciHata("Gemini zamanında cevap vermedi. Biraz sonra tekrar deneyin.", ex);
        }
        catch (HttpRequestException ex)
        {
            throw new DisServisHatasi("Gemini'ye ulaşılamadı. İnternet bağlantınızı kontrol edin.", ex);
        }

        if (durum is HttpStatusCode.TooManyRequests or >= HttpStatusCode.InternalServerError)
            throw new GeciciHata(HataMesaji(durum, json));
        if (durum != HttpStatusCode.OK)
            throw new DisServisHatasi(HataMesaji(durum, json));

        return CevabiCoz(json);
    }

    /// <summary>HTTP hata kodunu kullanıcının anlayacağı Türkçe bir açıklamaya çevirir.</summary>
    private string HataMesaji(HttpStatusCode durum, string json)
    {
        bool anahtarHatasi = json.Contains("API_KEY_INVALID", StringComparison.OrdinalIgnoreCase)
                             || json.Contains("API key not valid", StringComparison.OrdinalIgnoreCase);
        return durum switch
        {
            HttpStatusCode.BadRequest when anahtarHatasi => "Gemini API anahtarı geçersiz. appsettings.local.json dosyasını kontrol edin.",
            HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden => "Gemini API anahtarının bu işleme izni yok.",
            HttpStatusCode.NotFound => $"\"{ModelAdi}\" modeli bulunamadı. appsettings.local.json'daki GeminiModeli ayarını kontrol edin.",
            HttpStatusCode.TooManyRequests => "Gemini'nin ücretsiz kullanım sınırına ulaşıldı. Bir dakika bekleyip tekrar deneyin.",
            >= HttpStatusCode.InternalServerError => "Gemini şu an yoğun veya erişilemiyor. Biraz sonra tekrar deneyin.",
            _ => $"Gemini isteği başarısız oldu (HTTP {(int)durum})."
        };
    }

    /// <summary>Cevaptaki metin parçalarını birleştirir; güvenlik filtresine takıldıysa bunu bildirir.</summary>
    private static string CevabiCoz(string json)
    {
        try
        {
            using JsonDocument belge = JsonDocument.Parse(json);
            JsonElement kok = belge.RootElement;

            if (!kok.TryGetProperty("candidates", out JsonElement adaylar) || adaylar.GetArrayLength() == 0)
                throw new DisServisHatasi("Gemini bu soruya cevap vermedi (içerik filtresine takılmış olabilir). Soruyu farklı ifade edin.");

            JsonElement aday = adaylar[0];
            var metin = new StringBuilder();
            if (aday.TryGetProperty("content", out JsonElement icerik) && icerik.TryGetProperty("parts", out JsonElement parcalar))
            {
                foreach (JsonElement parca in parcalar.EnumerateArray())
                    if (parca.TryGetProperty("text", out JsonElement t))
                        metin.Append(t.GetString());
            }

            if (metin.Length == 0)
                throw new DisServisHatasi("Gemini boş bir cevap döndürdü. Soruyu farklı ifade edip tekrar deneyin.");
            return metin.ToString().Trim();
        }
        catch (JsonException ex)
        {
            throw new DisServisHatasi("Gemini'den gelen cevap okunamadı.", ex);
        }
    }
}
