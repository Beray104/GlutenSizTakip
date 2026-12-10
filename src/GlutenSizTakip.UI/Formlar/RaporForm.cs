using System.ComponentModel;
using DevExpress.LookAndFeel;
using DevExpress.XtraEditors;
using DevExpress.XtraReports.UI;
using GlutenSizTakip.Business.Servisler;
using GlutenSizTakip.UI.Ortak;
using GlutenSizTakip.UI.Raporlar;

namespace GlutenSizTakip.UI.Formlar;

/// <summary>
/// Sağlık raporu penceresi: dönem seçilir, rapor önizlenir (yazdırma ve PDF'e aktarma önizlemede var)
/// veya doğrudan PDF olarak kaydedilir.
/// </summary>
[DesignerCategory("Code")]
public class RaporForm : XtraForm
{
    private readonly RaporServisi _servis = new();
    private readonly DateEdit _dtBaslangic = new() { Width = 130 };
    private readonly DateEdit _dtBitis = new() { Width = 130 };

    public RaporForm()
    {
        Text = "Sağlık raporu (PDF)";
        Size = new Size(560, 300);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;

        AralikAyarla(30);
        _dtBaslangic.Properties.MaxValue = _dtBitis.Properties.MaxValue = DateTime.Today;

        var aciklama = new LabelControl
        {
            Text = "Seçtiğiniz dönemdeki öğün, semptom ve tahlil kayıtlarınız doktorunuza götürebileceğiniz " +
                   "tek bir rapor hâline getirilir.",
            Dock = DockStyle.Fill,
            AutoSizeMode = LabelAutoSizeMode.Vertical
        };
        aciklama.Appearance.ForeColor = DXSkinColors.ForeColors.DisabledText;

        var tarihler = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false };
        tarihler.Controls.AddRange(new Control[]
        {
            Etiket("Başlangıç:"), _dtBaslangic, Etiket("Bitiş:"), _dtBitis
        });

        var hazirlar = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false };
        hazirlar.Controls.AddRange(new Control[]
        {
            AralikDugmesi("Son 30 gün", 30), AralikDugmesi("Son 3 ay", 90), AralikDugmesi("Son 6 ay", 180)
        });

        var btnOnizle = new SimpleButton { Text = "Önizle", Size = new Size(110, 32) };
        btnOnizle.ImageOptions.SvgImage = Ikonlar.Getir(Ikonlar.Rapor);
        btnOnizle.ImageOptions.SvgImageSize = new Size(16, 16);
        btnOnizle.Click += (_, _) => Onizle();

        var btnPdf = new SimpleButton { Text = "PDF olarak kaydet", Size = new Size(150, 32) };
        btnPdf.ImageOptions.SvgImage = Ikonlar.Getir(Ikonlar.Pdf);
        btnPdf.ImageOptions.SvgImageSize = new Size(16, 16);
        btnPdf.Click += (_, _) => PdfKaydet();

        var btnKapat = new SimpleButton { Text = "Kapat", Size = new Size(90, 32), DialogResult = DialogResult.Cancel };

        var dugmeler = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(0, 8, 0, 0) };
        dugmeler.Controls.AddRange(new Control[] { btnKapat, btnPdf, btnOnizle });

        var tablo = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(14, 12, 14, 8), ColumnCount = 1, RowCount = 4 };
        tablo.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
        tablo.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
        tablo.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
        tablo.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        tablo.Controls.Add(aciklama, 0, 0);
        tablo.Controls.Add(tarihler, 0, 1);
        tablo.Controls.Add(hazirlar, 0, 2);
        tablo.Controls.Add(dugmeler, 0, 3);

        Controls.Add(tablo);
        CancelButton = btnKapat;
    }

    private static LabelControl Etiket(string metin) =>
        new() { Text = metin, Padding = new Padding(4, 6, 4, 0), AutoSizeMode = LabelAutoSizeMode.Horizontal };

    private SimpleButton AralikDugmesi(string metin, int gun)
    {
        var d = new SimpleButton { Text = metin, Width = 100 };
        d.Click += (_, _) => AralikAyarla(gun);
        return d;
    }

    private void AralikAyarla(int gun)
    {
        _dtBaslangic.DateTime = DateTime.Today.AddDays(-(gun - 1));
        _dtBitis.DateTime = DateTime.Today;
    }

    /// <summary>Raporu seçilen döneme göre hazırlar; hata olursa kullanıcıya gösterip null döner.</summary>
    private SaglikRaporu? RaporuHazirla()
    {
        try
        {
            UseWaitCursor = true;
            RaporVerisi veri = _servis.Hazirla(_dtBaslangic.DateTime, _dtBitis.DateTime);
            return new SaglikRaporu(veri);
        }
        catch (Exception ex)
        {
            Mesaj.Hata(ex);
            return null;
        }
        finally
        {
            UseWaitCursor = false;
        }
    }

    /// <summary>Önizleme penceresi: sayfalar görülür, yazdırılır veya PDF/Excel/Word'e aktarılır.</summary>
    private void Onizle()
    {
        using SaglikRaporu? rapor = RaporuHazirla();
        if (rapor == null)
            return;
        using var arac = new ReportPrintTool(rapor);
        arac.ShowRibbonPreviewDialog(UserLookAndFeel.Default);
    }

    private void PdfKaydet()
    {
        using var kaydet = new SaveFileDialog
        {
            Title = "Raporu PDF olarak kaydet",
            Filter = "PDF dosyası (*.pdf)|*.pdf",
            FileName = $"GlutenSizTakip_Rapor_{_dtBaslangic.DateTime:yyyyMMdd}-{_dtBitis.DateTime:yyyyMMdd}.pdf",
            InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments)
        };
        if (kaydet.ShowDialog(this) != DialogResult.OK)
            return;

        using SaglikRaporu? rapor = RaporuHazirla();
        if (rapor == null)
            return;
        try
        {
            rapor.ExportToPdf(kaydet.FileName);
            if (Mesaj.Onay($"Rapor kaydedildi:\n{kaydet.FileName}\n\nŞimdi açılsın mı?"))
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(kaydet.FileName) { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            Mesaj.Hata(ex);
        }
    }
}
