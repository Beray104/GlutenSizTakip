using GlutenSizTakip.Entities.Abstract;
using GlutenSizTakip.Entities.Exceptions;

namespace GlutenSizTakip.Entities.Concrete;

/// <summary>
/// Uygulamanın kullanıcısı. Şifrenin kendisi hiçbir zaman saklanmaz;
/// yalnızca geri çevrilemeyen özeti (hash) ve bu özete katılan rastgele tuz (salt) tutulur.
/// </summary>
public class Kullanici : IEntity
{
    public const int AdUzunlugu = 50;

    private string _ad = string.Empty;

    public int Id { get; set; }

    /// <summary>Giriş ekranında yazılan ve karşılama metninde görünen ad.</summary>
    public string Ad
    {
        get => _ad;
        set
        {
            string ad = value?.Trim() ?? string.Empty;
            if (ad.Length is 0 or > AdUzunlugu)
                throw new DogrulamaHatasi(nameof(Ad), $"Kullanıcı adı 1 ile {AdUzunlugu} karakter arasında olmalıdır.");
            _ad = ad;
        }
    }

    public byte[] SifreOzeti { get; set; } = [];

    public byte[] SifreTuzu { get; set; } = [];

    public DateTime KayitTarihi { get; set; } = DateTime.Now;
}
