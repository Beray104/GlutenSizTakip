using System.Text;
using System.Text.RegularExpressions;
using GlutenSizTakip.DataAccess.DisServisler;
using GlutenSizTakip.DataAccess.Repositories;
using GlutenSizTakip.Entities.Abstract;
using GlutenSizTakip.Entities.Concrete;
using GlutenSizTakip.Entities.Enums;
using GlutenSizTakip.Entities.Exceptions;

namespace GlutenSizTakip.Business.Servisler;

/// <summary>
/// Yapay zekâ asistanı: kullanıcının sorusunu, sohbet geçmişini ve kullanıcının
/// son günlerdeki kayıtlarını (öğün, semptom, tahlil) birlikte yapay zekâya gönderir.
/// Böylece asistan genel bilgi değil, kullanıcının kendi verisine dayalı cevap verir.
/// </summary>
public class AsistanServisi
{
    /// <summary>Asistana kaç günlük kayıt gönderilsin.</summary>
    public const int BaglamGunSayisi = 7;

    /// <summary>Yapay zekâya gönderilecek en fazla geçmiş mesaj (eski mesajlar maliyeti ve süreyi artırır).</summary>
    private const int GonderilecekMesajSayisi = 20;

    /// <summary>Her bölümde en fazla kaç satır gönderilsin (çok kayıt olursa en yenileri).</summary>
    private const int BolumBasinaSatir = 40;

    private const string SistemTalimati = """
        Sen "GlutenSiz Takip" uygulamasının asistanısın. Kullanıcı çölyak hastası.
        Görevin: glutensiz beslenme, çapraz bulaşma, etiket okuma, glutensiz tarif ve öğün önerileri
        konusunda yardımcı olmak ve kullanıcının kendi kayıtlarını (öğün, semptom, tahlil) yorumlamak.

        Kurallar:
        - Türkçe, samimi ve kısa cevap ver (çoğunlukla 3-8 cümle ya da kısa madde listesi).
        - Düz metin yaz. Markdown kullanma (**, #, tablo yok). Madde gerekirse satır başında "• " kullan.
        - Sen doktor değilsin. Teşhis koyma, ilaç veya doz önerme. Tahlil değerlerini sadece
          referans aralığına göre açıkla ve gerekirse doktora danışmasını öner.
        - Şiddetli karın ağrısı, kanlı dışkı, sürekli kusma, ani kilo kaybı gibi alarm belirtilerinde
          hemen doktora başvurmasını söyle.
        - Glutenli ürünü asla "az miktarda olur" diye önerme. Yulafın çapraz bulaşma riski taşıdığını,
          sadece "glutensiz" etiketli yulafın tercih edilmesi gerektiğini unutma.
        - Kullanıcının kayıtları aşağıda verilir. Soruyla ilgiliyse tarihleriyle birlikte bunlara dayan;
          kayıtlarda olmayan bir şeyi uydurma, emin değilsen söyle.
        - Bir ürünün glutensiz olup olmadığından emin değilsen "paketin etiketini kontrol edin" de.
        """;

    private readonly IYapayZekaServisi _yapayZeka;
    private readonly IRepository<SohbetMesaji> _mesajlar;
    private readonly OgunServisi _ogunler;
    private readonly SemptomServisi _semptomlar;
    private readonly TahlilServisi _tahliller;

    public AsistanServisi()
        : this(new GeminiServisi(), new Repository<SohbetMesaji>(),
               new OgunServisi(), new SemptomServisi(), new TahlilServisi()) { }

    public AsistanServisi(IYapayZekaServisi yapayZeka, IRepository<SohbetMesaji> mesajlar,
                          OgunServisi ogunler, SemptomServisi semptomlar, TahlilServisi tahliller)
    {
        _yapayZeka = yapayZeka;
        _mesajlar = mesajlar;
        _ogunler = ogunler;
        _semptomlar = semptomlar;
        _tahliller = tahliller;
    }

    /// <summary>API anahtarı ayarlı mı? Değilse ekran kullanıcıyı bilgilendirir.</summary>
    public bool Hazir => _yapayZeka.Hazir;

    public string ModelAdi => _yapayZeka.ModelAdi;

    /// <summary>Kayıtlı sohbet geçmişi, eskiden yeniye.</summary>
    public List<SohbetMesaji> Gecmis() =>
        _mesajlar.Listele().OrderBy(m => m.Tarih).ThenBy(m => m.Id).ToList();

