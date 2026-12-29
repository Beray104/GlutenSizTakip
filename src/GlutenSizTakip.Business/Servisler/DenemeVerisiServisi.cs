using GlutenSizTakip.Entities.Abstract;
using GlutenSizTakip.Entities.Concrete;
using GlutenSizTakip.Entities.Enums;

namespace GlutenSizTakip.Business.Servisler;

/// <summary>Örnek veri ekleme sonucunda kaç kayıt oluşturulduğu.</summary>
public record DenemeVerisiSonucu(int Ogun, int Semptom, int Tahlil, int Urun, int Takviye, int Randevu, int Restoran)
{
    public int Toplam => Ogun + Semptom + Tahlil + Urun + Takviye + Randevu + Restoran;
}

/// <summary>
/// Uygulamayı tanıtmak (demo) ve ekranları dolu görmek için gerçekçi örnek kayıtlar oluşturur.
/// - Son 45 günün öğünleri; aralarında 3 gluten kazası,
/// - kazalardan birkaç saat sonra başlayan ve o öğüne bağlı semptomlar, ara sıra hafif semptomlar,
/// - 3 kontrolde iyileşme gösteren tahliller (glutensiz diyetle tTG-IgA düşer, ferritin yükselir),
/// - birkaç örnek ürün,
/// - 3 takviye ve son 45 günün alım geçmişi (ara sıra unutulmuş günlerle),
/// - geçmiş (tamamlanmış) ve yaklaşan doktor / tahlil / diyetisyen randevuları,
/// - yorumlarıyla birlikte hayalî restoranlar (gerçek işletme adı kullanılmaz).
/// Örnek kayıtların notu <see cref="Isaret"/> ile başlar; böylece gerçek kayıtlara dokunmadan silinebilir.
/// Kayıtlar normal servislerle eklenir, yani doğrulama kuralları örnek veride de çalışır.
/// </summary>
public class DenemeVerisiServisi
{
    public const string Isaret = "[Örnek]";
    public const int GunSayisi = 45;

    /// <summary>Örnek ürün barkodları 200 ile başlar (mağaza içi kodlar için ayrılmış aralık; gerçek ürünle çakışmaz).</summary>
    private const string BarkodOneki = "20000000";

    private readonly OgunServisi _ogunler;
    private readonly SemptomServisi _semptomlar;
    private readonly TahlilServisi _tahliller;
    private readonly UrunServisi _urunler;
    private readonly TakviyeServisi _takviyeler;
    private readonly RandevuServisi _randevular;
    private readonly RestoranServisi _restoranlar;

    public DenemeVerisiServisi()
        : this(new OgunServisi(), new SemptomServisi(), new TahlilServisi(), new UrunServisi(),
               new TakviyeServisi(), new RandevuServisi(), new RestoranServisi()) { }

    public DenemeVerisiServisi(OgunServisi ogunler, SemptomServisi semptomlar, TahlilServisi tahliller,
                               UrunServisi urunler, TakviyeServisi takviyeler, RandevuServisi randevular,
                               RestoranServisi restoranlar)
    {
        _restoranlar = restoranlar;
        _randevular = randevular;
        _takviyeler = takviyeler;
        _ogunler = ogunler;
        _semptomlar = semptomlar;
        _tahliller = tahliller;
        _urunler = urunler;
    }

    private static bool OrnekMi(KayitBase k) => k.KullaniciNotu?.StartsWith(Isaret) == true;

    private static string Not(string? metin = null) => metin == null ? Isaret : $"{Isaret} {metin}";

    /// <summary>Veritabanında daha önce eklenmiş örnek veri var mı?</summary>
    public bool OrnekVeriVarMi() =>
        _ogunler.Listele().Any(OrnekMi) || _tahliller.Listele().Any(OrnekMi) ||
        _takviyeler.Listele().Any(t => t.Not?.StartsWith(Isaret) == true) ||
        _randevular.Listele().Any(r => r.Not?.StartsWith(Isaret) == true) ||
        _restoranlar.Listele().Any(r => r.Not?.StartsWith(Isaret) == true);

