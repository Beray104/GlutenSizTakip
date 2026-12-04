using GlutenSizTakip.Entities.Abstract;
using GlutenSizTakip.Entities.Enums;
using GlutenSizTakip.Entities.Exceptions;

namespace GlutenSizTakip.Entities.Concrete;

/// <summary>Kullanıcının yediği bir öğün. KayitBase'den kalıtım alır.</summary>
public class OgunKaydi : KayitBase, IRaporlanabilir
{
    private string _aciklama = string.Empty;

    public OgunTipi OgunTipi { get; set; }

    /// <summary>Ne yendiği (ör. "Glutensiz ekmek, peynir, domates"). Boş olamaz.</summary>
    public string Aciklama
    {
        get => _aciklama;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new DogrulamaHatasi(nameof(Aciklama), "Öğün açıklaması boş bırakılamaz.");
            if (value.Length > 1000)
                throw new DogrulamaHatasi(nameof(Aciklama), "Öğün açıklaması en fazla 1000 karakter olabilir.");
            _aciklama = value.Trim();
        }
    }

    /// <summary>Yanlışlıkla gluten alındıysa (kaza) true.</summary>
    public bool GlutenKazasi { get; set; }

    /// <summary>Bu öğünden sonra kaydedilen semptomlar (bire-çok ilişki).</summary>
    public List<SemptomKaydi> Semptomlar { get; set; } = new();

    public override void ZorunluAlanlariKontrolEt()
    {
        base.ZorunluAlanlariKontrolEt();
        if (string.IsNullOrWhiteSpace(Aciklama))
            throw new DogrulamaHatasi(nameof(Aciklama), "Öğün açıklaması boş bırakılamaz.");
    }

    public override string OzetGetir()
    {
        string kaza = GlutenKazasi ? " ⚠ Gluten kazası" : "";
        return $"{OgunTipi.Metin()}: {Aciklama}{kaza}";
    }

    public string RaporBolumu => "Öğünler";

    public string RaporSatiri() => $"{Tarih:dd.MM.yyyy HH:mm} | {OzetGetir()}";
}
