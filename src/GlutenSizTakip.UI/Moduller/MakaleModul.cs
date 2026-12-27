using System.Diagnostics;
using System.Text;
using DevExpress.Data;
using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using GlutenSizTakip.Business.Servisler;
using GlutenSizTakip.UI.Ortak;

namespace GlutenSizTakip.UI.Moduller;

/// <summary>Makaleler ekranı: solda makale listesi, sağda seçilen makalenin metni ve kaynakları.</summary>
public class MakaleModul : ModulBase
{
    /// <summary>Soldaki listede bir satır (görünüm modeli).</summary>
    private sealed class Satir
    {
        public required MakaleSatiri Kayit { get; init; }
        public string Favori => Kayit.Favori ? "★" : "";
        public string Baslik => Kayit.Makale.Baslik;
        public string Kategori => Kayit.Makale.Kategori;
        public string Durum => Kayit.Okundu ? "✓ Okundu" : "Okunmadı";

        /// <summary>Gösterilmez; arama kutusu makalenin içinde de arasın diye var.</summary>
        public string TamMetin =>
            Kayit.Makale.Ozet + " " + string.Join(" ", Kayit.Makale.Bolumler.Select(b => b.Baslik + " " + b.Metin));
    }

    private readonly MakaleServisi _servis = new();
    private readonly GridControl _grid = new();
    private readonly GridView _gridView;
    private readonly XtraScrollableControl _kaydirma = new() { Dock = DockStyle.Fill, Padding = new Padding(4, 8, 16, 16) };
    private readonly LabelControl _lblMetin = new();
    private readonly SimpleButton _btnOkundu = new() { Size = new Size(190, 32) };
    private readonly SimpleButton _btnFavori = new() { Size = new Size(160, 32) };

    public override string Baslik => "Makaleler";

    public override string Aciklama => "Çölyak hakkında kaynaklı, kısa bilgilendirme yazıları";

    public MakaleModul()
    {
        _gridView = Tablo.Hazirla(_grid, "Makalelerde ara (ör. yulaf, fritöz)...", () => { }, () => { });
        ListeyiHazirla();

        _lblMetin.Dock = DockStyle.Top;
        _lblMetin.AutoSizeMode = LabelAutoSizeMode.Vertical;   // metin uzadıkça aşağı büyür, panel kaydırılır
        _lblMetin.AllowHtmlString = true;
        _lblMetin.Appearance.Font = new Font(AppearanceObject.DefaultFont.FontFamily, 10.5f);
        _lblMetin.Appearance.TextOptions.WordWrap = WordWrap.Wrap;
        _lblMetin.HyperlinkClick += (_, e) => KaynagiAc(e.Link);
        _kaydirma.Controls.Add(_lblMetin);

        _btnOkundu.Click += (_, _) => Degistir(s => _servis.OkunduYap(s.Makale.Kod, !s.Okundu));
        _btnFavori.Click += (_, _) => Degistir(s => _servis.FavoriYap(s.Makale.Kod, !s.Favori));
        var dugmeler = new FlowLayoutPanel { Dock = DockStyle.Fill, Margin = Padding.Empty };
        dugmeler.Controls.Add(_btnOkundu);
        dugmeler.Controls.Add(_btnFavori);

        var detay = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, Padding = new Padding(12, 0, 0, 0), Margin = Padding.Empty };
        detay.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        detay.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        detay.Controls.Add(dugmeler, 0, 0);
        detay.Controls.Add(_kaydirma, 0, 1);

