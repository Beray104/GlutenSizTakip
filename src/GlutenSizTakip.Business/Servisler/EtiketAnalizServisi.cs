using System.Text.Json;
using System.Text.RegularExpressions;
using GlutenSizTakip.DataAccess.DisServisler;
using GlutenSizTakip.Entities.Enums;
using GlutenSizTakip.Entities.Exceptions;

namespace GlutenSizTakip.Business.Servisler;

/// <summary>Bir etiket fotoğrafının yapay zekâ ile okunmasının sonucu.</summary>
/// <param name="Oneri">Önerilen gluten durumu (güvenlik kuralları uygulanmış hâli).</param>
/// <param name="Aciklama">Önerinin gerekçesi (ekranda gösterilir).</param>
/// <param name="Barkod">Fotoğrafta barkod numarası okunabildiyse (8–14 rakam), yoksa null.</param>
public record EtiketAnalizSonucu(
    string? UrunAdi,
    string? Marka,
    string? Icindekiler,
    string? AlerjenUyarisi,
    GlutenDurumu Oneri,
    string Aciklama,
    string? Barkod = null);

/// <summary>
/// Ürün etiketinin fotoğrafını yapay zekâya okutur ve gluten durumu önerir.
/// Güvenlik için iki kontrol birleştirilir: yapay zekânın yorumu ve kural tabanlı içindekiler taraması.
/// İkisinden daha temkinli olan seçilir; yapay zekâ tek başına hiçbir zaman "Glutensiz" diyemez.
/// </summary>
public class EtiketAnalizServisi
{
    /// <summary>Gönderilebilecek en büyük fotoğraf (Gemini'nin satır içi sınırının altında kalır).</summary>
    public const int EnBuyukBoyutMb = 15;

    private static readonly Dictionary<string, string> MimeTurleri = new(StringComparer.OrdinalIgnoreCase)
    {
        [".jpg"] = "image/jpeg",
        [".jpeg"] = "image/jpeg",
        [".png"] = "image/png",
        [".webp"] = "image/webp"
    };

    /// <summary>Dosya seçme penceresinde kullanılacak filtre.</summary>
    public static string DosyaFiltresi => "Fotoğraflar (*.jpg; *.jpeg; *.png; *.webp)|*.jpg;*.jpeg;*.png;*.webp";

    private const string Talimat = """
        Bu fotoğraf bir gıda ürününün ambalajı. Kullanıcı çölyak hastası.
        Ambalajdaki yazıları oku ve SADECE aşağıdaki JSON nesnesiyle cevap ver:
        {
          "okunabildi": true/false,           // içindekiler yazısı okunabildi mi
          "urunAdi": "..." veya null,
          "marka": "..." veya null,
          "icindekiler": "..." veya null,     // içindekiler listesini ambalajdaki gibi, Türkçe ise Türkçe yaz
          "alerjenUyarisi": "..." veya null,  // ör. "Eser miktarda gluten içerebilir"
          "barkod": "..." veya null,          // barkodun altındaki rakamlar net okunuyorsa, sadece rakamlar
          "glutenDurumu": "GlutenIcerir" | "Riskli" | "Glutensiz" | "Bilinmiyor",
          "gerekce": "..."                    // tek cümle, Türkçe
        }
        Kurallar:
        - Buğday, arpa, çavdar, malt, irmik, bulgur, yulaf (glutensiz etiketi yoksa) varsa "GlutenIcerir" veya "Riskli" de.
        - "Eser miktarda gluten / içerebilir" uyarısı varsa "Riskli" de.
        - Sadece ambalajda açıkça "glutensiz" yazıyor veya glutensiz logosu varsa "Glutensiz" de.
        - Yazı okunamıyorsa veya içindekiler görünmüyorsa "okunabildi": false ve "Bilinmiyor" ver.
        - Görmediğin bir şeyi uydurma.
        """;

    private readonly IYapayZekaServisi _yapayZeka;

    public EtiketAnalizServisi() : this(new GeminiServisi()) { }

