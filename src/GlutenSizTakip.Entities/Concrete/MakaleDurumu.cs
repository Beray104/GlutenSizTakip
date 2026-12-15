using GlutenSizTakip.Entities.Abstract;
using GlutenSizTakip.Entities.Exceptions;

namespace GlutenSizTakip.Entities.Concrete;

/// <summary>
/// Kullanıcının bir makaleyle ilgili durumu: okundu mu, favori mi?
/// Makale metinleri uygulamanın içindedir (makaleler.json); veritabanında sadece kullanıcıya ait bilgi tutulur.
/// </summary>
public class MakaleDurumu : IEntity
{
    public const int KodUzunlugu = 60;

    private string _makaleKodu = string.Empty;

    public int Id { get; set; }

    /// <summary>makaleler.json içindeki değişmeyen kod (ör. "capraz-bulas").</summary>
    public string MakaleKodu
    {
        get => _makaleKodu;
        set
        {
            string kod = value?.Trim() ?? string.Empty;
            if (kod.Length is 0 or > KodUzunlugu)
                throw new DogrulamaHatasi(nameof(MakaleKodu), $"Makale kodu 1 ile {KodUzunlugu} karakter arasında olmalıdır.");
            _makaleKodu = kod;
        }
    }

    public bool Favori { get; set; }

    /// <summary>Okundu olarak işaretlendiği an; okunmadıysa null.</summary>
    public DateTime? OkunmaTarihi { get; set; }
}
