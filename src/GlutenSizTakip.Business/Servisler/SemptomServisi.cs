using GlutenSizTakip.DataAccess.Repositories;
using GlutenSizTakip.Entities.Concrete;
using GlutenSizTakip.Entities.Enums;
using GlutenSizTakip.Entities.Exceptions;

namespace GlutenSizTakip.Business.Servisler;

public class SemptomServisi : KayitServisiBase<SemptomKaydi>
{
    private readonly IRepository<OgunKaydi> _ogunRepo;

    public SemptomServisi() : this(new SemptomRepository(), new Repository<OgunKaydi>()) { }

    public SemptomServisi(IRepository<SemptomKaydi> repo, IRepository<OgunKaydi> ogunRepo) : base(repo)
    {
        _ogunRepo = ogunRepo;
    }

    /// <summary>
    /// Semptom bir öğünle ilişkilendirildiyse: öğün gerçekten var olmalı ve
    /// semptom, öğünden önce yaşanmış olamaz.
    /// </summary>
    protected override void Dogrula(SemptomKaydi kayit)
    {
        if (kayit.OgunId is not int ogunId)
            return;

        OgunKaydi? ogun = _ogunRepo.GetirId(ogunId);
        if (ogun == null)
            throw new DogrulamaHatasi(nameof(kayit.OgunId), "Seçilen öğün bulunamadı. Listeyi yenileyip tekrar deneyin.");

        if (kayit.Tarih < ogun.Tarih)
            throw new DogrulamaHatasi(nameof(kayit.Tarih), "Semptom, ilişkilendirildiği öğünden önce yaşanmış olamaz.");
    }

    /// <summary>
    /// Sadece OgunId kaydedilir. Ogun nesnesi dolu kalırsa EF Core onu
    /// yeni bir öğünmüş gibi tekrar eklemeye çalışabilir.
    /// </summary>
    protected override void KaydetmeyeHazirla(SemptomKaydi kayit)
    {
        kayit.Ogun = null;
    }

    /// <summary>Her gün için ortalama semptom şiddeti (grafik için). Tarihe göre sıralı.</summary>
    public SortedDictionary<DateTime, double> GunlukOrtalamaSiddet(DateTime baslangic, DateTime bitis)
    {
        var sonuc = new SortedDictionary<DateTime, double>();
        foreach (var gun in Listele(baslangic, bitis).GroupBy(s => s.Tarih.Date))
            sonuc[gun.Key] = Math.Round(gun.Average(s => s.Siddet), 1);
        return sonuc;
    }

    /// <summary>Hangi semptomun kaç kez yaşandığı, en sıktan en aza.</summary>
    public List<KeyValuePair<SemptomTipi, int>> EnSikSemptomlar(DateTime baslangic, DateTime bitis)
    {
        var sayac = new Dictionary<SemptomTipi, int>();
        foreach (SemptomKaydi s in Listele(baslangic, bitis))
            sayac[s.SemptomTipi] = sayac.GetValueOrDefault(s.SemptomTipi) + 1;

        return sayac.OrderByDescending(x => x.Value).ToList();
    }
}