    public DenemeVerisiSonucu Ekle()
    {
        // Aynı rastgelelik her seferinde aynı veriyi üretir (demo her bilgisayarda aynı görünür).
        var rnd = new Random(219);
        int ogunSayisi = 0, semptomSayisi = 0;

        // Kazaların günleri (bugünden kaç gün önce) ve o gün gluten içeren öğün.
        var kazalar = new Dictionary<int, (OgunTipi Tip, string Ne, string NotMetni)>
        {
            [38] = (OgunTipi.OgleYemegi, "Arkadaşlarla dışarıda mercimek çorbası ve ekmek", "Çorbaya un katılmış olabilir"),
            [21] = (OgunTipi.AksamYemegi, "Restoranda ızgara köfte, pilav", "Köftede ekmek içi varmış"),
            [9] = (OgunTipi.AraOgun, "İş yerinde ikram edilen kek", "Glutensiz sandım, sormadım")
        };

        for (int gunOnce = GunSayisi - 1; gunOnce >= 1; gunOnce--)
        {
            DateTime gun = DateTime.Today.AddDays(-gunOnce);
            foreach ((OgunTipi tip, int saat) in new[] { (OgunTipi.Kahvalti, 8), (OgunTipi.OgleYemegi, 13), (OgunTipi.AksamYemegi, 19) })
            {
                bool kaza = kazalar.TryGetValue(gunOnce, out var k) && k.Tip == tip;
                var ogun = new OgunKaydi
                {
                    Tarih = gun.AddHours(saat).AddMinutes(rnd.Next(0, 45)),
                    OgunTipi = tip,
                    Aciklama = kaza ? k.Ne : Sec(rnd, Menuler[tip]),
                    GlutenKazasi = kaza,
                    KullaniciNotu = Not(kaza ? k.NotMetni : null)
                };
                _ogunler.Ekle(ogun);
                ogunSayisi++;
                if (kaza)
                    semptomSayisi += KazaSemptomlariEkle(ogun, rnd);
            }

            // Ara öğün: kaza günü kesin, diğer günler ara sıra.
            bool araKaza = kazalar.TryGetValue(gunOnce, out var ak) && ak.Tip == OgunTipi.AraOgun;
            if (araKaza || rnd.NextDouble() < 0.4)
            {
                var ara = new OgunKaydi
                {
                    Tarih = gun.AddHours(16).AddMinutes(rnd.Next(0, 50)),
                    OgunTipi = OgunTipi.AraOgun,
                    Aciklama = araKaza ? ak.Ne : Sec(rnd, Menuler[OgunTipi.AraOgun]),
                    GlutenKazasi = araKaza,
                    KullaniciNotu = Not(araKaza ? ak.NotMetni : null)
                };
                _ogunler.Ekle(ara);
                ogunSayisi++;
                if (araKaza)
                    semptomSayisi += KazaSemptomlariEkle(ara, rnd);
            }

            // Kazadan bağımsız, hafif ve seyrek semptomlar (gerçek hayattaki gibi).
            if (!kazalar.ContainsKey(gunOnce) && !kazalar.ContainsKey(gunOnce + 1) && rnd.NextDouble() < 0.15)
            {
                _semptomlar.Ekle(new SemptomKaydi
                {
                    Tarih = gun.AddHours(rnd.Next(10, 22)),
                    SemptomTipi = Sec(rnd, new[] { SemptomTipi.Yorgunluk, SemptomTipi.BasAgrisi, SemptomTipi.Siskinlik }),
                    Siddet = rnd.Next(1, 3),
                    KullaniciNotu = Not()
                });
                semptomSayisi++;
            }
        }

        int tahlilSayisi = TahlilleriEkle();
        int urunSayisi = UrunleriEkle();
        int takviyeSayisi = TakviyeleriEkle(rnd);
        int randevuSayisi = RandevulariEkle();
        return new DenemeVerisiSonucu(ogunSayisi, semptomSayisi, tahlilSayisi, urunSayisi, takviyeSayisi, randevuSayisi, RestoranlariEkle());
    }

