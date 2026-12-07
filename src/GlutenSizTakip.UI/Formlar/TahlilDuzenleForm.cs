using System.ComponentModel;
using DevExpress.LookAndFeel;
using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using GlutenSizTakip.Business.Servisler;
using GlutenSizTakip.Entities.Concrete;
using GlutenSizTakip.Entities.Enums;
using GlutenSizTakip.UI.Ortak;

namespace GlutenSizTakip.UI.Formlar;

/// <summary>
/// Yeni tahlil sonucu ekleme veya mevcut sonucu düzenleme penceresi.
/// Test adı seçilince birim ve referans aralığı o testin son kaydından otomatik doldurulur;
/// değer yazılırken sonucun düşük / normal / yüksek olduğu anında gösterilir.
/// </summary>
[DesignerCategory("Code")]
public class TahlilDuzenleForm : XtraForm
{
    private readonly TahlilServisi _servis;
    private readonly TahlilKaydi? _mevcut;

    /// <summary>Her testin son kaydı; test seçilince birim ve referans buradan önerilir.</summary>
    private readonly Dictionary<string, TahlilKaydi> _sonKayitlar;

    private readonly DateEdit _dtTarih = new();
    private readonly ComboBoxEdit _cmbTest = new();
    private readonly SpinEdit _spnDeger = SayiKutusu();
    private readonly TextEdit _txtBirim = new() { Width = 110 };
    private readonly SpinEdit _spnRefAlt = SayiKutusu();
    private readonly SpinEdit _spnRefUst = SayiKutusu();
    private readonly LabelControl _lblDurum = new();
    private readonly MemoEdit _txtNot = new();

    public TahlilDuzenleForm(TahlilServisi servis, int? tahlilId)
    {
        _servis = servis;
        if (tahlilId is int id)
            _mevcut = _servis.GetirId(id) ?? throw new InvalidOperationException("Tahlil bulunamadı. Liste yenilenmiş olabilir.");

        _sonKayitlar = _servis.SonSonuclar()
            .ToDictionary(t => t.TestAdi, StringComparer.CurrentCultureIgnoreCase);

        ArayuzuOlustur();
        AlanlariDoldur();
    }

    private static SpinEdit SayiKutusu()
    {
        var kutu = new SpinEdit { Width = 110 };
        kutu.Properties.IsFloatValue = true;
        kutu.Properties.MinValue = 0;
        kutu.Properties.MaxValue = 1_000_000;
        kutu.Properties.Increment = 0.1m;
        kutu.Properties.EditMask = "#,##0.###";
        kutu.Properties.DisplayFormat.FormatType = FormatType.Numeric;
        kutu.Properties.DisplayFormat.FormatString = "#,##0.###";
        return kutu;
    }

