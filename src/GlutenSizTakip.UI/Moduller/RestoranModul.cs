using DevExpress.Data;
using DevExpress.LookAndFeel;
using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Repository;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using GlutenSizTakip.Business.Servisler;
using GlutenSizTakip.Entities.Concrete;
using GlutenSizTakip.UI.Formlar;
using GlutenSizTakip.UI.Ortak;

namespace GlutenSizTakip.UI.Moduller;

/// <summary>
/// Restoranlar ekranı: solda restoranlar ve çapraz bulaş riskleri, sağda seçilen restoranın
/// risk nedenleri, kontrolleri ve yorumları. Yorum eklenince risk hemen yeniden hesaplanır.
/// </summary>
public class RestoranModul : ModulBase, ICrudModul, ITopluSilme, IExcelAktarim
{
    /// <summary>Soldaki listede bir satır (görünüm modeli).</summary>
    private sealed class Satir
    {
        public required RestoranDurumu Durum { get; init; }
        public int Id => Durum.Restoran.Id;
        public string Ad => Durum.Restoran.Ad;
        public string? Semt => Durum.Restoran.Semt;
        public string? Mutfak => Durum.Restoran.MutfakTuru;
        public string Risk => RiskGorunumu.Metin(Durum.Risk.Risk);
        public double? Puan => Durum.OrtalamaPuan;
        public int Yorum => Durum.Yorumlar.Count;
        public int Semptom => Durum.SemptomSayisi;
    }

    private readonly RestoranServisi _servis = new();

    private readonly GridControl _grid = new();
    private readonly GridView _gridView;
    private readonly GridControl _gridYorum = new();
    private readonly GridView _yorumView;

    private readonly LabelControl _lblAd = MetinAlani(15f, FontStyle.Bold);
    private readonly LabelControl _lblRisk = MetinAlani(13f, FontStyle.Bold);
    private readonly LabelControl _lblNedenler = MetinAlani(9.5f);
    private readonly LabelControl _lblKontroller = MetinAlani(9.5f);
    private readonly LabelControl _lblYorumBaslik = MetinAlani(10.5f, FontStyle.Bold);
    private readonly SimpleButton _btnYorumEkle = new() { Text = "Yorum ekle", Size = new Size(120, 30) };
    private readonly SimpleButton _btnYorumSil = new() { Text = "Yorumu sil", Size = new Size(110, 30) };

    public override string Baslik => "Restoranlar";

    public override string Aciklama => "Dışarıda yemeden önce çapraz bulaş riskini ve nedenlerini görün";

