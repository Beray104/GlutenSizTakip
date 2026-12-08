using System.ComponentModel;
using DevExpress.LookAndFeel;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using GlutenSizTakip.Business.Servisler;
using GlutenSizTakip.Entities.Concrete;
using GlutenSizTakip.Entities.Enums;
using GlutenSizTakip.UI.Ortak;

namespace GlutenSizTakip.UI.Formlar;

/// <summary>
/// Yeni ürün ekleme veya mevcut ürünü düzenleme penceresi.
/// "İçindekileri tara" düğmesi etiketteki gluten kaynaklarını bulup bir gluten durumu önerir.
/// </summary>
[DesignerCategory("Code")]
public class UrunDuzenleForm : XtraForm
{
    private readonly UrunServisi _servis;
    private readonly Urun? _mevcut;
    private readonly string? _baslangicBarkodu;
    private readonly Urun? _taslak;     // internetten gelen, henüz kaydedilmemiş ürün

    /// <summary>Bilginin kaynağı. Kullanıcı durumu kendisi değiştirirse "Elle girildi" olur.</summary>
    private UrunKaynagi _kaynak;
    private bool _yukleniyor = true;

    private readonly TextEdit _txtBarkod = new();
    private readonly TextEdit _txtAd = new();
    private readonly TextEdit _txtMarka = new();
    private readonly ImageComboBoxEdit _cmbDurum = new();
    private readonly MemoEdit _txtIcindekiler = new();
    private readonly LabelControl _lblTarama = new();
    private readonly LabelControl _lblKaynak = new();

    /// <param name="barkod">Yeni üründe barkod alanına önceden yazılacak değer (ör. sorgulanıp bulunamayan barkod).</param>
    public UrunDuzenleForm(UrunServisi servis, int? urunId, string? barkod = null)
    {
        _servis = servis;
        _baslangicBarkodu = barkod;
        if (urunId is int id)
            _mevcut = _servis.GetirId(id) ?? throw new InvalidOperationException("Ürün bulunamadı. Liste yenilenmiş olabilir.");
        _kaynak = _mevcut?.Kaynak ?? UrunKaynagi.Manuel;

        ArayuzuOlustur();
        AlanlariDoldur();
        _yukleniyor = false;
    }

    /// <summary>İnternetten (Open Food Facts) bulunan ürünü kontrol edip kaydetmek için açar.</summary>
    public UrunDuzenleForm(UrunServisi servis, Urun taslak)
    {
        _servis = servis;
        _taslak = taslak;
        _kaynak = taslak.Kaynak;

        ArayuzuOlustur();
        AlanlariDoldur();
        _yukleniyor = false;
    }

