# Diyagramlar

GlutenSiz Takip'in veritabanı (ER) ve sınıf (UML) diyagramları. Diyagramlar projedeki gerçek koddan ve migration anlık görüntüsünden (`GlutenSizContextModelSnapshot.cs`) çıkarıldı.

Her diyagramın altında [Mermaid](https://mermaid.js.org/) kaynağı var; GitHub bu kaynağı doğrudan çizer, kod değişirse diyagram metin olarak güncellenebilir.


## ER diyagramı (veritabanı)

Veritabanındaki 11 tablo ve aralarındaki ilişkiler. Tablolar EF Core Code-First ile C# sınıflarından üretildi; sütun türleri ve uzunlukları `TabloAyarlari.cs` içindeki Fluent API ayarlarından gelir.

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

    IEntity <|.. Urun
    IEntity <|.. Restoran
    IEntity <|.. RestoranYorumu
    IEntity <|.. Takviye
    IEntity <|.. TakviyeAlimi
    IEntity <|.. Randevu
    IEntity <|.. SohbetMesaji
    IEntity <|.. MakaleDurumu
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
        +... 11 DbSet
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

Bütün ekranlar `abstract ModulBase`'den türer ve ana pencerede (`AnaForm`) yan menüden açılır. Kayıt ekleme, düzenleme ve silme olan ekranlar ayrıca `ICrudModul` arayüzünü uygular; başlık çubuğundaki Yeni/Düzenle/Sil düğmeleri bu arayüz üzerinden çalışır.

![UML 5: Arayüz katmanı](uml-5-arayuz.png)

<details>
<summary>Mermaid kaynağı</summary>

```mermaid
classDiagram
    direction TB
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
    }
    class ModulBase {
        <<abstract>>
        +string Baslik*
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
    class DashboardModul
    class AsistanModul
    class MakaleModul
    class UrunKontrolModul
    class OgunGunluguModul
    class SemptomTakibiModul
    class TahlilTakibiModul
    class TakviyeModul
    class TakvimModul
    class RestoranModul

    FluentDesignForm <|-- AnaForm
    XtraUserControl <|-- ModulBase
    AnaForm o-- ModulBase : açık modül
    ModulBase <|-- DashboardModul
    ModulBase <|-- AsistanModul
    ModulBase <|-- MakaleModul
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
```

</details>
