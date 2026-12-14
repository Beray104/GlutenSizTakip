using System.ComponentModel;
using DevExpress.XtraEditors;
using GlutenSizTakip.Business.Servisler;
using GlutenSizTakip.Entities.Concrete;
using GlutenSizTakip.UI.Ortak;

namespace GlutenSizTakip.UI.Formlar;

/// <summary>Bir restorana yorum ekleme penceresi.</summary>
[DesignerCategory("Code")]
public class RestoranYorumForm : XtraForm
{
    private readonly RestoranServisi _servis;
    private readonly Restoran _restoran;

    private readonly TextEdit _txtYazar = new() { Text = "Ben" };
    private readonly DateEdit _dtTarih = new();
    private readonly RatingControl _puan = new();
    private readonly CheckEdit _chkSemptom = new() { Text = "Yemekten sonra semptom yaşadım" };
    private readonly MemoEdit _txtMetin = new();

    public RestoranYorumForm(RestoranServisi servis, Restoran restoran)
    {
        _servis = servis;
        _restoran = restoran;

        Text = $"Yorum ekle – {restoran.Ad}";
        Size = new Size(500, 400);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;

        _txtYazar.Properties.MaxLength = RestoranYorumu.YazarUzunlugu;
        _dtTarih.Properties.MaxValue = DateTime.Today;
        _dtTarih.DateTime = DateTime.Today;
        _puan.Properties.ItemCount = RestoranYorumu.EnYuksekPuan;
        _puan.Properties.FillPrecision = RatingItemFillPrecision.Full;
        _puan.Properties.ItemIndent = 6;
        _txtMetin.Properties.MaxLength = RestoranYorumu.MetinUzunlugu;
        _txtMetin.Properties.NullValuePrompt = "Ne yediniz, personel nasıl davrandı, mutfakta neye dikkat ettiler?";

        var btnKaydet = new SimpleButton { Text = "Kaydet", Size = new Size(100, 32) };
        btnKaydet.ImageOptions.SvgImage = Ikonlar.Getir(Ikonlar.Ekle);
        btnKaydet.ImageOptions.SvgImageSize = new Size(16, 16);
        btnKaydet.Click += (_, _) => Kaydet();
        var btnIptal = new SimpleButton { Text = "İptal", Size = new Size(100, 32), DialogResult = DialogResult.Cancel };
        var dugmeler = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(0, 10, 0, 0) };
        dugmeler.Controls.Add(btnIptal);
        dugmeler.Controls.Add(btnKaydet);

        var tablo = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(14, 12, 14, 8), ColumnCount = 2, RowCount = 6 };
        tablo.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 110));
        tablo.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        foreach (int y in new[] { 34, 34, 40, 34 })
            tablo.RowStyles.Add(new RowStyle(SizeType.Absolute, y));
        tablo.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        tablo.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));

        _txtYazar.Dock = _dtTarih.Dock = _chkSemptom.Dock = _txtMetin.Dock = DockStyle.Fill;
        _puan.Size = new Size(170, 32);
        tablo.Controls.Add(Etiket("Yazan"), 0, 0);
        tablo.Controls.Add(_txtYazar, 1, 0);
        tablo.Controls.Add(Etiket("Ziyaret tarihi"), 0, 1);
        tablo.Controls.Add(_dtTarih, 1, 1);
        tablo.Controls.Add(Etiket("Puan"), 0, 2);
        tablo.Controls.Add(_puan, 1, 2);
        tablo.Controls.Add(_chkSemptom, 1, 3);
        tablo.Controls.Add(Etiket("Yorum"), 0, 4);
        tablo.Controls.Add(_txtMetin, 1, 4);
        tablo.Controls.Add(dugmeler, 0, 5);
        tablo.SetColumnSpan(dugmeler, 2);

        Controls.Add(tablo);
        CancelButton = btnIptal;
    }

    private static LabelControl Etiket(string metin) =>
        new() { Text = metin, Dock = DockStyle.Fill, Padding = new Padding(0, 6, 0, 0) };

    private void Kaydet()
    {
        try
        {
            _servis.YorumEkle(new RestoranYorumu
            {
                RestoranId = _restoran.Id,
                Yazar = _txtYazar.Text,
                Tarih = _dtTarih.DateTime,
                Puan = (int)Math.Round(_puan.Rating),   // seçilmediyse 0 → Entity doğrulama hatası verir
                SemptomYasandi = _chkSemptom.Checked,
                Metin = _txtMetin.Text
            });
            DialogResult = DialogResult.OK;
            Close();
        }
        catch (Exception ex)
        {
            Mesaj.Hata(ex);
        }
    }
}
