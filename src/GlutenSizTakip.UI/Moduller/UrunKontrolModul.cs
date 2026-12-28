using DevExpress.LookAndFeel;
using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using GlutenSizTakip.Business.Servisler;
using GlutenSizTakip.Entities.Concrete;
using GlutenSizTakip.Entities.Enums;
using GlutenSizTakip.UI.Formlar;
using GlutenSizTakip.UI.Ortak;

namespace GlutenSizTakip.UI.Moduller;

/// <summary>
/// Ürün Kontrol ekranı: üstte barkod sorgulama ve sonuç kartı, altta kayıtlı ürünler.
/// Barkod okuyucular klavye gibi çalışıp sonunda Enter gönderdiği için,
/// okuyucuyla okutmak da elle yazıp Enter'a basmak da aynı sorguyu başlatır.
/// </summary>
public class UrunKontrolModul : ModulBase, ICrudModul, ITopluSilme, IExcelAktarim
{
    private readonly UrunServisi _servis = new();

    private readonly TextEdit _txtBarkod = new();
    private readonly LabelControl _lblDurum = new();
    private readonly LabelControl _lblBilgi = new();
    private readonly SimpleButton _btnKartIslemi = new() { Size = new Size(120, 32), Visible = false };

    private readonly GridControl _grid = new();
    private readonly GridView _gridView;

    /// <summary>Son sorgunun sonucu: bulunan ürün veya bulunamayan barkod.</summary>
    private Urun? _bulunanUrun;
    private string? _bulunamayanBarkod;
    private Urun? _internetUrunu;          // internetten bulunan, henüz kaydedilmemiş ürün
    private EtiketAnalizSonucu? _fotoSonucu;   // fotoğraftan okunan, henüz kaydedilmemiş ürün
    private readonly EtiketAnalizServisi _etiketServisi = new();
    private readonly SimpleButton _btnFoto = new() { Text = "Fotoğrafla kontrol", Size = new Size(150, 32) };
    private int _sorguNo;                  // eski bir sorgunun geç gelen cevabını yok saymak için

    private readonly SimpleButton _btnSorgula = new() { Text = "Sorgula", Size = new Size(110, 32) };

    public override string Baslik => "Ürün Kontrol";

    public override string Aciklama => "Barkod ya da etiket fotoğrafıyla gluten durumunu kontrol edin";

    public UrunKontrolModul()
    {
        _gridView = Tablo.Hazirla(_grid, "Ürün adı, marka veya barkodla ara...", SeciliyiDuzenle, SeciliyiSil);
        TabloyuHazirla();

        Controls.Add(_grid);
        Controls.Add(SorguPaneliOlustur());
    }

    private Control SorguPaneliOlustur()
    {
        var panel = new PanelControl { Dock = DockStyle.Top, Height = 160 };

        // 1. satır: barkod kutusu + Sorgula
        _txtBarkod.Width = 260;
        _txtBarkod.Properties.MaxLength = 14;
        _txtBarkod.Properties.Appearance.Font = new Font(AppearanceObject.DefaultFont.FontFamily, 13f);
        _txtBarkod.Properties.NullValuePrompt = "Barkodu okutun veya yazın";
        _txtBarkod.KeyPress += (_, e) => { if (!char.IsDigit(e.KeyChar) && !char.IsControl(e.KeyChar)) e.Handled = true; };
        _txtBarkod.KeyDown += (_, e) =>
        {
            if (e.KeyCode != Keys.Enter) return;
            e.SuppressKeyPress = true;
            Sorgula();
        };

        _btnSorgula.ImageOptions.SvgImage = Ikonlar.Getir(Ikonlar.Barkod);
        _btnSorgula.ImageOptions.SvgImageSize = new Size(20, 20);
        _btnSorgula.Click += (_, _) => Sorgula();

        _btnFoto.ImageOptions.SvgImage = Ikonlar.Getir(Ikonlar.Asistan);
        _btnFoto.ImageOptions.SvgImageSize = new Size(20, 20);
        _btnFoto.ToolTip = "Barkod yoksa: ambalajın içindekiler kısmının fotoğrafını seçin, yapay zekâ okusun.";
        _btnFoto.Enabled = _etiketServisi.Hazir;
        _btnFoto.Click += (_, _) => FotograflaKontrol();

        var ustSatir = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false, Padding = new Padding(4, 6, 0, 0) };
        ustSatir.Controls.AddRange(new Control[]
        {
            new LabelControl { Text = "Barkod:", Padding = new Padding(0, 8, 4, 0), AutoSizeMode = LabelAutoSizeMode.Horizontal },
            _txtBarkod, _btnSorgula,
            new LabelControl { Text = "veya", Padding = new Padding(10, 8, 6, 0), AutoSizeMode = LabelAutoSizeMode.Horizontal },
            _btnFoto
        });

