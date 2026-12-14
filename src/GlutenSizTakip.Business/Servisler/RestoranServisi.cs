using GlutenSizTakip.DataAccess.Repositories;
using GlutenSizTakip.Entities.Concrete;
using GlutenSizTakip.Entities.Enums;
using GlutenSizTakip.Entities.Exceptions;

namespace GlutenSizTakip.Business.Servisler;

/// <summary>Listede bir restoran: kayıt, yorumları (yeniden eskiye) ve hesaplanan risk.</summary>
public record RestoranDurumu(Restoran Restoran, List<RestoranYorumu> Yorumlar, RiskSonucu Risk)
{
    public double? OrtalamaPuan => Yorumlar.Count == 0 ? null : Math.Round(Yorumlar.Average(y => y.Puan), 1);

    public int SemptomSayisi => Yorumlar.Count(y => y.SemptomYasandi);
}

/// <summary>
/// Restoranlar, yorumları ve çapraz bulaş riski.
/// Risk veritabanında saklanmaz, her okumada hesaplanır; böylece yeni yorum eklenince hemen güncellenir.
/// </summary>
public class RestoranServisi
{
    private readonly IRepository<Restoran> _repo;
    private readonly IRepository<RestoranYorumu> _yorumRepo;

    public RestoranServisi() : this(new Repository<Restoran>(), new Repository<RestoranYorumu>()) { }

    public RestoranServisi(IRepository<Restoran> repo, IRepository<RestoranYorumu> yorumRepo)
    {
        _repo = repo;
        _yorumRepo = yorumRepo;
    }

    public List<Restoran> Listele() => _repo.Listele().OrderBy(r => r.Ad).ToList();

    /// <summary>Riski hesaplanmış liste. En düşük riskli önce; bilgisi eksik olanlar ortaya, yüksek riskliler sona.</summary>
    public List<RestoranDurumu> DurumlariGetir()
    {
        ILookup<int, RestoranYorumu> yorumlar = _yorumRepo.Listele().ToLookup(y => y.RestoranId);
        return _repo.Listele()
            .Select(r =>
            {
                var kendi = yorumlar[r.Id].OrderByDescending(y => y.Tarih).ThenByDescending(y => y.Id).ToList();
                return new RestoranDurumu(r, kendi, BulasRiskiHesaplayici.Hesapla(r, kendi));
            })
            .OrderBy(d => RiskSirasi(d.Risk.Risk))
            .ThenByDescending(d => d.OrtalamaPuan ?? 0)
            .ThenBy(d => d.Restoran.Ad)
            .ToList();
    }

    private static int RiskSirasi(BulasRiski risk) => risk switch
    {
        BulasRiski.Dusuk => 0,
        BulasRiski.Orta => 1,
        BulasRiski.Bilinmiyor => 2,
        _ => 3
    };

    public Restoran? GetirId(int id) => _repo.GetirId(id);

    public Restoran Ekle(Restoran restoran)
    {
        Dogrula(restoran);
        return _repo.Ekle(restoran);
    }

    public void Guncelle(Restoran restoran)
    {
        if (restoran.Id <= 0)
            throw new DogrulamaHatasi("Id", "Güncellenecek restoran seçilmedi.");
        Dogrula(restoran);
        restoran.Yorumlar = new();   // yorumlar ayrı yönetilir
        _repo.Guncelle(restoran);
    }

    /// <summary>Restoranı ve yorumlarını siler (veritabanında cascade).</summary>
    public void Sil(int id) => _repo.Sil(id);

    private void Dogrula(Restoran restoran)
    {
        ArgumentNullException.ThrowIfNull(restoran);
        restoran.ZorunluAlanlariKontrolEt();
        if (_repo.VarMi(r => r.Id != restoran.Id && r.Ad == restoran.Ad && r.Semt == restoran.Semt))
            throw new DogrulamaHatasi(nameof(Restoran.Ad), $"\"{restoran}\" zaten listede var.");
    }

    // ------------------------------------------------------------------ Yorumlar

    public RestoranYorumu YorumEkle(RestoranYorumu yorum)
    {
        ArgumentNullException.ThrowIfNull(yorum);
        yorum.ZorunluAlanlariKontrolEt();
        if (!_repo.VarMi(r => r.Id == yorum.RestoranId))
            throw new DogrulamaHatasi("Restoran", "Restoran bulunamadı. Listeyi yenileyip tekrar deneyin.");
        yorum.Restoran = null;
        return _yorumRepo.Ekle(yorum);
    }

    public void YorumSil(int yorumId) => _yorumRepo.Sil(yorumId);
}
