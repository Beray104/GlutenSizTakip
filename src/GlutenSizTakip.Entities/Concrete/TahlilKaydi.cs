using GlutenSizTakip.Entities.Abstract;
using GlutenSizTakip.Entities.Enums;
using GlutenSizTakip.Entities.Exceptions;

namespace GlutenSizTakip.Entities.Concrete;

/// <summary>
/// Bir laboratuvar sonucu (ör. ferritin, B12, tTG-IgA).
/// Değerlendirme sabit aralıkla değil, kullanıcının girdiği
/// laboratuvar referans aralığıyla yapılır.
/// </summary>
public class TahlilKaydi : KayitBase, IRaporlanabilir
{
    private string _testAdi = string.Empty;
    private string _birim = string.Empty;
    private decimal _deger;

    public string TestAdi
    {
        get => _testAdi;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new DogrulamaHatasi(nameof(TestAdi), "Test adı boş bırakılamaz.");
            _testAdi = value.Trim();
        }
    }

    public decimal Deger
    {
        get => _deger;
        set
        {
            if (value < 0)
                throw new DogrulamaHatasi(nameof(Deger), "Tahlil değeri negatif olamaz.");
            _deger = value;
        }
    }

    /// <summary>Ölçü birimi (ör. ng/mL, U/mL).</summary>
    public string Birim
    {
        get => _birim;
        set => _birim = value?.Trim() ?? string.Empty;
    }

    /// <summary>Laboratuvar referans aralığının alt sınırı.</summary>
    public decimal RefAlt { get; private set; }

    /// <summary>Laboratuvar referans aralığının üst sınırı.</summary>
    public decimal RefUst { get; private set; }

    /// <summary>
    /// Referans aralığını iki sınırı birlikte kontrol ederek ayarlar.
    /// Ayrı ayrı set edilseydi alt > üst gibi tutarsız bir durum oluşabilirdi.
    /// </summary>
    public void ReferansAraligiAyarla(decimal alt, decimal ust)
    {
        if (alt < 0 || ust < 0)
            throw new DogrulamaHatasi(nameof(RefAlt), "Referans değerleri negatif olamaz.");
        if (alt > ust)
            throw new DogrulamaHatasi(nameof(RefAlt), "Referans alt sınırı üst sınırdan büyük olamaz.");
        RefAlt = alt;
        RefUst = ust;
    }

    /// <summary>Değerin referans aralığına göre durumu (veritabanına yazılmaz, hesaplanır).</summary>
    public TahlilSonucDurumu Durum =>
        Deger < RefAlt ? TahlilSonucDurumu.Dusuk :
        Deger > RefUst ? TahlilSonucDurumu.Yuksek :
        TahlilSonucDurumu.Normal;

    public override void ZorunluAlanlariKontrolEt()
    {
        base.ZorunluAlanlariKontrolEt();
        if (string.IsNullOrWhiteSpace(TestAdi))
            throw new DogrulamaHatasi(nameof(TestAdi), "Test adı boş bırakılamaz.");
    }

    public override string OzetGetir() =>
        $"{TestAdi}: {Deger:0.###} {Birim} (ref. {RefAlt:0.###}-{RefUst:0.###}) → {Durum.Metin()}";

    public string RaporBolumu => "Tahliller";

    public string RaporSatiri() => $"{Tarih:dd.MM.yyyy} | {OzetGetir()}";
}