    private void ArayuzuOlustur()
    {
        Text = _mevcut == null ? "Yeni tahlil sonucu" : "Tahlil sonucunu düzenle";
        Size = new Size(560, 540);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;

        // Tahlil tarihi (saat gerekmiyor)
        _dtTarih.Properties.MaxValue = DateTime.Today;
        _dtTarih.Properties.DisplayFormat.FormatString = "dd.MM.yyyy";
        _dtTarih.Properties.EditFormat.FormatString = "dd.MM.yyyy";
        _dtTarih.Properties.EditMask = "dd.MM.yyyy";

        // Test adı: listeden seçilebilir ya da yeni bir ad yazılabilir.
        _cmbTest.Properties.NullValuePrompt = "Listeden seçin veya yazın (ör. Ferritin)";
        var testAdlari = TahlilServisi.YayginTestler.Keys
            .Concat(_sonKayitlar.Keys)
            .Distinct(StringComparer.CurrentCultureIgnoreCase)
            .Order();
        _cmbTest.Properties.Items.AddRange(testAdlari.ToArray());
        _cmbTest.Properties.AutoComplete = true;
        _cmbTest.SelectedIndexChanged += (_, _) => TestSecildi();
        _cmbTest.Leave += (_, _) => TestSecildi();

        _txtBirim.Properties.MaxLength = 30;
        _txtBirim.Properties.NullValuePrompt = "ör. ng/mL";

        // Değer ya da referans değişince durum etiketi güncellenir.
        _spnDeger.EditValueChanged += (_, _) => DurumuGoster();
        _spnRefAlt.EditValueChanged += (_, _) => DurumuGoster();
        _spnRefUst.EditValueChanged += (_, _) => DurumuGoster();
        _lblDurum.Appearance.Font = new Font(AppearanceObject.DefaultFont.FontFamily, 10f, FontStyle.Bold);
        _lblDurum.Padding = new Padding(0, 6, 0, 0);

        var ipucu = new LabelControl
        {
            Text = "Referans aralığını kendi sonuç kağıdından girin; laboratuvarlar farklı aralık kullanabilir.",
            Dock = DockStyle.Fill,
            AutoSizeMode = LabelAutoSizeMode.Vertical
        };
        ipucu.Appearance.ForeColor = DXSkinColors.ForeColors.DisabledText;

        _txtNot.Properties.MaxLength = 500;
        _txtNot.Properties.NullValuePrompt = "İsteğe bağlı (ör. kontrol tahlili, takviyeye başladıktan 3 ay sonra)";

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
            RowCount = 9
        };
        tablo.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 110));
        tablo.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        tablo.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));    // 0 tarih
        tablo.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));    // 1 test adı
        tablo.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));    // 2 değer + birim
        tablo.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));    // 3 referans aralığı
        tablo.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));    // 4 durum
        tablo.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));    // 5 ipucu
        tablo.RowStyles.Add(new RowStyle(SizeType.Absolute, 24));    // 6 "Not" etiketi
        tablo.RowStyles.Add(new RowStyle(SizeType.Percent, 100));    // 7 not kutusu
        tablo.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));    // 8 düğmeler

        _dtTarih.Dock = _cmbTest.Dock = _txtNot.Dock = DockStyle.Fill;

        tablo.Controls.Add(Etiket("Tahlil tarihi"), 0, 0);
        tablo.Controls.Add(_dtTarih, 1, 0);
        tablo.Controls.Add(Etiket("Test"), 0, 1);
        tablo.Controls.Add(_cmbTest, 1, 1);
        tablo.Controls.Add(Etiket("Sonuç"), 0, 2);
        tablo.Controls.Add(Satir(_spnDeger, KucukEtiket("Birim:"), _txtBirim), 1, 2);
        tablo.Controls.Add(Etiket("Referans aralığı"), 0, 3);
        tablo.Controls.Add(Satir(_spnRefAlt, KucukEtiket("–"), _spnRefUst), 1, 3);
        tablo.Controls.Add(Etiket("Durum"), 0, 4);
        tablo.Controls.Add(_lblDurum, 1, 4);
        tablo.Controls.Add(ipucu, 1, 5);
        Yerlestir(tablo, Etiket("Not"), 6);
        Yerlestir(tablo, _txtNot, 7);

        var dugmeler = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.RightToLeft,
            Padding = new Padding(0, 10, 0, 0)
        };
        dugmeler.Controls.Add(btnIptal);
        dugmeler.Controls.Add(btnKaydet);
        Yerlestir(tablo, dugmeler, 8);

        Controls.Add(tablo);
        CancelButton = btnIptal;
    }

    private static LabelControl Etiket(string metin) =>
        new() { Text = metin, Dock = DockStyle.Fill, Padding = new Padding(0, 6, 0, 0) };

    private static LabelControl KucukEtiket(string metin) =>
        new() { Text = metin, AutoSizeMode = LabelAutoSizeMode.Horizontal, Padding = new Padding(10, 6, 6, 0) };

    /// <summary>Birkaç kontrolü yan yana dizen satır (ör. değer + birim).</summary>
    private static FlowLayoutPanel Satir(params Control[] kontroller)
    {
        var panel = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false, Margin = Padding.Empty };
        panel.Controls.AddRange(kontroller);
        return panel;
    }

    private static void Yerlestir(TableLayoutPanel tablo, Control kontrol, int satir)
    {
        tablo.Controls.Add(kontrol, 0, satir);
        tablo.SetColumnSpan(kontrol, 2);
    }

    /// <summary>
    /// Yeni kayıtta test seçilince birimi ve referans aralığını öner:
    /// önce bu testin son kaydına, yoksa yaygın testler listesine bakılır.
    /// Kullanıcının zaten yazdığı değerlerin üzerine yazılmaz.
    /// </summary>
    private void TestSecildi()
    {
        if (_mevcut != null)
            return;

        string ad = _cmbTest.Text.Trim();
        if (_sonKayitlar.TryGetValue(ad, out TahlilKaydi? son))
        {
            if (string.IsNullOrWhiteSpace(_txtBirim.Text))
                _txtBirim.Text = son.Birim;
            if (_spnRefAlt.Value == 0 && _spnRefUst.Value == 0)
            {
                _spnRefAlt.Value = son.RefAlt;
                _spnRefUst.Value = son.RefUst;
            }
        }
        else if (TahlilServisi.YayginTestler.TryGetValue(ad, out string? birim) && string.IsNullOrWhiteSpace(_txtBirim.Text))
        {
            _txtBirim.Text = birim;
        }
    }

    /// <summary>Girilen değeri referans aralığıyla karşılaştırıp sonucu renkli gösterir.</summary>
    private void DurumuGoster()
    {
        decimal alt = _spnRefAlt.Value, ust = _spnRefUst.Value, deger = _spnDeger.Value;
        if (ust <= 0 || alt > ust)
        {
            _lblDurum.Text = "Referans aralığını girin";
            _lblDurum.Appearance.ForeColor = DXSkinColors.ForeColors.DisabledText;
            return;
        }

        TahlilSonucDurumu durum = deger < alt ? TahlilSonucDurumu.Dusuk
                                : deger > ust ? TahlilSonucDurumu.Yuksek
                                : TahlilSonucDurumu.Normal;
        _lblDurum.Text = TahlilGorunumu.DurumMetni(durum);
        _lblDurum.Appearance.ForeColor = TahlilGorunumu.DurumRengi(durum);
    }

    private void AlanlariDoldur()
    {
        if (_mevcut != null)
        {
            _dtTarih.DateTime = _mevcut.Tarih;
            _cmbTest.Text = _mevcut.TestAdi;
            _spnDeger.Value = _mevcut.Deger;
            _txtBirim.Text = _mevcut.Birim;
            _spnRefAlt.Value = _mevcut.RefAlt;
            _spnRefUst.Value = _mevcut.RefUst;
            _txtNot.Text = _mevcut.KullaniciNotu;
        }
        else
        {
            _dtTarih.DateTime = DateTime.Today;
        }

        DurumuGoster();
    }

    private void Kaydet()
    {
        try
        {
            TahlilKaydi tahlil = _mevcut ?? new TahlilKaydi();
            tahlil.Tarih = _dtTarih.DateTime.Date;
            tahlil.TestAdi = _cmbTest.Text;                  // boşsa Entity DogrulamaHatasi fırlatır
            tahlil.Deger = _spnDeger.Value;
            tahlil.Birim = _txtBirim.Text;
            tahlil.ReferansAraligiAyarla(_spnRefAlt.Value, _spnRefUst.Value);   // alt > üst ise hata
            tahlil.KullaniciNotu = _txtNot.Text;

            if (_mevcut == null)
                _servis.Ekle(tahlil);
            else
                _servis.Guncelle(tahlil);

            DialogResult = DialogResult.OK;
            Close();
        }
        catch (Exception ex)
        {
            Mesaj.Hata(ex);
        }
    }
}