    /// <summary>Gluten kazasından 3–30 saat sonra başlayan, kazaya bağlı 3–4 semptom.</summary>
    private int KazaSemptomlariEkle(OgunKaydi ogun, Random rnd)
    {
        (SemptomTipi Tip, int SaatSonra, int Siddet, string? NotMetni)[] liste =
        {
            (SemptomTipi.Siskinlik, 3, 4, "Yemekten birkaç saat sonra başladı"),
            (SemptomTipi.KarinAgrisi, 5, rnd.Next(4, 6), null),
            (SemptomTipi.Ishal, 14, 3, null),
            (SemptomTipi.Yorgunluk, 28, 3, "Ertesi gün halsizlik")
        };
        int adet = rnd.NextDouble() < 0.5 ? 3 : 4;
        int eklenen = 0;
        foreach (var s in liste.Take(adet))
        {
            DateTime tarih = ogun.Tarih.AddHours(s.SaatSonra).AddMinutes(rnd.Next(0, 50));
            if (tarih > DateTime.Now)
                continue;
            _semptomlar.Ekle(new SemptomKaydi
            {
                Tarih = tarih,
                SemptomTipi = s.Tip,
                Siddet = s.Siddet,
                OgunId = ogun.Id,
                KullaniciNotu = Not(s.NotMetni)
            });
            eklenen++;
        }
        return eklenen;
    }

    /// <summary>
    /// Üç kontrol (yaklaşık 6 ay, 3 ay ve 1 hafta önce). Değerler glutensiz diyetle iyileşen bir hastayı yansıtır:
    /// tTG-IgA yüksekten normale iner, ferritin / D vitamini / hemoglobin yükselir; ferritin hâlâ biraz düşük.
    /// B12 bunlardan ayrı olarak yaklaşık ayda bir ölçülür ve dalgalı seyreder.
    /// </summary>
    private int TahlilleriEkle()
    {
        int[] gunlerOnce = { 180, 90, 6 };
        (string Test, decimal Alt, decimal Ust, decimal[] Degerler)[] testler =
        {
            ("tTG-IgA", 0, 10, new[] { 64m, 22m, 8m }),
            ("Ferritin", 13, 150, new[] { 6m, 9m, 12m }),
            ("Hemoglobin", 12, 16, new[] { 10.9m, 11.8m, 12.6m }),
            ("D vitamini (25-OH)", 30, 100, new[] { 12m, 24m, 33m })
        };

        // B12 daha sık ölçülür: takviye aksadıkça düşen, düzenli alındıkça yükselen dalgalı bir seyir.
        (int GunOnce, decimal Deger)[] b12Olcumleri =
        {
            (180, 168m), (150, 390m), (120, 240m), (90, 510m), (60, 330m), (32, 610m), (6, 450m)
        };

        int adet = 0;
        for (int i = 0; i < gunlerOnce.Length; i++)
        {
            foreach (var t in testler)
            {
                TahlilEkle(gunlerOnce[i], t.Test, t.Degerler[i], t.Alt, t.Ust);
                adet++;
            }
        }
        foreach (var (gunOnce, deger) in b12Olcumleri)
        {
            TahlilEkle(gunOnce, "B12 vitamini", deger, 200, 900);
            adet++;
        }
        return adet;
    }

    private void TahlilEkle(int gunOnce, string test, decimal deger, decimal alt, decimal ust)
    {
        var kayit = new TahlilKaydi
        {
            Tarih = DateTime.Today.AddDays(-gunOnce).AddHours(9),
            TestAdi = test,
            Deger = deger,
            Birim = TahlilServisi.YayginTestler[test],
            KullaniciNotu = Not()
        };
        kayit.ReferansAraligiAyarla(alt, ust);
        _tahliller.Ekle(kayit);
    }

    private int UrunleriEkle()
    {
        (string Ad, string Marka, GlutenDurumu Durum, string Icindekiler)[] urunler =
        {
            ("Pirinç patlağı (örnek)", "Örnek Marka", GlutenDurumu.Glutensiz, "Esmer pirinç, tuz."),
            ("Glutensiz ekmek (örnek)", "Örnek Fırın", GlutenDurumu.Glutensiz, "Mısır nişastası, pirinç unu, su, maya, tuz. Glutensizdir."),
            ("Yulaf ezmesi (örnek)", "Örnek Marka", GlutenDurumu.Riskli, "Yulaf ezmesi. Buğday işlenen tesiste üretilmiştir, eser miktarda gluten içerebilir."),
            ("Tam buğday kraker (örnek)", "Örnek Marka", GlutenDurumu.GlutenIcerir, "Tam buğday unu, bitkisel yağ, tuz, maya."),
            ("Mısır cipsi (örnek)", "Örnek Marka", GlutenDurumu.Riskli, "Mısır, ayçiçek yağı, tuz. Eser miktarda buğday içerebilir.")
        };

        int adet = 0;
        for (int i = 0; i < urunler.Length; i++)
        {
            string barkod = BarkodOneki + (i + 1).ToString("D5");
            if (_urunler.GetirBarkod(barkod) != null)
                continue;
            var u = urunler[i];
            _urunler.Ekle(new Urun
            {
                Barkod = barkod,
                Ad = u.Ad,
                Marka = u.Marka,
                GlutenDurumu = u.Durum,
                Icindekiler = u.Icindekiler,
                Kaynak = UrunKaynagi.Manuel
            });
            adet++;
        }
        return adet;
    }

