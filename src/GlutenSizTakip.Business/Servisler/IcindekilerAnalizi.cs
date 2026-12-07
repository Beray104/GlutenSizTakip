using System.Globalization;
using System.Text.RegularExpressions;
using GlutenSizTakip.Entities.Enums;

namespace GlutenSizTakip.Business.Servisler;

/// <summary>Bir içindekiler metninin taranmasının sonucu.</summary>
/// <param name="Oneri">Bulunan kelimelere göre önerilen gluten durumu.</param>
/// <param name="GlutenKaynaklari">Kesin gluten kaynağı olarak bulunan ifadeler (ör. "buğday unu").</param>
/// <param name="RiskliIfadeler">Çapraz bulaşma veya şüphe bildiren ifadeler (ör. "yulaf", "eser miktarda").</param>
public record IcindekilerSonucu(GlutenDurumu Oneri, List<string> GlutenKaynaklari, List<string> RiskliIfadeler)
{
    public string Aciklama =>
        Oneri switch
        {
            GlutenDurumu.GlutenIcerir => "Gluten kaynağı bulundu: " + string.Join(", ", GlutenKaynaklari),
            GlutenDurumu.Riskli => "Riskli ifade bulundu: " + string.Join(", ", RiskliIfadeler),
            GlutenDurumu.Glutensiz => "Bilinen bir gluten kaynağı bulunamadı. Yine de etiketteki uyarıları kontrol edin.",
            _ => "İçindekiler girilmemiş."
        };
}

/// <summary>
/// Kural tabanlı içindekiler taraması: Türkçe ve İngilizce gluten kaynaklarını
/// ve "eser miktarda içerebilir" gibi bulaşma uyarılarını arar.
/// Yapay zekâ olmadan da çalışır; sonuç sadece öneridir, son kararı kullanıcı verir.
/// </summary>
public static class IcindekilerAnalizi
{
    private static readonly CultureInfo Turkce = new("tr-TR");

    // Kelime başından eşleşir; Türkçe ekleri de yakalamak için sonunda \w* var ("buğdaydan", "irmikli").
    private static readonly Regex GlutenKaynagi = new(
        @"\b(buğday\w*|çavdar\w*|irmik\w*|bulgur\w*|kuskus\w*|arpa\b|arpa (unu|malt\w*)|malt\b|malt (özütü|ekstresi|sirkesi)|seitan|spelt|kamut|tritikale|gluten\b(?! içermez)|wheat|barley|rye\b|semolina)",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex RiskliIfade = new(
        @"\b(yulaf\w*|oats?\b|eser miktarda|iz miktarda|içerebilir|may contain|traces? of)",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    public static IcindekilerSonucu Tara(string? icindekiler)
    {
        if (string.IsNullOrWhiteSpace(icindekiler))
            return new IcindekilerSonucu(GlutenDurumu.Bilinmiyor, new(), new());

        string metin = icindekiler.ToLower(Turkce);
        List<string> gluten = Bul(GlutenKaynagi, metin);
        List<string> riskli = Bul(RiskliIfade, metin);

        GlutenDurumu oneri = gluten.Count > 0 ? GlutenDurumu.GlutenIcerir
                           : riskli.Count > 0 ? GlutenDurumu.Riskli
                           : GlutenDurumu.Glutensiz;
        return new IcindekilerSonucu(oneri, gluten, riskli);
    }

    private static List<string> Bul(Regex desen, string metin) =>
        desen.Matches(metin).Select(m => m.Value).Distinct().ToList();
}
