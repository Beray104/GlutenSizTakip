using DevExpress.LookAndFeel;
using GlutenSizTakip.Entities.Enums;

namespace GlutenSizTakip.UI.Ortak;

/// <summary>
/// Ürünün gluten durumunun ekranda nasıl görüneceği (simge, metin ve renk).
/// Tablo, sorgu kartı ve düzenleme penceresi aynı görünümü kullanır.
/// </summary>
public static class UrunGorunumu
{
    public static string DurumMetni(GlutenDurumu durum) => durum switch
    {
        GlutenDurumu.Glutensiz => "✓ Glutensiz",
        GlutenDurumu.Riskli => "⚠ Riskli",
        GlutenDurumu.GlutenIcerir => "✗ Gluten içerir",
        _ => "? Bilinmiyor"
    };

    public static EtiketTuru Etiket(GlutenDurumu durum) => durum switch
    {
        GlutenDurumu.Glutensiz => EtiketTuru.Olumlu,
        GlutenDurumu.Riskli => EtiketTuru.Dikkat,
        GlutenDurumu.GlutenIcerir => EtiketTuru.Olumsuz,
        _ => EtiketTuru.Notr
    };

    /// <summary>Glutensiz yeşil, riskli turuncu, gluten içeren kırmızı, bilinmeyen gri.</summary>
    public static Color DurumRengi(GlutenDurumu durum) => durum switch
    {
        GlutenDurumu.Glutensiz => TahlilGorunumu.Yesil,
        GlutenDurumu.Riskli => DXSkinColors.ForeColors.Warning,
        GlutenDurumu.GlutenIcerir => DXSkinColors.ForeColors.Critical,
        _ => DXSkinColors.ForeColors.DisabledText
    };
}
