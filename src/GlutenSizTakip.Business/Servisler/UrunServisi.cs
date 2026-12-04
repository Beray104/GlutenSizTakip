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

    public UrunServisi() : this(new Repository<Urun>()) { }

    public UrunServisi(IRepository<Urun> repo)
    {
        _repo = repo;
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
