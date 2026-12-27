using DevExpress.Utils.Drawing;
using DevExpress.XtraGrid.Views.Grid;

namespace GlutenSizTakip.UI.Ortak;

/// <summary>Durum etiketinin anlamı; rengi buna göre seçilir.</summary>
public enum EtiketTuru
{
    Notr,
    Olumlu,
    Dikkat,
    Olumsuz
}

/// <summary>
/// Tablolardaki yuvarlak köşeli renkli durum etiketleri (ör. yeşil "✓ Normal", kırmızı "✗ Yüksek risk").
/// Hücreyi hangi ekranda olursa olsun aynı kod çizer; ekran yalnızca kaydın hangi türe girdiğini söyler.
/// </summary>
public static class DurumEtiketi
{
    private static (Color Zemin, Color Yazi) Renkler(EtiketTuru tur) => tur switch
    {
        EtiketTuru.Olumlu => (Color.FromArgb(220, 241, 222), Tema.KoyuYesil),
        EtiketTuru.Dikkat => (Color.FromArgb(255, 236, 204), Color.FromArgb(150, 80, 0)),
        EtiketTuru.Olumsuz => (Color.FromArgb(253, 222, 222), Color.FromArgb(176, 28, 28)),
        _ => (Color.FromArgb(234, 236, 234), Color.FromArgb(90, 98, 90))
    };

    /// <summary>
    /// Verilen sütunu etiket olarak çizdirir. <paramref name="turSec"/> satırdaki kaydın etiket türünü döndürür;
    /// null dönerse hücre boş kalır.
    /// </summary>
    public static void Uygula<T>(GridView gorunum, string alan, Func<T, EtiketTuru?> turSec) where T : class
    {
        gorunum.CustomDrawCell += (_, e) =>
        {
            if (e.Column.FieldName != alan || gorunum.GetRow(e.RowHandle) is not T kayit)
                return;

            e.Appearance.DrawBackground(e.Cache, e.Bounds);   // seçili satırın zemini korunsun
            if (turSec(kayit) is { } tur && !string.IsNullOrEmpty(e.DisplayText))
                Ciz(e.Cache, e.Bounds, e.DisplayText, tur, gorunum.GridControl.LogicalToDeviceUnits(1f));
            e.Handled = true;
        };
    }

    private static float LogicalToDeviceUnits(this Control kontrol, float deger) => deger * kontrol.DeviceDpi / 96f;

    private static void Ciz(GraphicsCache tuval, Rectangle hucre, string metin, EtiketTuru tur, float olcek)
    {
        (Color zemin, Color yazi) = Renkler(tur);
        using var font = new Font("Segoe UI Semibold", 8.75f);
        int genislik = (int)tuval.CalcTextSize(metin, font).Width + (int)(22 * olcek);
        int yukseklik = (int)(24 * olcek);
        int bosluk = (int)(4 * olcek);
        var etiket = new Rectangle(hucre.X + bosluk, hucre.Y + (hucre.Height - yukseklik) / 2,
                                   Math.Min(genislik, hucre.Width - 2 * bosluk), yukseklik);
        if (etiket.Width <= 0)
            return;

        tuval.FillRoundedRectangle(zemin, etiket, new CornerRadius(yukseklik / 2));
        using var ortala = new StringFormat(StringFormatFlags.NoWrap)
        {
            Alignment = StringAlignment.Center,
            LineAlignment = StringAlignment.Center,
            Trimming = StringTrimming.EllipsisCharacter
        };
        tuval.DrawString(metin, font, tuval.GetSolidBrush(yazi), etiket, ortala);
    }
}
