using System.ComponentModel;
using System.Drawing.Printing;
using DevExpress.Drawing;
using DevExpress.Drawing.Printing;
using DevExpress.XtraPrinting;
using DevExpress.XtraReports.UI;
using GlutenSizTakip.Business.Servisler;

namespace GlutenSizTakip.UI.Raporlar;

/// <summary>
/// Doktora götürülecek sağlık raporu (DevExpress XtraReports).
/// Rapor koddan kurulur: başlıkta dönem ve özet sayılar, ardından öğün, semptom ve tahlil tabloları.
/// Her tablo ayrı bir alt rapor bandıdır (DetailReportBand) ve kendi listesine bağlanır;
/// tablo başlıkları her yeni sayfada tekrar basılır.
/// </summary>
[DesignerCategory("Code")]
public class SaglikRaporu : XtraReport
{
    private const string YaziTipi = "Segoe UI";
    private static readonly Color Yesil = Color.FromArgb(46, 125, 50);
    private static readonly Color AcikYesil = Color.FromArgb(232, 245, 233);
    private static readonly Color Kirmizi = Color.FromArgb(198, 40, 40);
    private static readonly Color Gri = Color.FromArgb(110, 110, 110);
    private static readonly Color CizgiRengi = Color.FromArgb(215, 215, 215);

    /// <summary>A4 genişliğinden kenar boşlukları çıktıktan sonra kalan yazılabilir genişlik (inçin yüzde biri).</summary>
    private const float Genislik = 727f;

    public SaglikRaporu(RaporVerisi veri)
    {
        PaperKind = DXPaperKind.A4;
        Margins = new DXMargins(50, 50, 50, 50);
        Font = new DXFont(YaziTipi, 9f);
        DisplayName = $"GlutenSiz Takip Sağlık Raporu {veri.Baslangic:dd.MM.yyyy}-{veri.Bitis:dd.MM.yyyy}";

        Bands.Add(new TopMarginBand { HeightF = 50 });
        Bands.Add(AltBilgiBandi(veri));
        Bands.Add(BaslikBandi(veri));
        Bands.Add(new DetailBand { HeightF = 0 });

        Bands.Add(Bolum(1, "Öğünler", veri.Ogunler,
            new[] { ("Tarih", 118f), ("Öğün", 105f), ("Ne yendi", 329f), ("Not", 175f) },
            new[] { "[Tarih]", "[OgunTipi]", "Iif([GlutenKazasi], [Aciklama] + '  (GLUTEN KAZASI)', [Aciklama])", "[Not]" },
            vurguAlani: "[GlutenKazasi]"));

        Bands.Add(Bolum(2, "Semptomlar", veri.Semptomlar,
            new[] { ("Tarih", 118f), ("Semptom", 95f), ("Şiddet", 50f), ("İlişkili öğün", 289f), ("Not", 175f) },
            new[] { "[Tarih]", "[Semptom]", "[SiddetMetni]", "[IliskiliOgun]", "[Not]" },
            vurguAlani: "[Siddet] >= 4"));

        Bands.Add(Bolum(3, "Tahliller", veri.Tahliller,
            new[] { ("Tarih", 90f), ("Test", 190f), ("Sonuç", 140f), ("Referans aralığı", 177f), ("Durum", 130f) },
            new[] { "[Tarih]", "[Test]", "[Sonuc]", "[Referans]", "[Durum]" },
            vurguAlani: "[NormalDisi]"));

        Bands.Add(SonNotBandi());
    }

    // ---------------------------------------------------------------- Başlık

