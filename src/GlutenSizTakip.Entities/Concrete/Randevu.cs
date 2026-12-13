using GlutenSizTakip.Entities.Abstract;
using GlutenSizTakip.Entities.Enums;
using GlutenSizTakip.Entities.Exceptions;

namespace GlutenSizTakip.Entities.Concrete;

/// <summary>
/// Kontrol takvimindeki bir randevu: doktor kontrolü, tahlil günü, diyetisyen, endoskopi vb.
/// Diğer kayıtların aksine gelecek tarihli olabilir (planlanan randevular).
/// </summary>
public class Randevu : IEntity, IRaporlanabilir
{
    public const int BaslikUzunlugu = 150;
    public const int YerUzunlugu = 150;
    public const int DoktorUzunlugu = 100;

    /// <summary>Bir randevu en fazla bu kadar sürebilir (yanlışlıkla aylar süren randevu girilmesin).</summary>
    public static readonly TimeSpan EnUzunSure = TimeSpan.FromDays(1);

    private string _baslik = string.Empty;
    private string? _yer;
    private string? _doktor;
    private string? _not;

    public int Id { get; set; }

    public string Baslik
    {
        get => _baslik;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new DogrulamaHatasi(nameof(Baslik), "Randevu başlığı boş bırakılamaz.");
            if (value.Trim().Length > BaslikUzunlugu)
                throw new DogrulamaHatasi(nameof(Baslik), $"Başlık en fazla {BaslikUzunlugu} karakter olabilir.");
            _baslik = value.Trim();
        }
    }

    public RandevuTuru Tur { get; set; } = RandevuTuru.DoktorKontrolu;

    public DateTime Baslangic { get; set; } = DateTime.Today.AddDays(1).AddHours(10);

    public DateTime Bitis { get; set; } = DateTime.Today.AddDays(1).AddHours(10).AddMinutes(30);

    /// <summary>Hastane / klinik / laboratuvar adı.</summary>
    public string? Yer
    {
        get => _yer;
        set => _yer = Kisalt(value, YerUzunlugu, nameof(Yer), "Yer");
    }

    public string? Doktor
    {
        get => _doktor;
        set => _doktor = Kisalt(value, DoktorUzunlugu, nameof(Doktor), "Doktor adı");
    }

    public string? Not
    {
        get => _not;
        set => _not = Kisalt(value, 500, nameof(Not), "Not");
    }

    /// <summary>Randevuya gidildi / tahlil verildi.</summary>
    public bool Tamamlandi { get; set; }

    public TimeSpan Sure => Bitis - Baslangic;

    public bool GectiMi => Bitis < DateTime.Now;

    /// <summary>Zaman aralığının tutarlı olduğunu kontrol eder (bitiş başlangıçtan sonra, süre makul).</summary>
    public void ZorunluAlanlariKontrolEt()
    {
        if (string.IsNullOrEmpty(Baslik))
            throw new DogrulamaHatasi(nameof(Baslik), "Randevu başlığı girilmelidir.");
        if (Bitis <= Baslangic)
            throw new DogrulamaHatasi(nameof(Bitis), "Bitiş saati başlangıç saatinden sonra olmalıdır.");
        if (Sure > EnUzunSure)
            throw new DogrulamaHatasi(nameof(Bitis), "Bir randevu en fazla 1 gün sürebilir.");
    }

    private static string? Kisalt(string? deger, int enFazla, string alan, string ad)
    {
        if (deger is { } d && d.Trim().Length > enFazla)
            throw new DogrulamaHatasi(alan, $"{ad} en fazla {enFazla} karakter olabilir.");
        return string.IsNullOrWhiteSpace(deger) ? null : deger.Trim();
    }

    /// <summary>Ör. "18.12.2026 10:30 · Doktor kontrolü: Gastroenteroloji (Dr. Ayşe Yılmaz)".</summary>
    public string Ozet =>
        $"{Baslangic:dd.MM.yyyy HH:mm} · {Tur.Metin()}: {Baslik}" + (Doktor != null ? $" ({Doktor})" : "");

    public string RaporBolumu => "Randevular";

    public string RaporSatiri() => Ozet + (Yer != null ? $" | {Yer}" : "") + (Tamamlandi ? " | tamamlandı" : "");

    public override string ToString() => Ozet;
}
