using GlutenSizTakip.DataAccess.Repositories;
using GlutenSizTakip.Entities.Concrete;
using GlutenSizTakip.Entities.Exceptions;

namespace GlutenSizTakip.Business.Servisler;

/// <summary>
/// Takviye listesinde bir satır: takviye, bugün alınıp alınmadığı ve son 30 gündeki uyum oranı.
/// </summary>
public record TakviyeDurumu(Takviye Takviye, DateTime? BugunAlinmaZamani, int AlinanGun, int BeklenenGun)
{
    public bool BugunAlindi => BugunAlinmaZamani != null;

    /// <summary>Son 30 günde (ya da başlangıçtan beri) alınan gün yüzdesi; beklenen gün yoksa null.</summary>
    public int? UyumYuzdesi => BeklenenGun == 0 ? null : (int)Math.Round(100.0 * AlinanGun / BeklenenGun);

    /// <summary>Saati geçtiği hâlde bugün alınmadıysa true (ör. 08:00'lik takviye öğlen hâlâ alınmadı).</summary>
    public bool Gecikti => Takviye.Aktif && !BugunAlindi && Takviye.Saat is { } s && DateTime.Now.TimeOfDay > s;
}

/// <summary>
/// Takviye tanımları ve günlük alım işaretleri.
/// Uyum oranı = son <see cref="UyumGunSayisi"/> günde (başlangıç tarihinden önceki günler sayılmaz) alınan gün sayısı / beklenen gün sayısı.
/// </summary>
public class TakviyeServisi
{
    public const int UyumGunSayisi = 30;

    /// <summary>Takviye adı seçilirken önerilen, çölyakta sık kullanılan takviyeler.</summary>
    public static readonly IReadOnlyList<string> YayginTakviyeler = new[]
    {
        "Demir", "B12 vitamini", "D vitamini", "Folik asit", "Kalsiyum", "Çinko", "Magnezyum", "Probiyotik", "Multivitamin"
    };

    private readonly IRepository<Takviye> _repo;
    private readonly IRepository<TakviyeAlimi> _alimRepo;

    public TakviyeServisi() : this(new Repository<Takviye>(), new Repository<TakviyeAlimi>()) { }

    public TakviyeServisi(IRepository<Takviye> repo, IRepository<TakviyeAlimi> alimRepo)
    {
        _repo = repo;
        _alimRepo = alimRepo;
    }

    // ------------------------------------------------------------------ Takviye tanımları

    /// <summary>Önce kullanılanlar (aktif), saat sırasına göre; sonra bırakılanlar.</summary>
    public List<Takviye> Listele() =>
        _repo.Listele()
             .OrderByDescending(t => t.Aktif)
             .ThenBy(t => t.Saat ?? TimeSpan.MaxValue)
             .ThenBy(t => t.Ad)
             .ToList();

    public Takviye? GetirId(int id) => _repo.GetirId(id);

    public Takviye Ekle(Takviye takviye)
    {
        Dogrula(takviye);
        return _repo.Ekle(takviye);
    }

    public void Guncelle(Takviye takviye)
    {
        if (takviye.Id <= 0)
            throw new DogrulamaHatasi("Id", "Güncellenecek takviye seçilmedi.");
        Dogrula(takviye);
        takviye.Alimlar = new();   // alım geçmişi ayrı yönetilir; güncellemede dokunulmaz
        _repo.Guncelle(takviye);
    }

    /// <summary>Takviyeyi ve tüm alım geçmişini siler (veritabanında cascade).</summary>
    public void Sil(int id) => _repo.Sil(id);

    private void Dogrula(Takviye takviye)
    {
        ArgumentNullException.ThrowIfNull(takviye);
        takviye.ZorunluAlanlariKontrolEt();

        // Aynı adlı iki aktif takviye karışıklık yaratır (hangisini aldım?).
        bool ayniAdVar = _repo.VarMi(t => t.Id != takviye.Id && t.Aktif && t.Ad == takviye.Ad && t.Doz == takviye.Doz);
        if (takviye.Aktif && ayniAdVar)
            throw new DogrulamaHatasi(nameof(Takviye.Ad), $"\"{takviye.Ozet}\" zaten listede var.");
    }

