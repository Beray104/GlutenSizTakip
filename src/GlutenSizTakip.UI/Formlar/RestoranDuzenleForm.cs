using System.ComponentModel;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using GlutenSizTakip.Business.Servisler;
using GlutenSizTakip.Entities.Concrete;
using GlutenSizTakip.Entities.Enums;
using GlutenSizTakip.UI.Ortak;

namespace GlutenSizTakip.UI.Formlar;

/// <summary>Restoran ekleme / düzenleme: temel bilgiler ve çapraz bulaş kontrolleri.</summary>
[DesignerCategory("Code")]
public class RestoranDuzenleForm : XtraForm
{
    private readonly RestoranServisi _servis;
    private readonly Restoran? _mevcut;

    private readonly TextEdit _txtAd = new();
    private readonly TextEdit _txtSemt = new();
    private readonly ComboBoxEdit _cmbMutfak = new();
    private readonly CheckEdit _chkIddia = new() { Text = "Glutensiz ürün sunduğunu belirtiyor" };
    private readonly ImageComboBoxEdit _cmbHazirlik = KontrolKutusu();
    private readonly ImageComboBoxEdit _cmbFritoz = KontrolKutusu();
    private readonly ImageComboBoxEdit _cmbPersonel = KontrolKutusu();
    private readonly ImageComboBoxEdit _cmbSertifika = KontrolKutusu();
    private readonly MemoEdit _txtNot = new();

    public RestoranDuzenleForm(RestoranServisi servis, int? restoranId)
    {
        _servis = servis;
        if (restoranId is int id)
            _mevcut = _servis.GetirId(id) ?? throw new InvalidOperationException("Restoran bulunamadı. Liste yenilenmiş olabilir.");

        ArayuzuOlustur();
        AlanlariDoldur();
    }

    private static ImageComboBoxEdit KontrolKutusu()
    {
        var kutu = new ImageComboBoxEdit();
        kutu.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
        foreach (KontrolDurumu d in Enum.GetValues<KontrolDurumu>())
            kutu.Properties.Items.Add(new ImageComboBoxItem(d.Metin(), d));
        return kutu;
    }

    private void ArayuzuOlustur()
    {
        Text = _mevcut == null ? "Yeni restoran" : "Restoranı düzenle";
        Size = new Size(540, 570);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;

        _txtAd.Properties.MaxLength = Restoran.AdUzunlugu;
        _txtSemt.Properties.MaxLength = Restoran.KisaMetinUzunlugu;
        _txtSemt.Properties.NullValuePrompt = "İsteğe bağlı (ör. Merkez)";
        _cmbMutfak.Properties.MaxLength = Restoran.KisaMetinUzunlugu;
        _cmbMutfak.Properties.Items.AddRange(new[] { "Ev yemekleri", "Kafe", "Fırın / pastane", "Pizza", "Burger", "Kebap / ızgara", "Balık" });
        _txtNot.Properties.MaxLength = 500;
        _txtNot.Properties.NullValuePrompt = "İsteğe bağlı (ör. önceden aramak gerekiyor)";

        var btnKaydet = new SimpleButton { Text = "Kaydet", Size = new Size(100, 32) };
        btnKaydet.ImageOptions.SvgImage = Ikonlar.Getir(Ikonlar.Ekle);
        btnKaydet.ImageOptions.SvgImageSize = new Size(16, 16);
        btnKaydet.Click += (_, _) => Kaydet();
        var btnIptal = new SimpleButton { Text = "İptal", Size = new Size(100, 32), DialogResult = DialogResult.Cancel };
        var dugmeler = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(0, 10, 0, 0) };
        dugmeler.Controls.Add(btnIptal);
        dugmeler.Controls.Add(btnKaydet);

        var tablo = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(14, 12, 14, 8), ColumnCount = 2, RowCount = 12 };
        tablo.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 210));
        tablo.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        foreach (int y in new[] { 34, 34, 34, 34, 34, 34, 34, 34, 34, 24 })
            tablo.RowStyles.Add(new RowStyle(SizeType.Absolute, y));
        tablo.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        tablo.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));

        void Satir(int no, string etiket, Control kontrol)
        {
            kontrol.Dock = DockStyle.Fill;
            tablo.Controls.Add(Etiket(etiket), 0, no);
            tablo.Controls.Add(kontrol, 1, no);
        }
        void TamSatir(int no, Control kontrol)
        {
            kontrol.Dock = DockStyle.Fill;
            tablo.Controls.Add(kontrol, 0, no);
            tablo.SetColumnSpan(kontrol, 2);
        }

        var lblKontrol = Etiket("Çapraz bulaş kontrolleri (sormadıysanız \"Bilinmiyor\" bırakın)");
        lblKontrol.Appearance.FontStyleDelta = FontStyle.Bold;

        Satir(0, "Restoran adı", _txtAd);
        Satir(1, "Semt", _txtSemt);
        Satir(2, "Mutfak türü", _cmbMutfak);
        TamSatir(3, _chkIddia);
        TamSatir(4, lblKontrol);
        Satir(5, "Ayrı hazırlık alanı var mı?", _cmbHazirlik);
        Satir(6, "Ayrı fritöz (veya kızartma yok)?", _cmbFritoz);
        Satir(7, "Personel bilgili mi?", _cmbPersonel);
        Satir(8, "Glutensiz sertifikası var mı?", _cmbSertifika);
        TamSatir(9, Etiket("Not"));
        TamSatir(10, _txtNot);
        TamSatir(11, dugmeler);

        Controls.Add(tablo);
        CancelButton = btnIptal;
    }

    private static LabelControl Etiket(string metin) =>
        new() { Text = metin, Dock = DockStyle.Fill, Padding = new Padding(0, 6, 0, 0) };

    private void AlanlariDoldur()
    {
        Restoran r = _mevcut ?? new Restoran { Ad = "-" };
        _txtAd.Text = _mevcut?.Ad ?? "";
        _txtSemt.Text = r.Semt;
        _cmbMutfak.Text = r.MutfakTuru;
        _chkIddia.Checked = r.GlutensizIddiasi;
        _cmbHazirlik.EditValue = r.AyriHazirlikAlani;
        _cmbFritoz.EditValue = r.AyriFritoz;
        _cmbPersonel.EditValue = r.BilgiliPersonel;
        _cmbSertifika.EditValue = r.Sertifika;
        _txtNot.Text = r.Not;
    }

    private static KontrolDurumu Secilen(ImageComboBoxEdit kutu) =>
        kutu.EditValue is KontrolDurumu d ? d : KontrolDurumu.Bilinmiyor;

    private void Kaydet()
    {
        try
        {
            Restoran r = _mevcut ?? new Restoran();
            r.Ad = _txtAd.Text;
            r.Semt = _txtSemt.Text;
            r.MutfakTuru = _cmbMutfak.Text;
            r.GlutensizIddiasi = _chkIddia.Checked;
            r.AyriHazirlikAlani = Secilen(_cmbHazirlik);
            r.AyriFritoz = Secilen(_cmbFritoz);
            r.BilgiliPersonel = Secilen(_cmbPersonel);
            r.Sertifika = Secilen(_cmbSertifika);
            r.Not = _txtNot.Text;

            if (_mevcut == null)
                _servis.Ekle(r);
            else
                _servis.Guncelle(r);

            DialogResult = DialogResult.OK;
            Close();
        }
        catch (Exception ex)
        {
            Mesaj.Hata(ex);
        }
    }
}
