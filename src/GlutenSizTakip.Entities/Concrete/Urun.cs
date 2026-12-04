using GlutenSizTakip.Entities.Abstract;
using GlutenSizTakip.Entities.Enums;
using GlutenSizTakip.Entities.Exceptions;

namespace GlutenSizTakip.Entities.Concrete;

/// <summary>
/// Barkodla sorgulanabilen bir gıda ürünü.
/// Tarihli bir sağlık kaydı olmadığı için KayitBase'den değil,
/// sadece IEntity arayüzünden türer.
/// </summary>
public class Urun : IEntity
{
    private string _barkod = string.Empty;
    private string _ad = string.Empty;

    public int Id { get; set; }

    /// <summary>8–14 haneli, sadece rakamlardan oluşan barkod (EAN-8, EAN-13, UPC...).</summary>
    public string Barkod
    {
        get => _barkod;
        set
        {
            string temiz = value?.Trim() ?? string.Empty;
            if (temiz.Length < 8 || temiz.Length > 14 || !temiz.All(char.IsDigit))
                throw new DogrulamaHatasi(nameof(Barkod), "Barkod 8–14 haneli ve sadece rakamlardan oluşmalıdır.");
            _barkod = temiz;
        }
    }

    public string Ad
    {
        get => _ad;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new DogrulamaHatasi(nameof(Ad), "Ürün adı boş bırakılamaz.");
            _ad = value.Trim();
        }
    }

    public string? Marka { get; set; }

    public GlutenDurumu GlutenDurumu { get; set; } = GlutenDurumu.Bilinmiyor;

    /// <summary>Etiketteki içindekiler listesi.</summary>
    public string? Icindekiler { get; set; }

    /// <summary>Bilginin nereden geldiği (elle giriş, Open Food Facts, yapay zekâ).</summary>
    public UrunKaynagi Kaynak { get; set; } = UrunKaynagi.Manuel;

    public DateTime EklenmeTarihi { get; set; } = DateTime.Now;

    /// <summary>Hiç atanmamış zorunlu alanları (barkod, ad) kaydetmeden önce yakalar.</summary>
    public void ZorunluAlanlariKontrolEt()
    {
        if (string.IsNullOrEmpty(Barkod))
            throw new DogrulamaHatasi(nameof(Barkod), "Barkod girilmelidir.");
        if (string.IsNullOrEmpty(Ad))
            throw new DogrulamaHatasi(nameof(Ad), "Ürün adı girilmelidir.");
    }

    public override string ToString() =>
        string.IsNullOrWhiteSpace(Marka) ? $"{Ad} – {GlutenDurumu.Metin()}" : $"{Marka} {Ad} – {GlutenDurumu.Metin()}";
}
