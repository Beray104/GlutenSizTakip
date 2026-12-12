using GlutenSizTakip.Entities.Abstract;
using GlutenSizTakip.Entities.Exceptions;

namespace GlutenSizTakip.Entities.Concrete;

/// <summary>
/// Düzenli kullanılan bir takviye / ilaç (ör. demir, B12, D vitamini).
/// Çölyakta emilim bozukluğu nedeniyle bu takviyeler sık reçete edilir.
/// Her gün alınıp alınmadığı <see cref="TakviyeAlimi"/> kayıtlarıyla izlenir (bire-çok ilişki).
/// </summary>
public class Takviye : IEntity, IRaporlanabilir
{
    public const int AdUzunlugu = 100;
    public const int DozUzunlugu = 50;

    private string _ad = string.Empty;
    private string? _doz;
    private string? _not;
    private TimeSpan? _saat;
    private DateTime _baslangic = DateTime.Today;

    public int Id { get; set; }

    public string Ad
    {
        get => _ad;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new DogrulamaHatasi(nameof(Ad), "Takviye adı boş bırakılamaz.");
            if (value.Trim().Length > AdUzunlugu)
                throw new DogrulamaHatasi(nameof(Ad), $"Takviye adı en fazla {AdUzunlugu} karakter olabilir.");
            _ad = value.Trim();
        }
    }

    /// <summary>Ör. "1 tablet", "1000 IU", "5 damla". İsteğe bağlı.</summary>
    public string? Doz
    {
        get => _doz;
        set
        {
            if (value is { Length: > DozUzunlugu })
                throw new DogrulamaHatasi(nameof(Doz), $"Doz en fazla {DozUzunlugu} karakter olabilir.");
            _doz = string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }
    }

    /// <summary>Günün hangi saatinde alınacağı (ör. 08:00). Boşsa saat belirtilmemiştir.</summary>
    public TimeSpan? Saat
    {
        get => _saat;
        set
        {
            if (value is { } s && (s < TimeSpan.Zero || s >= TimeSpan.FromDays(1)))
                throw new DogrulamaHatasi(nameof(Saat), "Saat 00:00 ile 23:59 arasında olmalıdır.");
            _saat = value;
        }
    }

    /// <summary>Kullanmaya başlanan gün. Uyum oranı bu günden itibaren hesaplanır.</summary>
    public DateTime BaslangicTarihi
    {
        get => _baslangic;
        set
        {
            if (value.Date > DateTime.Today)
                throw new DogrulamaHatasi(nameof(BaslangicTarihi), "Başlangıç tarihi gelecekte olamaz.");
            _baslangic = value.Date;
        }
    }

    /// <summary>Kullanım bittiyse pasif yapılır; geçmiş kayıtlar silinmeden saklanır.</summary>
    public bool Aktif { get; set; } = true;

    public string? Not
    {
        get => _not;
        set
        {
            if (value is { Length: > 500 })
                throw new DogrulamaHatasi(nameof(Not), "Not en fazla 500 karakter olabilir.");
            _not = string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }
    }

    public List<TakviyeAlimi> Alimlar { get; set; } = new();

    public void ZorunluAlanlariKontrolEt()
    {
        if (string.IsNullOrEmpty(Ad))
            throw new DogrulamaHatasi(nameof(Ad), "Takviye adı girilmelidir.");
    }

    /// <summary>Ör. "D vitamini · 1000 IU · 08:00".</summary>
    public string Ozet
    {
        get
        {
            var parcalar = new List<string> { Ad };
            if (Doz != null) parcalar.Add(Doz);
            if (Saat is { } s) parcalar.Add(s.ToString(@"hh\:mm"));
            return string.Join(" · ", parcalar);
        }
    }

    public string RaporBolumu => "Takviyeler";

    public string RaporSatiri() =>
        $"{Ozet} | {(Aktif ? "kullanıyor" : "bıraktı")} | başlangıç {BaslangicTarihi:dd.MM.yyyy}";

    public override string ToString() => Ozet;
}

/// <summary>Bir takviyenin belirli bir gün alındığını gösteren kayıt.</summary>
public class TakviyeAlimi : IEntity
{
    private DateTime _tarih = DateTime.Now;

    public int Id { get; set; }

    public int TakviyeId { get; set; }
    public Takviye? Takviye { get; set; }

    /// <summary>Alındığı zaman.</summary>
    public DateTime Tarih
    {
        get => _tarih;
        set
        {
            if (value.Date > DateTime.Today)
                throw new DogrulamaHatasi(nameof(Tarih), "Alım tarihi gelecekte olamaz.");
            _tarih = value;
        }
    }
}
