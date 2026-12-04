using GlutenSizTakip.DataAccess.Repositories;
using GlutenSizTakip.Entities.Concrete;

namespace GlutenSizTakip.Business.Servisler;

public class OgunServisi : KayitServisiBase<OgunKaydi>
{
    public OgunServisi() : this(new Repository<OgunKaydi>()) { }

    public OgunServisi(IRepository<OgunKaydi> repo) : base(repo) { }

    /// <summary>İki tarih arasında kaç kez yanlışlıkla gluten alındığı.</summary>
    public int KazaSayisi(DateTime baslangic, DateTime bitis) =>
        Listele(baslangic, bitis).Count(o => o.GlutenKazasi);

    /// <summary>
    /// Son gluten kazasından bu yana geçen gün sayısı ("kazasız gün serisi").
    /// Hiç kaza yoksa ilk öğün kaydından bu yana geçen gün sayılır.
    /// Hiç öğün kaydı yoksa 0 döner.
    /// </summary>
    public int KazasizGunSerisi()
    {
        List<OgunKaydi> kazalar = Repo.Listele(o => o.GlutenKazasi);
        if (kazalar.Count > 0)
            return (DateTime.Today - kazalar.Max(o => o.Tarih).Date).Days;

        List<OgunKaydi> tumOgunler = Repo.Listele();
        if (tumOgunler.Count == 0)
            return 0;

        return (DateTime.Today - tumOgunler.Min(o => o.Tarih).Date).Days;
    }
}