    // ------------------------------------------------------------------ Günlük alım

    /// <summary>Her takviye için bugünkü durum ve son 30 günlük uyum.</summary>
    public List<TakviyeDurumu> DurumlariGetir()
    {
        DateTime bugun = DateTime.Today;
        DateTime pencereBasi = bugun.AddDays(-(UyumGunSayisi - 1));
        List<TakviyeAlimi> alimlar = _alimRepo.Listele(a => a.Tarih >= pencereBasi);

        var sonuc = new List<TakviyeDurumu>();
        foreach (Takviye t in Listele())
        {
            var buTakviyeninkiler = alimlar.Where(a => a.TakviyeId == t.Id).ToList();
            DateTime? bugunku = buTakviyeninkiler.Where(a => a.Tarih.Date == bugun)
                                                 .Select(a => (DateTime?)a.Tarih).Min();

            DateTime bas = t.BaslangicTarihi > pencereBasi ? t.BaslangicTarihi : pencereBasi;
            int beklenen = (bugun - bas).Days + 1;
            // Bugün henüz bitmedi: bugün alınmadıysa bugünü "beklenen" saymayalım, oran haksız yere düşmesin.
            if (bugunku == null)
                beklenen--;
            int alinan = buTakviyeninkiler.Select(a => a.Tarih.Date).Where(g => g >= bas).Distinct().Count();

            sonuc.Add(new TakviyeDurumu(t, bugunku, alinan, Math.Max(beklenen, 0)));
        }
        return sonuc;
    }

    /// <summary>Takviyeyi bugün alındı olarak işaretler. Zaten işaretliyse bir şey yapmaz.</summary>
    public void BugunAlindiIsaretle(int takviyeId)
    {
        Takviye takviye = _repo.GetirId(takviyeId)
            ?? throw new DogrulamaHatasi("Takviye", "Takviye bulunamadı. Listeyi yenileyip tekrar deneyin.");
        if (!takviye.Aktif)
            throw new DogrulamaHatasi("Takviye", $"\"{takviye.Ad}\" artık kullanılmıyor olarak işaretli.");

        DateTime bugun = DateTime.Today, yarin = bugun.AddDays(1);
        if (_alimRepo.VarMi(a => a.TakviyeId == takviyeId && a.Tarih >= bugun && a.Tarih < yarin))
            return;

        _alimRepo.Ekle(new TakviyeAlimi { TakviyeId = takviyeId, Tarih = DateTime.Now });
    }

    /// <summary>Bugünkü işareti geri alır (yanlışlıkla işaretlendiyse).</summary>
    public void BugunkuAlimiGeriAl(int takviyeId)
    {
        DateTime bugun = DateTime.Today, yarin = bugun.AddDays(1);
        foreach (TakviyeAlimi a in _alimRepo.Listele(a => a.TakviyeId == takviyeId && a.Tarih >= bugun && a.Tarih < yarin))
            _alimRepo.Sil(a.Id);
    }

    /// <summary>Son N günde bir takviyenin alındığı günler (takvim/rapor için).</summary>
    public HashSet<DateTime> AlinanGunler(int takviyeId, int gunSayisi = UyumGunSayisi)
    {
        DateTime bas = DateTime.Today.AddDays(-(gunSayisi - 1));
        return _alimRepo.Listele(a => a.TakviyeId == takviyeId && a.Tarih >= bas)
                        .Select(a => a.Tarih.Date)
                        .ToHashSet();
    }

    /// <summary>Örnek veri için: belirli bir geçmiş zamanda alındı kaydı ekler.</summary>
    internal void AlimEkle(int takviyeId, DateTime zaman) =>
        _alimRepo.Ekle(new TakviyeAlimi { TakviyeId = takviyeId, Tarih = zaman });
}
