using System.Linq.Expressions;
using GlutenSizTakip.Entities.Abstract;

namespace GlutenSizTakip.DataAccess.Repositories;

/// <summary>
/// Tüm tablolar için ortak CRUD işlemlerini tanımlayan generic arayüz.
/// T yalnızca IEntity'yi uygulayan bir sınıf olabilir (where kısıtı).
/// Üst katman (Business) veritabanını değil, bu arayüzü tanır.
/// </summary>
public interface IRepository<T> where T : class, IEntity
{
    /// <summary>Kayıtları listeler. Filtre verilirse sadece uyanları getirir.</summary>
    List<T> Listele(Expression<Func<T, bool>>? filtre = null);

    /// <summary>Id'ye göre tek kayıt getirir; yoksa null döner.</summary>
    T? GetirId(int id);

    /// <summary>Koşula uyan en az bir kayıt var mı?</summary>
    bool VarMi(Expression<Func<T, bool>> kosul);

    T Ekle(T kayit);
    void Guncelle(T kayit);
    void Sil(int id);
}
