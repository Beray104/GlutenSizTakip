using System.Linq.Expressions;
using GlutenSizTakip.DataAccess.Context;
using GlutenSizTakip.Entities.Abstract;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace GlutenSizTakip.DataAccess.Repositories;

/// <summary>
/// IRepository&lt;T&gt; arayüzünün EF Core ile yazılmış genel uygulaması.
/// Tek bir sınıf, Urun, OgunKaydi, SemptomKaydi... hepsi için çalışır.
///
/// Her işlem kendi kısa ömürlü DbContext'ini açar ve kapatır (using).
/// Masaüstü uygulamalarında bağlantıların açık kalmasını önlemenin güvenli yolu budur.
///
/// Metotlar virtual: özel bir tablo farklı davranış isterse (ör. ilişkili verileri de
/// getirmek) alt sınıfta override edebilir.
/// </summary>
public class Repository<T> : IRepository<T> where T : class, IEntity
{
    /// <summary>Yeni bir veritabanı bağlantısı (context) oluşturur.</summary>
    protected virtual GlutenSizContext ContextOlustur() => new();

    /// <summary>
    /// Okuma işlemlerinin başladığı temel sorgu. Alt sınıflar override ederek
    /// ilişkili tabloları da (Include) getirebilir. Bkz. SemptomRepository.
    /// </summary>
    protected virtual IQueryable<T> Sorgu(GlutenSizContext db) => db.Set<T>().AsNoTracking();

    public virtual List<T> Listele(Expression<Func<T, bool>>? filtre = null)
    {
        return Calistir(db =>
        {
            IQueryable<T> sorgu = Sorgu(db);
            if (filtre != null)
                sorgu = sorgu.Where(filtre);
            return sorgu.ToList();
        });
    }

    public virtual T? GetirId(int id) =>
        Calistir(db => Sorgu(db).FirstOrDefault(k => k.Id == id));

    public virtual bool VarMi(Expression<Func<T, bool>> kosul) =>
        Calistir(db => db.Set<T>().Any(kosul));

    public virtual T Ekle(T kayit)
    {
        return Calistir(db =>
        {
            db.Set<T>().Add(kayit);
            db.SaveChanges();
            return kayit;   // Id artık veritabanının verdiği değerle dolu
        });
    }

    public virtual void Guncelle(T kayit)
    {
        Calistir(db =>
        {
            db.Set<T>().Update(kayit);
            return db.SaveChanges();
        });
    }

    public virtual void Sil(int id)
    {
        Calistir(db =>
        {
            T? kayit = db.Set<T>().Find(id);
            if (kayit == null)
                throw new VeriErisimHatasi($"Silinecek kayıt bulunamadı (Id: {id}).");
            db.Set<T>().Remove(kayit);
            return db.SaveChanges();
        });
    }

    /// <summary>
    /// Bir veritabanı işlemini çalıştırır; teknik hataları kullanıcıya
    /// gösterilebilecek anlaşılır bir VeriErisimHatasi'na çevirir.
    /// </summary>
    protected TSonuc Calistir<TSonuc>(Func<GlutenSizContext, TSonuc> islem)
    {
        try
        {
            using GlutenSizContext db = ContextOlustur();
            return islem(db);
        }
        catch (DbUpdateException ex)
        {
            throw new VeriErisimHatasi("Kayıt veritabanına yazılamadı. Girilen bilgileri kontrol edin.", ex);
        }
        catch (SqlException ex)
        {
            throw new VeriErisimHatasi("Veritabanına bağlanılamadı. SQL Server LocalDB'nin kurulu olduğundan emin olun.", ex);
        }
    }
}