    private ReportHeaderBand BaslikBandi(RaporVerisi v)
    {
        var bant = new ReportHeaderBand { HeightF = 215 };

        bant.Controls.Add(Etiket("GlutenSiz Takip – Sağlık Özeti", 0, 0, Genislik, 32, 18f, true, Yesil));
        bant.Controls.Add(Etiket($"Dönem: {v.Donem}", 0, 36, Genislik, 20, 10.5f, false, Color.Black));
        bant.Controls.Add(Etiket($"Oluşturulma: {v.OlusturmaZamani:dd.MM.yyyy HH:mm}", 0, 56, Genislik, 18, 9f, false, Gri));

        var cizgi = new XRLine { LocationF = new PointF(0, 78), SizeF = new SizeF(Genislik, 4), ForeColor = Yesil, LineWidth = 2 };
        bant.Controls.Add(cizgi);

        // Dört özet kutusu
        float kutuGenislik = (Genislik - 3 * 10) / 4;
        (string Baslik, string Deger, string Alt, bool Uyari)[] kutular =
        {
            ("Öğün kaydı", $"{v.OgunSayisi}", v.KazaSayisi == 0 ? "gluten kazası yok" : $"{v.KazaSayisi} gluten kazası", v.KazaSayisi > 0),
            ("Semptom", $"{v.SemptomSayisi}", v.SemptomSayisi == 0 ? "kayıt yok" : $"ort. şiddet {v.OrtalamaSiddet:0.0}/5", false),
            ("Kazasız gün serisi", $"{v.KazasizGunSerisi} gün", "bugün itibarıyla", false),
            ("Tahlil", $"{v.Tahliller.Count}", v.NormalDisiTahlilSayisi == 0 ? "hepsi referans içinde" : $"{v.NormalDisiTahlilSayisi} referans dışı", v.NormalDisiTahlilSayisi > 0)
        };
        for (int i = 0; i < kutular.Length; i++)
        {
            float x = i * (kutuGenislik + 10);
            var k = kutular[i];
            var kutu = new XRPanel
            {
                LocationF = new PointF(x, 92),
                SizeF = new SizeF(kutuGenislik, 72),
                BackColor = AcikYesil,
                Borders = BorderSide.None
            };
            kutu.Controls.Add(Etiket(k.Baslik, 8, 4, kutuGenislik - 16, 16, 8.5f, false, Gri));
            kutu.Controls.Add(Etiket(k.Deger, 8, 20, kutuGenislik - 16, 28, 16f, true, k.Uyari ? Kirmizi : Yesil));
            kutu.Controls.Add(Etiket(k.Alt, 8, 50, kutuGenislik - 16, 16, 8.5f, false, k.Uyari ? Kirmizi : Gri));
            bant.Controls.Add(kutu);
        }

        bant.Controls.Add(Etiket($"En sık semptomlar: {v.EnSikSemptomlar}", 0, 174, Genislik, 18, 9.5f, false, Color.Black));
        bant.Controls.Add(Etiket("Kırmızı satırlar: gluten kazası olan öğünler, şiddeti 4–5 olan semptomlar ve referans dışı tahliller.",
            0, 193, Genislik, 16, 8.5f, false, Gri));
        return bant;
    }

    // ---------------------------------------------------------------- Bölümler

    /// <summary>
    /// Bir tablo bölümü: başlık + her sayfada tekrar eden sütun başlıkları + her kayıt için bir satır.
    /// vurguAlani doğru olan satırlar kalın ve kırmızı basılır. Liste boşsa "kayıt yok" yazılır.
    /// </summary>
    private DetailReportBand Bolum<T>(int sira, string baslik, List<T> liste,
                                      (string Baslik, float Genislik)[] sutunlar, string[] ifadeler, string vurguAlani)
    {
        var bolum = new DetailReportBand { Level = sira - 1 };

        var ust = new ReportHeaderBand { HeightF = 34 };
        ust.Controls.Add(Etiket($"{sira}. {baslik} ({liste.Count})", 0, 10, Genislik, 22, 12f, true, Yesil));
        bolum.Bands.Add(ust);

        if (liste.Count == 0)
        {
            // Boş liste: tek satırlık sahte veriyle sadece "kayıt yok" yazısı basılır.
            bolum.DataSource = new[] { 0 };
            var bos = new DetailBand { HeightF = 22 };
            bos.Controls.Add(Etiket("Bu dönemde kayıt yok.", 0, 2, Genislik, 18, 9f, false, Gri));
            bolum.Bands.Add(bos);
            return bolum;
        }

        bolum.DataSource = liste;

        var sutunBasligi = new GroupHeaderBand { HeightF = 22, RepeatEveryPage = true };
        sutunBasligi.Controls.Add(Tablo(sutunlar, sutunlar.Select(s => s.Baslik).ToArray(), basliksatiri: true, vurguAlani: null));
        bolum.Bands.Add(sutunBasligi);

        var detay = new DetailBand { HeightF = 20 };
        detay.Controls.Add(Tablo(sutunlar, ifadeler, basliksatiri: false, vurguAlani: vurguAlani));
        bolum.Bands.Add(detay);
        return bolum;
    }

