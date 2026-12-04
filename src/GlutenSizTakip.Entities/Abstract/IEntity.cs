namespace GlutenSizTakip.Entities.Abstract;

/// <summary>
/// Veritabanında saklanan her sınıfın uyguladığı arayüz.
/// İleride yazacağımız IRepository&lt;T&gt; yalnızca IEntity olan sınıflarla çalışacak.
/// </summary>
public interface IEntity
{
    int Id { get; set; }
}