    /// <summary>
    /// Soruyu kaydeder, yapay zekâdan cevap alır, cevabı da kaydedip döner.
    /// Yapay zekâ cevap veremezse soru da geri silinir (geçmişte cevapsız soru kalmaz).
    /// </summary>
    public async Task<SohbetMesaji> SoruSorAsync(string soru, CancellationToken iptal = default)
    {
        if (string.IsNullOrWhiteSpace(soru))
            throw new DogrulamaHatasi("Soru", "Lütfen bir soru yazın.");

        SohbetMesaji soruMesaji = _mesajlar.Ekle(new SohbetMesaji { Rol = SohbetRolu.Kullanici, Icerik = soru });
        try
        {
            List<YapayZekaMesaji> gonderilecek = Gecmis()
                .TakeLast(GonderilecekMesajSayisi)
                .SkipWhile(m => m.Rol != SohbetRolu.Kullanici)     // geçmiş kullanıcı mesajıyla başlamalı
                .Select(m => new YapayZekaMesaji(m.Rol == SohbetRolu.Kullanici, m.Icerik))
                .ToList();

            string talimat = SistemTalimati + "\n\n" + KisiselBaglamOlustur();
            string cevap = await _yapayZeka.SohbetEtAsync(talimat, gonderilecek, iptal);

            return _mesajlar.Ekle(new SohbetMesaji
            {
                Rol = SohbetRolu.Asistan,
                Icerik = MarkdownTemizle(Kirp(cevap))
            });
        }
        catch
        {
            _mesajlar.Sil(soruMesaji.Id);
            throw;
        }
    }

    /// <summary>Tüm sohbet geçmişini siler.</summary>
    public void GecmisiTemizle()
    {
        foreach (SohbetMesaji m in _mesajlar.Listele())
            _mesajlar.Sil(m.Id);
    }

    /// <summary>
    /// Kullanıcının son günlerdeki kayıtlarını yapay zekânın okuyacağı düz metne çevirir.
    /// Öğün, semptom ve tahlil kayıtları IRaporlanabilir arayüzü sayesinde aynı yöntemle yazılır.
    /// </summary>
    public string KisiselBaglamOlustur()
    {
        var metin = new StringBuilder();
        metin.AppendLine($"=== KULLANICININ KAYITLARI (bugün: {DateTime.Now:dd.MM.yyyy dddd HH:mm}) ===");
        metin.AppendLine($"Kazasız gün serisi: {_ogunler.KazasizGunSerisi()} gün");

        Bolum(metin, $"Son {BaglamGunSayisi} günün öğünleri", _ogunler.SonGunler(BaglamGunSayisi));

        // Semptomlarda ilişkili öğün de yazılsın ki asistan bağlantı kurabilsin.
        List<SemptomKaydi> semptomlar = _semptomlar.SonGunler(BaglamGunSayisi);
        Bolum(metin, $"Son {BaglamGunSayisi} günün semptomları", semptomlar,
              s => s.Ogun == null ? "" : $" (ilişkili öğün: {s.Ogun.Tarih:dd.MM HH:mm} {s.Ogun.OzetGetir()})");

        Bolum(metin, "Her testin en son tahlil sonucu", _tahliller.SonSonuclar());
        return metin.ToString();
    }

    private static void Bolum<T>(StringBuilder metin, string baslik, List<T> kayitlar, Func<T, string>? ek = null)
        where T : IRaporlanabilir
    {
        metin.AppendLine().AppendLine($"{baslik}:");
        if (kayitlar.Count == 0)
        {
            metin.AppendLine("- kayıt yok");
            return;
        }
        foreach (T kayit in kayitlar.Take(BolumBasinaSatir))
            metin.AppendLine($"- {kayit.RaporSatiri()}{ek?.Invoke(kayit)}");
        if (kayitlar.Count > BolumBasinaSatir)
            metin.AppendLine($"- ... ve {kayitlar.Count - BolumBasinaSatir} kayıt daha");
    }

    private static string Kirp(string metin) =>
        metin.Length <= SohbetMesaji.EnFazlaUzunluk ? metin : metin[..(SohbetMesaji.EnFazlaUzunluk - 3)] + "...";

    /// <summary>Model yine de Markdown kullanırsa (**kalın**, # başlık, * madde) düz metne çevirir.</summary>
    public static string MarkdownTemizle(string metin)
    {
        string sonuc = metin.Replace("**", "").Replace("__", "");
        sonuc = Regex.Replace(sonuc, @"^\s*#{1,6}\s*", "", RegexOptions.Multiline);
        sonuc = Regex.Replace(sonuc, @"^(\s*)[\*\-]\s+", "$1• ", RegexOptions.Multiline);
        return sonuc.Trim();
    }
}
