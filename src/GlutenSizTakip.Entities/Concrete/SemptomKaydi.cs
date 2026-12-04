using GlutenSizTakip.Entities.Abstract;
using GlutenSizTakip.Entities.Enums;
using GlutenSizTakip.Entities.Exceptions;

namespace GlutenSizTakip.Entities.Concrete;

/// <summary>Kullanıcının yaşadığı bir semptom. KayitBase'den kalıtım alır.</summary>
public class SemptomKaydi : KayitBase, IRaporlanabilir
{
    public const int EnDusukSiddet = 1;
    public const int EnYuksekSiddet = 5;

    private int _siddet = EnDusukSiddet;

    public SemptomTipi SemptomTipi { get; set; }

    /// <summary>Semptomun şiddeti: 1 (hafif) ile 5 (çok şiddetli) arası.</summary>
    public int Siddet
    {
        get => _siddet;
        set
        {
            if (value < EnDusukSiddet || value > EnYuksekSiddet)
                throw new DogrulamaHatasi(nameof(Siddet),
                    $"Şiddet {EnDusukSiddet} ile {EnYuksekSiddet} arasında olmalıdır.");
            _siddet = value;
        }
    }

    /// <summary>Semptomun ilişkilendirildiği öğün (isteğe bağlı).</summary>
    public int? OgunId { get; set; }
    public OgunKaydi? Ogun { get; set; }

    public override string OzetGetir() => $"{SemptomTipi.Metin()} (şiddet {Siddet}/{EnYuksekSiddet})";

    public string RaporBolumu => "Semptomlar";

    public string RaporSatiri() => $"{Tarih:dd.MM.yyyy HH:mm} | {OzetGetir()}";
}
