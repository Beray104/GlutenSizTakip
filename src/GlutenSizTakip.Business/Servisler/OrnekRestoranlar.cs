using GlutenSizTakip.Entities.Concrete;
using GlutenSizTakip.Entities.Enums;
using static GlutenSizTakip.Entities.Enums.KontrolDurumu;

namespace GlutenSizTakip.Business.Servisler;

/// <summary>
/// Demo için HAYALÎ restoranlar ve yorumlar. Gerçek işletmelerle ilgisi yoktur; adları da bunu belli eder.
/// Her restoran risk hesabının farklı bir durumunu gösterir.
/// </summary>
internal static class OrnekRestoranlar
{
    public static List<(Restoran Restoran, List<RestoranYorumu> Yorumlar)> Olustur() => new()
    {
        // Bütün kontroller olumlu, semptom yok → düşük risk
        (Yer("Örnek Glutensiz Mutfak", "Merkez", "Ev yemekleri", true, Evet, Evet, Evet, Evet, "Mutfağın tamamı glutensiz"),
            new()
            {
                Yorum("Deniz", 12, 5, false, "Mutfağa hiç un girmediğini söylediler, hazırlık alanını da gösterdiler. Hiç sorun yaşamadım."),
                Yorum("Ege", 48, 5, false, "Glutensiz mantı buldum sonunda! Personel çölyağın ne olduğunu biliyor."),
                Yorum("Umut", 95, 4, false, "Çeşit az ama içim rahat yedim.")
            }),

        // Kontroller olumlu ama bir kişi semptom bildirmiş → orta risk
        (Yer("Örnek Sahil Balık", "Sahil", "Balık", true, Evet, Evet, Evet, Bilinmiyor, "Balıklar unsuz ızgarada istenebiliyor"),
            new()
            {
                Yorum("Derya", 20, 5, false, "Izgarayı folyoyla kapladılar, çok özenliydiler."),
                Yorum("Toprak", 33, 2, true, "Salatadan sonra akşam şişkinlik ve karın ağrısı oldu. Sosta un olabilir."),
                Yorum("Deniz", 70, 4, false, "Sade ızgara levrek yedim, sorun olmadı.")
            }),

        // Glutensiz iddiası var, puanı yüksek ama ortak fritöz ve semptomlar → yüksek risk
        (Yer("Örnek Burger Evi", "Üniversite", "Burger", true, Hayir, Hayir, Bilinmiyor, Hayir, "Menüde \"glutensiz burger\" yazıyor"),
            new()
            {
                Yorum("Ege", 9, 2, true, "Ekmek glutensizdi ama patatesler nugget'larla aynı yağda kızarıyor. Gece çok kötüydüm."),
                Yorum("Çınar", 27, 5, false, "Lezzet harika, glutensiz ekmeği çok başarılı."),
                Yorum("Umut", 41, 3, true, "Aynı tezgâhta hazırladılar, ertesi gün ishal oldum."),
                Yorum("Nehir", 60, 5, false, "Çölyak değilim ama arkadaşım için glutensiz seçenek olması güzel.")
            }),

        // İddia var ama kimse kontrolleri sormamış → bilgi yetersiz
        (Yer("Örnek Kampüs Kafe", "Üniversite", "Kafe", true, Bilinmiyor, Bilinmiyor, Bilinmiyor, Bilinmiyor, "Vitrinde \"glutensiz kek\" etiketi var"),
            new()
            {
                Yorum("Nehir", 15, 4, false, "Glutensiz kek güzeldi ama normal keklerle aynı vitrinde duruyor.")
            }),

        // Personel bilgisiz, iddia yok → orta risk
        (Yer("Örnek Ocakbaşı", "Çarşı", "Kebap / ızgara", false, Evet, Evet, Hayir, Hayir, "Pilavda şehriye olabilir, sorun"),
            new()
            {
                Yorum("Toprak", 30, 3, false, "Şiş yedim, sorun olmadı ama garson glutenin ne olduğunu bilmiyordu.")
            }),

        // Pastane: un havada → yüksek risk
        (Yer("Örnek Çarşı Fırını", "Çarşı", "Fırın / pastane", true, Hayir, Bilinmiyor, Hayir, Hayir, "Glutensiz ekmek aynı fırında pişiyor"),
            new()
            {
                Yorum("Derya", 18, 1, true, "Glutensiz ekmek aldım ama aynı tezgâhta un vardı. İki saat sonra karın ağrısı başladı.")
            })
    };

    private static Restoran Yer(string ad, string semt, string mutfak, bool iddia, KontrolDurumu hazirlik,
                                KontrolDurumu fritoz, KontrolDurumu personel, KontrolDurumu sertifika, string not) => new()
    {
        Ad = ad,
        Semt = semt,
        MutfakTuru = mutfak,
        GlutensizIddiasi = iddia,
        AyriHazirlikAlani = hazirlik,
        AyriFritoz = fritoz,
        BilgiliPersonel = personel,
        Sertifika = sertifika,
        Not = not
    };

    private static RestoranYorumu Yorum(string yazar, int gunOnce, int puan, bool semptom, string metin) => new()
    {
        Yazar = yazar,
        Tarih = DateTime.Today.AddDays(-gunOnce),
        Puan = puan,
        SemptomYasandi = semptom,
        Metin = metin
    };
}
