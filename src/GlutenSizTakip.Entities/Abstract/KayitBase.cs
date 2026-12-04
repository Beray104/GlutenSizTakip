using GlutenSizTakip.Entities.Exceptions;

namespace GlutenSizTakip.Entities.Abstract;

/// <summary>
/// Tarihi olan tüm sağlık kayıtlarının (öğün, semptom, tahlil...) ortak atası.
/// abstract olduğu için tek başına nesnesi oluşturulamaz; sadece kalıtım için vardır.
/// </summary>
public abstract class KayitBase : IEntity
{
    private DateTime _tarih = DateTime.Now;
    private string? _kullaniciNotu;

    public int Id { get; set; }

    /// <summary>Kaydın tarihi. Gelecekteki bir tarih girilemez.</summary>
    public DateTime Tarih
    {
        get => _tarih;
        set
        {
            if (value.Date > DateTime.Today)
                throw new DogrulamaHatasi(nameof(Tarih), "Kayıt tarihi gelecekte olamaz.");
            _tarih = value;
        }
    }

    /// <summary>İsteğe bağlı kısa not (en fazla 500 karakter).</summary>
    public string? KullaniciNotu
    {
        get => _kullaniciNotu;
        set
        {
            if (value is { Length: > 500 })
                throw new DogrulamaHatasi(nameof(KullaniciNotu), "Not en fazla 500 karakter olabilir.");
            _kullaniciNotu = string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }
    }

    /// <summary>
    /// Dashboard'da gösterilecek kısa özet. Her alt sınıf kendi özetini
    /// farklı şekilde üretir (çok biçimlilik).
    /// </summary>
    public abstract string OzetGetir();

    /// <summary>
    /// Property'ler sadece değer atanınca kontrol edilir; hiç atanmamış zorunlu alanı
    /// yakalamak için kaydetmeden önce bu metot çağrılır. Alt sınıflar kendi
    /// zorunlu alanlarını eklemek için override eder.
    /// </summary>
    public virtual void ZorunluAlanlariKontrolEt()
    {
        if (Tarih == default)
            throw new DogrulamaHatasi(nameof(Tarih), "Kayıt tarihi girilmelidir.");
    }

    public override string ToString() => $"{Tarih:dd.MM.yyyy HH:mm} - {OzetGetir()}";
}
