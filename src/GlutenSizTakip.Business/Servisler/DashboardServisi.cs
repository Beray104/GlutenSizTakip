using GlutenSizTakip.Entities.Concrete;
using GlutenSizTakip.Entities.Enums;

namespace GlutenSizTakip.Business.Servisler;

/// <summary>Bir günün semptom ve kaza bilgisi (grafik için).</summary>
/// <param name="OrtalamaSiddet">O günkü semptomların ortalama şiddeti; semptom yoksa 0.</param>
public record GunlukDurum(DateTime Gun, int SemptomSayisi, double OrtalamaSiddet, bool GlutenKazasi);

/// <summary>Ana sayfada gösterilen özet bilgilerin tamamı.</summary>
public record DashboardOzeti(
    int KazasizGunSerisi,
    int BuHaftaSemptomSayisi,
    double BuHaftaOrtalamaSiddet,
    int GecenHaftaSemptomSayisi,
    int BuAyKazaSayisi,
    List<TahlilKaydi> NormalDisiTahliller,
    int UrunSayisi,
    int GlutensizUrunSayisi,
    List<GunlukDurum> SonGunler,
    List<KeyValuePair<SemptomTipi, int>> EnSikSemptomlar,
    List<TakviyeDurumu> AktifTakviyeler,
    Randevu? SonrakiRandevu);

/// <summary>
/// Ana sayfa (dashboard) için diğer servislerden özet bilgileri toplar.
/// Kendi verisi yoktur; Öğün, Semptom, Tahlil ve Ürün servislerini birleştirir.
/// </summary>
public class DashboardServisi
{
    /// <summary>Grafikte gösterilecek gün sayısı.</summary>
    public const int GrafikGunSayisi = 30;

    private readonly OgunServisi _ogunler;
    private readonly SemptomServisi _semptomlar;
    private readonly TahlilServisi _tahliller;
    private readonly UrunServisi _urunler;
    private readonly TakviyeServisi _takviyeler;
    private readonly RandevuServisi _randevular;

    public DashboardServisi()
        : this(new OgunServisi(), new SemptomServisi(), new TahlilServisi(), new UrunServisi(),
               new TakviyeServisi(), new RandevuServisi()) { }

    public DashboardServisi(OgunServisi ogunler, SemptomServisi semptomlar, TahlilServisi tahliller,
                            UrunServisi urunler, TakviyeServisi takviyeler, RandevuServisi randevular)
    {
        _randevular = randevular;
        _takviyeler = takviyeler;
        _ogunler = ogunler;
        _semptomlar = semptomlar;
        _tahliller = tahliller;
        _urunler = urunler;
    }

    public DashboardOzeti OzetGetir()
    {
        DateTime bugun = DateTime.Today;
        DateTime grafikBasi = bugun.AddDays(-(GrafikGunSayisi - 1));

        // Son 30 günün kayıtları bir kez okunur, haftalık sayılar da bunlardan hesaplanır.
        List<SemptomKaydi> semptomlar = _semptomlar.Listele(grafikBasi, bugun);
        List<OgunKaydi> ogunler = _ogunler.Listele(grafikBasi, bugun);

        DateTime buHaftaBasi = bugun.AddDays(-6);      // bugün dahil son 7 gün
        DateTime gecenHaftaBasi = bugun.AddDays(-13);
        List<SemptomKaydi> buHafta = semptomlar.Where(s => s.Tarih.Date >= buHaftaBasi).ToList();
        int gecenHafta = semptomlar.Count(s => s.Tarih.Date >= gecenHaftaBasi && s.Tarih.Date < buHaftaBasi);

        List<Urun> urunler = _urunler.Listele();

        return new DashboardOzeti(
            KazasizGunSerisi: _ogunler.KazasizGunSerisi(),
            BuHaftaSemptomSayisi: buHafta.Count,
            BuHaftaOrtalamaSiddet: buHafta.Count == 0 ? 0 : Math.Round(buHafta.Average(s => s.Siddet), 1),
            GecenHaftaSemptomSayisi: gecenHafta,
            BuAyKazaSayisi: ogunler.Count(o => o.GlutenKazasi),
            NormalDisiTahliller: _tahliller.NormalDisiSonSonuclar(),
            UrunSayisi: urunler.Count,
            GlutensizUrunSayisi: urunler.Count(u => u.GlutenDurumu == GlutenDurumu.Glutensiz),
            SonGunler: GunlukDurumlar(grafikBasi, bugun, semptomlar, ogunler),
            EnSikSemptomlar: _semptomlar.EnSikSemptomlar(grafikBasi, bugun).Take(6).ToList(),
            AktifTakviyeler: _takviyeler.DurumlariGetir().Where(d => d.Takviye.Aktif).ToList(),
            SonrakiRandevu: _randevular.SonrakiRandevu());
    }

    /// <summary>Aralıktaki her gün için (kayıt olmayan günler dahil) semptom ve kaza bilgisi.</summary>
    private static List<GunlukDurum> GunlukDurumlar(DateTime bas, DateTime bitis,
                                                   List<SemptomKaydi> semptomlar, List<OgunKaydi> ogunler)
    {
        var gunlukSemptom = semptomlar.GroupBy(s => s.Tarih.Date).ToDictionary(g => g.Key, g => g.ToList());
        var kazaGunleri = ogunler.Where(o => o.GlutenKazasi).Select(o => o.Tarih.Date).ToHashSet();

        var sonuc = new List<GunlukDurum>();
        for (DateTime gun = bas.Date; gun <= bitis.Date; gun = gun.AddDays(1))
        {
            gunlukSemptom.TryGetValue(gun, out List<SemptomKaydi>? gununSemptomlari);
            sonuc.Add(new GunlukDurum(
                gun,
                gununSemptomlari?.Count ?? 0,
                gununSemptomlari == null ? 0 : Math.Round(gununSemptomlari.Average(s => s.Siddet), 1),
                kazaGunleri.Contains(gun)));
        }
        return sonuc;
    }
}