        // 2. satır: sonuç kartı (büyük renkli durum + ürün bilgisi + Ekle/Düzenle düğmesi)
        _lblDurum.Appearance.Font = new Font(AppearanceObject.DefaultFont.FontFamily, 16f, FontStyle.Bold);
        _lblDurum.Dock = DockStyle.Fill;
        _lblDurum.AutoSizeMode = LabelAutoSizeMode.None;
        _lblDurum.Appearance.TextOptions.VAlignment = VertAlignment.Top;
        _lblDurum.Padding = new Padding(8, 4, 0, 0);
        _lblBilgi.Dock = DockStyle.Fill;
        _lblBilgi.AutoSizeMode = LabelAutoSizeMode.None;
        _lblBilgi.Appearance.TextOptions.WordWrap = WordWrap.Wrap;
        _lblBilgi.Appearance.TextOptions.VAlignment = VertAlignment.Top;
        _lblBilgi.Padding = new Padding(0, 6, 0, 0);
        _btnKartIslemi.Anchor = AnchorStyles.Top | AnchorStyles.Left;
        _btnKartIslemi.Click += (_, _) => KartIsleminiYap();

        // Kart: solda büyük durum yazısı, sağda ürün bilgisi ve altında Ekle/Düzenle düğmesi.
        var kart = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 2 };
        kart.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 230));
        kart.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        kart.RowStyles.Add(new RowStyle(SizeType.Absolute, 56));
        kart.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        kart.Controls.Add(_lblDurum, 0, 0);
        kart.SetRowSpan(_lblDurum, 2);
        kart.Controls.Add(_lblBilgi, 1, 0);
        kart.Controls.Add(_btnKartIslemi, 1, 1);

        var duzen = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2 };
        duzen.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
        duzen.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        duzen.Controls.Add(ustSatir, 0, 0);
        duzen.Controls.Add(kart, 0, 1);

        panel.Controls.Add(duzen);
        return panel;
    }

    private void TabloyuHazirla()
    {
        _gridView.Columns.AddRange(new[]
        {
            Tablo.Sutun(nameof(Urun.Barkod), "Barkod", 120),
            Tablo.Sutun(nameof(Urun.Ad), "Ürün", 220),
            Tablo.Sutun(nameof(Urun.Marka), "Marka", 130),
            Tablo.Sutun(nameof(Urun.GlutenDurumu), "Gluten durumu", 130),
            Tablo.Sutun(nameof(Urun.Kaynak), "Kaynak", 120),
            Tablo.Sutun(nameof(Urun.EklenmeTarihi), "Eklenme", 120)
        });

        var barkod = _gridView.Columns[nameof(Urun.Barkod)];
        barkod.Summary.Add(DevExpress.Data.SummaryItemType.Count, barkod.FieldName, "{0} ürün");
        var eklenme = _gridView.Columns[nameof(Urun.EklenmeTarihi)];
        eklenme.DisplayFormat.FormatType = FormatType.DateTime;
        eklenme.DisplayFormat.FormatString = "dd.MM.yyyy";
        _gridView.Columns[nameof(Urun.Ad)].SortOrder = DevExpress.Data.ColumnSortOrder.Ascending;

        _gridView.CustomColumnDisplayText += (_, e) =>
        {
            if (e.Value is GlutenDurumu durum)
                e.DisplayText = UrunGorunumu.DurumMetni(durum);
            else if (e.Value is UrunKaynagi kaynak)
                e.DisplayText = kaynak.Metin();
        };

        DurumEtiketi.Uygula<Urun>(_gridView, nameof(Urun.GlutenDurumu), u => UrunGorunumu.Etiket(u.GlutenDurumu));
    }

    public override void Yenile()
    {
        try
        {
            int? seciliId = (_gridView.GetFocusedRow() as Urun)?.Id;
            List<Urun> urunler = _servis.Listele();
            _grid.DataSource = urunler;
            _gridView.BestFitColumns();
            if (seciliId is int id)
                SatiriSec(id);

            // Sorgu yapılmadıysa kartta genel özet görünsün.
            if (_bulunanUrun == null && _bulunamayanBarkod == null && _internetUrunu == null && _fotoSonucu == null)
                OzetiGoster(urunler);
        }
        catch (Exception ex)
        {
            Mesaj.Hata(ex);
        }
    }

    private void OzetiGoster(List<Urun> urunler)
    {
        _lblDurum.Text = "Barkod sorgula";
        _lblDurum.Appearance.ForeColor = DXSkinColors.ForeColors.ControlText;
        int Say(GlutenDurumu d) => urunler.Count(u => u.GlutenDurumu == d);
        _lblBilgi.Text = urunler.Count == 0
            ? "Henüz kayıtlı ürün yok. Barkodu okutun; ürün kayıtlı değilse buradan ekleyebilirsiniz."
            : $"Kayıtlı {urunler.Count} ürün: {Say(GlutenDurumu.Glutensiz)} glutensiz · {Say(GlutenDurumu.Riskli)} riskli · " +
              $"{Say(GlutenDurumu.GlutenIcerir)} gluten içerir · {Say(GlutenDurumu.Bilinmiyor)} bilinmiyor";
        _btnKartIslemi.Visible = false;
    }

    /// <summary>
    /// Barkodu önce kayıtlı ürünlerde arar; yoksa internette (Open Food Facts) arar.
    /// İnternet araması beklenirken ekran donmasın diye async çalışır.
    /// </summary>
    private async void Sorgula()
    {
        string barkod = _txtBarkod.Text.Trim();
        if (barkod.Length is < 8 or > 14)
        {
            Mesaj.Uyari("Barkod 8–14 haneli olmalıdır.");
            _txtBarkod.Focus();
            return;
        }

        int buSorgu = ++_sorguNo;
        _internetUrunu = null;
        _fotoSonucu = null;
        try
        {
            // 1) Kayıtlı ürünler
            _bulunanUrun = _servis.GetirBarkod(barkod);
            _bulunamayanBarkod = null;
            if (_bulunanUrun != null)
            {
                BulunanUrunuGoster(_bulunanUrun);
                return;
            }

            // 2) İnternet
            AraniyorGoster(barkod);
            Urun? internettenGelen = await _servis.InternettenAraAsync(barkod);
            if (buSorgu != _sorguNo)
                return;                    // bu arada yeni bir barkod okutuldu

            if (internettenGelen != null)
            {
                _internetUrunu = internettenGelen;
                InternetUrununuGoster(internettenGelen);
            }
            else
            {
                _bulunamayanBarkod = barkod;
                BulunamadiGoster(barkod);
            }
        }
        catch (Exception ex)
        {
            if (buSorgu != _sorguNo)
                return;
            _bulunamayanBarkod = barkod;
            BulunamadiGoster(barkod);
            Mesaj.Hata(ex);
        }
        finally
        {
            if (buSorgu == _sorguNo)
            {
                _btnSorgula.Enabled = true;
                // Sonraki okutma eski barkodun üzerine yazsın.
                _txtBarkod.Focus();
                _txtBarkod.SelectAll();
            }
        }
    }

    /// <summary>
    /// Barkodsuz kontrol: etiket fotoğrafını yapay zekâya okutur, sonucu kartta gösterir.
    /// Fotoğrafta barkod da okunduysa ve o barkod kayıtlıysa kayıtlı ürün gösterilir.
    /// </summary>
    private async void FotograflaKontrol()
    {
        using var secici = new OpenFileDialog
        {
            Title = "Ambalajın içindekiler kısmının fotoğrafını seçin",
            Filter = EtiketAnalizServisi.DosyaFiltresi
        };
        if (secici.ShowDialog(FindForm()) != DialogResult.OK)
            return;

        int buSorgu = ++_sorguNo;
        _bulunanUrun = null;
        _bulunamayanBarkod = null;
        _internetUrunu = null;
        _fotoSonucu = null;

        _btnFoto.Enabled = _btnSorgula.Enabled = false;
        _lblDurum.Text = "Okunuyor...";
        _lblDurum.Appearance.ForeColor = DXSkinColors.ForeColors.DisabledText;
        _lblBilgi.Text = $"{System.IO.Path.GetFileName(secici.FileName)} yapay zekâ ile okunuyor, birkaç saniye sürebilir...";
        _btnKartIslemi.Visible = false;
        try
        {
            EtiketAnalizSonucu sonuc = await _etiketServisi.FotograftanOkuAsync(secici.FileName);
            if (buSorgu != _sorguNo)
                return;

            // Fotoğraftaki barkod kayıtlı bir ürüne aitse, kayıtlı (kullanıcının onayladığı) bilgi esas alınır.
            Urun? kayitli = sonuc.Barkod == null ? null : _servis.GetirBarkod(sonuc.Barkod);
            if (kayitli != null)
            {
                _bulunanUrun = kayitli;
                _txtBarkod.Text = kayitli.Barkod;
                BulunanUrunuGoster(kayitli);
                _lblBilgi.Text += $"\nFotoğraftaki barkod bu kayıtlı ürünle eşleşti. Yapay zekâ yorumu: {UrunGorunumu.DurumMetni(sonuc.Oneri)}";
                return;
            }

            _fotoSonucu = sonuc;
            FotoSonucunuGoster(sonuc);
        }
        catch (Exception ex)
        {
            if (buSorgu != _sorguNo)
                return;
            OzetiGoster(_servis.Listele());
            Mesaj.Hata(ex);
        }
        finally
        {
            if (buSorgu == _sorguNo)
            {
                _btnFoto.Enabled = true;
                _btnSorgula.Enabled = true;
            }
        }
    }

    private void FotoSonucunuGoster(EtiketAnalizSonucu sonuc)
    {
        _lblDurum.Text = UrunGorunumu.DurumMetni(sonuc.Oneri);
        _lblDurum.Appearance.ForeColor = UrunGorunumu.DurumRengi(sonuc.Oneri);

        string ad = string.Join(" – ", new[] { sonuc.Marka, sonuc.UrunAdi }.Where(s => s != null));
        if (ad.Length == 0) ad = "Adı okunamayan ürün";
        _lblBilgi.Text = $"{ad} · fotoğraftan okundu (yapay zekâ, henüz kaydedilmedi)\n{sonuc.Aciklama}";

        _btnKartIslemi.Text = "Ürün olarak kaydet";
        _btnKartIslemi.Width = 170;
        _btnKartIslemi.ImageOptions.SvgImage = Ikonlar.Getir(Ikonlar.Ekle);
        _btnKartIslemi.ImageOptions.SvgImageSize = new Size(16, 16);
        _btnKartIslemi.Visible = sonuc.Icindekiler != null;
    }

    private void FotoSonucunuKaydet(EtiketAnalizSonucu sonuc)
    {
        using var form = new UrunDuzenleForm(_servis, sonuc);
        if (form.ShowDialog(FindForm()) != DialogResult.OK)
            return;

        // Kaydedilen ürünü barkoduyla bulup kartta göster.
        string barkod = form.KaydedilenBarkod ?? "";
        _fotoSonucu = null;
        _txtBarkod.Text = barkod;
        SonrakiDurumuGuncelle(barkod.Length > 0 ? barkod : null);
    }

    private void AraniyorGoster(string barkod)
    {
        _btnSorgula.Enabled = false;
        _lblDurum.Text = "Aranıyor...";
        _lblDurum.Appearance.ForeColor = DXSkinColors.ForeColors.DisabledText;
        _lblBilgi.Text = $"{barkod} kayıtlı ürünlerde yok, {_servis.DisKaynakAdi}'te aranıyor...";
        _btnKartIslemi.Visible = false;
    }

    /// <summary>İnternetten bulunan (henüz kaydedilmemiş) ürünü kartta gösterir.</summary>
    private void InternetUrununuGoster(Urun urun)
    {
        _lblDurum.Text = UrunGorunumu.DurumMetni(urun.GlutenDurumu);
        _lblDurum.Appearance.ForeColor = UrunGorunumu.DurumRengi(urun.GlutenDurumu);

        string ad = string.IsNullOrWhiteSpace(urun.Marka) ? urun.Ad : $"{urun.Marka} – {urun.Ad}";
        string aciklama = urun.GlutenDurumu == GlutenDurumu.Bilinmiyor
            ? "Gluten bilgisi bulunamadı; paketin etiketini kontrol edin."
            : "Bu sonuç internetteki bilgiye göre; paketin etiketiyle karşılaştırın.";
        _lblBilgi.Text = $"{ad}\n{_servis.DisKaynakAdi}'te bulundu (henüz kaydedilmedi). {aciklama}";

        _btnKartIslemi.Text = "Kontrol et ve kaydet";
        _btnKartIslemi.Width = 170;
        _btnKartIslemi.ImageOptions.SvgImage = Ikonlar.Getir(Ikonlar.Ekle);
        _btnKartIslemi.ImageOptions.SvgImageSize = new Size(16, 16);
        _btnKartIslemi.Visible = true;
    }

    private void BulunanUrunuGoster(Urun urun)
    {
        _lblDurum.Text = UrunGorunumu.DurumMetni(urun.GlutenDurumu);
        _lblDurum.Appearance.ForeColor = UrunGorunumu.DurumRengi(urun.GlutenDurumu);

        string ad = string.IsNullOrWhiteSpace(urun.Marka) ? urun.Ad : $"{urun.Marka} – {urun.Ad}";
        string uyari = urun.GlutenDurumu switch
        {
            GlutenDurumu.Riskli => "Çapraz bulaşma riski olabilir; etiketi kontrol edin.",
            GlutenDurumu.Bilinmiyor => "Gluten durumu henüz belirlenmemiş; etiketi kontrol edip güncelleyin.",
            _ => ""
        };
        _lblBilgi.Text = $"{ad}\nBarkod: {urun.Barkod} · Kaynak: {urun.Kaynak.Metin()}\n{uyari}".TrimEnd();

        _btnKartIslemi.Text = "Düzenle";
        _btnKartIslemi.Width = 120;
        _btnKartIslemi.ImageOptions.SvgImage = Ikonlar.Getir(Ikonlar.Duzenle);
        _btnKartIslemi.ImageOptions.SvgImageSize = new Size(16, 16);
        _btnKartIslemi.Visible = true;

        SatiriSec(urun.Id);
    }

    private void BulunamadiGoster(string barkod)
    {
        _lblDurum.Text = "Kayıtlı değil";
        _lblDurum.Appearance.ForeColor = DXSkinColors.ForeColors.DisabledText;
        _lblBilgi.Text = $"{barkod} barkodlu ürün ne kayıtlı ürünlerde ne de {_servis.DisKaynakAdi}'te bulundu.\n" +
                         "Etiketi kontrol edip ürünü kendiniz ekleyebilirsiniz.";

        _btnKartIslemi.Text = "Ürünü ekle";
        _btnKartIslemi.Width = 120;
        _btnKartIslemi.ImageOptions.SvgImage = Ikonlar.Getir(Ikonlar.Ekle);
        _btnKartIslemi.ImageOptions.SvgImageSize = new Size(16, 16);
        _btnKartIslemi.Visible = true;
    }

    /// <summary>Karttaki düğme: bulunan ürünü düzenler veya bulunamayan barkodla yeni ürün ekler.</summary>
    private void KartIsleminiYap()
    {
        if (_fotoSonucu != null)
            FotoSonucunuKaydet(_fotoSonucu);
        else if (_internetUrunu != null)
            InternetUrununuKaydet(_internetUrunu);
        else if (_bulunanUrun != null)
            DuzenlemeAc(_bulunanUrun.Id);
        else if (_bulunamayanBarkod != null)
            EklemeAc(_bulunamayanBarkod);
    }

    private void SatiriSec(int urunId)
    {
        int satir = _gridView.LocateByValue(nameof(Urun.Id), urunId);
        if (satir >= 0)
            _gridView.FocusedRowHandle = satir;
    }

    /// <summary>Kayıt değiştikten sonra listeyi ve (varsa) son sorgunun kartını tazeler.</summary>
    private void SonrakiDurumuGuncelle(string? sorgulananBarkod)
    {
        Yenile();
        VeriDegistiBildir();

        if (sorgulananBarkod != null)
        {
            _internetUrunu = null;
            _bulunanUrun = _servis.GetirBarkod(sorgulananBarkod);
            _bulunamayanBarkod = _bulunanUrun == null ? sorgulananBarkod : null;
            if (_bulunanUrun != null) BulunanUrunuGoster(_bulunanUrun);
            else BulunamadiGoster(sorgulananBarkod);
        }
    }

    private void InternetUrununuKaydet(Urun taslak)
    {
        using var form = new UrunDuzenleForm(_servis, taslak);
        if (form.ShowDialog(FindForm()) == DialogResult.OK)
            SonrakiDurumuGuncelle(taslak.Barkod);
    }

    private void EklemeAc(string? barkod)
    {
        using var form = new UrunDuzenleForm(_servis, null, barkod);
        if (form.ShowDialog(FindForm()) == DialogResult.OK)
            SonrakiDurumuGuncelle(barkod);
    }

    private void DuzenlemeAc(int urunId)
    {
        using var form = new UrunDuzenleForm(_servis, urunId);
        if (form.ShowDialog(FindForm()) == DialogResult.OK)
            SonrakiDurumuGuncelle(_bulunanUrun?.Id == urunId ? _bulunanUrun.Barkod : null);
    }

    private Urun? SeciliUrun() => _gridView.GetFocusedRow() as Urun;

    public void YeniKayit() => EklemeAc(null);

    public void SeciliyiDuzenle()
    {
        Urun? secili = SeciliUrun();
        if (secili == null)
        {
            Mesaj.Uyari("Düzenlemek için listeden bir ürün seçin.");
            return;
        }
        DuzenlemeAc(secili.Id);
    }

    public GridView ExcelTablosu => _gridView;

    // --- Toplu silme (ITopluSilme) ---
    public GridView SilmeTablosu => _gridView;

    public string SilmeUyarisi => "";

    public string KayitAdi(object satir) => satir.ToString()!;

    public void KaydiSil(object satir)
    {
        var urun = (Urun)satir;
        _servis.Sil(urun.Id);
        if (_bulunanUrun?.Id == urun.Id)
        {
            // Kartta gösterilen ürün silindiyse kart "kayıtlı değil" durumuna geçer.
            _bulunamayanBarkod = _bulunanUrun.Barkod;
            _bulunanUrun = null;
            BulunamadiGoster(_bulunamayanBarkod);
        }
    }

    public void SeciliyiSil()
    {
        Urun? secili = SeciliUrun();
        if (secili == null)
        {
            Mesaj.Uyari("Silmek için listeden bir ürün seçin.");
            return;
        }

        if (!Mesaj.Onay($"Bu ürün silinsin mi?\n\n{secili}"))
            return;

        try
        {
            KaydiSil(secili);
            Yenile();
            VeriDegistiBildir();
        }
        catch (Exception ex)
        {
            Mesaj.Hata(ex);
        }
    }
}
