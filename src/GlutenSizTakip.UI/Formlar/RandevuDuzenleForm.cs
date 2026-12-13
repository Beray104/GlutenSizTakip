using System.ComponentModel;
using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using GlutenSizTakip.Business.Servisler;
using GlutenSizTakip.Entities.Concrete;
using GlutenSizTakip.Entities.Enums;
using GlutenSizTakip.UI.Ortak;

namespace GlutenSizTakip.UI.Formlar;

/// <summary>Yeni randevu ekleme veya mevcut randevuyu düzenleme penceresi.</summary>
[DesignerCategory("Code")]
public class RandevuDuzenleForm : XtraForm
{
    private readonly RandevuServisi _servis;
    private readonly Randevu? _mevcut;

    private readonly ImageComboBoxEdit _cmbTur = new();
    private readonly TextEdit _txtBaslik = new();
    private readonly DateEdit _dtGun = new();
    private readonly TimeEdit _timeBas = new();
    private readonly TimeEdit _timeBit = new();
    private readonly TextEdit _txtYer = new();
    private readonly TextEdit _txtDoktor = new();
    private readonly CheckEdit _chkTamam = new() { Text = "Randevuya gidildi / tamamlandı" };
    private readonly MemoEdit _txtNot = new();

    /// <summary>Kullanıcı başlığı kendisi yazmadıysa türe göre önerilen başlık kullanılır.</summary>
    private string? _onerilenBaslik;

    /// <param name="baslangic">Takvimde boş bir alana tıklanarak açıldıysa seçilen zaman.</param>
    public RandevuDuzenleForm(RandevuServisi servis, int? randevuId, DateTime? baslangic = null, DateTime? bitis = null)
    {
        _servis = servis;
        if (randevuId is int id)
            _mevcut = _servis.GetirId(id) ?? throw new InvalidOperationException("Randevu bulunamadı. Takvim yenilenmiş olabilir.");

        ArayuzuOlustur();
        AlanlariDoldur(baslangic, bitis);
    }