        var duzen = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
        duzen.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42));
        duzen.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58));
        duzen.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        duzen.Controls.Add(_grid, 0, 0);
        duzen.Controls.Add(detay, 1, 0);
        Controls.Add(duzen);

        MakaleyiGoster();
    }

    private void ListeyiHazirla()
    {
        _gridView.OptionsView.ShowGroupPanel = false;
        _gridView.Columns.AddRange(new[]
        {
            Tablo.Sutun(nameof(Satir.Favori), "★", 36),
            Tablo.Sutun(nameof(Satir.Baslik), "Makale", 270),
            Tablo.Sutun(nameof(Satir.Kategori), "Konu", 120),
            Tablo.Sutun(nameof(Satir.Durum), "Durum", 90)
        });
        var tamMetin = Tablo.Sutun(nameof(Satir.TamMetin), "Metin", 10);
        _gridView.Columns.Add(tamMetin);
        tamMetin.Visible = false;
        tamMetin.OptionsColumn.ShowInCustomizationForm = false;
        _gridView.OptionsFind.FindFilterColumns = $"{nameof(Satir.Baslik)};{nameof(Satir.Kategori)};{nameof(Satir.TamMetin)}";

        _gridView.Columns[nameof(Satir.Favori)].AppearanceCell.ForeColor = Color.FromArgb(230, 160, 0);
        _gridView.Columns[nameof(Satir.Baslik)].Summary.Add(SummaryItemType.Count, nameof(Satir.Baslik), "{0} makale");

        _gridView.RowCellStyle += (_, e) =>
        {
            if (_gridView.GetRow(e.RowHandle) is not Satir s)
                return;
            if (e.Column.FieldName == nameof(Satir.Baslik) && !s.Kayit.Okundu)
                e.Appearance.FontStyleDelta = FontStyle.Bold;   // okunmayanlar kalın
        };
        DurumEtiketi.Uygula<Satir>(_gridView, nameof(Satir.Durum), s => s.Kayit.Okundu ? EtiketTuru.Olumlu : EtiketTuru.Notr);
        _gridView.FocusedRowObjectChanged += (_, _) => MakaleyiGoster();
    }

    private MakaleSatiri? Secili() => (_gridView.GetFocusedRow() as Satir)?.Kayit;

    private void MakaleyiGoster()
    {
        MakaleSatiri? s = Secili();
        _btnOkundu.Enabled = _btnFavori.Enabled = s != null;
        _btnOkundu.Text = s is { Okundu: true } ? "Okunmadı yap" : "✓ Okundu olarak işaretle";
        _btnFavori.Text = s is { Favori: true } ? "Favoriden çıkar" : "★ Favorilere ekle";
        _lblMetin.Text = s == null ? "Okumak için listeden bir makale seçin." : HtmlOlustur(s.Makale);
        _kaydirma.VerticalScroll.Value = 0;   // yeni makale baştan başlasın
    }

    /// <summary>Makaleyi DevExpress'in desteklediği basit HTML etiketleriyle biçimlendirir.</summary>
    private static string HtmlOlustur(Makale m)
    {
        var sb = new StringBuilder();
        sb.Append($"<size=17><b>{m.Baslik}</b></size><br><i>{m.Ozet}</i><br>");
        foreach (MakaleBolumu b in m.Bolumler)
            sb.Append($"<br><size=12><b>{b.Baslik}</b></size><br>{b.Metin.Replace("\n", "<br>")}<br>");

        sb.Append("<br><b>Kaynaklar</b><br>");
        foreach (MakaleKaynagi k in m.Kaynaklar)
            sb.Append($"• <href={k.Url}>{k.Ad}</href><br>");
        sb.Append("<br><size=9><i>Bu yazı genel bilgilendirme içindir, doktor veya diyetisyen tavsiyesinin yerine geçmez.</i></size>");
        return sb.ToString();
    }

    private static void KaynagiAc(string adres)
    {
        if (!Uri.TryCreate(adres, UriKind.Absolute, out Uri? uri) || uri.Scheme != Uri.UriSchemeHttps)
            return;
        try
        {
            Process.Start(new ProcessStartInfo(uri.AbsoluteUri) { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            Mesaj.Hata(ex);
        }
    }

    private void Degistir(Action<MakaleSatiri> islem)
    {
        if (Secili() is not { } s)
            return;
        try
        {
            islem(s);
            Yenile();
        }
        catch (Exception ex)
        {
            Mesaj.Hata(ex);
        }
    }

    /// <summary>Listeyi yeniler; favoriler üste taşınsa bile aynı makale seçili kalır.</summary>
    public override void Yenile()
    {
        try
        {
            string? kod = Secili()?.Makale.Kod;
            List<Satir> satirlar = _servis.Listele().Select(k => new Satir { Kayit = k }).ToList();
            _grid.DataSource = satirlar;
            int sira = satirlar.FindIndex(s => s.Kayit.Makale.Kod == kod);
            if (sira >= 0)
                _gridView.FocusedRowHandle = _gridView.GetRowHandle(sira);
            MakaleyiGoster();
        }
        catch (Exception ex)
        {
            Mesaj.Hata(ex);
        }
    }
}
