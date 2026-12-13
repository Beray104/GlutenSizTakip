using GlutenSizTakip.DataAccess.Repositories;
using GlutenSizTakip.Entities.Concrete;
using GlutenSizTakip.Entities.Exceptions;

namespace GlutenSizTakip.Business.Servisler;

/// <summary>
/// Kontrol takvimi: doktor, tahlil, diyetisyen randevuları.
/// Takvimde sürükleyerek taşıma / uzatma da bu servisten geçer, böylece kurallar her durumda uygulanır.
/// </summary>
public class RandevuServisi
{
    private readonly IRepository<Randevu> _repo;

    public RandevuServisi() : this(new Repository<Randevu>()) { }

    public RandevuServisi(IRepository<Randevu> repo)
    {
        _repo = repo;
    }

    public List<Randevu> Listele() => _repo.Listele().OrderBy(r => r.Baslangic).ToList();

    /// <summary>Verilen aralıkla kesişen randevular (takvimin görünen dönemi için).</summary>
    public List<Randevu> Listele(DateTime baslangic, DateTime bitis) =>
        _repo.Listele(r => r.Bitis > baslangic && r.Baslangic < bitis).OrderBy(r => r.Baslangic).ToList();

    public Randevu? GetirId(int id) => _repo.GetirId(id);

    /// <summary>Henüz bitmemiş, tamamlanmamış randevular; en yakın önce.</summary>
    public List<Randevu> Yaklasanlar(int adet = 5)
    {
        DateTime simdi = DateTime.Now;
        return _repo.Listele(r => r.Bitis >= simdi && !r.Tamamlandi)
                    .OrderBy(r => r.Baslangic)
                    .Take(adet)
                    .ToList();
    }

    public Randevu? SonrakiRandevu() => Yaklasanlar(1).FirstOrDefault();

    public Randevu Ekle(Randevu randevu)
    {
        Dogrula(randevu);
        return _repo.Ekle(randevu);
    }

    public void Guncelle(Randevu randevu)
    {
        if (randevu.Id <= 0)
            throw new DogrulamaHatasi("Id", "Güncellenecek randevu seçilmedi.");
        Dogrula(randevu);
        _repo.Guncelle(randevu);
    }

    /// <summary>Takvimde sürükleme / boyutlandırma sonrası yeni zamanı kaydeder.</summary>
    public void ZamaniDegistir(int id, DateTime baslangic, DateTime bitis)
    {
        Randevu randevu = _repo.GetirId(id)
            ?? throw new DogrulamaHatasi("Randevu", "Randevu bulunamadı. Takvimi yenileyip tekrar deneyin.");
        randevu.Baslangic = baslangic;
        randevu.Bitis = bitis;
        Guncelle(randevu);
    }

    public void TamamlandiOlarakIsaretle(int id, bool tamamlandi)
    {
        Randevu randevu = _repo.GetirId(id)
            ?? throw new DogrulamaHatasi("Randevu", "Randevu bulunamadı.");
        if (tamamlandi && randevu.Baslangic > DateTime.Now)
            throw new DogrulamaHatasi(nameof(Randevu.Tamamlandi), "Henüz zamanı gelmemiş bir randevu tamamlandı olarak işaretlenemez.");
        randevu.Tamamlandi = tamamlandi;
        _repo.Guncelle(randevu);
    }

    public void Sil(int id) => _repo.Sil(id);

    private static void Dogrula(Randevu randevu)
    {
        ArgumentNullException.ThrowIfNull(randevu);
        randevu.ZorunluAlanlariKontrolEt();
        if (randevu.Tamamlandi && randevu.Baslangic > DateTime.Now)
            throw new DogrulamaHatasi(nameof(Randevu.Tamamlandi), "Gelecekteki bir randevu tamamlandı olarak işaretlenemez.");
    }

    /// <summary>"bugün", "yarın", "5 gün sonra", "3 gün önce" gibi okunabilir metin.</summary>
    public static string GoreceliGun(DateTime tarih)
    {
        int fark = (tarih.Date - DateTime.Today).Days;
        return fark switch
        {
            0 => "bugün",
            1 => "yarın",
            -1 => "dün",
            > 1 => $"{fark} gün sonra",
            _ => $"{-fark} gün önce"
        };
    }
}