    private void ArayuzuOlustur()
    {
        Text = _mevcut != null ? "Ürünü düzenle"
             : _taslak != null ? "İnternetten bulunan ürünü kontrol edin"
             : "Yeni ürün";
        Size = new Size(600, 600);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;

        // Barkod: en fazla 14 rakam, harf yazılamaz.
        _txtBarkod.Properties.MaxLength = 14;
        _txtBarkod.Properties.NullValuePrompt = "8–14 haneli barkod (ör. 8690000000000)";
        _txtBarkod.KeyPress += (_, e) => { if (!char.IsDigit(e.KeyChar) && !char.IsControl(e.KeyChar)) e.Handled = true; };

        _txtAd.Properties.MaxLength = 200;
        _txtAd.Properties.NullValuePrompt = "ör. Glutensiz ekmek";
        _txtMarka.Properties.MaxLength = 100;
        _txtMarka.Properties.NullValuePrompt = "İsteğe bağlı";

        // Gluten durumu: simgeli Türkçe metinler.
        _cmbDurum.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
        foreach (GlutenDurumu durum in Enum.GetValues<GlutenDurumu>())
            _cmbDurum.Properties.Items.Add(new ImageComboBoxItem(UrunGorunumu.DurumMetni(durum), durum));
        _cmbDurum.EditValueChanged += (_, _) => DurumDegisti();

        _txtIcindekiler.Properties.MaxLength = 4000;
        _txtIcindekiler.Properties.NullValuePrompt = "Etiketteki içindekiler listesini yazın veya yapıştırın";

        var btnTara = new SimpleButton { Text = "İçindekileri tara", Size = new Size(140, 26) };
        btnTara.ImageOptions.SvgImage = Ikonlar.Getir(Ikonlar.Uyari);
        btnTara.ImageOptions.SvgImageSize = new Size(16, 16);
        btnTara.Click += (_, _) => IcindekileriTara();

        _lblTarama.Dock = DockStyle.Fill;
        _lblTarama.AutoSizeMode = LabelAutoSizeMode.Vertical;
        _lblKaynak.Dock = DockStyle.Fill;
        _lblKaynak.Appearance.ForeColor = DXSkinColors.ForeColors.DisabledText;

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
        tablo.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));    // 0 barkod
        tablo.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));    // 1 ad
        tablo.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));    // 2 marka
        tablo.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));    // 3 gluten durumu
        tablo.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));    // 4 "İçindekiler" + tara düğmesi
        tablo.RowStyles.Add(new RowStyle(SizeType.Percent, 100));    // 5 içindekiler kutusu
        tablo.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));    // 6 tarama sonucu
        tablo.RowStyles.Add(new RowStyle(SizeType.Absolute, 24));    // 7 kaynak
        tablo.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));    // 8 düğmeler

        _txtBarkod.Dock = _txtAd.Dock = _txtMarka.Dock = _cmbDurum.Dock = _txtIcindekiler.Dock = DockStyle.Fill;

        tablo.Controls.Add(Etiket("Barkod"), 0, 0);
        tablo.Controls.Add(_txtBarkod, 1, 0);
        tablo.Controls.Add(Etiket("Ürün adı"), 0, 1);
        tablo.Controls.Add(_txtAd, 1, 1);
        tablo.Controls.Add(Etiket("Marka"), 0, 2);
        tablo.Controls.Add(_txtMarka, 1, 2);
        tablo.Controls.Add(Etiket("Gluten durumu"), 0, 3);
        tablo.Controls.Add(_cmbDurum, 1, 3);
        tablo.Controls.Add(Etiket("İçindekiler"), 0, 4);
        var taraPaneli = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft, Margin = Padding.Empty };
        taraPaneli.Controls.Add(btnTara);
        tablo.Controls.Add(taraPaneli, 1, 4);
        Yerlestir(tablo, _txtIcindekiler, 5);
        Yerlestir(tablo, _lblTarama, 6);
        Yerlestir(tablo, _lblKaynak, 7);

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

    private static void Yerlestir(TableLayoutPanel tablo, Control kontrol, int satir)
    {
        tablo.Controls.Add(kontrol, 0, satir);
        tablo.SetColumnSpan(kontrol, 2);
    }

    private GlutenDurumu SeciliDurum() =>
        _cmbDurum.EditValue is GlutenDurumu durum ? durum : GlutenDurumu.Bilinmiyor;

    /// <summary>
    /// Kullanıcı durumu kendisi seçtiyse etiketi kontrol etmiş sayılır: kaynak "Elle girildi" olur.
    /// (Böylece yapay zekâdan gelen bir ürünü kullanıcı doğrulayıp "Glutensiz" yapabilir.)
    /// </summary>
    private void DurumDegisti()
    {
        _cmbDurum.ForeColor = UrunGorunumu.DurumRengi(SeciliDurum());
        if (!_yukleniyor)
            _kaynak = UrunKaynagi.Manuel;
        KaynagiGoster();
    }

    private void KaynagiGoster() =>
        _lblKaynak.Text = $"Bilginin kaynağı: {_kaynak.Metin()}";

    /// <summary>İçindekileri kural tabanlı tarar, sonucu gösterir ve durumu önerir.</summary>
    private void IcindekileriTara()
    {
        IcindekilerSonucu sonuc = IcindekilerAnalizi.Tara(_txtIcindekiler.Text);
        _lblTarama.Text = sonuc.Aciklama;
        _lblTarama.Appearance.ForeColor = UrunGorunumu.DurumRengi(sonuc.Oneri);

        if (sonuc.Oneri != GlutenDurumu.Bilinmiyor)
            _cmbDurum.EditValue = sonuc.Oneri;
    }

    private void AlanlariDoldur()
    {
        Urun? dolu = _mevcut ?? _taslak;
        if (dolu != null)
        {
            _txtBarkod.Text = dolu.Barkod;
            _txtAd.Text = dolu.Ad;
            _txtMarka.Text = dolu.Marka;
            _cmbDurum.EditValue = dolu.GlutenDurumu;
            _txtIcindekiler.Text = dolu.Icindekiler;
        }
        else
        {
            _txtBarkod.Text = _baslangicBarkodu;
            _cmbDurum.EditValue = GlutenDurumu.Bilinmiyor;
        }

        _cmbDurum.ForeColor = UrunGorunumu.DurumRengi(SeciliDurum());
        _lblTarama.Text = _taslak != null
            ? "Bilgiler internetten geldi ve eksik/hatalı olabilir. Paketin üzerindeki etiketle karşılaştırıp öyle kaydedin."
            : "İpucu: içindekileri girip \"İçindekileri tara\" ile gluten kaynaklarını kontrol edebilirsiniz.";
        _lblTarama.Appearance.ForeColor = DXSkinColors.ForeColors.DisabledText;
        KaynagiGoster();
    }

    private void Kaydet()
    {
        try
        {
            Urun urun = _mevcut ?? new Urun();
            urun.Barkod = _txtBarkod.Text;                 // 8–14 rakam değilse Entity DogrulamaHatasi fırlatır
            urun.Ad = _txtAd.Text;
            urun.Marka = string.IsNullOrWhiteSpace(_txtMarka.Text) ? null : _txtMarka.Text.Trim();
            urun.GlutenDurumu = SeciliDurum();
            urun.Icindekiler = string.IsNullOrWhiteSpace(_txtIcindekiler.Text) ? null : _txtIcindekiler.Text.Trim();
            urun.Kaynak = _kaynak;

            if (_mevcut == null)
                _servis.Ekle(urun);
            else
                _servis.Guncelle(urun);

            DialogResult = DialogResult.OK;
            Close();
        }
        catch (Exception ex)
        {
            Mesaj.Hata(ex);
        }
    }
}
