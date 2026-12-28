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
/// Yeni semptom ekleme veya mevcut semptomu düzenleme penceresi.
/// Şiddet yıldızla seçilir; semptom isteğe bağlı olarak son 48 saatteki bir öğünle ilişkilendirilir.
/// </summary>
[DesignerCategory("Code")]
public class SemptomDuzenleForm : XtraForm
{
    private const int OgunYok = -1;            // "öğünle ilişkilendirme" seçeneğinin değeri
    private const int OgunAramaSaati = 48;     // semptomdan önceki kaç saatin öğünleri listelensin

    private readonly SemptomServisi _servis;
    private readonly OgunServisi _ogunServisi = new();
    private readonly SemptomKaydi? _mevcut;

    private readonly DateEdit _dtTarih = new();
    private readonly ImageComboBoxEdit _cmbSemptom = new();
    private readonly RatingControl _rating = new();
    private readonly LabelControl _lblSiddet = new();
    private readonly ImageComboBoxEdit _cmbOgun = new();
    private readonly MemoEdit _txtNot = new();

    public SemptomDuzenleForm(SemptomServisi servis, int? semptomId)
    {
        _servis = servis;
        if (semptomId is int id)
            _mevcut = _servis.GetirId(id) ?? throw new InvalidOperationException("Semptom bulunamadı. Liste yenilenmiş olabilir.");

        ArayuzuOlustur();
        AlanlariDoldur();
    }