    public EtiketAnalizServisi(IYapayZekaServisi yapayZeka)
    {
        _yapayZeka = yapayZeka;
    }

    public bool Hazir => _yapayZeka.Hazir;

    /// <summary>Fotoğraf dosyasını okur, yapay zekâya gönderir ve sonucu güvenlik kurallarıyla birleştirir.</summary>
    public async Task<EtiketAnalizSonucu> FotograftanOkuAsync(string dosyaYolu, CancellationToken iptal = default)
    {
        if (!File.Exists(dosyaYolu))
            throw new DogrulamaHatasi("Fotograf", "Fotoğraf dosyası bulunamadı.");
        if (!MimeTurleri.TryGetValue(Path.GetExtension(dosyaYolu), out string? mime))
            throw new DogrulamaHatasi("Fotograf", "Sadece JPG, PNG veya WEBP fotoğraf seçebilirsiniz.");
        if (new FileInfo(dosyaYolu).Length > EnBuyukBoyutMb * 1024L * 1024L)
            throw new DogrulamaHatasi("Fotograf", $"Fotoğraf en fazla {EnBuyukBoyutMb} MB olabilir.");

        byte[] gorsel = await File.ReadAllBytesAsync(dosyaYolu, iptal);
        string json = await _yapayZeka.GorseliYorumlaAsync(Talimat, gorsel, mime, iptal);
        return SonucuOlustur(json);
    }

    /// <summary>Yapay zekânın JSON cevabını okur ve güvenlik kurallarını uygular.</summary>
    public static EtiketAnalizSonucu SonucuOlustur(string json)
    {
        YapayZekaCevabi cevap = Coz(json);

        if (!cevap.Okunabildi || string.IsNullOrWhiteSpace(cevap.Icindekiler))
            return new EtiketAnalizSonucu(cevap.UrunAdi, cevap.Marka, cevap.Icindekiler, cevap.AlerjenUyarisi,
                GlutenDurumu.Bilinmiyor,
                "Fotoğrafta içindekiler okunamadı. Yazının net göründüğü, daha yakından çekilmiş bir fotoğraf deneyin.",
                cevap.Barkod);

        // 1) Kural tabanlı tarama: içindekiler + alerjen uyarısı birlikte taranır.
        IcindekilerSonucu tarama = IcindekilerAnalizi.Tara($"{cevap.Icindekiler}. {cevap.AlerjenUyarisi}");

        // 2) İkisinden daha temkinli olan seçilir.
        GlutenDurumu oneri = DahaTemkinli(cevap.GlutenDurumu, tarama.Oneri);

        // 3) Yapay zekâ tek başına "Glutensiz" diyemez (UrunServisi'ndeki kuralın aynısı).
        string aciklama = cevap.Gerekce;
        if (oneri == GlutenDurumu.Glutensiz)
        {
            oneri = GlutenDurumu.Riskli;
            aciklama += " Yapay zekâ sonucu olduğu için \"Riskli\" olarak işaretlendi; " +
                        "glutensiz etiketini kendiniz görürseniz durumu elle \"Glutensiz\" yapabilirsiniz.";
        }
        else if (oneri != cevap.GlutenDurumu)
        {
            aciklama += $" Kural taraması daha temkinli sonuç verdi: {tarama.Aciklama}";
        }

        return new EtiketAnalizSonucu(cevap.UrunAdi, cevap.Marka, cevap.Icindekiler, cevap.AlerjenUyarisi,
            oneri, aciklama.Trim(), cevap.Barkod);
    }