    public RestoranModul()
    {
        _gridView = Tablo.Hazirla(_grid, "Restoranlarda ara (ör. kafe, merkez)...", SeciliyiDuzenle, SeciliyiSil);
        ListeyiHazirla();
        _yorumView = YorumTablosunuHazirla();

        _btnYorumEkle.ImageOptions.SvgImage = Ikonlar.Getir(Ikonlar.Ekle);
        _btnYorumEkle.ImageOptions.SvgImageSize = new Size(16, 16);
        _btnYorumEkle.Click += (_, _) => YorumEkle();
        _btnYorumSil.Click += (_, _) => YorumSil();

        var duzen = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
        duzen.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 54));
        duzen.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 46));
        duzen.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        duzen.Controls.Add(_grid, 0, 0);
        duzen.Controls.Add(DetayPaneli(), 1, 0);
        Controls.Add(duzen);

        DetayiGoster();
    }

    private static LabelControl MetinAlani(float punto, FontStyle stil = FontStyle.Regular)
    {
        var l = new LabelControl { Dock = DockStyle.Fill, AutoSizeMode = LabelAutoSizeMode.None };
        l.Appearance.Font = new Font(AppearanceObject.DefaultFont.FontFamily, punto, stil);
        l.Appearance.TextOptions.WordWrap = WordWrap.Wrap;
        l.Appearance.TextOptions.VAlignment = VertAlignment.Top;
        l.Appearance.TextOptions.Trimming = Trimming.EllipsisCharacter;
        return l;
    }

    private void ListeyiHazirla()
    {
        _gridView.OptionsView.ShowGroupPanel = false;
        _gridView.Columns.AddRange(new[]
        {
            Tablo.Sutun(nameof(Satir.Ad), "Restoran", 190),
            Tablo.Sutun(nameof(Satir.Semt), "Semt", 90),
            Tablo.Sutun(nameof(Satir.Mutfak), "Mutfak", 100),
            Tablo.Sutun(nameof(Satir.Risk), "Çapraz bulaş riski", 130),
            Tablo.Sutun(nameof(Satir.Puan), "Puan", 55),
            Tablo.Sutun(nameof(Satir.Yorum), "Yorum", 55),
            Tablo.Sutun(nameof(Satir.Semptom), "Semptom", 65)
        });
        _gridView.Columns[nameof(Satir.Ad)].Summary.Add(SummaryItemType.Count, nameof(Satir.Ad), "{0} restoran");
        _gridView.Columns[nameof(Satir.Puan)].DisplayFormat.FormatType = FormatType.Numeric;
        _gridView.Columns[nameof(Satir.Puan)].DisplayFormat.FormatString = "0.0";
        _gridView.Columns[nameof(Satir.Semptom)].ToolTip = "Yemekten sonra semptom bildiren yorum sayısı";

        _gridView.RowCellStyle += (_, e) =>
        {
            if (e.Column.FieldName == nameof(Satir.Semptom) && _gridView.GetRow(e.RowHandle) is Satir { Semptom: > 0 })
                e.Appearance.ForeColor = DXSkinColors.ForeColors.Critical;
        };
        DurumEtiketi.Uygula<Satir>(_gridView, nameof(Satir.Risk), s => RiskGorunumu.Etiket(s.Durum.Risk.Risk));
        _gridView.FocusedRowObjectChanged += (_, _) => DetayiGoster();
    }

    private GridView YorumTablosunuHazirla()
    {
        var g = new GridView(_gridYorum);
        _gridYorum.Dock = DockStyle.Fill;
        _gridYorum.MainView = g;
        g.OptionsBehavior.Editable = false;
        g.OptionsView.ShowGroupPanel = false;
        g.OptionsView.ShowIndicator = false;
        g.OptionsView.RowAutoHeight = true;   // uzun yorumlar satıra sığsın
        g.OptionsDetail.EnableMasterViewMode = false;
        g.OptionsSelection.EnableAppearanceFocusedCell = false;

        var uzunMetin = new RepositoryItemMemoEdit();
        _gridYorum.RepositoryItems.Add(uzunMetin);
        g.Columns.AddRange(new[]
        {
            Tablo.Sutun(nameof(RestoranYorumu.Tarih), "Tarih", 80),
            Tablo.Sutun(nameof(RestoranYorumu.Yazar), "Yazan", 80),
            Tablo.Sutun(nameof(RestoranYorumu.Puan), "Puan", 90),
            Tablo.Sutun(nameof(RestoranYorumu.Metin), "Yorum", 300)
        });
        g.Columns[nameof(RestoranYorumu.Puan)].MinWidth = 105;   // beş yıldız her genişlikte sığsın
        g.Columns[nameof(RestoranYorumu.Metin)].ColumnEdit = uzunMetin;
        g.Columns[nameof(RestoranYorumu.Tarih)].DisplayFormat.FormatType = FormatType.DateTime;
        g.Columns[nameof(RestoranYorumu.Tarih)].DisplayFormat.FormatString = "dd.MM.yyyy";
        g.Columns[nameof(RestoranYorumu.Puan)].AppearanceCell.TextOptions.HAlignment = HorzAlignment.Near;
        // Yıldızlar okunur olsun (Semptom ekranındakiyle aynı görünüm).
        g.Columns[nameof(RestoranYorumu.Puan)].AppearanceCell.Font = new Font("Segoe UI Symbol", 12f);
        g.Columns[nameof(RestoranYorumu.Puan)].AppearanceCell.ForeColor = Color.FromArgb(230, 160, 0);
        g.FocusRectStyle = DrawFocusRectStyle.None;   // seçili hücrede mavi çerçeve çıkmasın

        g.CustomColumnDisplayText += (_, e) =>
        {
            if (e.Column.FieldName == nameof(RestoranYorumu.Puan) && e.Value is int puan)
                e.DisplayText = SemptomTakibiModul.Yildizlar(puan);
        };
        // Semptom bildiren yorumlar kırmızı
        g.RowStyle += (_, e) =>
        {
            if (g.GetRow(e.RowHandle) is RestoranYorumu { SemptomYasandi: true })
            {
                e.Appearance.ForeColor = DXSkinColors.ForeColors.Critical;
                e.HighPriority = true;
            }
        };
        return g;
    }

    private Control DetayPaneli()
    {
        var uyari = MetinAlani(9f);
        uyari.Text = "Düşük risk \"güvenli\" demek değildir. Her gidişinizde çölyak olduğunuzu söyleyip " +
                     "hazırlık alanını ve fritözü personele yeniden sorun.";
        uyari.Appearance.ForeColor = DXSkinColors.ForeColors.Warning;

        // Nedenler (sol) ve kontroller (sağ) yan yana
        var bilgi = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Margin = Padding.Empty };
        bilgi.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58));
        bilgi.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42));
        bilgi.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        bilgi.Controls.Add(_lblNedenler, 0, 0);
        bilgi.Controls.Add(_lblKontroller, 1, 0);

        var yorumUst = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 1, Margin = Padding.Empty };
        yorumUst.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        yorumUst.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 128));
        yorumUst.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 118));
        yorumUst.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        _lblYorumBaslik.Appearance.TextOptions.VAlignment = VertAlignment.Center;
        yorumUst.Controls.Add(_lblYorumBaslik, 0, 0);
        yorumUst.Controls.Add(_btnYorumEkle, 1, 0);
        yorumUst.Controls.Add(_btnYorumSil, 2, 0);

        var detay = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 6, Padding = new Padding(12, 4, 0, 0), Margin = Padding.Empty };
        detay.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));    // ad
        detay.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));    // risk
        detay.RowStyles.Add(new RowStyle(SizeType.Absolute, 150));   // nedenler + kontroller
        detay.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));    // uyarı
        detay.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));    // yorum başlığı + düğmeler
        detay.RowStyles.Add(new RowStyle(SizeType.Percent, 100));    // yorumlar
        detay.Controls.Add(_lblAd, 0, 0);
        detay.Controls.Add(_lblRisk, 0, 1);
        detay.Controls.Add(bilgi, 0, 2);
        detay.Controls.Add(uyari, 0, 3);
        detay.Controls.Add(yorumUst, 0, 4);
        detay.Controls.Add(_gridYorum, 0, 5);
        return detay;
    }

    private Satir? SeciliSatir() => _gridView.GetFocusedRow() as Satir;

    private void DetayiGoster()
    {
        Satir? s = SeciliSatir();
        _btnYorumEkle.Enabled = s != null;
        _btnYorumSil.Enabled = s is { Yorum: > 0 };
        if (s == null)
        {
            _lblAd.Text = "Restoran seçilmedi";
            _lblRisk.Text = "";
            _lblNedenler.Text = "Yukarıdaki \"Yeni\" ile restoran ekleyebilir veya listeden birini seçebilirsiniz.";
            _lblKontroller.Text = "";
            _lblYorumBaslik.Text = "Yorumlar";
            _gridYorum.DataSource = null;
            return;
        }

        Restoran r = s.Durum.Restoran;
        _lblAd.Text = r.ToString();
        _lblRisk.Text = RiskGorunumu.Metin(s.Durum.Risk.Risk);
        _lblRisk.Appearance.ForeColor = RiskGorunumu.Renk(s.Durum.Risk.Risk);
        _lblNedenler.Text = "Neden?\n" + string.Join("\n", s.Durum.Risk.Nedenler.Select(n => "• " + n)) +
                            (r.Not == null ? "" : $"\nNot: {r.Not}");
        _lblKontroller.Text = string.Join("\n", new[]
        {
            "Kontroller",
            RiskGorunumu.KontrolSatiri("Ayrı hazırlık alanı", r.AyriHazirlikAlani),
            RiskGorunumu.KontrolSatiri("Ayrı fritöz", r.AyriFritoz),
            RiskGorunumu.KontrolSatiri("Bilgili personel", r.BilgiliPersonel),
            RiskGorunumu.KontrolSatiri("Sertifika", r.Sertifika),
            (r.GlutensizIddiasi ? "✓" : "✗") + " Glutensiz ürün iddiası"
        });
        _lblYorumBaslik.Text = s.Puan is { } puan ? $"Yorumlar ({s.Yorum}) · ortalama {puan:0.0}/5" : "Yorumlar (henüz yok)";
        _gridYorum.DataSource = s.Durum.Yorumlar;
    }

    public override void Yenile() => Yenile(SeciliSatir()?.Id);

    /// <summary>Listeyi yeniler; risk değişince satırın yeri değişse bile aynı restoran seçili kalır.</summary>
    private void Yenile(int? seciliId)
    {
        try
        {
            List<Satir> satirlar = _servis.DurumlariGetir().Select(d => new Satir { Durum = d }).ToList();
            _grid.DataSource = satirlar;
            int sira = satirlar.FindIndex(s => s.Id == seciliId);
            if (sira >= 0)
                _gridView.FocusedRowHandle = _gridView.GetRowHandle(sira);
            DetayiGoster();
        }
        catch (Exception ex)
        {
            Mesaj.Hata(ex);
        }
    }

    private void YorumEkle()
    {
        if (SeciliSatir() is not { } s)
            return;
        using var form = new RestoranYorumForm(_servis, s.Durum.Restoran);
        if (form.ShowDialog(FindForm()) == DialogResult.OK)
            Yenile(s.Id);
    }

    private void YorumSil()
    {
        if (SeciliSatir() is not { } s || _yorumView.GetFocusedRow() is not RestoranYorumu y)
        {
            Mesaj.Uyari("Silmek için bir yorum seçin.");
            return;
        }
        if (!Mesaj.Onay($"{y.Yazar} adlı kişinin {y.Tarih:dd.MM.yyyy} tarihli yorumu silinsin mi?"))
            return;
        try
        {
            _servis.YorumSil(y.Id);
            Yenile(s.Id);
        }
        catch (Exception ex)
        {
            Mesaj.Hata(ex);
        }
    }

    public void YeniKayit() => DuzenlemePenceresi(null);

    public void SeciliyiDuzenle()
    {
        if (SeciliSatir() is { } s)
            DuzenlemePenceresi(s.Id);
        else
            Mesaj.Uyari("Düzenlemek için listeden bir restoran seçin.");
    }

    private void DuzenlemePenceresi(int? id)
    {
        using var form = new RestoranDuzenleForm(_servis, id);
        if (form.ShowDialog(FindForm()) == DialogResult.OK)
            Yenile(id);
    }

    public GridView ExcelTablosu => _gridView;

    // --- Toplu silme (ITopluSilme) ---
    public GridView SilmeTablosu => _gridView;

    public string SilmeUyarisi => "Restoranların yorumları da silinir.";

    public string KayitAdi(object satir) => ((Satir)satir).Ad;

    public void KaydiSil(object satir) => _servis.Sil(((Satir)satir).Id);

    public void SeciliyiSil()
    {
        if (SeciliSatir() is not { } s)
        {
            Mesaj.Uyari("Silmek için listeden bir restoran seçin.");
            return;
        }
        if (!Mesaj.Onay($"\"{s.Durum.Restoran}\" ve {s.Yorum} yorumu silinsin mi?"))
            return;
        try
        {
            _servis.Sil(s.Id);
            Yenile();
        }
        catch (Exception ex)
        {
            Mesaj.Hata(ex);
        }
    }
}