    /// <summary>
    /// Doktorun önerdiği 3 takviye. Geçmiş günlerin çoğunda alınmış, arada unutulmuş günler var (gerçekçi uyum %80–95).
    /// Bugünkü alım işaretlenmez: demoda "Bugün alındı" kutusuna tıklanarak gösterilebilir.
    /// </summary>
    private int TakviyeleriEkle(Random rnd)
    {
        (string Ad, string Doz, int Saat, double UnutmaOlasiligi, string NotMetni)[] liste =
        {
            ("Demir", "1 tablet", 8, 0.15, "Aç karnına, portakal suyuyla"),
            ("D vitamini", "1000 IU", 9, 0.08, "Kahvaltıdan sonra"),
            ("B12 vitamini", "1 dilaltı tablet", 21, 0.20, "Akşam yemeğinden sonra")
        };
        foreach (var t in liste)
        {
            Takviye takviye = _takviyeler.Ekle(new Takviye
            {
                Ad = t.Ad,
                Doz = t.Doz,
                Saat = TimeSpan.FromHours(t.Saat),
                BaslangicTarihi = DateTime.Today.AddDays(-GunSayisi),
                Aktif = true,
                Not = Not(t.NotMetni)
            });
            for (int gunOnce = GunSayisi; gunOnce >= 1; gunOnce--)
                if (rnd.NextDouble() >= t.UnutmaOlasiligi)
                    _takviyeler.AlimEkle(takviye.Id, DateTime.Today.AddDays(-gunOnce).AddHours(t.Saat).AddMinutes(rnd.Next(0, 40)));
        }
        return liste.Length;
    }

    /// <summary>
    /// Tahlil günleriyle uyumlu randevular: 6 ay / 3 ay / 1 hafta önceki tahliller ve kontroller (tamamlandı),
    /// ileride bir kontrol, bir diyetisyen görüşmesi ve 3 ay sonraki tahlil.
    /// </summary>
    private int RandevulariEkle()
    {
        DateTime Gun(int fark, int saat, int dakika = 0) => DateTime.Today.AddDays(fark).AddHours(saat).AddMinutes(dakika);
        (RandevuTuru Tur, string Baslik, DateTime Bas, int Dakika, string? Yer, string? Doktor, string? NotMetni)[] liste =
        {
            (RandevuTuru.Tahlil, "Kan tahlili (tTG-IgA, ferritin, B12, D vitamini)", Gun(-180, 8, 30), 30, "Örnek Hastanesi Laboratuvarı", null, "Aç karnına"),
            (RandevuTuru.DoktorKontrolu, "Gastroenteroloji kontrolü", Gun(-176, 10), 30, "Örnek Hastanesi", "Dr. Örnek Hekim", "Tahlil sonuçları değerlendirildi, takviyeler başlandı"),
            (RandevuTuru.Tahlil, "Kontrol tahlili", Gun(-90, 8, 30), 30, "Örnek Hastanesi Laboratuvarı", null, null),
            (RandevuTuru.Diyetisyen, "Diyetisyen görüşmesi", Gun(-60, 14), 45, "Örnek Beslenme Polikliniği", null, "Gizli gluten kaynakları konuşuldu"),
            (RandevuTuru.Tahlil, "Kontrol tahlili", Gun(-6, 8, 30), 30, "Örnek Hastanesi Laboratuvarı", null, null),
            (RandevuTuru.DoktorKontrolu, "Gastroenteroloji kontrolü", Gun(5, 10, 30), 30, "Örnek Hastanesi", "Dr. Örnek Hekim", "Son tahlil sonuçlarını ve PDF raporu götür"),
            (RandevuTuru.Diyetisyen, "Diyetisyen görüşmesi", Gun(19, 15), 45, "Örnek Beslenme Polikliniği", null, null),
            (RandevuTuru.Tahlil, "3 aylık kontrol tahlili", Gun(84, 8, 30), 30, "Örnek Hastanesi Laboratuvarı", null, "Aç karnına")
        };
        foreach (var r in liste)
        {
            _randevular.Ekle(new Randevu
            {
                Tur = r.Tur,
                Baslik = r.Baslik,
                Baslangic = r.Bas,
                Bitis = r.Bas.AddMinutes(r.Dakika),
                Yer = r.Yer,
                Doktor = r.Doktor,
                Tamamlandi = r.Bas < DateTime.Now,
                Not = Not(r.NotMetni)
            });
        }
        return liste.Length;
    }

