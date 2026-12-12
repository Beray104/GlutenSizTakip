using System.ComponentModel;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using GlutenSizTakip.Business.Servisler;
using GlutenSizTakip.Entities.Concrete;
using GlutenSizTakip.UI.Ortak;

namespace GlutenSizTakip.UI.Formlar;

/// <summary>Yeni takviye ekleme veya mevcut takviyeyi düzenleme penceresi.</summary>
[DesignerCategory("Code")]
public class TakviyeDuzenleForm : XtraForm
{
    private readonly TakviyeServisi _servis;
    private readonly Takviye? _mevcut;

    private readonly ComboBoxEdit _cmbAd = new();
    private readonly TextEdit _txtDoz = new();
    private readonly CheckEdit _chkSaat = new() { Text = "Belirli bir saatte alıyorum" };
    private readonly TimeEdit _timeSaat = new();
    private readonly DateEdit _dtBaslangic = new();
    private readonly CheckEdit _chkAktif = new() { Text = "Hâlâ kullanıyorum" };
    private readonly MemoEdit _txtNot = new();

    public TakviyeDuzenleForm(TakviyeServisi servis, int? takviyeId)
    {
        _servis = servis;
        if (takviyeId is int id)
            _mevcut = _servis.GetirId(id) ?? throw new InvalidOperationException("Takviye bulunamadı. Liste yenilenmiş olabilir.");

        ArayuzuOlustur();
        AlanlariDoldur();
    }

    private void ArayuzuOlustur()
    {
        Text = _mevcut == null ? "Yeni takviye" : "Takviyeyi düzenle";
        Size = new Size(520, 450);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;

        // Ad: listeden seçilebilir ya da elle yazılabilir.
        _cmbAd.Properties.Items.AddRange(TakviyeServisi.YayginTakviyeler.ToArray());
        _cmbAd.Properties.MaxLength = Takviye.AdUzunlugu;
        _cmbAd.Properties.NullValuePrompt = "Listeden seçin veya yazın (ör. D vitamini)";

        _txtDoz.Properties.MaxLength = Takviye.DozUzunlugu;
        _txtDoz.Properties.NullValuePrompt = "İsteğe bağlı (ör. 1 tablet, 1000 IU, 5 damla)";

        _timeSaat.Properties.Mask.EditMask = "HH:mm";
        _timeSaat.Properties.DisplayFormat.FormatString = "HH:mm";
        _timeSaat.Properties.DisplayFormat.FormatType = DevExpress.Utils.FormatType.DateTime;
        _timeSaat.Width = 90;
        _chkSaat.CheckedChanged += (_, _) => _timeSaat.Enabled = _chkSaat.Checked;

        _dtBaslangic.Properties.MaxValue = DateTime.Today;

        _txtNot.Properties.MaxLength = 500;
        _txtNot.Properties.NullValuePrompt = "İsteğe bağlı (ör. aç karnına, portakal suyuyla; doktor: Dr. ...)";

        var btnKaydet = new SimpleButton { Text = "Kaydet", Size = new Size(100, 32) };
        btnKaydet.ImageOptions.SvgImage = Ikonlar.Getir(Ikonlar.Ekle);
        btnKaydet.ImageOptions.SvgImageSize = new Size(16, 16);
        btnKaydet.Click += (_, _) => Kaydet();
        var btnIptal = new SimpleButton { Text = "İptal", Size = new Size(100, 32), DialogResult = DialogResult.Cancel };

        var tablo = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(14, 12, 14, 8), ColumnCount = 2, RowCount = 8 };
        tablo.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 110));
        tablo.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        foreach (int yukseklik in new[] { 34, 34, 34, 34, 30, 24 })
            tablo.RowStyles.Add(new RowStyle(SizeType.Absolute, yukseklik));
        tablo.RowStyles.Add(new RowStyle(SizeType.Percent, 100));   // not kutusu
        tablo.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));   // düğmeler

        _cmbAd.Dock = _txtDoz.Dock = _dtBaslangic.Dock = _txtNot.Dock = _chkAktif.Dock = DockStyle.Fill;

        var saatPaneli = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false, Margin = Padding.Empty };
        _chkSaat.Width = 200;
        saatPaneli.Controls.Add(_chkSaat);
        saatPaneli.Controls.Add(_timeSaat);

        tablo.Controls.Add(Etiket("Takviye"), 0, 0);
        tablo.Controls.Add(_cmbAd, 1, 0);
        tablo.Controls.Add(Etiket("Doz"), 0, 1);
        tablo.Controls.Add(_txtDoz, 1, 1);
        tablo.Controls.Add(Etiket("Saat"), 0, 2);
        tablo.Controls.Add(saatPaneli, 1, 2);
        tablo.Controls.Add(Etiket("Başlangıç"), 0, 3);
        tablo.Controls.Add(_dtBaslangic, 1, 3);
        tablo.Controls.Add(_chkAktif, 1, 4);
        Yerlestir(tablo, Etiket("Not"), 5);
        Yerlestir(tablo, _txtNot, 6);

        var dugmeler = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(0, 10, 0, 0) };
        dugmeler.Controls.Add(btnIptal);
        dugmeler.Controls.Add(btnKaydet);
        Yerlestir(tablo, dugmeler, 7);

        Controls.Add(tablo);
        CancelButton = btnIptal;
    }

    private static LabelControl Etiket(string metin) =>
        new() { Text = metin, Dock = DockStyle.Fill, Padding = new Padding(0, 6, 0, 0) };

    private static void Yerlestir(TableLayoutPanel tablo, Control kontrol, int satir)
    {
        tablo.Controls.Add(kontrol, 0, satir);
        tablo.SetColumnSpan(kontrol, 2);
    }

    private void AlanlariDoldur()
    {
        if (_mevcut != null)
        {
            _cmbAd.Text = _mevcut.Ad;
            _txtDoz.Text = _mevcut.Doz;
            _chkSaat.Checked = _mevcut.Saat != null;
            _timeSaat.Time = DateTime.Today.Add(_mevcut.Saat ?? new TimeSpan(8, 0, 0));
            _dtBaslangic.DateTime = _mevcut.BaslangicTarihi;
            _chkAktif.Checked = _mevcut.Aktif;
            _txtNot.Text = _mevcut.Not;
        }
        else
        {
            _chkSaat.Checked = true;
            _timeSaat.Time = DateTime.Today.AddHours(8);
            _dtBaslangic.DateTime = DateTime.Today;
            _chkAktif.Checked = true;
        }
        _timeSaat.Enabled = _chkSaat.Checked;
    }

    private void Kaydet()
    {
        try
        {
            Takviye takviye = _mevcut ?? new Takviye();
            takviye.Ad = _cmbAd.Text;             // boşsa Entity DogrulamaHatasi fırlatır
            takviye.Doz = _txtDoz.Text;
            takviye.Saat = _chkSaat.Checked ? new TimeSpan(_timeSaat.Time.Hour, _timeSaat.Time.Minute, 0) : null;
            takviye.BaslangicTarihi = _dtBaslangic.DateTime;
            takviye.Aktif = _chkAktif.Checked;
            takviye.Not = _txtNot.Text;

            if (_mevcut == null)
                _servis.Ekle(takviye);
            else
                _servis.Guncelle(takviye);

            DialogResult = DialogResult.OK;
            Close();
        }
        catch (Exception ex)
        {
            Mesaj.Hata(ex);
        }
    }
}
