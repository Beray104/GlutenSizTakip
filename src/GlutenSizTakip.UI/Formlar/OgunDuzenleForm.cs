using System.ComponentModel;
using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using GlutenSizTakip.Business.Servisler;
using GlutenSizTakip.Entities.Concrete;
using GlutenSizTakip.Entities.Enums;
using GlutenSizTakip.UI.Ortak;

namespace GlutenSizTakip.UI.Formlar;

/// <summary>
/// Yeni öğün ekleme veya mevcut öğünü düzenleme penceresi.
/// ogunId null ise yeni kayıt, dolu ise düzenleme modunda açılır.
/// </summary>
[DesignerCategory("Code")]
public class OgunDuzenleForm : XtraForm
{
    private readonly OgunServisi _servis;
    private readonly OgunKaydi? _mevcut;

    private readonly DateEdit _dtTarih = new();
    private readonly ImageComboBoxEdit _cmbOgunTipi = new();
    private readonly MemoEdit _txtAciklama = new();
    private readonly CheckEdit _chkKaza = new();
    private readonly MemoEdit _txtNot = new();

    public OgunDuzenleForm(OgunServisi servis, int? ogunId)
    {
        _servis = servis;
        if (ogunId is int id)
            _mevcut = _servis.GetirId(id) ?? throw new InvalidOperationException("Öğün bulunamadı. Liste yenilenmiş olabilir.");

        ArayuzuOlustur();
        AlanlariDoldur();
    }

