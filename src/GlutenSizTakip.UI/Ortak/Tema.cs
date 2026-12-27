using DevExpress.LookAndFeel;
using DevExpress.Skins;
using DevExpress.Utils.Svg;
using DevExpress.XtraEditors;

namespace GlutenSizTakip.UI.Ortak;

/// <summary>Uygulamanın renkleri ve logosu tek yerde: tema değişecekse sadece burası değişir.</summary>
public static class Tema
{
    /// <summary>Logodaki koyu yeşil; seçili satır, düğme ve menü vurgusunda kullanılır.</summary>
    public static readonly Color AnaYesil = Color.FromArgb(46, 125, 50);

    /// <summary>Pencerelerin çok açık yeşil zemini; beyaz kartlar ve tablolar bunun üstünde durur.</summary>
    public static readonly Color SayfaZemini = Color.FromArgb(241, 248, 242);

    /// <summary>Yan menünün pastel yeşil zemini.</summary>
    public static readonly Color MenuZemini = Color.FromArgb(225, 240, 226);

    /// <summary>Menüde fareyle üzerine gelinen satır.</summary>
    public static readonly Color MenuUzerinde = Color.FromArgb(207, 231, 209);

    /// <summary>Menüde seçili (açık) ekranın satırı.</summary>
    public static readonly Color MenuSecili = Color.FromArgb(190, 222, 193);

    /// <summary>Menü grup başlıklarının koyu yeşil yazı rengi.</summary>
    public static readonly Color KoyuYesil = Color.FromArgb(27, 94, 32);

    private const string LogoKaynagi = "GlutenSizTakip.UI.Kaynaklar.logo.svg";

    /// <summary>Program açılırken bir kez çağrılır: DevExpress temasının vurgu ve zemin rengini yeşil yapar.</summary>
    public static void Uygula()
    {
        UserLookAndFeel.Default.SetSkinStyle(SkinStyle.WXI);
        WindowsFormsSettings.SetAccentColor(AnaYesil);

        // Temanın paletindeki gri zemin rengi değişince bütün pencereler ve paneller birlikte değişir.
        SvgPalette palet = CommonSkins.GetSkin(UserLookAndFeel.Default).SvgPalettes[Skin.DefaultSkinPaletteName];
        SvgColor? zemin = palet.Colors.FirstOrDefault(renk => renk.Name == "Background 0");
        if (zemin != null)
            zemin.Value = SayfaZemini;
        LookAndFeelHelper.ForceDefaultLookAndFeelChanged();
    }

    /// <summary>Yan menüyü pastel yeşile boyar: zemin, grup başlıkları, üzerine gelinen ve seçili satır.</summary>
    public static void MenuyuBoya(DevExpress.XtraBars.Navigation.AccordionControl menu)
    {
        menu.Appearance.AccordionControl.BackColor = MenuZemini;
        menu.ScrollBarMode = DevExpress.XtraBars.Navigation.ScrollBarMode.Touch;   // kaydırma çubuğu yer kaplamasın, gri şerit kalmasın
        foreach (var gorunum in new[] { menu.Appearance.Group, menu.Appearance.Item })
        {
            gorunum.Default.BackColor = MenuZemini;
            gorunum.Normal.BackColor = MenuZemini;
            gorunum.Hovered.BackColor = MenuUzerinde;
            gorunum.Pressed.BackColor = MenuSecili;
        }
        menu.Appearance.Group.Normal.ForeColor = KoyuYesil;
        menu.Appearance.Group.Hovered.ForeColor = KoyuYesil;
        menu.Appearance.Group.Pressed.ForeColor = KoyuYesil;
    }

    /// <summary>Programın içine gömülü logo (Kaynaklar\logo.svg); bulunamazsa null döner, pencere varsayılan simgeyle açılır.</summary>
    public static SvgImage? Logo()
    {
        using System.IO.Stream? akis = typeof(Tema).Assembly.GetManifestResourceStream(LogoKaynagi);
        return akis == null ? null : SvgImage.FromStream(akis);
    }
}
