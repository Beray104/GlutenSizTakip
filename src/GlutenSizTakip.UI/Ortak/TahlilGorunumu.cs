using DevExpress.LookAndFeel;
using GlutenSizTakip.Entities.Enums;

namespace GlutenSizTakip.UI.Ortak;

/// <summary>
/// Tahlil sonucunun ekranda nasıl görüneceği (metin ve renk).
/// Hem tabloda hem düzenleme penceresinde aynı görünüm kullanılır.
/// </summary>
public static class TahlilGorunumu
{
    /// <summary>"Olumlu" durumların yeşili (normal tahlil, glutensiz ürün).</summary>
    public static readonly Color Yesil = Color.FromArgb(40, 160, 70);

    public static string DurumMetni(TahlilSonucDurumu durum) => durum switch
    {
        TahlilSonucDurumu.Dusuk => "↓ Düşük",
        TahlilSonucDurumu.Yuksek => "↑ Yüksek",
        _ => "✓ Normal"
    };

    public static EtiketTuru Etiket(TahlilSonucDurumu durum) => durum switch
    {
        TahlilSonucDurumu.Dusuk => EtiketTuru.Dikkat,
        TahlilSonucDurumu.Yuksek => EtiketTuru.Olumsuz,
        _ => EtiketTuru.Olumlu
    };

    /// <summary>Düşük turuncu, yüksek kırmızı, normal yeşil (renkler seçili temaya uyar).</summary>
    public static Color DurumRengi(TahlilSonucDurumu durum) => durum switch
    {
        TahlilSonucDurumu.Dusuk => DXSkinColors.ForeColors.Warning,
        TahlilSonucDurumu.Yuksek => DXSkinColors.ForeColors.Critical,
        _ => Yesil
    };
}
