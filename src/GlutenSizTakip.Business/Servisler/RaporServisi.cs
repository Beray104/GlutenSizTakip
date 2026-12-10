using GlutenSizTakip.Entities.Concrete;
using GlutenSizTakip.Entities.Enums;
using GlutenSizTakip.Entities.Exceptions;

namespace GlutenSizTakip.Business.Servisler;

/// <summary>Raporda bir öğün satırı (metinler hazır biçimlendirilmiş).</summary>
public record RaporOgunSatiri(string Tarih, string OgunTipi, string Aciklama, bool GlutenKazasi, string Not);

/// <summary>Raporda bir semptom satırı.</summary>
public record RaporSemptomSatiri(string Tarih, string Semptom, int Siddet, string SiddetMetni, string IliskiliOgun, string Not);

/// <summary>Raporda bir tahlil satırı.</summary>
public record RaporTahlilSatiri(string Tarih, string Test, string Sonuc, string Referans, string Durum, bool NormalDisi);

/// <summary>
/// Sağlık raporunun (PDF) tüm verisi. Rapor bu nesneye bağlanır;
/// listeler raporun alt bölümlerini (öğünler, semptomlar, tahliller) oluşturur.
/// </summary>
public class RaporVerisi
{
    public DateTime Baslangic { get; init; }
    public DateTime Bitis { get; init; }
    public DateTime OlusturmaZamani { get; init; } = DateTime.Now;

    public string Donem => $"{Baslangic:dd.MM.yyyy} – {Bitis:dd.MM.yyyy} ({(Bitis.Date - Baslangic.Date).Days + 1} gün)";

    public int OgunSayisi { get; init; }
    public int KazaSayisi { get; init; }
    public int SemptomSayisi { get; init; }
    public double OrtalamaSiddet { get; init; }
    public int KazasizGunSerisi { get; init; }
    public int NormalDisiTahlilSayisi { get; init; }

    /// <summary>Ör. "Şişkinlik (5), Karın ağrısı (3)".</summary>
    public string EnSikSemptomlar { get; init; } = "";

    public List<RaporOgunSatiri> Ogunler { get; init; } = new();
    public List<RaporSemptomSatiri> Semptomlar { get; init; } = new();
    public List<RaporTahlilSatiri> Tahliller { get; init; } = new();
}

/// <summary>
/// Doktora götürülecek sağlık raporunun verisini hazırlar.
/// Raporun görünümü UI katmanında (XtraReports) tanımlıdır; burada sadece veri toplanır ve biçimlendirilir.
/// </summary>
public class RaporServisi
{
    private readonly OgunServisi _ogunler;
    private readonly SemptomServisi _semptomlar;
    private readonly TahlilServisi _tahliller;

    public RaporServisi() : this(new OgunServisi(), new SemptomServisi(), new TahlilServisi()) { }

    public RaporServisi(OgunServisi ogunler, SemptomServisi semptomlar, TahlilServisi tahliller)
    {
        _ogunler = ogunler;
        _semptomlar = semptomlar;
        _tahliller = tahliller;
    }

    /// <summary>Tahlil durumu, uygulamadaki gibi okla birlikte (ör. "↓ Düşük").</summary>
    private static string DurumMetni(TahlilSonucDurumu durum) => durum switch
    {
        TahlilSonucDurumu.Dusuk => "↓ " + durum.Metin(),
        TahlilSonucDurumu.Yuksek => "↑ " + durum.Metin(),
        _ => "✓ " + durum.Metin()
    };

    public RaporVerisi Hazirla(DateTime baslangic, DateTime bitis)
    {
        if (baslangic.Date > bitis.Date)
            throw new DogrulamaHatasi("Tarih", "Başlangıç tarihi bitiş tarihinden sonra olamaz.");
        if ((bitis.Date - baslangic.Date).Days > 366)
            throw new DogrulamaHatasi("Tarih", "Rapor en fazla 1 yıllık dönem için hazırlanabilir.");

        // Rapor eskiden yeniye okunur (servisler yeniden eskiye döndürür).
        List<OgunKaydi> ogunler = _ogunler.Listele(baslangic, bitis).OrderBy(o => o.Tarih).ToList();
        List<SemptomKaydi> semptomlar = _semptomlar.Listele(baslangic, bitis).OrderBy(s => s.Tarih).ToList();
        List<TahlilKaydi> tahliller = _tahliller.Listele(baslangic, bitis).OrderBy(t => t.TestAdi).ThenBy(t => t.Tarih).ToList();

        string enSik = string.Join(", ", _semptomlar.EnSikSemptomlar(baslangic, bitis)
            .Take(4).Select(x => $"{x.Key.Metin()} ({x.Value})"));

        return new RaporVerisi
        {
            Baslangic = baslangic.Date,
            Bitis = bitis.Date,
            OgunSayisi = ogunler.Count,
            KazaSayisi = ogunler.Count(o => o.GlutenKazasi),
            SemptomSayisi = semptomlar.Count,
            OrtalamaSiddet = semptomlar.Count == 0 ? 0 : Math.Round(semptomlar.Average(s => s.Siddet), 1),
            KazasizGunSerisi = _ogunler.KazasizGunSerisi(),
            NormalDisiTahlilSayisi = tahliller.Count(t => t.Durum != TahlilSonucDurumu.Normal),
            EnSikSemptomlar = enSik.Length == 0 ? "—" : enSik,

            Ogunler = ogunler.Select(o => new RaporOgunSatiri(
                $"{o.Tarih:dd.MM.yyyy HH:mm}", o.OgunTipi.Metin(), o.Aciklama, o.GlutenKazasi,
                o.KullaniciNotu ?? "")).ToList(),

            Semptomlar = semptomlar.Select(s => new RaporSemptomSatiri(
                $"{s.Tarih:dd.MM.yyyy HH:mm}", s.SemptomTipi.Metin(), s.Siddet, $"{s.Siddet}/{SemptomKaydi.EnYuksekSiddet}",
                s.Ogun == null ? "" : $"{s.Ogun.Tarih:dd.MM HH:mm} {s.Ogun.OgunTipi.Metin()}: {s.Ogun.Aciklama}" +
                                      (s.Ogun.GlutenKazasi ? " (gluten kazası)" : ""),
                s.KullaniciNotu ?? "")).ToList(),

            Tahliller = tahliller.Select(t => new RaporTahlilSatiri(
                $"{t.Tarih:dd.MM.yyyy}", t.TestAdi, $"{t.Deger:0.###} {t.Birim}".Trim(),
                $"{t.RefAlt:0.###} – {t.RefUst:0.###}", DurumMetni(t.Durum), t.Durum != TahlilSonucDurumu.Normal)).ToList()
        };
    }
}
