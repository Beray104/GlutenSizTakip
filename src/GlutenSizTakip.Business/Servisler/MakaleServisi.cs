using System.Text.Json;
using GlutenSizTakip.DataAccess.Repositories;
using GlutenSizTakip.Entities.Concrete;
using GlutenSizTakip.Entities.Exceptions;

namespace GlutenSizTakip.Business.Servisler;

public record MakaleBolumu(string Baslik, string Metin);

public record MakaleKaynagi(string Ad, string Url);

/// <summary>makaleler.json dosyasındaki bir makale.</summary>
public record Makale(string Kod, string Baslik, string Kategori, string Ozet,
                     List<MakaleBolumu> Bolumler, List<MakaleKaynagi> Kaynaklar);

/// <summary>Listede bir makale: içerik ve kullanıcının okundu / favori bilgisi.</summary>
public record MakaleSatiri(Makale Makale, bool Favori, DateTime? OkunmaTarihi)
{
    public bool Okundu => OkunmaTarihi != null;
}

/// <summary>
/// Bilgilendirici makaleler. Metinler programın içine gömülü JSON dosyasından okunur (internet gerekmez);
/// okundu ve favori bilgisi veritabanında saklanır.
/// </summary>
public class MakaleServisi
{
    private const string KaynakAdi = "GlutenSizTakip.Business.Icerik.makaleler.json";

    // Dosya bir kez, ilk ihtiyaçta okunur; çalışırken değişmez.
    private static readonly Lazy<List<Makale>> _makaleler = new(DosyadanOku);

    private readonly IRepository<MakaleDurumu> _repo;

    public MakaleServisi() : this(new Repository<MakaleDurumu>()) { }

    public MakaleServisi(IRepository<MakaleDurumu> repo) => _repo = repo;

    /// <summary>Favoriler önce, sonra dosyadaki sırayla.</summary>
    public List<MakaleSatiri> Listele()
    {
        Dictionary<string, MakaleDurumu> durumlar = _repo.Listele().ToDictionary(d => d.MakaleKodu);
        return _makaleler.Value
            .Select(m =>
            {
                durumlar.TryGetValue(m.Kod, out MakaleDurumu? d);
                return new MakaleSatiri(m, d?.Favori ?? false, d?.OkunmaTarihi);
            })
            .OrderByDescending(s => s.Favori)   // OrderBy kararlıdır: dosyadaki sıra korunur
            .ToList();
    }

    public void FavoriYap(string kod, bool favori) => DurumuDegistir(kod, d => d.Favori = favori);

    public void OkunduYap(string kod, bool okundu) =>
        DurumuDegistir(kod, d => d.OkunmaTarihi = okundu ? DateTime.Now : null);

    private void DurumuDegistir(string kod, Action<MakaleDurumu> degisiklik)
    {
        if (_makaleler.Value.All(m => m.Kod != kod))
            throw new DogrulamaHatasi("Makale", "Makale bulunamadı.");

        MakaleDurumu durum = _repo.Listele(d => d.MakaleKodu == kod).FirstOrDefault()
                             ?? new MakaleDurumu { MakaleKodu = kod };
        degisiklik(durum);
        if (durum.Id == 0)
            _repo.Ekle(durum);
        else
            _repo.Guncelle(durum);
    }

    private static List<Makale> DosyadanOku()
    {
        using Stream akis = typeof(MakaleServisi).Assembly.GetManifestResourceStream(KaynakAdi)
                            ?? throw new InvalidOperationException("Makale dosyası programın içinde bulunamadı.");
        return JsonSerializer.Deserialize<List<Makale>>(akis, new JsonSerializerOptions(JsonSerializerDefaults.Web))
               ?? new List<Makale>();
    }
}
