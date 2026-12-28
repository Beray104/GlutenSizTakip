using System.Globalization;
using System.Text.RegularExpressions;
using GlutenSizTakip.Entities.Concrete;

namespace GlutenSizTakip.Business.Servisler;

/// <summary>Bir yiyeceğin semptomlarla ilişkisinin ne kadar belirgin olduğu; büyük değer listede üstte durur.</summary>
public enum SupheDuzeyi
{
    IliskiYok,
    AzVeri,
    Izlenmeli,
    Supheli
}

/// <summary>Bir yiyeceğin analiz sonucu.</summary>
/// <param name="YenmeSayisi">Seçilen aralıkta kaç öğünde geçtiği.</param>
/// <param name="SemptomluSayisi">Bu öğünlerin kaçından sonra 48 saat içinde semptom başladığı.</param>
/// <param name="BaglananSayisi">Kullanıcının bu öğünlerden kaçını bir semptomla kendisinin ilişkilendirdiği.</param>
public record SupheliYiyecek(string Ad, int YenmeSayisi, int SemptomluSayisi, int BaglananSayisi, SupheDuzeyi Duzey, string Neden)
{
    public int Oran => (int)Math.Round(100.0 * SemptomluSayisi / YenmeSayisi);
}

/// <summary>
/// Semptomlardan önce sık yenen yiyecekleri bulur. Yapay zekâ kullanmaz; sayarak karşılaştırır:
/// bir yiyecekten sonra semptom görülme oranı, bütün öğünlerin ortalama oranıyla karşılaştırılır.
/// Sonuç kanıt değildir, yalnızca nelere dikkat edilebileceğini gösterir.
/// </summary>
public static class SupheliYiyecekAnalizi
{
    /// <summary>Öğünden sonra bu kadar saat içinde başlayan semptom, o öğünle birlikte sayılır.</summary>
    public const int PencereSaat = 48;

    /// <summary>Oranın anlamlı sayılması için yiyeceğin en az bu kadar yenmiş olması gerekir.</summary>
    private const int EnAzYenme = 5;

    private static readonly CultureInfo Turkce = new("tr-TR");
    private static readonly Regex Ayirici = new(@"[,;+/\n]|\s+ve\s+|\s+ile\s+", RegexOptions.Compiled);
    private static readonly Regex ParantezliNot = new(@"\([^)]*\)", RegexOptions.Compiled);
    private static readonly Regex Yer = new(@"^((restoranda|lokantada|kafede|dışarıda|evde|okulda|iş yerinde|misafirlikte|arkadaşlarla|ikram edilen)\s+)+", RegexOptions.Compiled);
    private static readonly Regex Miktar = new(@"^[\d½¼.,]+\s*((adet|dilim|bardak|kase|tabak|porsiyon|kaşık|avuç|gr|ml)\s+)?", RegexOptions.Compiled);

    public static List<SupheliYiyecek> Hesapla(IReadOnlyCollection<OgunKaydi> ogunler, IReadOnlyCollection<SemptomKaydi> semptomlar)
    {
        if (ogunler.Count == 0)
            return [];

        HashSet<int> semptomluOgunler = ogunler.Where(o => semptomlar.Any(s => PencereIcinde(o, s))).Select(o => o.Id).ToHashSet();
        HashSet<int> baglananOgunler = semptomlar.Where(s => s.OgunId != null).Select(s => s.OgunId!.Value).ToHashSet();
        double genelOran = (double)semptomluOgunler.Count / ogunler.Count;

        return ogunler
            .SelectMany(o => Yiyecekler(o.Aciklama).Select(ad => (Ad: ad, o.Id)))
            .GroupBy(x => x.Ad)
            .Select(g => Degerlendir(g.Key, g.Count(),
                                     g.Count(x => semptomluOgunler.Contains(x.Id)),
                                     g.Count(x => baglananOgunler.Contains(x.Id)), genelOran))
            .OrderByDescending(y => y.Duzey)
            .ThenByDescending(y => y.BaglananSayisi)
            .ThenByDescending(y => y.Oran)
            .ThenByDescending(y => y.YenmeSayisi)
            .ToList();
    }

    private static bool PencereIcinde(OgunKaydi ogun, SemptomKaydi semptom) =>
        semptom.Tarih >= ogun.Tarih && semptom.Tarih <= ogun.Tarih.AddHours(PencereSaat);

    private static SupheliYiyecek Degerlendir(string ad, int yenme, int semptomlu, int baglanan, double genelOran)
    {
        double oran = (double)semptomlu / yenme;
        bool yeterliVeri = yenme >= EnAzYenme;

        (SupheDuzeyi duzey, string neden) = (yenme, baglanan) switch
        {
            (_, >= 2) => (SupheDuzeyi.Supheli, $"{baglanan} kez semptomla ilişkilendirdiniz"),
            _ when yeterliVeri && oran >= 0.6 && oran >= 2 * genelOran => (SupheDuzeyi.Supheli, "Ardından semptom görülme oranı ortalamanızın en az 2 katı"),
            (_, 1) => (SupheDuzeyi.Izlenmeli, "1 kez semptomla ilişkilendirdiniz"),
            _ when yeterliVeri && semptomlu >= 2 && oran >= 1.5 * genelOran => (SupheDuzeyi.Izlenmeli, "Ardından semptom görülme oranı ortalamanızın üstünde"),
            _ when !yeterliVeri => (SupheDuzeyi.AzVeri, $"Karar vermek için en az {EnAzYenme} öğün gerekir"),
            _ => (SupheDuzeyi.IliskiYok, "Belirgin bir ilişki görünmüyor")
        };
        return new SupheliYiyecek(char.ToUpper(ad[0], Turkce) + ad[1..], yenme, semptomlu, baglanan, duzey, neden);
    }

    /// <summary>
    /// Öğün açıklamasını yiyeceklere ayırır: "Evde 2 dilim ekmek, peynir ve domates (tuzsuz)" → ekmek, peynir, domates.
    /// Aynı öğündeki tekrarlar bir kez sayılır.
    /// </summary>
    public static IEnumerable<string> Yiyecekler(string aciklama) =>
        Ayirici.Split(ParantezliNot.Replace(aciklama.ToLower(Turkce), " "))
               .Select(p => Miktar.Replace(Yer.Replace(p.Trim(' ', '.', '!'), ""), "").Trim())
               .Where(p => p.Length >= 2)
               .Distinct();
}

/// <summary>Seçilen tarih aralığının kayıtlarını toplayıp analizi çalıştırır.</summary>
public class SupheliYiyecekServisi
{
    private readonly OgunServisi _ogunler;
    private readonly SemptomServisi _semptomlar;

    public SupheliYiyecekServisi() : this(new OgunServisi(), new SemptomServisi()) { }

    public SupheliYiyecekServisi(OgunServisi ogunler, SemptomServisi semptomlar)
    {
        _ogunler = ogunler;
        _semptomlar = semptomlar;
    }

    public List<SupheliYiyecek> Analiz(DateTime baslangic, DateTime bitis) =>
        SupheliYiyecekAnalizi.Hesapla(
            _ogunler.Listele(baslangic, bitis),
            _semptomlar.Listele(baslangic, bitis.AddHours(SupheliYiyecekAnalizi.PencereSaat)));   // son günün semptomları sonraya sarkabilir
}