    private void ArayuzuOlustur()
    {
        Text = _mevcut == null ? "Yeni randevu" : "Randevuyu düzenle";
        Size = new Size(540, 500);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;

        _cmbTur.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
        foreach (RandevuTuru tur in Enum.GetValues<RandevuTuru>())
            _cmbTur.Properties.Items.Add(new ImageComboBoxItem(tur.Metin(), tur));
        _cmbTur.EditValueChanged += (_, _) => BaslikOner();

        _txtBaslik.Properties.MaxLength = Randevu.BaslikUzunlugu;
        _txtBaslik.Properties.NullValuePrompt = "ör. Gastroenteroloji kontrolü";

        foreach (TimeEdit t in new[] { _timeBas, _timeBit })
        {
            t.Properties.Mask.EditMask = "HH:mm";
            t.Properties.DisplayFormat.FormatType = FormatType.DateTime;
            t.Properties.DisplayFormat.FormatString = "HH:mm";
            t.Width = 80;
        }
        // Başlangıç saati değişince süre korunsun (bitiş de aynı miktar kaysın).
        TimeSpan oncekiBas = TimeSpan.Zero;
        _timeBas.Enter += (_, _) => oncekiBas = _timeBas.Time.TimeOfDay;
        _timeBas.EditValueChanged += (_, _) =>
        {
            if (!_timeBas.Focused) return;
            TimeSpan fark = _timeBas.Time.TimeOfDay - oncekiBas;
            _timeBit.Time = _timeBit.Time.Add(fark);
            oncekiBas = _timeBas.Time.TimeOfDay;
        };

        _txtYer.Properties.MaxLength = Randevu.YerUzunlugu;
        _txtYer.Properties.NullValuePrompt = "İsteğe bağlı (hastane, klinik, laboratuvar)";
        _txtDoktor.Properties.MaxLength = Randevu.DoktorUzunlugu;
        _txtDoktor.Properties.NullValuePrompt = "İsteğe bağlı";
        _txtNot.Properties.MaxLength = 500;
        _txtNot.Properties.NullValuePrompt = "İsteğe bağlı (ör. aç gelinecek, eski tahlilleri getir)";

        var btnKaydet = new SimpleButton { Text = "Kaydet", Size = new Size(100, 32) };
        btnKaydet.ImageOptions.SvgImage = Ikonlar.Getir(Ikonlar.Ekle);
        btnKaydet.ImageOptions.SvgImageSize = new Size(16, 16);
        btnKaydet.Click += (_, _) => Kaydet();
        var btnIptal = new SimpleButton { Text = "İptal", Size = new Size(100, 32), DialogResult = DialogResult.Cancel };

        var tablo = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(14, 12, 14, 8), ColumnCount = 2, RowCount = 10 };
        tablo.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 100));
        tablo.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        foreach (int y in new[] { 34, 34, 34, 34, 34, 34, 30, 24 })
            tablo.RowStyles.Add(new RowStyle(SizeType.Absolute, y));
        tablo.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        tablo.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));

        _cmbTur.Dock = _txtBaslik.Dock = _txtYer.Dock = _txtDoktor.Dock = _txtNot.Dock = _chkTamam.Dock = DockStyle.Fill;

        var saatPaneli = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false, Margin = Padding.Empty };
        _dtGun.Width = 130;
        saatPaneli.Controls.AddRange(new Control[]
        {
            _dtGun, new LabelControl { Text = "  saat", Padding = new Padding(0, 6, 4, 0) }, _timeBas,
            new LabelControl { Text = "  –  ", Padding = new Padding(0, 6, 0, 0) }, _timeBit
        });

        tablo.Controls.Add(Etiket("Tür"), 0, 0);
        tablo.Controls.Add(_cmbTur, 1, 0);
        tablo.Controls.Add(Etiket("Başlık"), 0, 1);
        tablo.Controls.Add(_txtBaslik, 1, 1);
        tablo.Controls.Add(Etiket("Tarih"), 0, 2);
        tablo.Controls.Add(saatPaneli, 1, 2);
        tablo.Controls.Add(Etiket("Yer"), 0, 3);
        tablo.Controls.Add(_txtYer, 1, 3);
        tablo.Controls.Add(Etiket("Doktor"), 0, 4);
        tablo.Controls.Add(_txtDoktor, 1, 4);
        tablo.Controls.Add(_chkTamam, 1, 5);
        Yerlestir(tablo, Etiket("Not"), 7);
        Yerlestir(tablo, _txtNot, 8);

        var dugmeler = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(0, 10, 0, 0) };
        dugmeler.Controls.Add(btnIptal);
        dugmeler.Controls.Add(btnKaydet);
        Yerlestir(tablo, dugmeler, 9);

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

    private static string VarsayilanBaslik(RandevuTuru tur) => tur switch
    {
        RandevuTuru.DoktorKontrolu => "Gastroenteroloji kontrolü",
        RandevuTuru.Tahlil => "Kan tahlili (tTG-IgA, ferritin, B12, D vitamini)",
        RandevuTuru.Diyetisyen => "Diyetisyen görüşmesi",
        RandevuTuru.Endoskopi => "Endoskopi / biyopsi",
        _ => ""
    };

    /// <summary>Başlık boşsa veya hâlâ önceki öneriyse, seçilen türe göre yeni başlık önerir.</summary>
    private void BaslikOner()
    {
        if (_cmbTur.EditValue is not RandevuTuru tur)
            return;
        if (string.IsNullOrWhiteSpace(_txtBaslik.Text) || _txtBaslik.Text == _onerilenBaslik)
        {
            _onerilenBaslik = VarsayilanBaslik(tur);
            _txtBaslik.Text = _onerilenBaslik;
        }
    }

    private void AlanlariDoldur(DateTime? baslangic, DateTime? bitis)
    {
        if (_mevcut != null)
        {
            _txtBaslik.Text = _mevcut.Baslik;
            _cmbTur.EditValue = _mevcut.Tur;
            _dtGun.DateTime = _mevcut.Baslangic.Date;
            _timeBas.Time = _mevcut.Baslangic;
            _timeBit.Time = _mevcut.Bitis;
            _txtYer.Text = _mevcut.Yer;
            _txtDoktor.Text = _mevcut.Doktor;
            _chkTamam.Checked = _mevcut.Tamamlandi;
            _txtNot.Text = _mevcut.Not;
            return;
        }

        DateTime bas = baslangic ?? DateTime.Today.AddDays(1).AddHours(10);
        DateTime bit = bitis is { } b && b > bas && b - bas <= TimeSpan.FromHours(8) ? b : bas.AddMinutes(30);
        // Ay görünümünde güne tıklanınca saat 00:00 gelir; makul bir saate çek.
        if (bas.TimeOfDay == TimeSpan.Zero)
        {
            bas = bas.Date.AddHours(10);
            bit = bas.AddMinutes(30);
        }
        _dtGun.DateTime = bas.Date;
        _timeBas.Time = bas;
        _timeBit.Time = bit;
        _cmbTur.EditValue = RandevuTuru.DoktorKontrolu;
        BaslikOner();
    }

    private void Kaydet()
    {
        try
        {
            DateTime gun = _dtGun.DateTime.Date;
            DateTime bas = gun + _timeBas.Time.TimeOfDay;
            DateTime bit = gun + _timeBit.Time.TimeOfDay;

            Randevu randevu = _mevcut ?? new Randevu();
            randevu.Baslik = _txtBaslik.Text;
            randevu.Tur = _cmbTur.EditValue is RandevuTuru tur ? tur : RandevuTuru.Diger;
            randevu.Baslangic = bas;
            randevu.Bitis = bit;
            randevu.Yer = _txtYer.Text;
            randevu.Doktor = _txtDoktor.Text;
            randevu.Tamamlandi = _chkTamam.Checked;
            randevu.Not = _txtNot.Text;

            if (_mevcut == null)
                _servis.Ekle(randevu);
            else
                _servis.Guncelle(randevu);

            DialogResult = DialogResult.OK;
            Close();
        }
        catch (Exception ex)
        {
            Mesaj.Hata(ex);
        }
    }
}
