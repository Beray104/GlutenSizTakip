using GlutenSizTakip.DataAccess.Repositories;
using GlutenSizTakip.Entities.Concrete;
using GlutenSizTakip.Entities.Enums;
using GlutenSizTakip.Entities.Exceptions;

namespace GlutenSizTakip.Business.Servisler;

public class TahlilServisi : KayitServisiBase<TahlilKaydi>
{
    /// <summary>
    /// Çölyak takibinde sık istenen tahliller ve yaygın birimleri (yeni kayıtta öneri olarak).
    /// Referans aralığı bilerek verilmez: laboratuvarlar farklı aralık kullanır,
    /// kullanıcı kendi sonuç kağıdındaki aralığı girer.
    /// </summary>
    public static readonly IReadOnlyDictionary<string, string> YayginTestler = new Dictionary<string, string>
    {
        ["tTG-IgA"] = "U/mL",
        ["Toplam IgA"] = "mg/dL",
        ["EMA-IgA"] = "titre",
        ["Ferritin"] = "ng/mL",
        ["Demir"] = "µg/dL",
        ["Hemoglobin"] = "g/dL",
        ["B12 vitamini"] = "pg/mL",
        ["Folik asit"] = "ng/mL",
        ["D vitamini (25-OH)"] = "ng/mL",
        ["Kalsiyum"] = "mg/dL",
        ["ALT"] = "U/L",
        ["TSH"] = "mIU/L"
    };

    public TahlilServisi() : this(new Repository<TahlilKaydi>()) { }

    public TahlilServisi(IRepository<TahlilKaydi> repo) : base(repo) { }

    /// <summary>Referans aralığı girilmeden tahlil kaydedilemez (renkli uyarı buna dayanıyor).</summary>
    protected override void Dogrula(TahlilKaydi kayit)
    {
        if (kayit.RefUst <= 0)
            throw new DogrulamaHatasi(nameof(kayit.RefUst),
                "Laboratuvar referans aralığını girin. Değerlendirme bu aralığa göre yapılır.");
    }

    /// <summary>Her testin en son sonucu (ör. en son ferritin, en son B12...).</summary>
    public List<TahlilKaydi> SonSonuclar() =>
        Repo.Listele()
            .GroupBy(t => t.TestAdi, StringComparer.CurrentCultureIgnoreCase)
            .Select(g => g.OrderByDescending(t => t.Tarih).First())
            .OrderBy(t => t.TestAdi)
            .ToList();

    /// <summary>Son sonuçlardan referans aralığı dışında kalanlar (dashboard uyarısı için).</summary>
    public List<TahlilKaydi> NormalDisiSonSonuclar() =>
        SonSonuclar().Where(t => t.Durum != TahlilSonucDurumu.Normal).ToList();

    /// <summary>Bir testin tüm geçmişi, eskiden yeniye (grafik için).</summary>
    public List<TahlilKaydi> TestGecmisi(string testAdi)
    {
        if (string.IsNullOrWhiteSpace(testAdi))
            throw new DogrulamaHatasi("TestAdi", "Test adı seçilmedi.");

        string aranan = testAdi.Trim();
        return Repo.Listele(t => t.TestAdi == aranan).OrderBy(t => t.Tarih).ToList();
    }

    /// <summary>Daha önce girilmiş test adları (açılır listede öneri olarak).</summary>
    public List<string> KayitliTestAdlari() =>
        Repo.Listele().Select(t => t.TestAdi).Distinct(StringComparer.CurrentCultureIgnoreCase).Order().ToList();
}