    private void ArayuzuOlustur()
    {
        Text = _mevcut == null ? "Yeni semptom" : "Semptomu düzenle";
        Size = new Size(560, 470);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;

        // Tarih + saat
        _dtTarih.Properties.CalendarTimeEditing = DefaultBoolean.True;
        _dtTarih.Properties.DisplayFormat.FormatType = FormatType.DateTime;
        _dtTarih.Properties.DisplayFormat.FormatString = "dd.MM.yyyy HH:mm";
        _dtTarih.Properties.EditFormat.FormatType = FormatType.DateTime;
        _dtTarih.Properties.EditFormat.FormatString = "dd.MM.yyyy HH:mm";
        _dtTarih.Properties.EditMask = "dd.MM.yyyy HH:mm";
        _dtTarih.Properties.MaxValue = DateTime.Today.AddDays(1).AddSeconds(-1);
        // Tarih değişince o tarihten önceki öğünler yeniden listelenir.
        _dtTarih.EditValueChanged += (_, _) => OgunleriYukle();

        // Semptom tipi
        _cmbSemptom.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
        foreach (SemptomTipi tip in Enum.GetValues<SemptomTipi>())
            _cmbSemptom.Properties.Items.Add(new ImageComboBoxItem(tip.Metin(), tip));

        // Şiddet: 5 yıldızlı puanlama + yanında metin karşılığı
        _rating.Properties.ItemCount = SemptomKaydi.EnYuksekSiddet;
        _rating.Properties.FillPrecision = RatingItemFillPrecision.Full;
        _rating.Properties.ItemIndent = 6;
        _rating.EditValueChanged += (_, _) => _lblSiddet.Text = SiddetMetni(SeciliSiddet());
        _lblSiddet.Padding = new Padding(8, 6, 0, 0);
        _lblSiddet.AutoSizeMode = LabelAutoSizeMode.Horizontal;

        // İlişkili öğün
        _cmbOgun.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;

        _txtNot.Properties.MaxLength = 500;
        _txtNot.Properties.NullValuePrompt = "İsteğe bağlı (ör. yemekten 2 saat sonra başladı)";

        var btnKaydet = new SimpleButton { Text = "Kaydet", Size = new Size(100, 32) };
        btnKaydet.ImageOptions.SvgImage = Ikonlar.Getir(Ikonlar.Ekle);
        btnKaydet.ImageOptions.SvgImageSize = new Size(16, 16);
        btnKaydet.Click += (_, _) => Kaydet();
        var btnIptal = new SimpleButton { Text = "İptal", Size = new Size(100, 32), DialogResult = DialogResult.Cancel };

        // Düzen: iki sütunlu tablo (solda etiket, sağda alan), sabit satır yükseklikleri.
        var tablo = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(14, 12, 14, 8),
            ColumnCount = 2,
            RowCount = 7
        };
        tablo.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 110));
        tablo.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        tablo.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));    // 0 tarih
        tablo.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));    // 1 semptom
        tablo.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));    // 2 şiddet
        tablo.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));    // 3 öğün
        tablo.RowStyles.Add(new RowStyle(SizeType.Absolute, 24));    // 4 "Not" etiketi
        tablo.RowStyles.Add(new RowStyle(SizeType.Percent, 100));    // 5 not kutusu
        tablo.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));    // 6 düğmeler

        _dtTarih.Dock = _cmbSemptom.Dock = _cmbOgun.Dock = _txtNot.Dock = DockStyle.Fill;

        var siddetPaneli = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false, Margin = Padding.Empty };
        _rating.Size = new Size(170, 32);
        siddetPaneli.Controls.Add(_rating);
        siddetPaneli.Controls.Add(_lblSiddet);

        tablo.Controls.Add(Etiket("Tarih ve saat"), 0, 0);
        tablo.Controls.Add(_dtTarih, 1, 0);
        tablo.Controls.Add(Etiket("Semptom"), 0, 1);
        tablo.Controls.Add(_cmbSemptom, 1, 1);
        tablo.Controls.Add(Etiket("Şiddet"), 0, 2);
        tablo.Controls.Add(siddetPaneli, 1, 2);
        tablo.Controls.Add(Etiket("İlişkili öğün"), 0, 3);
        tablo.Controls.Add(_cmbOgun, 1, 3);
        Yerlestir(tablo, Etiket("Not"), 4);
        Yerlestir(tablo, _txtNot, 5);

        var dugmeler = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.RightToLeft,
            Padding = new Padding(0, 10, 0, 0)
        };
        dugmeler.Controls.Add(btnIptal);
        dugmeler.Controls.Add(btnKaydet);
        Yerlestir(tablo, dugmeler, 6);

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

    private int SeciliSiddet() => (int)Math.Round(_rating.Rating);

    private static string SiddetMetni(int siddet) => siddet switch
    {
        1 => "1 – Hafif",
        2 => "2 – Hafif-orta",
        3 => "3 – Orta",
        4 => "4 – Şiddetli",
        5 => "5 – Çok şiddetli",
        _ => "Yıldızlara tıklayarak seçin"
    };

    /// <summary>
    /// Semptom tarihinden önceki 48 saatteki öğünleri açılır listeye doldurur.
    /// Daha önce seçili olan öğün listede hâlâ varsa seçili kalır.
    /// </summary>
    private void OgunleriYukle()
    {
        int? oncekiSecim = _cmbOgun.EditValue is int id && id != OgunYok ? id : _mevcut?.OgunId;
        DateTime semptomZamani = _dtTarih.DateTime;

        _cmbOgun.Properties.Items.BeginUpdate();
        try
        {
            _cmbOgun.Properties.Items.Clear();
            _cmbOgun.Properties.Items.Add(new ImageComboBoxItem("(Öğünle ilişkilendirme)", (object)OgunYok));

            List<OgunKaydi> ogunler = _ogunServisi
                .Listele(semptomZamani.AddHours(-OgunAramaSaati), semptomZamani)
                .Where(o => o.Tarih <= semptomZamani && o.Tarih >= semptomZamani.AddHours(-OgunAramaSaati))
                .ToList();

            foreach (OgunKaydi o in ogunler)
            {
                string kaza = o.GlutenKazasi ? "  ⚠ kaza" : "";
                _cmbOgun.Properties.Items.Add(new ImageComboBoxItem(
                    $"{o.Tarih:dd.MM HH:mm} · {o.OgunTipi.Metin()}: {o.Aciklama}{kaza}", (object)o.Id));   // object: int verilirse simge numarası sanılıyor
            }
        }
        catch (Exception ex)
        {
            Mesaj.Hata(ex);
        }
        finally
        {
            _cmbOgun.Properties.Items.EndUpdate();
        }

        bool listedeVar = oncekiSecim is int secim && _cmbOgun.Properties.Items.Cast<ImageComboBoxItem>().Any(i => i.Value is int v && v == secim);
        _cmbOgun.EditValue = listedeVar ? oncekiSecim : OgunYok;
    }

    private void AlanlariDoldur()
    {
        if (_mevcut != null)
        {
            _dtTarih.DateTime = _mevcut.Tarih;
            _cmbSemptom.EditValue = _mevcut.SemptomTipi;
            _rating.Rating = _mevcut.Siddet;
            _txtNot.Text = _mevcut.KullaniciNotu;
        }
        else
        {
            _dtTarih.DateTime = DateTime.Now;
            _cmbSemptom.EditValue = SemptomTipi.Siskinlik;
            _rating.Rating = 3;
        }

        _lblSiddet.Text = SiddetMetni(SeciliSiddet());
        OgunleriYukle();
    }

    private void Kaydet()
    {
        try
        {
            SemptomKaydi semptom = _mevcut ?? new SemptomKaydi();
            semptom.Tarih = _dtTarih.DateTime;
            semptom.SemptomTipi = _cmbSemptom.EditValue is SemptomTipi tip ? tip : SemptomTipi.Diger;
            semptom.Siddet = SeciliSiddet();      // 1–5 dışıysa Entity DogrulamaHatasi fırlatır
            semptom.OgunId = _cmbOgun.EditValue is int ogunId && ogunId != OgunYok ? ogunId : null;
            semptom.KullaniciNotu = _txtNot.Text;

            if (_mevcut == null)
                _servis.Ekle(semptom);
            else
                _servis.Guncelle(semptom);

            DialogResult = DialogResult.OK;
            Close();
        }
        catch (Exception ex)
        {
            Mesaj.Hata(ex);
        }
    }
}
