using GlutenSizTakip.Entities.Concrete;
using GlutenSizTakip.Entities.Enums;

namespace GlutenSizTakip.Business.Servisler;

/// <summary>Hesaplanan risk ve kullanıcıya gösterilecek nedenleri.</summary>
public record RiskSonucu(BulasRiski Risk, List<string> Nedenler);

/// <summary>
/// Bir restoranın çapraz bulaş riskini kurallarla hesaplar (yapay zekâ kullanılmaz, sonuç her zaman açıklanabilir).
///
/// Temel ilke: şüphede temkinli olan sonuç kazanır.
/// - Riski YÜKSELTEN bilgi tek başına yeterlidir (ortak fritöz, semptom bildirimi...).
/// - "Düşük risk" için ise bütün temel kontrollerin olumlu olması ve hiç semptom bildirilmemesi gerekir.
/// - Yerin "glutensiz" iddiası, yüksek puan veya sertifika riski tek başına düşürmez.
/// </summary>
public static class BulasRiskiHesaplayici
{
    /// <summary>Bu süre içindeki semptom bildirimleri "yakın tarihli" sayılır.</summary>
    public const int YakinAySayisi = 12;

    public static RiskSonucu Hesapla(Restoran restoran, IReadOnlyCollection<RestoranYorumu> yorumlar)
    {
        var nedenler = new List<string>();
        BulasRiski enAz = BulasRiski.Bilinmiyor;   // olumsuz bilgilerin gerektirdiği en düşük seviye

        void Yukselt(BulasRiski seviye, string neden)
        {
            if (seviye > enAz)
                enAz = seviye;
            nedenler.Add(neden);
        }

        // 1) Semptom bildirimleri
        DateTime sinir = DateTime.Today.AddMonths(-YakinAySayisi);
        int yakin = yorumlar.Count(y => y.SemptomYasandi && y.Tarih >= sinir);
        int eski = yorumlar.Count(y => y.SemptomYasandi && y.Tarih < sinir);
        if (yakin >= 2)
            Yukselt(BulasRiski.Yuksek, $"Son {YakinAySayisi} ayda {yakin} kişi yemekten sonra semptom bildirdi");
        else if (yakin == 1)
            Yukselt(BulasRiski.Orta, $"Son {YakinAySayisi} ayda 1 kişi yemekten sonra semptom bildirdi");
        if (eski > 0)
            Yukselt(BulasRiski.Orta, $"{YakinAySayisi} aydan eski {eski} semptom bildirimi var");

        // 2) Olumsuz kontroller
        if (restoran.AyriHazirlikAlani == KontrolDurumu.Hayir)
            Yukselt(BulasRiski.Yuksek, "Glutensiz yemekler ayrı alanda hazırlanmıyor");
        if (restoran.AyriFritoz == KontrolDurumu.Hayir)
            Yukselt(BulasRiski.Yuksek, "Kızartmalar ortak fritözde yapılıyor");
        if (restoran.BilgiliPersonel == KontrolDurumu.Hayir)
            Yukselt(BulasRiski.Orta, "Personel çapraz bulaş konusunda bilgili değil");
        if (!restoran.GlutensizIddiasi)
            Yukselt(BulasRiski.Orta, "Glutensiz ürün sunduğunu belirtmiyor");

        // 3) Cevabı bilinmeyen temel kontroller
        var bilinmeyenler = new List<string>();
        if (restoran.AyriHazirlikAlani == KontrolDurumu.Bilinmiyor) bilinmeyenler.Add("ayrı hazırlık alanı");
        if (restoran.AyriFritoz == KontrolDurumu.Bilinmiyor) bilinmeyenler.Add("ayrı fritöz");
        if (restoran.BilgiliPersonel == KontrolDurumu.Bilinmiyor) bilinmeyenler.Add("personel bilgisi");
        if (bilinmeyenler.Count > 0)
            nedenler.Add("Bilinmiyor, sorulmalı: " + string.Join(", ", bilinmeyenler));

        if (enAz != BulasRiski.Bilinmiyor)
            return new RiskSonucu(enAz, nedenler);

        // Olumsuz bilgi yok; ama eksik bilgi varsa düşük risk denemez.
        if (bilinmeyenler.Count > 0)
        {
            nedenler.Add("\"Glutensiz ürünümüz var\" demesi tek başına yeterli değil");
            return new RiskSonucu(BulasRiski.Bilinmiyor, nedenler);
        }

        nedenler.Add("Ayrı hazırlık alanı ve ayrı fritöz var, personel bilgili");
        nedenler.Add(yorumlar.Count == 0 ? "Henüz yorum yok" : "Yorumlarda semptom bildirimi yok");
        if (restoran.Sertifika == KontrolDurumu.Evet)
            nedenler.Add("Glutensiz sertifikası var");
        return new RiskSonucu(BulasRiski.Dusuk, nedenler);
    }
}
