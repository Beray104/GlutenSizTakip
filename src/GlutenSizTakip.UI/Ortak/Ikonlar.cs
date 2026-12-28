using DevExpress.Images;
using DevExpress.Utils.Svg;

namespace GlutenSizTakip.UI.Ortak;

/// <summary>
/// DevExpress'in hazır SVG ikon kütüphanesinden kullandığımız ikonlar.
/// Hepsi tek yerde olduğu için ikon değiştirmek kolay.
/// </summary>
public static class Ikonlar
{
    public const string Ekle = "svgimages/icon%20builder/actions_add.svg";
    public const string Duzenle = "svgimages/icon%20builder/actions_edit.svg";
    public const string Sil = "svgimages/icon%20builder/actions_delete.svg";
    public const string Geri = "svgimages/icon%20builder/actions_arrow3left.svg";
    public const string Yenile = "svgimages/icon%20builder/actions_refresh.svg";
    public const string Ogun = "svgimages/icon%20builder/travel_restaurant.svg";
    public const string Semptom = "svgimages/outlook%20inspired/doctor.svg";
    public const string Tahlil = "svgimages/dashboards/chartline.svg";
    public const string AnaSayfa = "svgimages/business%20objects/bo_dashboard.svg";
    public const string Takviye = "svgimages/outlook%20inspired/tasklist.svg";
    public const string Restoran = "svgimages/icon%20builder/travel_mappointer.svg";
    public const string Makale = "svgimages/icon%20builder/actions_book.svg";
    public const string Rapor = "svgimages/diagramicons/showprintpreview.svg";
    public const string Pdf = "svgimages/export/exporttopdf.svg";
    public const string Asistan = "svgimages/xaf/action_ai.svg";
    public const string Gonder = "svgimages/icon%20builder/actions_send.svg";
    public const string Barkod = "svgimages/icon%20builder/shopping_barcode.svg";
    public const string Takvim = "svgimages/scheduling/calendar.svg";
    public const string Excel = "svgimages/export/exporttoxlsx.svg";
    public const string Kart = "svgimages/business%20objects/bo_contact.svg";
    public const string Analiz = "svgimages/icon%20builder/actions_zoom.svg";
    public const string Resim = "svgimages/icon%20builder/actions_image.svg";
    public const string Yazdir = "svgimages/print/print.svg";
    public const string Uyari = "svgimages/status/warning.svg";

    /// <summary>İkonu yükler; bulunamazsa null döner (düğme ikonsuz görünür, uygulama çökmez).</summary>
    public static SvgImage? Getir(string yol)
    {
        try { return ImageResourceCache.Default.GetSvgImage(yol); }
        catch { return null; }
    }
}
