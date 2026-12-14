namespace GlutenSizTakip.Entities.Enums;

/// <summary>
/// Enum değerlerini ekranda gösterilecek Türkçe metne çevirir.
/// Örnek: SemptomTipi.KarinAgrisi.Metin() → "Karın ağrısı"
/// </summary>
public static class EnumMetinleri
{
    public static string Metin(this GlutenDurumu durum) => durum switch
    {
        GlutenDurumu.Glutensiz => "Glutensiz",
        GlutenDurumu.Riskli => "Riskli",
        GlutenDurumu.GlutenIcerir => "Gluten içerir",
        _ => "Bilinmiyor"
    };

    public static string Metin(this OgunTipi tip) => tip switch
    {
        OgunTipi.Kahvalti => "Kahvaltı",
        OgunTipi.OgleYemegi => "Öğle yemeği",
        OgunTipi.AksamYemegi => "Akşam yemeği",
        _ => "Ara öğün"
    };

    public static string Metin(this SemptomTipi tip) => tip switch
    {
        SemptomTipi.Siskinlik => "Şişkinlik",
        SemptomTipi.KarinAgrisi => "Karın ağrısı",
        SemptomTipi.Ishal => "İshal",
        SemptomTipi.Kabizlik => "Kabızlık",
        SemptomTipi.Yorgunluk => "Yorgunluk",
        SemptomTipi.BasAgrisi => "Baş ağrısı",
        SemptomTipi.Bulanti => "Bulantı",
        SemptomTipi.CiltDokuntusu => "Cilt döküntüsü",
        _ => "Diğer"
    };

    public static string Metin(this UrunKaynagi kaynak) => kaynak switch
    {
        UrunKaynagi.OpenFoodFacts => "Open Food Facts",
        UrunKaynagi.YapayZeka => "Yapay zekâ",
        _ => "Elle girildi"
    };

    public static string Metin(this TahlilSonucDurumu durum) => durum switch
    {
        TahlilSonucDurumu.Dusuk => "Düşük",
        TahlilSonucDurumu.Yuksek => "Yüksek",
        _ => "Normal"
    };

    public static string Metin(this RandevuTuru tur) => tur switch
    {
        RandevuTuru.DoktorKontrolu => "Doktor kontrolü",
        RandevuTuru.Tahlil => "Tahlil",
        RandevuTuru.Diyetisyen => "Diyetisyen",
        RandevuTuru.Endoskopi => "Endoskopi / biyopsi",
        _ => "Diğer"
    };

    public static string Metin(this KontrolDurumu durum) => durum switch
    {
        KontrolDurumu.Evet => "Evet",
        KontrolDurumu.Hayir => "Hayır",
        _ => "Bilinmiyor"
    };

    public static string Metin(this BulasRiski risk) => risk switch
    {
        BulasRiski.Dusuk => "Düşük risk",
        BulasRiski.Orta => "Orta risk",
        BulasRiski.Yuksek => "Yüksek risk",
        _ => "Bilinmiyor"
    };
}
