using DevExpress.Utils.Svg;
using DevExpress.XtraEditors;

namespace GlutenSizTakip.UI.Ortak;

/// <summary>Uygulamanın renkleri ve logosu tek yerde: tema değişecekse sadece burası değişir.</summary>
public static class Tema
{
    /// <summary>Logodaki koyu yeşil; seçili satır, düğme ve menü vurgusunda kullanılır.</summary>
    public static readonly Color AnaYesil = Color.FromArgb(46, 125, 50);

    private const string LogoKaynagi = "GlutenSizTakip.UI.Kaynaklar.logo.svg";

    /// <summary>Program açılırken bir kez çağrılır: DevExpress temasının vurgu rengini yeşil yapar.</summary>
    public static void Uygula() => WindowsFormsSettings.SetAccentColor(AnaYesil);

    /// <summary>Programın içine gömülü logo (Kaynaklar\logo.svg); bulunamazsa null döner, pencere varsayılan simgeyle açılır.</summary>
    public static SvgImage? Logo()
    {
        using System.IO.Stream? akis = typeof(Tema).Assembly.GetManifestResourceStream(LogoKaynagi);
        return akis == null ? null : SvgImage.FromStream(akis);
    }
}