    /// <summary>
    /// Fotoğraftan okunan ürün, formdaki ürünle aynı mı? Yanlış ürünün fotoğrafı seçilirse
    /// başka bir ürünün içindekileri bu ürüne yazılmasın diye kontrol edilir.
    /// Ad veya markada ortak bir kelime (en az 3 harf) varsa aynı ürün sayılır.
    /// Karşılaştırılacak bilgi yoksa (form boş ya da fotoğrafta ad okunamadı) true döner.
    /// </summary>
    public static bool AyniUrunMu(string? kayitliAd, string? kayitliMarka, EtiketAnalizSonucu sonuc)
    {
        HashSet<string> kayitli = Kelimeler($"{kayitliAd} {kayitliMarka}");
        HashSet<string> fotograftaki = Kelimeler($"{sonuc.UrunAdi} {sonuc.Marka}");
        if (kayitli.Count == 0 || fotograftaki.Count == 0)
            return true;

        // "nutella" ile "nutellalı" gibi ekli hâller de eşleşsin diye başlangıç karşılaştırması yapılır.
        return kayitli.Any(k => fotograftaki.Any(f => k.StartsWith(f) || f.StartsWith(k)));
    }

    private static readonly HashSet<string> AnlamsizKelimeler = new() { "glutensiz", "gluten", "free", "ürün", "urun", "the" };

    private static HashSet<string> Kelimeler(string metin) =>
        Regex.Split(metin.ToLower(new System.Globalization.CultureInfo("tr-TR")), @"[^\p{L}\p{N}]+")
             .Where(k => k.Length >= 3 && !AnlamsizKelimeler.Contains(k))
             .ToHashSet();

    /// <summary>İki durumdan çölyak hastası için daha güvenli (temkinli) olanı.</summary>
    public static GlutenDurumu DahaTemkinli(GlutenDurumu a, GlutenDurumu b)
    {
        static int Risk(GlutenDurumu d) => d switch
        {
            GlutenDurumu.GlutenIcerir => 3,
            GlutenDurumu.Riskli => 2,
            GlutenDurumu.Bilinmiyor => 1,
            _ => 0      // Glutensiz
        };
        return Risk(a) >= Risk(b) ? a : b;
    }

    private record YapayZekaCevabi(bool Okunabildi, string? UrunAdi, string? Marka, string? Icindekiler,
                                   string? AlerjenUyarisi, GlutenDurumu GlutenDurumu, string Gerekce, string? Barkod);

    private static YapayZekaCevabi Coz(string json)
    {
        try
        {
            // Model bazen JSON'u ```json ... ``` içine alır; sadece { ... } kısmı okunur.
            int bas = json.IndexOf('{'), son = json.LastIndexOf('}');
            if (bas < 0 || son <= bas)
                throw new DisServisHatasi("Yapay zekâ beklenen biçimde cevap vermedi. Tekrar deneyin.");

            using JsonDocument belge = JsonDocument.Parse(json[bas..(son + 1)]);
            JsonElement k = belge.RootElement;

            string? Metin(string alan) =>
                k.TryGetProperty(alan, out JsonElement d) && d.ValueKind == JsonValueKind.String
                && !string.IsNullOrWhiteSpace(d.GetString()) ? d.GetString()!.Trim() : null;

            bool okunabildi = k.TryGetProperty("okunabildi", out JsonElement o) && o.ValueKind == JsonValueKind.True;
            GlutenDurumu durum = Enum.TryParse(Metin("glutenDurumu"), ignoreCase: true, out GlutenDurumu okunan)
                                 && Enum.IsDefined(okunan)
                ? okunan : GlutenDurumu.Bilinmiyor;

            // Barkod: sadece rakamlar ve 8–14 hane ise kabul edilir (yanlış okunmuş barkod sorgulanmasın).
            string? barkod = Metin("barkod")?.Replace(" ", "");
            if (barkod is not null && (barkod.Length is < 8 or > 14 || !barkod.All(char.IsDigit)))
                barkod = null;

            return new YapayZekaCevabi(okunabildi, Metin("urunAdi"), Metin("marka"), Metin("icindekiler"),
                Metin("alerjenUyarisi"), durum, Metin("gerekce") ?? "", barkod);
        }
        catch (JsonException ex)
        {
            throw new DisServisHatasi("Yapay zekânın cevabı okunamadı. Tekrar deneyin.", ex);
        }
    }
}
