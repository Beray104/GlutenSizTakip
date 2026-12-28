# Diyagramlar

GlutenSiz Takip'in veritabanı (ER), sınıf ve davranış (UML) diyagramları ile proje takvimi. Diyagramlar projedeki gerçek koddan ve migration anlık görüntüsünden (`GlutenSizContextModelSnapshot.cs`) çıkarıldı.

Her diyagramın altında [Mermaid](https://mermaid.js.org/) kaynağı var; GitHub bu kaynağı doğrudan çizer, kod değişirse diyagram metin olarak güncellenebilir.


## ER diyagramı (veritabanı)

Veritabanındaki 12 tablo ve aralarındaki ilişkiler. Tablolar EF Core Code-First ile C# sınıflarından üretildi; sütun türleri ve uzunlukları `TabloAyarlari.cs` içindeki Fluent API ayarlarından gelir.

| İlişki | Tür | Silme davranışı |
|---|---|---|
| `Ogunler` → `Semptomlar` | bire-çok, isteğe bağlı (`OgunId` boş olabilir) | Öğün silinirse semptom kalır, bağlantısı kopar (`SetNull`) |
| `Restoranlar` → `RestoranYorumlari` | bire-çok | Restoran silinince yorumları da silinir (`Cascade`) |
| `Takviyeler` → `TakviyeAlimlari` | bire-çok | Takviye silinince alım kayıtları da silinir (`Cascade`) |

Kısaltmalar: **PK** birincil anahtar, **FK** yabancı anahtar, **UK** tekil (unique) index. Şiddet ve puan için 1–5 aralığı, randevuda bitişin başlangıçtan sonra olması veritabanı düzeyinde CHECK kısıtıyla da korunur.

![ER diyagramı (veritabanı)](er-diyagrami.png)

<details>
<summary>Mermaid kaynağı</summary>

```mermaid
erDiagram
    Ogunler |o--o{ Semptomlar : "bir öğünün semptomları (silinince SetNull)"
    Restoranlar ||--o{ RestoranYorumlari : "yorumlar (silinince Cascade)"
    Takviyeler ||--o{ TakviyeAlimlari : "günlük alımlar (silinince Cascade)"
    Ogunler {
        int Id PK
        nvarchar(1000) Aciklama
        bit GlutenKazasi
        nvarchar(500) KullaniciNotu  "boş olabilir"
        int OgunTipi
        datetime2 Tarih
    }
    Semptomlar {
        int Id PK
        nvarchar(500) KullaniciNotu  "boş olabilir"
        int OgunId FK "boş olabilir"
        int SemptomTipi
        int Siddet  "Siddet BETWEEN 1 AND 5"
        datetime2 Tarih
    }
    Tahliller {
        int Id PK
        nvarchar(30) Birim
        decimal(12,3) Deger
        nvarchar(500) KullaniciNotu  "boş olabilir"
        decimal(12,3) RefAlt
        decimal(12,3) RefUst
        datetime2 Tarih
        nvarchar(100) TestAdi
    }
    Urunler {
        int Id PK
        nvarchar(200) Ad
        nvarchar(14) Barkod UK
        datetime2 EklenmeTarihi
        int GlutenDurumu
        nvarchar(4000) Icindekiler  "boş olabilir"
        int Kaynak
        nvarchar(100) Marka  "boş olabilir"
    }
    Restoranlar {
        int Id PK
        nvarchar(120) Ad
        int AyriFritoz
        int AyriHazirlikAlani
        int BilgiliPersonel
        bit GlutensizIddiasi
        nvarchar(60) MutfakTuru  "boş olabilir"
        nvarchar(500) Not  "boş olabilir"
        nvarchar(60) Semt  "boş olabilir"
        int Sertifika
    }
    RestoranYorumlari {
        int Id PK
        nvarchar(1000) Metin
        int Puan  "Puan BETWEEN 1 AND 5"
        int RestoranId FK
        bit SemptomYasandi
        date Tarih
        nvarchar(60) Yazar
    }
    Takviyeler {
        int Id PK
        nvarchar(100) Ad
        bit Aktif
        date BaslangicTarihi
        nvarchar(50) Doz  "boş olabilir"
        nvarchar(500) Not  "boş olabilir"
        time Saat  "boş olabilir"
    }
    TakviyeAlimlari {
        int Id PK
        int TakviyeId FK
        datetime2 Tarih
    }
    Randevular {
        int Id PK
        datetime2 Baslangic
        nvarchar(150) Baslik
        datetime2 Bitis  "Bitis > Baslangic"
        nvarchar(100) Doktor  "boş olabilir"
        nvarchar(500) Not  "boş olabilir"
        bit Tamamlandi
        int Tur
        nvarchar(150) Yer  "boş olabilir"
    }
    SohbetMesajlari {
        int Id PK
        nvarchar(max) Icerik
        int Rol
        datetime2 Tarih
    }
    MakaleDurumlari {
        int Id PK
        bit Favori
        nvarchar(60) MakaleKodu UK
        datetime2 OkunmaTarihi  "boş olabilir"
    }
    Kullanicilar {
        int Id PK
        nvarchar(50) Ad UK
        datetime2 KayitTarihi
        binary(32) SifreOzeti
        binary(16) SifreTuzu
    }
```

</details>

## UML 1: Sağlık kayıtları ve kalıtım

Tarihi olan sağlık kayıtlarının ortak atası `abstract KayitBase`. Ortak alanlar (`Tarih`, `KullaniciNotu`) ve doğrulama burada; her alt sınıf `OzetGetir()` metodunu kendine göre yazar (abstract → override). Geçersiz bir değer girildiğinde `DogrulamaHatasi` fırlatılır.

![UML 1: Sağlık kayıtları ve kalıtım](uml-1-kalitim.png)

<details>
<summary>Mermaid kaynağı</summary>

```mermaid
classDiagram
    direction TB
    class IEntity {
        <<interface>>
        +int Id
    }
    class IRaporlanabilir {
        <<interface>>
        +string RaporBolumu
        +RaporSatiri() string
    }
    class KayitBase {
        <<abstract>>
        -DateTime _tarih
        -string _kullaniciNotu
        +int Id
        +DateTime Tarih
        +string KullaniciNotu
        +OzetGetir()* string
        +ZorunluAlanlariKontrolEt() void
        +ToString() string
    }
    class OgunKaydi {
        +OgunTipi OgunTipi
        +string Aciklama
        +bool GlutenKazasi
        +List~SemptomKaydi~ Semptomlar
        +OzetGetir() string
        +ZorunluAlanlariKontrolEt() void
        +RaporSatiri() string
    }
    class SemptomKaydi {
        +SemptomTipi SemptomTipi
        +int Siddet
        +int? OgunId
        +OgunKaydi Ogun
        +OzetGetir() string
        +RaporSatiri() string
    }
    class TahlilKaydi {
        +string TestAdi
        +decimal Deger
        +decimal RefAlt
        +decimal RefUst
        +string Birim
        +ReferansAraligiAyarla(alt, ust) void
        +OzetGetir() string
        +ZorunluAlanlariKontrolEt() void
        +RaporSatiri() string
    }
    class Exception
    class DogrulamaHatasi {
        +string AlanAdi
    }

    IEntity <|.. KayitBase : uygular
    KayitBase <|-- OgunKaydi
    KayitBase <|-- SemptomKaydi
    KayitBase <|-- TahlilKaydi
    IRaporlanabilir <|.. OgunKaydi
    IRaporlanabilir <|.. SemptomKaydi
    IRaporlanabilir <|.. TahlilKaydi
    OgunKaydi "0..1" o-- "*" SemptomKaydi : semptomlar
    Exception <|-- DogrulamaHatasi
    KayitBase ..> DogrulamaHatasi : geçersiz değerde fırlatır
```

</details>

## UML 2: Diğer varlıklar

Tarih tabanlı olmayan varlıklar doğrudan `IEntity` arayüzünü uygular. PDF raporuna giren takviye ve randevular ayrıca `IRaporlanabilir` arayüzünü uygular.

![UML 2: Diğer varlıklar](uml-2-diger-varliklar.png)

<details>
<summary>Mermaid kaynağı</summary>

```mermaid
classDiagram
    direction TB
    class IEntity {
        <<interface>>
        +int Id
    }
    class IRaporlanabilir {
        <<interface>>
        +string RaporBolumu
        +RaporSatiri() string
    }
    class Urun {
        +string Barkod
        +string Ad
        +string Icindekiler
        +GlutenDurumu GlutenDurumu
        +UrunKaynagi Kaynak
    }
    class Restoran {
        +string Ad
        +KontrolDurumu AyriFritoz
        +KontrolDurumu AyriHazirlikAlani
        +bool GlutensizIddiasi
        +List~RestoranYorumu~ Yorumlar
    }
    class RestoranYorumu {
        +int RestoranId
        +int Puan
        +bool SemptomYasandi
    }
    class Takviye {
        +string Ad
        +string Doz
        +bool Aktif
        +List~TakviyeAlimi~ Alimlar
    }
    class TakviyeAlimi {
        +int TakviyeId
        +DateTime Tarih
    }
    class Randevu {
        +string Baslik
        +DateTime Baslangic
        +DateTime Bitis
        +bool Tamamlandi
    }
    class SohbetMesaji {
        +SohbetRolu Rol
        +string Icerik
    }
    class MakaleDurumu {
        +string MakaleKodu
        +bool Favori
    }
    class Kullanici {
        +string Ad
        +byte[] SifreOzeti
        +byte[] SifreTuzu
    }

    IEntity <|.. Urun
    IEntity <|.. Restoran
    IEntity <|.. RestoranYorumu
    IEntity <|.. Takviye
    IEntity <|.. TakviyeAlimi
    IEntity <|.. Randevu
    IEntity <|.. SohbetMesaji
    IEntity <|.. MakaleDurumu
    IEntity <|.. Kullanici
    IRaporlanabilir <|.. Takviye
    IRaporlanabilir <|.. Randevu
    Restoran "1" *-- "*" RestoranYorumu : yorumlar
    Takviye "1" *-- "*" TakviyeAlimi : alımlar
```

</details>

## UML 3: Veri erişimi ve iş katmanı

Generic `Repository<T>` tek sınıfla bütün tabloların ekleme, listeleme, güncelleme ve silme işlerini yapar. `SemptomRepository` yalnızca temel sorguyu override eder (bağlı öğünü de getirmek için). İş katmanındaki `KayitServisiBase<T>` repository'yi arayüz olarak yapıcıdan alır (bağımlılık enjeksiyonu).

![UML 3: Veri erişimi ve iş katmanı](uml-3-veri-erisim.png)

<details>
<summary>Mermaid kaynağı</summary>

```mermaid
classDiagram
    direction TB
    class IRepository~T~ {
        <<interface>>
        +Listele(filtre) List~T~
        +GetirId(id) T
        +VarMi(kosul) bool
        +Ekle(kayit) T
        +Guncelle(kayit) void
        +Sil(id) void
    }
    class Repository~T~ {
        #ContextOlustur() GlutenSizContext
        #Sorgu(db) IQueryable~T~
        #Calistir(islem) TSonuc
    }
    class SemptomRepository {
        #Sorgu(db) IQueryable~SemptomKaydi~
    }
    class GlutenSizContext {
        +DbSet~OgunKaydi~ Ogunler
        +DbSet~SemptomKaydi~ Semptomlar
        +... 12 DbSet
        #OnConfiguring(options) void
        #OnModelCreating(builder) void
    }
    class DbContext {
        <<EF Core>>
    }
    class KayitServisiBase~T~ {
        <<abstract>>
        #IRepository~T~ Repo
        +Listele(baslangic, bitis) List~T~
        +Ekle(kayit) T
        +Guncelle(kayit) void
        +Sil(id) void
        #Dogrula(kayit) void
        #KaydetmeyeHazirla(kayit) void
    }
    class OgunServisi
    class SemptomServisi
    class TahlilServisi

    IRepository~T~ <|.. Repository~T~ : uygular
    Repository~T~ <|-- SemptomRepository : kalıtım
    DbContext <|-- GlutenSizContext
    Repository~T~ ..> GlutenSizContext : her işlemde açar
    KayitServisiBase~T~ o-- IRepository~T~ : yapıcıdan alır
    KayitServisiBase~T~ <|-- OgunServisi
    KayitServisiBase~T~ <|-- SemptomServisi
    KayitServisiBase~T~ <|-- TahlilServisi
```

</details>

## UML 4: Dış servisler (Gemini, Open Food Facts)

İnternet servisleri arayüzlerin arkasındadır; iş katmanı yalnızca `IYapayZekaServisi` ve `IUrunBilgiServisi` arayüzlerini tanır. Başka bir yapay zekâ ya da ürün veritabanına geçmek için yalnızca yeni bir sınıf yazmak yeterlidir.

![UML 4: Dış servisler (Gemini, Open Food Facts)](uml-4-dis-servisler.png)

<details>
<summary>Mermaid kaynağı</summary>

```mermaid
classDiagram
    direction TB
    class IYapayZekaServisi {
        <<interface>>
        +string ModelAdi
        +bool Hazir
        +SohbetEtAsync(talimat, mesajlar) Task~string~
        +GorseliYorumlaAsync(talimat, gorsel, mime) Task~string~
    }
    class GeminiServisi {
        -string _anahtar
        -DenemeliGonderAsync(govde) Task~string~
    }
    class IUrunBilgiServisi {
        <<interface>>
        +string KaynakAdi
        +BarkodlaAraAsync(barkod) Task~DisUrunBilgisi~
    }
    class OpenFoodFactsServisi {
        -HttpClient Istemci$
    }
    class AsistanServisi {
        +SoruSorAsync(soru) Task~SohbetMesaji~
        +KisiselBaglamOlustur() string
    }
    class EtiketAnalizServisi {
        +FotograftanOkuAsync(dosyaYolu) Task~EtiketAnalizSonucu~
    }
    class UrunServisi {
        +InternettenAraAsync(barkod) Task~Urun~
        +GlutenDurumuBelirle(bilgi)$ GlutenDurumu
    }
    class DisServisHatasi
    class Exception

    IYapayZekaServisi <|.. GeminiServisi : uygular
    IUrunBilgiServisi <|.. OpenFoodFactsServisi : uygular
    AsistanServisi o-- IYapayZekaServisi
    EtiketAnalizServisi o-- IYapayZekaServisi
    UrunServisi o-- IUrunBilgiServisi
    Exception <|-- DisServisHatasi
```

</details>

## UML 5: Arayüz katmanı

Bütün ekranlar `abstract ModulBase`'den türer ve ana pencerede (`AnaForm`) yan menüden açılır. Ana pencereden önce `GirisForm` gösterilir. Kayıt ekleme, düzenleme ve silme olan ekranlar ayrıca `ICrudModul` arayüzünü uygular; başlık şeridindeki Yeni ve Düzenle düğmeleri bu arayüz üzerinden çalışır. Tablolu ekranlar `ITopluSilme` ile kutucukla seçilen birden fazla kaydı siler; tek kayıt silen Takvim yalnızca `ICrudModul` kullanır. Tablosu olan ekranlar `IExcelAktarim` ile listelerini Excel'e aktarır. `TakviyeHatirlatici` saati geçen takviyeleri Windows bildirimiyle hatırlatır.

![UML 5: Arayüz katmanı](uml-5-arayuz.png)

<details>
<summary>Mermaid kaynağı</summary>

```mermaid
classDiagram
    direction TB
    class GirisForm {
        -KullaniciServisi _servis
        +Kullanici GirisYapan
        -HazirlaAsync() Task
        -DevamEtAsync() Task
    }
    class XtraForm {
        <<DevExpress>>
    }
    class FluentDesignForm {
        <<DevExpress>>
    }
    class XtraUserControl {
        <<DevExpress>>
    }
    class AnaForm {
        -AccordionControl _menu
        -ModulBase _aktifModul
        -ModulAc(modul) void
        -KayitIslemi(islem) void
        -SecilenleriSil() void
        -ExceleAktar() void
    }
    class ModulBase {
        <<abstract>>
        +string Baslik*
        +string Aciklama
        +Yenile()* void
        +event VeriDegisti
        +event BaskaModulIstendi
        #VeriDegistiBildir() void
        #BaskaModulAc(modul) void
    }
    class ICrudModul {
        <<interface>>
        +YeniKayit() void
        +SeciliyiDuzenle() void
        +SeciliyiSil() void
    }
    class ITopluSilme {
        <<interface>>
        +GridView SilmeTablosu
        +KayitAdi(satir) string
        +KaydiSil(satir) void
    }
    class SecimModu {
        <<sealed>>
        +List~object~ Secilenler
        +event SecimDegisti
        +Bitir() void
    }
    class IExcelAktarim {
        <<interface>>
        +GridView ExcelTablosu
    }
    class TakviyeHatirlatici {
        <<sealed, IDisposable>>
        +event Tiklandi
        +Baslat() void
        -KontrolEt() void
    }
    class DashboardModul
    class AsistanModul
    class ColyakKartiModul
    class SupheliYiyecekModul
    class MakaleModul
    class UrunKontrolModul
    class OgunGunluguModul
    class SemptomTakibiModul
    class TahlilTakibiModul
    class TakviyeModul
    class TakvimModul
    class RestoranModul

    XtraForm <|-- GirisForm
    GirisForm ..> AnaForm : giriş başarılıysa açılır
    FluentDesignForm <|-- AnaForm
    XtraUserControl <|-- ModulBase
    AnaForm o-- ModulBase : açık modül
    AnaForm *-- EkranBasligi : başlık şeridi
    AnaForm o-- SecimModu : silme sırasında
    AnaForm ..> ITopluSilme
    AnaForm ..> IExcelAktarim
    AnaForm *-- TakviyeHatirlatici : takviye bildirimi
    ModulBase <|-- DashboardModul
    ModulBase <|-- AsistanModul
    ModulBase <|-- MakaleModul
    ModulBase <|-- ColyakKartiModul
    ModulBase <|-- SupheliYiyecekModul
    IExcelAktarim <|.. SupheliYiyecekModul
    ModulBase <|-- UrunKontrolModul
    ModulBase <|-- OgunGunluguModul
    ModulBase <|-- SemptomTakibiModul
    ModulBase <|-- TahlilTakibiModul
    ModulBase <|-- TakviyeModul
    ModulBase <|-- TakvimModul
    ModulBase <|-- RestoranModul
    ICrudModul <|.. UrunKontrolModul
    ICrudModul <|.. OgunGunluguModul
    ICrudModul <|.. SemptomTakibiModul
    ICrudModul <|.. TahlilTakibiModul
    ICrudModul <|.. TakviyeModul
    ICrudModul <|.. TakvimModul
    ICrudModul <|.. RestoranModul
    note for ITopluSilme "Takvim dışındaki altı<br/>kayıt ekranı uygular"
    note for IExcelAktarim "Aynı altı ekran ve<br/>Yiyecek Analizi uygular"
```

</details>

## UML 6: Kartlar ve OOP örnekleri

Üst sınıf `YuvarlakKart` kartın çerçevesini çizer; alt sınıflar yalnızca içini (`IcerikCiz`) override eder. `SeriHedefi` ve `SemptomHaftasi` birer **struct**; `SemptomHaftasi` `>`, `<` ve `+` operatörlerini **aşırı yükler**, `GunlukDurumListesi` güne sıra ya da tarihle ulaşan iki **indeksleyici** sunar.

![UML 6: Kartlar ve OOP örnekleri](uml-6-ana-sayfa.png)

<details>
<summary>Mermaid kaynağı</summary>

```mermaid
classDiagram
    direction TB
    class Panel {
        <<WinForms>>
    }
    class YuvarlakKart {
        #KenarRengi Color
        #ZeminFircasi(alan) Brush
        #OnPaint(e) void
        #IcerikCiz(g, yol) void
    }
    class EkranBasligi {
        #ZeminFircasi(alan) Brush
        +DugmeEkle(metin, ikon, anaDugme, islem) SimpleButton
        +Goster(baslik, aciklama, dugmeler) void
        #IcerikCiz(g, yol) void
    }
    class OzetKutusu {
        +Goster(deger, detay, renk) void
        #IcerikCiz(g, yol) void
    }
    class KarsilamaPaneli {
        +event SeriTiklandi
        +DugmeEkle(metin, ikon, islem) void
        +Goster(seri, altMetin) void
        #IcerikCiz(g, yol) void
    }
    class ColyakKarti {
        +Goster(metin, ad) void
        +Ciz(g, alan) void
        +ResimOlustur() Bitmap
        #IcerikCiz(g, yol) void
    }
    class KartMetni {
        <<record>>
        +string Dil
        +string Baslik
        +IReadOnlyList~KartMetni~ Diller$
    }
    class SeriHedefi {
        <<struct>>
        +int Gun
        +int Hedef
        +double Oran
        +Hesapla(gun)$ SeriHedefi
    }
    class SemptomHaftasi {
        <<struct>>
        +int Sayi
        +double OrtalamaSiddet
        +operator>(a, b)$ bool
        +operator<(a, b)$ bool
        +operator+(hafta, gun)$ SemptomHaftasi
    }
    class GunlukDurumListesi {
        <<sealed>>
        +this[int sira] GunlukDurum
        +this[DateTime tarih] GunlukDurum
    }
    class DashboardServisi {
        +OzetGetir() DashboardOzeti
        -HaftaOzeti(gunler, sonGun)$ SemptomHaftasi
    }
    class DashboardModul

    Panel <|-- YuvarlakKart
    YuvarlakKart <|-- EkranBasligi
    YuvarlakKart <|-- OzetKutusu
    YuvarlakKart <|-- KarsilamaPaneli
    YuvarlakKart <|-- ColyakKarti
    ColyakKarti --> KartMetni : seçilen dil
    DashboardModul *-- "4" OzetKutusu
    DashboardModul *-- KarsilamaPaneli
    DashboardModul --> DashboardServisi
    KarsilamaPaneli --> SeriHedefi
    DashboardServisi ..> SemptomHaftasi : hesaplar
    DashboardServisi ..> GunlukDurumListesi : oluşturur
```

</details>

## UML 7: Kullanım senaryoları (Use-Case)

Uygulamanın tek kullanıcısı vardır; internet servisleri ise yardımcı aktörlerdir. Bütün işlemler giriş yapıldıktan sonra açılır.

![UML 7: Kullanım senaryoları (Use-Case)](uml-7-use-case.png)

<details>
<summary>Mermaid kaynağı</summary>

```mermaid
flowchart LR
    K["👤<br/>Çölyak hastası<br/>(kullanıcı)"]
    subgraph S["GlutenSiz Takip"]
        direction TB
        U1(["Hesap oluşturma ve giriş"])
        U2(["Ana sayfada özeti görme"])
        U3(["Öğün kaydetme"])
        U4(["Semptom kaydetme"])
        U5(["Tahlil sonuçlarını izleme"])
        U6(["Takviye alımını işaretleme"])
        U7(["Randevu planlama"])
        U8(["Ürünü barkodla sorgulama"])
        U9(["Etiketi fotoğrafla kontrol etme"])
        U10(["Restoran riskini değerlendirme"])
        U11(["Makale okuma"])
        U12(["Asistana soru sorma"])
        U13(["Sağlık raporunu PDF alma"])
        U14(["Yiyecek analizini inceleme"])
        U15(["Çölyak kartı hazırlama"])
        U16(["Listeyi Excel'e aktarma"])
        U17(["Takviye bildirimi alma"])
    end
    G["🌐<br/>Google Gemini"]
    O["🌐<br/>Open Food Facts"]
    K --- U1 & U2 & U3 & U4 & U5 & U6 & U7 & U8 & U9 & U10 & U11 & U12 & U13 & U14 & U15 & U16 & U17
    U8 --- O
    U9 --- G
    U12 --- G
```

</details>

## UML 8: Etkinlik diyagramı (Activity) – barkodla ürün kontrolü

Barkod önce yerel veritabanında, yoksa Open Food Facts'te aranır. İnternetten gelen ürün kendiliğinden kaydedilmez; kullanıcı etiketle karşılaştırıp onaylar.

![UML 8: Etkinlik diyagramı (Activity) – barkodla ürün kontrolü](uml-8-activity.png)

<details>
<summary>Mermaid kaynağı</summary>

```mermaid
flowchart TD
    A((" ")) --> B(["Barkodu gir veya okut"])
    B --> C(["Kayıtlı ürünlerde ara"])
    C --> D{"Kayıtlı mı?"}
    D -- "Evet" --> E(["Gluten durumunu göster"])
    D -- "Hayır" --> F(["Open Food Facts'te ara"])
    F --> G{"Bulundu mu?"}
    G -- "Hayır" --> H(["'Kayıtlı değil' uyarısını göster"])
    H --> I(["Kullanıcı etiketi okuyup ürünü elle girer"])
    G -- "Evet" --> J(["Alerjen ve içindekileri tara"])
    J --> K{"Gluten kaynağı var mı?"}
    K -- "Var" --> L(["Gluten içerir"])
    K -- "Eser miktar / riskli ifade" --> M(["Riskli"])
    K -- "Yok, glutensiz etiketli" --> N(["Glutensiz"])
    K -- "Yok, etiket de yok" --> O(["Bilinmiyor"])
    L & M & N & O --> P(["Sonucu göster, etiketle karşılaştırmayı hatırlat"])
    P --> Q{"Kullanıcı kaydetsin mi?"}
    I --> R(["Ürünü veritabanına kaydet"])
    Q -- "Evet" --> R
    R --> E
    E --> Z((("&nbsp;")))
    Q -- "Hayır" --> Z
    style A fill:#2E7D32
    style Z fill:#2E7D32
```

</details>

## UML 9: Sıralama diyagramı (Sequence) – giriş

Uygulama açılınca veritabanı arka planda hazırlanır, sonra kullanıcı giriş yapar. Şifrenin kendisi hiçbir yerde saklanmaz; yalnızca özetler karşılaştırılır.

![UML 9: Sıralama diyagramı (Sequence) – giriş](uml-9-sequence.png)

<details>
<summary>Mermaid kaynağı</summary>

```mermaid
sequenceDiagram
    actor K as Kullanıcı
    participant F as GirisForm
    participant V as VeritabaniServisi
    participant S as KullaniciServisi
    participant O as SifreOzetleyici
    participant R as Repository#lt;Kullanici#gt;
    participant A as AnaForm
    K->>F: Uygulamayı açar
    F->>V: Hazirla()
    V-->>F: Migration'lar uygulandı
    F->>S: KayitliKullanici()
    S->>R: Listele()
    R-->>S: Kullanıcı
    S-->>F: Kullanıcı
    F-->>K: "Merhaba" ekranı
    K->>F: Şifreyi yazar, Giriş yap
    F->>S: GirisYap(ad, sifre)
    S->>R: Listele()
    R-->>S: Kullanıcı (özet, tuz)
    S->>O: Dogrula(sifre, ozet, tuz)
    O-->>S: doğru / yanlış
    alt Şifre doğru
        S-->>F: Kullanıcı
        F->>A: Giriş başarılı, Program.cs ana pencereyi açar
        A-->>K: Ana sayfa
    else Ad veya şifre yanlış
        S--xF: DogrulamaHatasi
        F-->>K: "Kullanıcı adı veya şifre hatalı."
    end
```

</details>

## UML 10: Etkileşim diyagramı (Interaction) – asistana soru

Nesnelerin asistana sorulan bir soruda birbirine gönderdiği mesajlar, numara sırasıyla. Gemini cevap veremezse kaydedilen soru geri silinir.

![UML 10: Etkileşim diyagramı (Interaction) – asistana soru](uml-10-interaction.png)

<details>
<summary>Mermaid kaynağı</summary>

```mermaid
flowchart LR
    K["👤 Kullanıcı"]
    M["<u>:AsistanModul</u>"]
    A["<u>:AsistanServisi</u>"]
    R["<u>:Repository&lt;SohbetMesaji&gt;</u>"]
    H["<u>:OgunServisi</u><br/><u>:SemptomServisi</u><br/><u>:TahlilServisi</u>"]
    G["<u>:GeminiServisi</u>"]
    K -- "1: soruyu yazar" --> M
    M -- "2: SoruSorAsync(soru)" --> A
    A -- "3: Ekle(soru)<br/>4: Listele() – geçmiş" --> R
    A -- "5: son kayıtları al" --> H
    A -- "6: SohbetEtAsync(talimat, mesajlar)" --> G
    G -- "7: cevap" --> A
    A -- "8: Ekle(cevap)" --> R
    A -- "9: cevap mesajı" --> M
    M -- "10: mesaj balonu" --> K
```

</details>

## Proje takvimi (Gantt)

Tarihler deponun commit geçmişinden alındı; 29 Aralık ve sonrası plandır.

![Proje takvimi (Gantt)](gantt.png)

<details>
<summary>Mermaid kaynağı</summary>

```mermaid
%%{init: {"gantt": {"fontSize": 20, "sectionFontSize": 20, "barHeight": 32, "barGap": 6, "leftPadding": 210, "rightPadding": 60, "topPadding": 60}, "themeCSS": ".tick text{font-size:16px} .titleText{font-size:24px}"}}%%
gantt
    title GlutenSiz Takip proje takvimi (Aralık 2026)
    dateFormat YYYY-MM-DD
    axisFormat %d.%m
    tickInterval 2day
    todayMarker off
    section Altyapı
    Entities, DataAccess, Business katmanları :2026-12-04, 1d
    section Temel ekranlar
    Öğün Günlüğü ve Semptom Takibi            :2026-12-05, 1d
    Tahlil Takibi ve Ürün Kontrol             :2026-12-07, 1d
    section Dış servisler
    Open Food Facts ve Gemini asistan         :2026-12-08, 1d
    Etiket fotoğrafı analizi                  :2026-12-09, 1d
    section Özet ve rapor
    Ana sayfa ve PDF sağlık raporu            :2026-12-10, 1d
    section Ek modüller
    Örnek veri ve Takviye takibi              :2026-12-12, 1d
    Kontrol takvimi                           :2026-12-13, 1d
    Restoranlar                               :2026-12-14, 1d
    Makaleler                                 :2026-12-15, 2d
    section Tasarım ve giriş
    Yan menü, logo, tema ve grafikler         :2026-12-16, 3d
    Giriş ekranı                              :2026-12-21, 6d
    Ana sayfa ve tasarım yenileme             :2026-12-26, 2d
    Kart, Excel, yiyecek analizi, bildirim    :2026-12-28, 1d
    section Belgeleme ve teslim
    README, ekran görüntüleri, ER ve UML      :2026-12-19, 2d
    Kurulum dosyası ve yeni diyagramlar       :2026-12-27, 2d
    Yazılı rapor                              :2026-12-28, 1d
    Test ve sunum provası                     :2026-12-29, 1d
    Sunum                                     :milestone, 2026-12-30, 0d
```

</details>
