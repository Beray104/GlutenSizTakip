namespace GlutenSizTakip.Business.Servisler;

/// <summary>
/// Bir haftanın semptom özeti. &gt; ve &lt; operatörleri aşırı yüklendiği için iki hafta
/// doğrudan karşılaştırılabilir: <c>buHafta &gt; gecenHafta</c>.
/// </summary>
public readonly record struct SemptomHaftasi(int Sayi, int ToplamSiddet)
{
    public double OrtalamaSiddet => Sayi == 0 ? 0 : Math.Round((double)ToplamSiddet / Sayi, 1);

    /// <summary>Soldaki haftada daha fazla semptom mu yaşandı?</summary>
    public static bool operator >(SemptomHaftasi a, SemptomHaftasi b) => a.Sayi > b.Sayi;

    /// <summary>C# bu ikisinin birlikte tanımlanmasını zorunlu tutar.</summary>
    public static bool operator <(SemptomHaftasi a, SemptomHaftasi b) => a.Sayi < b.Sayi;

    /// <summary>Haftaya bir günün semptomlarını ekler: <c>hafta += gun</c>.</summary>
    public static SemptomHaftasi operator +(SemptomHaftasi hafta, GunlukDurum gun) =>
        new(hafta.Sayi + gun.SemptomSayisi, hafta.ToplamSiddet + gun.ToplamSiddet);
}
