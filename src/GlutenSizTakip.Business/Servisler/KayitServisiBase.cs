using GlutenSizTakip.DataAccess.Repositories;
using GlutenSizTakip.Entities.Abstract;
using GlutenSizTakip.Entities.Exceptions;

namespace GlutenSizTakip.Business.Servisler;

/// <summary>
/// Tarihli sağlık kayıtları (öğün, semptom, tahlil) için ortak iş mantığı.
///
/// - Generic: T, KayitBase'den türeyen herhangi bir sınıf olabilir.
/// - Abstract: tek başına kullanılmaz; OgunServisi, SemptomServisi gibi sınıflar bundan türer.
/// - Repository'yi doğrudan oluşturmaz, IRepository&lt;T&gt; arayüzü olarak alır.
///   Böylece servis, verinin nereden geldiğini bilmek zorunda kalmaz.
///
/// Arayüz (formlar) veritabanına asla doğrudan erişmez; her işlem bu servislerden geçer.
/// </summary>
public abstract class KayitServisiBase<T> where T : KayitBase
{
    protected readonly IRepository<T> Repo;

    protected KayitServisiBase(IRepository<T> repo)
    {
        Repo = repo;
    }

    /// <summary>Tüm kayıtları yeniden eskiye sıralı getirir.</summary>
    public List<T> Listele() =>
        Repo.Listele().OrderByDescending(k => k.Tarih).ToList();

    /// <summary>İki tarih arasındaki (iki gün de dahil) kayıtları yeniden eskiye sıralı getirir.</summary>
    public List<T> Listele(DateTime baslangic, DateTime bitis)
    {
        if (baslangic.Date > bitis.Date)
            throw new DogrulamaHatasi("Tarih", "Başlangıç tarihi bitiş tarihinden sonra olamaz.");

        DateTime bas = baslangic.Date;
        DateTime son = bitis.Date.AddDays(1);   // bitiş gününün tamamı dahil olsun
        return Repo.Listele(k => k.Tarih >= bas && k.Tarih < son)
                   .OrderByDescending(k => k.Tarih)
                   .ToList();
    }

    /// <summary>Son N günün kayıtları (bugün dahil).</summary>
    public List<T> SonGunler(int gunSayisi) =>
        Listele(DateTime.Today.AddDays(-(gunSayisi - 1)), DateTime.Today);

    public T? GetirId(int id) => Repo.GetirId(id);

    public T Ekle(T kayit)
    {
        ArgumentNullException.ThrowIfNull(kayit);
        kayit.ZorunluAlanlariKontrolEt();
        Dogrula(kayit);
        KaydetmeyeHazirla(kayit);
        return Repo.Ekle(kayit);
    }

    public void Guncelle(T kayit)
    {
        ArgumentNullException.ThrowIfNull(kayit);
        if (kayit.Id <= 0)
            throw new DogrulamaHatasi("Id", "Güncellenecek kayıt seçilmedi.");
        kayit.ZorunluAlanlariKontrolEt();
        Dogrula(kayit);
        KaydetmeyeHazirla(kayit);
        Repo.Guncelle(kayit);
    }

    public void Sil(int id) => Repo.Sil(id);

    /// <summary>
    /// Kaydetmeden önce yapılacak, sınıfa özel kontroller.
    /// Varsayılan olarak bir şey yapmaz; alt sınıflar override eder.
    /// (Basit kurallar zaten Entity'lerin property'lerinde kontrol ediliyor;
    /// burada başka tablolara bakmayı gerektiren kurallar yazılır.)
    /// </summary>
    protected virtual void Dogrula(T kayit)
    {
    }

    /// <summary>Kaydetmeden hemen önce nesneyi veritabanına uygun hale getirir.</summary>
    protected virtual void KaydetmeyeHazirla(T kayit)
    {
    }
}
