using GlutenSizTakip.Entities.Abstract;
using GlutenSizTakip.Entities.Enums;
using GlutenSizTakip.Entities.Exceptions;

namespace GlutenSizTakip.Entities.Concrete;

/// <summary>
/// Dışarıda yemek yenebilecek bir yer ve çapraz bulaş açısından bilinenler.
/// Yerin "glutensiz ürünümüz var" demesi (<see cref="GlutensizIddiasi"/>) tek başına güvence değildir;
/// risk, mutfak kontrollerinden ve yorumlardan ayrıca hesaplanır.
/// </summary>
public class Restoran : IEntity
{
    public const int AdUzunlugu = 120;
    public const int KisaMetinUzunlugu = 60;

    private string _ad = string.Empty;
    private string? _semt;
    private string? _mutfakTuru;
    private string? _not;

    public int Id { get; set; }

    public string Ad
    {
        get => _ad;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new DogrulamaHatasi(nameof(Ad), "Restoran adı boş bırakılamaz.");
            _ad = Sinirla(value, AdUzunlugu, nameof(Ad), "Restoran adı")!;
        }
    }

    public string? Semt
    {
        get => _semt;
        set => _semt = Sinirla(value, KisaMetinUzunlugu, nameof(Semt), "Semt");
    }

    /// <summary>Ör. "Ev yemekleri", "Kafe", "Pizza".</summary>
    public string? MutfakTuru
    {
        get => _mutfakTuru;
        set => _mutfakTuru = Sinirla(value, KisaMetinUzunlugu, nameof(MutfakTuru), "Mutfak türü");
    }

    /// <summary>Yer, glutensiz ürün sunduğunu söylüyor mu?</summary>
    public bool GlutensizIddiasi { get; set; }

    /// <summary>Glutensiz yemekler ayrı tezgâh ve ekipmanla mı hazırlanıyor?</summary>
    public KontrolDurumu AyriHazirlikAlani { get; set; }

    /// <summary>Kızartmalar ayrı yağda mı yapılıyor? Hiç kızartma yoksa da "Evet" sayılır.</summary>
    public KontrolDurumu AyriFritoz { get; set; }

    /// <summary>Personel çölyak ve çapraz bulaş hakkında bilgili mi?</summary>
    public KontrolDurumu BilgiliPersonel { get; set; }

    /// <summary>Glutensiz üretim / servis sertifikası var mı?</summary>
    public KontrolDurumu Sertifika { get; set; }

    public string? Not
    {
        get => _not;
        set => _not = Sinirla(value, 500, nameof(Not), "Not");
    }

    public List<RestoranYorumu> Yorumlar { get; set; } = new();

    public void ZorunluAlanlariKontrolEt()
    {
        if (string.IsNullOrEmpty(Ad))
            throw new DogrulamaHatasi(nameof(Ad), "Restoran adı girilmelidir.");
    }

    private static string? Sinirla(string? deger, int enFazla, string alan, string ad)
    {
        string? temiz = string.IsNullOrWhiteSpace(deger) ? null : deger.Trim();
        if (temiz?.Length > enFazla)
            throw new DogrulamaHatasi(alan, $"{ad} en fazla {enFazla} karakter olabilir.");
        return temiz;
    }

    public override string ToString() => Semt == null ? Ad : $"{Ad} ({Semt})";
}

/// <summary>Bir restoran hakkındaki deneyim: puan, yorum ve sonrasında semptom yaşanıp yaşanmadığı.</summary>
public class RestoranYorumu : IEntity
{
    public const int EnDusukPuan = 1;
    public const int EnYuksekPuan = 5;
    public const int MetinUzunlugu = 1000;
    public const int YazarUzunlugu = 60;

    private string _yazar = string.Empty;
    private string _metin = string.Empty;
    private int _puan = EnYuksekPuan;
    private DateTime _tarih = DateTime.Today;

    public int Id { get; set; }

    public int RestoranId { get; set; }
    public Restoran? Restoran { get; set; }

    public string Yazar
    {
        get => _yazar;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new DogrulamaHatasi(nameof(Yazar), "Yorumu yazan kişi boş bırakılamaz.");
            if (value.Trim().Length > YazarUzunlugu)
                throw new DogrulamaHatasi(nameof(Yazar), $"Ad en fazla {YazarUzunlugu} karakter olabilir.");
            _yazar = value.Trim();
        }
    }

    /// <summary>Yemeğin yendiği gün.</summary>
    public DateTime Tarih
    {
        get => _tarih;
        set
        {
            if (value.Date > DateTime.Today)
                throw new DogrulamaHatasi(nameof(Tarih), "Ziyaret tarihi gelecekte olamaz.");
            _tarih = value.Date;
        }
    }

    public int Puan
    {
        get => _puan;
        set
        {
            if (value is < EnDusukPuan or > EnYuksekPuan)
                throw new DogrulamaHatasi(nameof(Puan), $"Puan {EnDusukPuan} ile {EnYuksekPuan} arasında olmalıdır.");
            _puan = value;
        }
    }

    public string Metin
    {
        get => _metin;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new DogrulamaHatasi(nameof(Metin), "Yorum boş bırakılamaz.");
            if (value.Trim().Length > MetinUzunlugu)
                throw new DogrulamaHatasi(nameof(Metin), $"Yorum en fazla {MetinUzunlugu} karakter olabilir.");
            _metin = value.Trim();
        }
    }

    /// <summary>Yemekten sonra çölyak semptomu yaşandı mı? Risk hesabında en ağır bilgidir.</summary>
    public bool SemptomYasandi { get; set; }

    public void ZorunluAlanlariKontrolEt()
    {
        if (string.IsNullOrEmpty(Yazar))
            throw new DogrulamaHatasi(nameof(Yazar), "Yorumu yazan kişi girilmelidir.");
        if (string.IsNullOrEmpty(Metin))
            throw new DogrulamaHatasi(nameof(Metin), "Yorum girilmelidir.");
    }
}
