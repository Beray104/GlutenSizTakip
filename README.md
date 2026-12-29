<p align="center">
  <img src="src/GlutenSizTakip.UI/Kaynaklar/logo.svg" width="96" alt="GlutenSiz Takip logosu">
</p>

<h1 align="center">GlutenSiz Takip – Çölyak Sağlık Takip Sistemi</h1>

<p align="center">
  Çölyak hastalarının beslenmesini, semptomlarını, tahlillerini ve dışarıda yemek risklerini<br>
  tek yerden takip etmesini sağlayan masaüstü uygulaması.<br>
  <i>YMH Nesne Tabanlı Programlama dersi dönem projesi</i>
</p>

> [!IMPORTANT]
> Uygulama **teşhis koymaz ve tıbbi tavsiye vermez**. Kayıt tutar, görselleştirir ve gerektiğinde doktora gitmeyi hatırlatır.
> Hiçbir ürünü ya da restoranı "güvenli" ilan etmez; en iyi sonuç "düşük risk"tir.

![Ana sayfa](docs/ekran-goruntuleri/ana-sayfa.png)

## Özellikler

| Ekran | Ne yapar |
|---|---|
| **Giriş** | İlk açılışta hesap oluşturma, sonra şifreyle giriş; şifrenin kendisi değil PBKDF2 özeti saklanır |
| **Ana Sayfa** | Hızlı ekleme düğmeleri, hedefli kazasız gün halkası, haftalık semptomlar, referans dışı tahliller, bugünkü takviyeler ve sonraki randevu kartları; son 30 günün semptom şiddeti ve gluten kazaları grafiği |
| **Ürün Kontrol** | Barkodla ürün sorgulama ([Open Food Facts](https://world.openfoodfacts.org)), içindekiler listesinden gluten analizi, **etiket fotoğrafını yapay zekâyla okuma** |
| **Öğün Günlüğü** | Öğün kaydı ve gluten kazası işaretleme |
| **Semptomlar** | 1–5 şiddetle semptom kaydı, isteğe bağlı olarak bir öğünle ilişkilendirme |
| **Yiyecek Analizi** | Yedikten sonraki 48 saat içinde semptom görülen yiyecekleri sayarak karşılaştırır, nedeniyle birlikte listeler |
| **Tahliller** | tTG-IgA, ferritin, B12, D vitamini vb. sonuçlar; referans aralığı dışındakiler renkli, zaman içindeki değişim grafikte |
| **Takviyeler** | Günlük takviye listesi, "bugün alındı" işareti; uygulama açıkken saati geçenler için **Windows bildirimi** |
| **Takvim** | Doktor ve tahlil randevuları (DevExpress Scheduler) |
| **Restoranlar** | Restoran yorumları ve **açıklamalı çapraz bulaş riski** hesabı (ortak fritöz, ayrı hazırlık alanı, semptom bildirimleri) |
| **Çölyak Kartı** | Restoranda gösterilecek kart: Türkçe, İngilizce, Almanca, Fransızca ve İspanyolca; resim olarak kaydetme ve yazdırma |
| **Makaleler** | Kaynaklı bilgilendirme yazıları, arama, okundu ve favori takibi |
| **Asistan** | Kullanıcının kendi kayıtlarını bilen yapay zekâ sohbet asistanı (Google Gemini) |
| **Sağlık Raporu (PDF)** | Doktora götürülecek özet rapor (DevExpress XtraReports) |

Tablolu ekranlarda **Sil** düğmesi kutucukları açar; birden fazla kayıt seçilip tek onayla silinebilir. **Excel** düğmesi listeyi arama ve sıralamasıyla `.xlsx` dosyasına aktarır. Referans dışı tahliller ve saati geçen takviyeler yan menüde sayıyla gösterilir.

## Ekran görüntüleri

<sub>Görüntülerdeki kayıtlar uygulamanın <b>Örnek veri</b> özelliğiyle yüklenen deneme verileridir. Büyütmek için görsele tıklayın.</sub>

<table>
  <tr>
    <td width="50%" valign="top"><a href="docs/ekran-goruntuleri/urun-kontrol.png"><img src="docs/ekran-goruntuleri/urun-kontrol.png" alt="Ürün Kontrol"></a><br><b>Ürün Kontrol</b><br><sub>Barkod sorgulama, gluten durumu ve bilginin kaynağı</sub></td>
    <td width="50%" valign="top"><a href="docs/ekran-goruntuleri/restoranlar.png"><img src="docs/ekran-goruntuleri/restoranlar.png" alt="Restoranlar"></a><br><b>Restoranlar</b><br><sub>Çapraz bulaş riski ve nedenleri, kontroller, yorumlar</sub></td>
  </tr>
  <tr>
    <td width="50%" valign="top"><a href="docs/ekran-goruntuleri/ogun-gunlugu.png"><img src="docs/ekran-goruntuleri/ogun-gunlugu.png" alt="Öğün Günlüğü"></a><br><b>Öğün Günlüğü</b><br><sub>Tarih aralığına göre öğünler, gluten kazaları etiketli</sub></td>
    <td width="50%" valign="top"><a href="docs/ekran-goruntuleri/semptomlar.png"><img src="docs/ekran-goruntuleri/semptomlar.png" alt="Semptomlar"></a><br><b>Semptomlar</b><br><sub>Şiddet yıldızlarla, ilişkili öğün ve dönem özeti</sub></td>
  </tr>
  <tr>
    <td width="50%" valign="top"><a href="docs/ekran-goruntuleri/tahliller.png"><img src="docs/ekran-goruntuleri/tahliller.png" alt="Tahliller"></a><br><b>Tahliller</b><br><sub>Referans dışı sonuçlar renkli, seçili testin geçmiş grafiği</sub></td>
    <td width="50%" valign="top"><a href="docs/ekran-goruntuleri/takviyeler.png"><img src="docs/ekran-goruntuleri/takviyeler.png" alt="Takviyeler"></a><br><b>Takviyeler</b><br><sub>Bugün alınacaklar, saati geçenler ve 30 günlük uyum</sub></td>
  </tr>
  <tr>
    <td width="50%" valign="top"><a href="docs/ekran-goruntuleri/takvim.png"><img src="docs/ekran-goruntuleri/takvim.png" alt="Takvim"></a><br><b>Takvim</b><br><sub>Doktor ve tahlil randevuları, yaklaşan randevular listesi</sub></td>
    <td width="50%" valign="top"><a href="docs/ekran-goruntuleri/makaleler.png"><img src="docs/ekran-goruntuleri/makaleler.png" alt="Makaleler"></a><br><b>Makaleler</b><br><sub>Kaynaklı bilgilendirme yazıları, arama, okundu ve favori</sub></td>
  </tr>
  <tr>
    <td width="50%" valign="top"><a href="docs/ekran-goruntuleri/asistan.png"><img src="docs/ekran-goruntuleri/asistan.png" alt="Asistan"></a><br><b>Asistan</b><br><sub>Kullanıcının kayıtlarını bilen Gemini destekli sohbet</sub></td>
    <td width="50%" valign="top"><a href="docs/ekran-goruntuleri/saglik-raporu.png"><img src="docs/ekran-goruntuleri/saglik-raporu.png" alt="Sağlık Raporu (PDF)"></a><br><b>Sağlık Raporu (PDF)</b><br><sub>Doktora götürülecek özet raporun ilk sayfası</sub></td>
  </tr>
  <tr>
    <td width="50%" valign="top"><a href="docs/ekran-goruntuleri/yiyecek-analizi.png"><img src="docs/ekran-goruntuleri/yiyecek-analizi.png" alt="Yiyecek Analizi"></a><br><b>Yiyecek Analizi</b><br><sub>Semptomlardan önce sık yenen yiyecekler ve nedenleri</sub></td>
    <td width="50%" valign="top"><a href="docs/ekran-goruntuleri/colyak-karti.png"><img src="docs/ekran-goruntuleri/colyak-karti.png" alt="Çölyak Kartı"></a><br><b>Çölyak Kartı</b><br><sub>Restoranda gösterilecek kart, 5 dilde</sub></td>
  </tr>
  <tr>
    <td width="50%" valign="top"><a href="docs/ekran-goruntuleri/giris.png"><img src="docs/ekran-goruntuleri/giris.png" alt="Giriş ekranı"></a><br><b>Giriş</b><br><sub>Şifreyle giriş; ilk açılışta hesap oluşturulur</sub></td>
    <td width="50%" valign="top"></td>
  </tr>
</table>

## Kullanılan teknolojiler

- **C# / .NET 10**, Windows Forms
- **DevExpress WinForms 26.1**: FluentDesignForm, AccordionControl, GridControl, ChartControl, SchedulerControl, XtraReports
- **SQL Server LocalDB** + **Entity Framework Core 10** (Code-First, migration'lar)
- **Google Gemini API**: sohbet asistanı ve etiket fotoğrafı analizi
- **Open Food Facts API**: barkodla ürün bilgisi

## Mimari

Proje dört katmandan oluşur. Her katman yalnızca altındakini tanır; arayüz veritabanına doğrudan erişemez.

```
GlutenSizTakip.slnx
└── src
    ├── GlutenSizTakip.UI          → DevExpress ekranları ve formlar
    │        ↓
    ├── GlutenSizTakip.Business    → iş kuralları ve servisler (risk hesabı, doğrulama, rapor, asistan)
    │        ↓
    ├── GlutenSizTakip.DataAccess  → EF Core DbContext, generic Repository, migration'lar, dış servisler
    │        ↓
    └── GlutenSizTakip.Entities    → varlık sınıfları, enum'lar, özel hata sınıfı
```

ER diyagramı, UML diyagramları (sınıf, use-case, activity, sequence, interaction) ve proje takvimi: **[docs/diyagramlar](docs/diyagramlar/README.md)**

<p align="center">
  <a href="docs/diyagramlar/README.md"><img src="docs/diyagramlar/uml-1-kalitim.png" alt="UML: sağlık kayıtları ve kalıtım" width="560"></a>
</p>

### Nesne yönelimli tasarım

| Kavram | Projede nerede |
|---|---|
| **Kapsülleme** | Varlıklarda `private` alan + kontrollü property (`SemptomKaydi.Siddet` 1–5 dışını, `KayitBase.Tarih` gelecek tarihi kabul etmez) |
| **Kalıtım** | `OgunKaydi`, `SemptomKaydi`, `TahlilKaydi` → `abstract KayitBase`; `DogrulamaHatasi` → `Exception`; ekranlar → `ModulBase`; `OzetKutusu`, `KarsilamaPaneli`, `EkranBasligi`, `ColyakKarti` → `YuvarlakKart` |
| **Çok biçimlilik** | `OzetGetir()` ve `ZorunluAlanlariKontrolEt()` override'ları; `KayitServisiBase<T>.Ekle()` türü bilmeden doğru doğrulamayı çağırır |
| **Soyutlama / arayüz** | `IEntity`, `IRaporlanabilir`, `IRepository<T>`, `IYapayZekaServisi`, `ICrudModul`, `ITopluSilme`, `IExcelAktarim` |
| **Generic yapılar** | `Repository<T> where T : class, IEntity`, `KayitServisiBase<T> where T : KayitBase` |
| **Struct ve operatör aşırı yükleme** | `SeriHedefi`; `SemptomHaftasi` için `>`, `<` ve `+` |
| **İndeksleyici** | `GunlukDurumListesi`: sıra numarasıyla ve tarihle erişim |
| **Olaylar** | `ModulBase.VeriDegisti`, `SecimModu.SecimDegisti`, `TakviyeHatirlatici.Tiklandi` |
| **Özel hata yönetimi** | `DogrulamaHatasi`, `VeriErisimHatasi`, `DisServisHatasi`; arayüz hata türüne göre farklı mesaj gösterir |

## Kurulum ve çalıştırma

### Gereksinimler

- Windows 10/11
- **Visual Studio 2026** ve şu iş yükleri: *.NET masaüstü geliştirme*, *Veri depolama ve işleme* (SQL Server LocalDB bununla gelir)
- **DevExpress WinForms 26.1** (lisans veya deneme sürümü)
- İsteğe bağlı: Google Gemini API anahtarı (asistan ve fotoğraf analizi için)

### Adımlar

1. Depoyu klonlayın ve `GlutenSizTakip.slnx` dosyasını Visual Studio ile açın.
2. `GlutenSizTakip.UI` projesini başlangıç projesi yapın.
3. **Yapay zekâ özellikleri için:** `src/GlutenSizTakip.UI/appsettings.example.json` dosyasını aynı klasöre `appsettings.local.json` adıyla kopyalayın ve anahtarınızı yazın:
   ```json
   {
     "GeminiApiAnahtari": "BURAYA_GEMINI_API_ANAHTARINIZI_YAZIN",
     "GeminiModeli": "gemini-3.5-flash-lite",
     "BaglantiCumlesi": ""
   }
   ```
   Anahtar [Google AI Studio](https://aistudio.google.com/apikey) üzerinden ücretsiz alınabilir. `appsettings.local.json` `.gitignore`'da olduğu için depoya yüklenmez.
4. **F5** ile çalıştırın ve ilk açılışta bir kullanıcı adı ile şifre belirleyin. Veritabanı (`GlutenSizTakipDb`) ilk açılışta LocalDB üzerinde **otomatik oluşturulur** ve migration'lar uygulanır; elle bir şey yapmanız gerekmez.
5. Ekranları dolu görmek için ana pencerede **Ctrl+Shift+D** tuşlarına basıp onaylayın; hayalî örnek kayıtlar eklenir. Aynı kısayol örnek kayıtları siler, kendi kayıtlarınıza dokunmaz.

> [!NOTE]
> - Anahtar girilmezse uygulama yine çalışır; yalnızca Asistan ve "Fotoğrafla kontrol" devre dışı kalır.
> - Farklı bir SQL Server kullanmak için `BaglantiCumlesi` alanına kendi bağlantı cümlenizi yazabilirsiniz. Boş bırakılırsa `(localdb)\MSSQLLocalDB` kullanılır.
> - İlk açılışta LocalDB'nin uyanması birkaç saniye sürebilir.

## Veri ve gizlilik

- Tüm kayıtlar **yalnızca bilgisayarınızdaki** LocalDB veritabanında tutulur.
- Asistan kullanıldığında son günlerin özet kayıtları yanıt üretmek için Google Gemini'ye gönderilir.
- Örnek verideki restoranlar ve ürünler **hayalîdir**.
