# Rapor Notları

Yazılı rapor için geliştirme sırasında tutulan notlar.

## Yapay zekâ kullanımı (kod yardımı)
| Tarih | Ne yapıldı |
|---|---|
| 04.12.2026 | Proje iskeleti (4 katmanlı solution, .gitignore, README) Claude yardımıyla oluşturuldu. |
| 04.12.2026 | Entity sınıfları (KayitBase, OgunKaydi, SemptomKaydi, TahlilKaydi, Urun, DogrulamaHatasi) Claude yardımıyla tasarlandı. |
| 04.12.2026 | DataAccess katmanı (GlutenSizContext, tablo ayarları, IRepository&lt;T&gt; / Repository&lt;T&gt;, ilk migration) Claude yardımıyla yazıldı. |

## Karşılaşılan zorluklar ve çözümler
| Tarih | Sorun | Çözüm |
|---|---|---|
| 04.12.2026 | GitHub'a push yapılamadı (403 hatası). | Bilgisayardaki GitHub CLI başka bir hesapla (brykr) giriş yapmıştı. `gh auth login` ile Beray104 hesabı eklendi. |
| 04.12.2026 | DevExpress şablonu .NET 8 ile geldi, .NET 8'in desteği bitmişti. | Tüm projeler .NET 10'a geçirildi. |