    private void ArayuzuOlustur()
    {
        Text = _mevcut == null ? "Yeni öğün" : "Öğünü düzenle";
        Size = new Size(540, 520);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;

        // Tarih + saat seçimi
        _dtTarih.Properties.CalendarTimeEditing = DefaultBoolean.True;
        _dtTarih.Properties.DisplayFormat.FormatType = FormatType.DateTime;
        _dtTarih.Properties.DisplayFormat.FormatString = "dd.MM.yyyy HH:mm";
        _dtTarih.Properties.EditFormat.FormatType = FormatType.DateTime;
        _dtTarih.Properties.EditFormat.FormatString = "dd.MM.yyyy HH:mm";
        _dtTarih.Properties.EditMask = "dd.MM.yyyy HH:mm";
        _dtTarih.Properties.MaxValue = DateTime.Today.AddDays(1).AddSeconds(-1);   // gelecek seçilemez

        // Öğün tipi: enum değerleri Türkçe metinleriyle listelenir.
        _cmbOgunTipi.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
        foreach (OgunTipi tip in Enum.GetValues<OgunTipi>())
            _cmbOgunTipi.Properties.Items.Add(new ImageComboBoxItem(tip.Metin(), tip));

        _txtAciklama.Properties.MaxLength = 1000;
        _txtAciklama.Properties.NullValuePrompt = "Ör. Glutensiz ekmek, beyaz peynir, domates";

        _chkKaza.Text = "Yanlışlıkla gluten aldım (kaza)";

        _txtNot.Properties.MaxLength = 500;
        _txtNot.Properties.NullValuePrompt = "İsteğe bağlı (ör. dışarıda yendi, çapraz bulaşma şüphesi)";

        var btnKaydet = new SimpleButton { Text = "Kaydet", Size = new Size(100, 32) };
        btnKaydet.ImageOptions.SvgImage = Ikonlar.Getir(Ikonlar.Ekle);
        btnKaydet.ImageOptions.SvgImageSize = new Size(16, 16);
        btnKaydet.Click += (_, _) => Kaydet();
        var btnIptal = new SimpleButton { Text = "İptal", Size = new Size(100, 32), DialogResult = DialogResult.Cancel };

        // Düzen: iki sütunlu tablo (solda etiket, sağda alan).
        // Satır yükseklikleri sabit olduğu için her alan her zaman aynı yerde ve boyutta durur.
        var tablo = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(14, 12, 14, 8),
            ColumnCount = 2,
            RowCount = 8
        };
        tablo.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 110));
        tablo.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        tablo.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));    // 0 tarih
        tablo.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));    // 1 öğün
        tablo.RowStyles.Add(new RowStyle(SizeType.Absolute, 24));    // 2 "Ne yendi?" etiketi
        tablo.RowStyles.Add(new RowStyle(SizeType.Percent, 60));     // 3 açıklama kutusu
        tablo.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));    // 4 kaza kutucuğu
        tablo.RowStyles.Add(new RowStyle(SizeType.Absolute, 24));    // 5 "Not" etiketi
        tablo.RowStyles.Add(new RowStyle(SizeType.Percent, 40));     // 6 not kutusu
        tablo.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));    // 7 düğmeler

        _dtTarih.Dock = _cmbOgunTipi.Dock = DockStyle.Fill;
        _txtAciklama.Dock = _txtNot.Dock = DockStyle.Fill;
        _chkKaza.Dock = DockStyle.Fill;

        tablo.Controls.Add(Etiket("Tarih ve saat"), 0, 0);
        tablo.Controls.Add(_dtTarih, 1, 0);
        tablo.Controls.Add(Etiket("Öğün"), 0, 1);
        tablo.Controls.Add(_cmbOgunTipi, 1, 1);
        Yerlestir(tablo, Etiket("Ne yendi? *"), 2);
        Yerlestir(tablo, _txtAciklama, 3);
        Yerlestir(tablo, _chkKaza, 4);
        Yerlestir(tablo, Etiket("Not"), 5);
        Yerlestir(tablo, _txtNot, 6);

        var dugmeler = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.RightToLeft,
            Padding = new Padding(0, 10, 0, 0)
        };
        dugmeler.Controls.Add(btnIptal);
        dugmeler.Controls.Add(btnKaydet);
        Yerlestir(tablo, dugmeler, 7);

        Controls.Add(tablo);
        AcceptButton = null;          // Enter tuşu açıklama kutusunda yeni satır açsın
        CancelButton = btnIptal;
    }

    private static LabelControl Etiket(string metin) =>
        new() { Text = metin, Dock = DockStyle.Fill, Padding = new Padding(0, 6, 0, 0) };

    /// <summary>Bir kontrolü tablonun verilen satırına, iki sütunu birden kaplayacak şekilde koyar.</summary>
    private static void Yerlestir(TableLayoutPanel tablo, Control kontrol, int satir)
    {
        tablo.Controls.Add(kontrol, 0, satir);
        tablo.SetColumnSpan(kontrol, 2);
    }

    private void AlanlariDoldur()
    {
        if (_mevcut != null)
        {
            _dtTarih.DateTime = _mevcut.Tarih;
            _cmbOgunTipi.EditValue = _mevcut.OgunTipi;
            _txtAciklama.Text = _mevcut.Aciklama;
            _chkKaza.Checked = _mevcut.GlutenKazasi;
            _txtNot.Text = _mevcut.KullaniciNotu;
            return;
        }

        // Yeni kayıt: şimdiki zaman ve saate uygun öğün tipi önerilir.
        DateTime simdi = DateTime.Now;
        _dtTarih.DateTime = simdi;
        _cmbOgunTipi.EditValue = simdi.Hour switch
        {
            < 11 => OgunTipi.Kahvalti,
            < 16 => OgunTipi.OgleYemegi,
            < 22 => OgunTipi.AksamYemegi,
            _ => OgunTipi.AraOgun
        };
    }

    private void Kaydet()
    {
        try
        {
            // Düzenlemede mevcut nesne güncellenir, yenide boş bir nesne oluşturulur.
            // Property'lere değer atanırken Entity'deki doğrulamalar çalışır;
            // hatalı bir değer DogrulamaHatasi fırlatır ve aşağıda yakalanır.
            OgunKaydi ogun = _mevcut ?? new OgunKaydi();
            ogun.Tarih = _dtTarih.DateTime;
            ogun.OgunTipi = _cmbOgunTipi.EditValue is OgunTipi tip ? tip : OgunTipi.AraOgun;
            ogun.Aciklama = _txtAciklama.Text;
            ogun.GlutenKazasi = _chkKaza.Checked;
            ogun.KullaniciNotu = _txtNot.Text;

            if (_mevcut == null)
                _servis.Ekle(ogun);
            else
                _servis.Guncelle(ogun);

            DialogResult = DialogResult.OK;
            Close();
        }
        catch (Exception ex)
        {
            Mesaj.Hata(ex);   // pencere açık kalır, kullanıcı düzeltip tekrar dener
        }
    }
}