    /// <summary>Tek satırlık tablo: başlık satırı sabit metinli, veri satırı ifadelerle (ExpressionBinding) dolar.</summary>
    private static XRTable Tablo((string Baslik, float Genislik)[] sutunlar, string[] icerik, bool basliksatiri, string? vurguAlani)
    {
        var tablo = new XRTable
        {
            LocationF = new PointF(0, 0),
            SizeF = new SizeF(sutunlar.Sum(s => s.Genislik), 20),
            Borders = BorderSide.Bottom,
            BorderColor = CizgiRengi
        };
        tablo.BeginInit();
        var satir = new XRTableRow();
        for (int i = 0; i < sutunlar.Length; i++)
        {
            var hucre = new XRTableCell
            {
                WidthF = sutunlar[i].Genislik,
                Padding = new PaddingInfo(4, 4, 3, 3),
                WordWrap = true,
                CanGrow = true
            };
            if (basliksatiri)
            {
                hucre.Text = icerik[i];
                hucre.Font = new DXFont(YaziTipi, 8.5f, DXFontStyle.Bold);
                hucre.BackColor = AcikYesil;
                hucre.ForeColor = Yesil;
            }
            else
            {
                hucre.ExpressionBindings.Add(new ExpressionBinding("BeforePrint", "Text", icerik[i]));
                if (vurguAlani != null)
                {
                    hucre.ExpressionBindings.Add(new ExpressionBinding("BeforePrint", "Font.Bold", vurguAlani));
                    hucre.ExpressionBindings.Add(new ExpressionBinding("BeforePrint", "ForeColor",
                        $"Iif({vurguAlani}, 'Firebrick', 'Black')"));
                }
            }
            satir.Cells.Add(hucre);
        }
        tablo.Rows.Add(satir);
        tablo.EndInit();
        return tablo;
    }

    // ---------------------------------------------------------------- Alt kısım

    private static ReportFooterBand SonNotBandi()
    {
        var bant = new ReportFooterBand { HeightF = 50 };
        bant.Controls.Add(Etiket(
            "Bu rapor, GlutenSiz Takip uygulamasında kullanıcının kendi girdiği kayıtlardan otomatik oluşturulmuştur. " +
            "Tıbbi teşhis veya tedavi önerisi içermez; değerlendirme için hekiminize danışınız.",
            0, 16, Genislik, 30, 8.5f, false, Gri));
        return bant;
    }

    private static BottomMarginBand AltBilgiBandi(RaporVerisi v)
    {
        var bant = new BottomMarginBand { HeightF = 50 };
        bant.Controls.Add(Etiket($"GlutenSiz Takip · {v.Donem}", 0, 14, 450, 18, 8f, false, Gri));
        bant.Controls.Add(new XRPageInfo
        {
            LocationF = new PointF(Genislik - 200, 14),
            SizeF = new SizeF(200, 18),
            PageInfo = PageInfo.NumberOfTotal,
            TextFormatString = "Sayfa {0} / {1}",
            TextAlignment = TextAlignment.TopRight,
            Font = new DXFont(YaziTipi, 8f),
            ForeColor = Gri
        });
        return bant;
    }

    private static XRLabel Etiket(string metin, float x, float y, float genislik, float yukseklik,
                                  float punto, bool kalin, Color renk) =>
        new()
        {
            Text = metin,
            LocationF = new PointF(x, y),
            SizeF = new SizeF(genislik, yukseklik),
            Font = new DXFont(YaziTipi, punto, kalin ? DXFontStyle.Bold : DXFontStyle.Regular),
            ForeColor = renk,
            Padding = new PaddingInfo(0, 0, 0, 0),
            WordWrap = true,
            CanGrow = true
        };
}
