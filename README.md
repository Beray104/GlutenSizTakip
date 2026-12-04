# GlutenSiz Takip – Çölyak Sağlık Takip Sistemi

Çölyak hastalarının beslenmesini, tahlillerini ve semptomlarını tek yerden takip etmesini sağlayan masaüstü uygulaması.
YMH Nesne Tabanlı Programlama dersi dönem projesi.

> Uygulama teşhis koymaz; takip eder, görselleştirir ve doktora gitmeyi hatırlatır.

## Kullanılan teknolojiler
- C# / .NET 10, Windows Forms
- DevExpress WinForms 26.1
- SQL Server LocalDB + Entity Framework Core
- Google Gemini API (yapay zekâ chatbot)

## Proje yapısı
```
GlutenSizTakip.slnx
└── src
    ├── GlutenSizTakip.Entities    → varlık sınıfları (Urun, Ogun, Semptom...)
    ├── GlutenSizTakip.DataAccess  → veritabanı erişimi (EF Core)
    ├── GlutenSizTakip.Business    → iş kuralları ve servisler
    └── GlutenSizTakip.UI          → DevExpress arayüzü
```

## Çalıştırma
1. Visual Studio 2026 ile `GlutenSizTakip.slnx` dosyasını açın.
2. DevExpress WinForms (26.1) kurulu olmalıdır.
3. `GlutenSizTakip.UI` projesini başlangıç projesi yapıp çalıştırın.

_(Veritabanı ve API anahtarı kurulum adımları geliştirme ilerledikçe eklenecek.)_
