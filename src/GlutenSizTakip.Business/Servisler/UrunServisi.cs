using GlutenSizTakip.DataAccess.DisServisler;
using GlutenSizTakip.DataAccess.Repositories;
using GlutenSizTakip.Entities.Concrete;
using GlutenSizTakip.Entities.Enums;
using GlutenSizTakip.Entities.Exceptions;

namespace GlutenSizTakip.Business.Servisler;

/// <summary>
/// Ürün kataloğu işlemleri. Ürün tarihli bir sağlık kaydı olmadığı için
/// KayitServisiBase'den değil, doğrudan IRepository&lt;Urun&gt; ile çalışır.
/// </summary>
public class UrunServisi
{
    private readonly IRepository<Urun> _repo;
    private readonly IUrunBilgiServisi _disKaynak;

    public UrunServisi() : this(new Repository<Urun>(), new OpenFoodFactsServisi()) { }

    public UrunServisi(IRepository<Urun> repo, IUrunBilgiServisi disKaynak)
    {
        _repo = repo;
        _disKaynak = disKaynak;
    }

    /// <summary>İnternetteki ürün kaynağının adı (ekranda gösterilir).</summary>
    public string DisKaynakAdi => _disKaynak.KaynakAdi;

    /// <summary>
    /// Barkodu internetteki ürün veritabanında arar ve kaydedilmemiş bir Urun taslağı döner.
    /// Kullanıcı bilgileri kontrol edip kaydetmeye karar verir; burada veritabanına yazılmaz.
    /// </summary>
    public async Task<Urun?> InternettenAraAsync(string barkod, CancellationToken iptal = default)
    {
        DisUrunBilgisi? bilgi = await _disKaynak.BarkodlaAraAsync(barkod, iptal);
        if (bilgi == null)
            return null;

        var urun = new Urun
        {
            Barkod = bilgi.Barkod,
            Ad = string.IsNullOrWhiteSpace(bilgi.Ad) ? "(Adı bilinmeyen ürün)" : bilgi.Ad,
            Marka = bilgi.Marka,
            Icindekiler = bilgi.Icindekiler,
            Kaynak = UrunKaynagi.OpenFoodFacts,
            GlutenDurumu = GlutenDurumuBelirle(bilgi)
        };
        return urun;
    }

    /// <summary>
    /// Dış kaynaktan gelen bilgiye göre gluten durumu. Sıra önemlidir, en güvenli sonuç önce gelir:
    /// 1) Alerjenlerde gluten → Gluten içerir
    /// 2) İçindekilerde gluten kaynağı → Gluten içerir
    /// 3) "Eser miktarda gluten" veya içindekilerde riskli ifade → Riskli
    /// 4) Üründe glutensiz etiketi var → Glutensiz
    /// 5) Hiçbiri değilse → Bilinmiyor (etiket yoksa "glutensiz" denmez; kullanıcı kontrol eder)
    /// </summary>
    public static GlutenDurumu GlutenDurumuBelirle(DisUrunBilgisi bilgi)
    {
        static bool GlutenVar(IEnumerable<string> etiketler) =>
            etiketler.Any(e => e.Equals("en:gluten", StringComparison.OrdinalIgnoreCase));

        IcindekilerSonucu tarama = IcindekilerAnalizi.Tara(bilgi.Icindekiler);

        if (GlutenVar(bilgi.Alerjenler) || tarama.Oneri == GlutenDurumu.GlutenIcerir)
            return GlutenDurumu.GlutenIcerir;
        if (GlutenVar(bilgi.IzMiktarlari) || tarama.Oneri == GlutenDurumu.Riskli)
            return GlutenDurumu.Riskli;
        if (bilgi.Etiketler.Any(e => e is "en:no-gluten" or "en:gluten-free"))
            return GlutenDurumu.Glutensiz;
        return GlutenDurumu.Bilinmiyor;
    }

    public List<Urun> Listele() => _repo.Listele().OrderBy(u => u.Ad).ToList();

    public Urun? GetirId(int id) => _repo.GetirId(id);

    /// <summary>Barkoda göre yerel veritabanında arar; yoksa null döner.</summary>
    public Urun? GetirBarkod(string barkod)
    {
        string aranan = barkod?.Trim() ?? string.Empty;
        if (aranan.Length == 0)
            return null;
        return _repo.Listele(u => u.Barkod == aranan).FirstOrDefault();
    }

    /// <summary>Ürün adında veya markasında geçen metne göre arama.</summary>
    public List<Urun> Ara(string metin)
    {
        if (string.IsNullOrWhiteSpace(metin))
            return Listele();

        string m = metin.Trim();
        return _repo.Listele(u => u.Ad.Contains(m) || (u.Marka != null && u.Marka.Contains(m)))
                    .OrderBy(u => u.Ad)
                    .ToList();
    }

    public Urun Ekle(Urun urun)
    {
        ArgumentNullException.ThrowIfNull(urun);
        urun.ZorunluAlanlariKontrolEt();
        if (_repo.VarMi(u => u.Barkod == urun.Barkod))
            throw new DogrulamaHatasi(nameof(urun.Barkod), "Bu barkodla kayıtlı bir ürün zaten var.");

        GuvenlikKuraliUygula(urun);
        return _repo.Ekle(urun);
    }

    public void Guncelle(Urun urun)
    {
        ArgumentNullException.ThrowIfNull(urun);
        urun.ZorunluAlanlariKontrolEt();
        if (urun.Id <= 0)
            throw new DogrulamaHatasi("Id", "Güncellenecek ürün seçilmedi.");
        if (_repo.VarMi(u => u.Barkod == urun.Barkod && u.Id != urun.Id))
            throw new DogrulamaHatasi(nameof(urun.Barkod), "Bu barkod başka bir ürüne ait.");

        GuvenlikKuraliUygula(urun);
        _repo.Guncelle(urun);
    }

    public void Sil(int id) => _repo.Sil(id);

    /// <summary>
    /// Güvenlik kuralı: Yapay zekânın yorumu tek başına "Glutensiz" etiketi veremez.
    /// Kaynağı yapay zekâ olan bir ürün en fazla "Riskli" olarak kaydedilir;
    /// kullanıcı etiketi kendisi kontrol edip elle düzeltebilir.
    /// </summary>
    private static void GuvenlikKuraliUygula(Urun urun)
    {
        if (urun.Kaynak == UrunKaynagi.YapayZeka && urun.GlutenDurumu == GlutenDurumu.Glutensiz)
            urun.GlutenDurumu = GlutenDurumu.Riskli;
    }
}
