using DevExpress.LookAndFeel;
using GlutenSizTakip.Entities.Enums;

namespace GlutenSizTakip.UI.Ortak;

/// <summary>Çapraz bulaş riskinin ve restoran kontrollerinin ekranda nasıl görüneceği (simge, metin, renk).</summary>
public static class RiskGorunumu
{
    public static string Metin(BulasRiski risk) => risk switch
    {
        BulasRiski.Dusuk => "● Düşük risk",
        BulasRiski.Orta => "▲ Orta risk",
        BulasRiski.Yuksek => "✗ Yüksek risk",
        _ => "? Bilgi yetersiz"
    };

    public static EtiketTuru Etiket(BulasRiski risk) => risk switch
    {
        BulasRiski.Dusuk => EtiketTuru.Olumlu,
        BulasRiski.Orta => EtiketTuru.Dikkat,
        BulasRiski.Yuksek => EtiketTuru.Olumsuz,
        _ => EtiketTuru.Notr
    };

    public static Color Renk(BulasRiski risk) => risk switch
    {
        BulasRiski.Dusuk => TahlilGorunumu.Yesil,
        BulasRiski.Orta => DXSkinColors.ForeColors.Warning,
        BulasRiski.Yuksek => DXSkinColors.ForeColors.Critical,
        _ => DXSkinColors.ForeColors.DisabledText
    };

    /// <summary>Ör. "✓ Ayrı fritöz", "✗ Ayrı fritöz", "? Ayrı fritöz (bilinmiyor)".</summary>
    public static string KontrolSatiri(string ad, KontrolDurumu durum) => durum switch
    {
        KontrolDurumu.Evet => $"✓ {ad}",
        KontrolDurumu.Hayir => $"✗ {ad}",
        _ => $"? {ad} (bilinmiyor)"
    };
}
