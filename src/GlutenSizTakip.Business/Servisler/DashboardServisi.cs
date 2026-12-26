using GlutenSizTakip.Entities.Concrete;
using GlutenSizTakip.Entities.Enums;

namespace GlutenSizTakip.Business.Servisler;

/// <summary>Bir günün semptom ve kaza bilgisi (grafik için).</summary>
public record GunlukDurum(DateTime Gun, int SemptomSayisi, int ToplamSiddet, bool GlutenKazasi)
{
    /// <summary>O günkü semptomların ortalama şiddeti; semptom yoksa 0.</summary>
    public double OrtalamaSiddet => SemptomSayisi == 0 ? 0 : Math.Round((double)ToplamSiddet / SemptomSayisi, 1);
}

/// <summary>Ana sayfada gösterilen özet bilgilerin tamamı.</summary>
public record DashboardOzeti(
    int KazasizGunSerisi,
    SemptomHaftasi BuHafta,
    SemptomHaftasi GecenHafta,
    int BuAyKazaSayisi,
    List<TahlilKaydi> NormalDisiTahliller,
    int UrunSayisi,
    int GlutensizUrunSayisi,
    GunlukDurumListesi SonGunler,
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

        GunlukDurumListesi gunler = GunlukDurumlar(grafikBasi, bugun, semptomlar, ogunler);

        List<Urun> urunler = _urunler.Listele();

        return new DashboardOzeti(
            KazasizGunSerisi: _ogunler.KazasizGunSerisi(),
            BuHafta: HaftaOzeti(gunler, bugun),                  // bugün dahil son 7 gün
            GecenHafta: HaftaOzeti(gunler, bugun.AddDays(-7)),   // ondan önceki 7 gün
            BuAyKazaSayisi: ogunler.Count(o => o.GlutenKazasi),
            NormalDisiTahliller: _tahliller.NormalDisiSonSonuclar(),
            UrunSayisi: urunler.Count,
            GlutensizUrunSayisi: urunler.Count(u => u.GlutenDurumu == GlutenDurumu.Glutensiz),
            SonGunler: gunler,
            EnSikSemptomlar: _semptomlar.EnSikSemptomlar(grafikBasi, bugun).Take(6).ToList(),
            AktifTakviyeler: _takviyeler.DurumlariGetir().Where(d => d.Takviye.Aktif).ToList(),
            SonrakiRandevu: _randevular.SonrakiRandevu());
    }

    /// <summary>Verilen günde biten 7 günün semptom özeti.</summary>
    private static SemptomHaftasi HaftaOzeti(GunlukDurumListesi gunler, DateTime sonGun)
    {
        var hafta = new SemptomHaftasi();
        for (int i = 0; i < 7; i++)
            hafta += gunler[sonGun.AddDays(-i)];
        return hafta;
    }

    /// <summary>Aralıktaki her gün için (kayıt olmayan günler dahil) semptom ve kaza bilgisi.</summary>
    private static GunlukDurumListesi GunlukDurumlar(DateTime bas, DateTime bitis,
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
                gununSemptomlari?.Sum(s => s.Siddet) ?? 0,
                kazaGunleri.Contains(gun)));
        }
        return new GunlukDurumListesi(sonuc);
    }
}