    private int RestoranlariEkle()
    {
        var liste = OrnekRestoranlar.Olustur();
        foreach (var (restoran, yorumlar) in liste)
        {
            restoran.Not = Not(restoran.Not);
            _restoranlar.Ekle(restoran);
            foreach (RestoranYorumu yorum in yorumlar)
            {
                yorum.RestoranId = restoran.Id;
                _restoranlar.YorumEkle(yorum);
            }
        }
        return liste.Count;
    }

    /// <summary>Sadece örnek kayıtları siler; kullanıcının kendi kayıtlarına dokunmaz. Silinen kayıt sayısını döner.</summary>
    public int Sil()
    {
        int adet = 0;
        // Önce semptomlar (öğüne bağlı olabilirler), sonra öğünler.
        foreach (SemptomKaydi s in _semptomlar.Listele().Where(OrnekMi)) { _semptomlar.Sil(s.Id); adet++; }
        foreach (OgunKaydi o in _ogunler.Listele().Where(OrnekMi)) { _ogunler.Sil(o.Id); adet++; }
        foreach (TahlilKaydi t in _tahliller.Listele().Where(OrnekMi)) { _tahliller.Sil(t.Id); adet++; }
        foreach (Restoran r in _restoranlar.Listele().Where(r => r.Not?.StartsWith(Isaret) == true))
        {
            _restoranlar.Sil(r.Id);   // yorumları da silinir (cascade)
            adet++;
        }
        foreach (Randevu r in _randevular.Listele().Where(r => r.Not?.StartsWith(Isaret) == true))
        {
            _randevular.Sil(r.Id);
            adet++;
        }
        foreach (Takviye t in _takviyeler.Listele().Where(t => t.Not?.StartsWith(Isaret) == true))
        {
            _takviyeler.Sil(t.Id);   // alım geçmişi de silinir (cascade)
            adet++;
        }
        foreach (Urun u in _urunler.Listele().Where(u => u.Barkod.StartsWith(BarkodOneki) && u.Ad.EndsWith("(örnek)")))
        {
            _urunler.Sil(u.Id);
            adet++;
        }
        return adet;
    }

    private static readonly Dictionary<OgunTipi, string[]> Menuler = new()
    {
        [OgunTipi.Kahvalti] = new[]
        {
            "Haşlanmış yumurta, beyaz peynir, domates, salatalık, zeytin",
            "Glutensiz ekmek, peynir, bal",
            "Menemen, glutensiz ekmek",
            "Pirinç patlağı, fıstık ezmesi, muz",
            "Omlet, avokado, domates"
        },
        [OgunTipi.OgleYemegi] = new[]
        {
            "Pirinç pilavı, tavuk sote, salata",
            "Kuru fasulye, pirinç pilavı, cacık",
            "Izgara balık, haşlanmış patates, roka",
            "Glutensiz makarna, domates sos",
            "Mercimek çorbası (evde, unsuz), yoğurt",
            "Karnıyarık, pilav"
        },
        [OgunTipi.AksamYemegi] = new[]
        {
            "Fırında tavuk, sebze, yeşil salata",
            "Zeytinyağlı taze fasulye, pilav, yoğurt",
            "Etli nohut, pirinç pilavı",
            "Izgara köfte (evde, ekmeksiz), közlenmiş biber",
            "Sebze çorbası, omlet",
            "Somon, kinoa salatası"
        },
        [OgunTipi.AraOgun] = new[]
        {
            "Elma, ceviz",
            "Yoğurt, muz",
            "Glutensiz kurabiye",
            "Mısır patlağı",
            "Kuru kayısı, fındık"
        }
    };

    private static T Sec<T>(Random rnd, T[] liste) => liste[rnd.Next(liste.Length)];
}
