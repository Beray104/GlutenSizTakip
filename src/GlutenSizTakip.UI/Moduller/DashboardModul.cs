using DevExpress.LookAndFeel;
using DevExpress.Utils;
using DevExpress.XtraCharts;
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
/// Ana sayfa (dashboard): üstte karşılama, hızlı ekleme ve kazasız gün halkası, altında dört özet kartı, ortada son 30 günün semptom grafiği
/// (gluten kazası olan günler yarı saydam kırmızı şeritle) ve en sık semptomlar, altta referans dışı tahliller.
/// Kartlara tıklanınca ilgili ekran açılır.
/// </summary>
public class DashboardModul : ModulBase
{
    private static readonly Color Yesil = TahlilGorunumu.Yesil;
    private static readonly Color Mavi = Color.FromArgb(0, 120, 212);

    private readonly DashboardServisi _servis = new();

    private readonly KarsilamaPaneli _karsilama = new();
    private readonly OzetKutusu _kutuSemptom = new("Haftalık semptomlar", Ikonlar.Semptom);
    private readonly OzetKutusu _kutuTahlil = new("Referans dışı tahliller", Ikonlar.Tahlil);
    private readonly OzetKutusu _kutuTakviye = new("Bugünkü takviyeler", Ikonlar.Takviye);
    private readonly OzetKutusu _kutuRandevu = new("Sonraki randevu", Ikonlar.Takvim);

    private readonly ChartControl _grafikGunluk = new();
    private readonly ChartControl _grafikEnSik = new();
    private readonly GridControl _gridTahlil = new();
    private readonly GridView _gridTahlilView;
    private readonly LabelControl _lblTahlilBaslik = new();

    public override string Baslik => "Ana Sayfa";

    public DashboardModul()
    {
        _gridTahlilView = TahliliHazirla();
        GrafikleriHazirla();

        _karsilama.SeriTiklandi += (_, _) => BaskaModulAc(new OgunGunluguModul());
        _karsilama.DugmeEkle("Öğün ekle", Ikonlar.Ogun, () => HizliEkle(new OgunDuzenleForm(new OgunServisi(), null)));
        _karsilama.DugmeEkle("Semptom ekle", Ikonlar.Semptom, () => HizliEkle(new SemptomDuzenleForm(new SemptomServisi(), null)));
        _karsilama.DugmeEkle("Ürün kontrol et", Ikonlar.Barkod, () => BaskaModulAc(new UrunKontrolModul()));

        _kutuSemptom.Click += (_, _) => BaskaModulAc(new SemptomTakibiModul());
        _kutuTahlil.Click += (_, _) => BaskaModulAc(new TahlilTakibiModul());
        _kutuRandevu.Click += (_, _) => BaskaModulAc(new TakvimModul());
        _kutuTakviye.Click += (_, _) => BaskaModulAc(new TakviyeModul());

        // Düzen: 4 satır — karşılama, özet kartları (sabit), grafikler (esnek), tahlil listesi (sabit).
        var duzen = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4 };
        duzen.RowStyles.Add(new RowStyle(SizeType.Absolute, LogicalToDeviceUnits(148)));
        duzen.RowStyles.Add(new RowStyle(SizeType.Absolute, LogicalToDeviceUnits(122)));
        duzen.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        duzen.RowStyles.Add(new RowStyle(SizeType.Absolute, LogicalToDeviceUnits(140)));

        OzetKutusu[] kutular = [_kutuSemptom, _kutuTahlil, _kutuTakviye, _kutuRandevu];
        var kutuSatiri = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = kutular.Length, RowCount = 1, Margin = Padding.Empty };
        for (int i = 0; i < kutular.Length; i++)
        {
            kutuSatiri.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / kutular.Length));
            kutuSatiri.Controls.Add(kutular[i], i, 0);
        }

        var grafikler = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Margin = Padding.Empty };
        grafikler.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 64));
        grafikler.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 36));
        grafikler.Controls.Add(Kart(_grafikGunluk), 0, 0);
        grafikler.Controls.Add(Kart(_grafikEnSik), 1, 0);

        _lblTahlilBaslik.Dock = DockStyle.Top;
        _lblTahlilBaslik.Padding = new Padding(4, 0, 0, 6);
        _lblTahlilBaslik.Appearance.Font = new Font("Segoe UI Semibold", 11f);

        duzen.Controls.Add(_karsilama, 0, 0);
        duzen.Controls.Add(kutuSatiri, 0, 1);
        duzen.Controls.Add(grafikler, 0, 2);
        duzen.Controls.Add(Kart(_gridTahlil, _lblTahlilBaslik), 0, 3);
        Controls.Add(duzen);

        RenkleriUygula();
        LookAndFeel.StyleChanged += (_, _) => RenkleriUygula();   // başlıktaki tema seçici kullanılınca kartlar da uyum sağlasın
    }

    /// <summary>Verilen kontrolleri yuvarlak köşeli bir kartın içine koyar.</summary>
    private static YuvarlakKart Kart(params Control[] icerik)
    {
        var kart = new YuvarlakKart();
        kart.Controls.AddRange(icerik);
        return kart;
    }

    private void RenkleriUygula()
    {
        _grafikGunluk.BackColor = _grafikEnSik.BackColor = YuvarlakKart.Zemin;
        _lblTahlilBaslik.BackColor = YuvarlakKart.Zemin;
        Invalidate(true);
    }

    /// <summary>Ekleme penceresini ana sayfadan ayrılmadan açar; kaydedilirse özet yenilenir.</summary>
    private void HizliEkle(XtraForm form)
    {
        using (form)
        {
            if (form.ShowDialog(FindForm()) != DialogResult.OK)
                return;
        }
        Yenile();
        VeriDegistiBildir();
    }

    private void GrafikleriHazirla()
    {
        foreach (ChartControl grafik in new[] { _grafikGunluk, _grafikEnSik })
        {
            grafik.Dock = DockStyle.Fill;
            grafik.Legend.Visibility = DefaultBoolean.False;
            grafik.EmptyChartText.Text = "Bu dönemde semptom kaydı yok";
            // Fare üzerindeyken dikey imleç çizgisi yerine küçük bir ipucu kutusu gösterilsin
            // (imleç çizgisi gluten kazası çizgileriyle karışıyordu).
            grafik.CrosshairEnabled = DefaultBoolean.False;
            grafik.ToolTipEnabled = DefaultBoolean.True;
            grafik.BorderOptions.Visibility = DefaultBoolean.False;   // sade, çerçevesiz görünüm
            grafik.Padding.All = 12;
        }
        // Açıklama: başlığın sağında, yan yana ve çerçevesiz.
        Legend aciklama = _grafikGunluk.Legend;
        aciklama.Visibility = DefaultBoolean.True;
        aciklama.AlignmentHorizontal = LegendAlignmentHorizontal.Right;
        aciklama.AlignmentVertical = LegendAlignmentVertical.TopOutside;
        aciklama.Direction = LegendDirection.LeftToRight;
        aciklama.Border.Visibility = DefaultBoolean.False;
        aciklama.BackColor = Color.Transparent;
    }

    private GridView TahliliHazirla()
    {
        var gorunum = new GridView(_gridTahlil);
        _gridTahlil.Dock = DockStyle.Fill;
        _gridTahlil.MainView = gorunum;
        gorunum.BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder;   // çerçeveyi kart çiziyor
        gorunum.OptionsBehavior.Editable = false;
        gorunum.OptionsView.ShowGroupPanel = false;
        gorunum.OptionsView.ShowIndicator = false;
        gorunum.OptionsDetail.EnableMasterViewMode = false;
        gorunum.OptionsSelection.EnableAppearanceFocusedCell = false;

        gorunum.Columns.AddRange(new[]
        {
            Tablo.Sutun(nameof(TahlilKaydi.Tarih), "Tarih", 90),
            Tablo.Sutun(nameof(TahlilKaydi.TestAdi), "Test", 160),
            Tablo.Sutun(nameof(TahlilKaydi.Deger), "Sonuç", 100),
            Tablo.Sutun(nameof(TahlilKaydi.RefAlt), "Referans", 140),
            Tablo.Sutun(nameof(TahlilKaydi.Durum), "Durum", 100)
        });
        foreach (DevExpress.XtraGrid.Columns.GridColumn sutun in gorunum.Columns)
            sutun.AppearanceCell.TextOptions.HAlignment = sutun.AppearanceHeader.TextOptions.HAlignment = HorzAlignment.Near;
        gorunum.Columns[nameof(TahlilKaydi.Tarih)].DisplayFormat.FormatType = FormatType.DateTime;
        gorunum.Columns[nameof(TahlilKaydi.Tarih)].DisplayFormat.FormatString = "dd.MM.yyyy";

        gorunum.CustomColumnDisplayText += (_, e) =>
        {
            if (_gridTahlil.DataSource is not List<TahlilKaydi> liste || e.ListSourceRowIndex < 0 || e.ListSourceRowIndex >= liste.Count)
                return;
            TahlilKaydi t = liste[e.ListSourceRowIndex];
            e.DisplayText = e.Column.FieldName switch
            {
                nameof(TahlilKaydi.Deger) => $"{t.Deger:0.###} {t.Birim}",
                nameof(TahlilKaydi.RefAlt) => $"{t.RefAlt:0.###} – {t.RefUst:0.###} {t.Birim}",
                nameof(TahlilKaydi.Durum) => TahlilGorunumu.DurumMetni(t.Durum),
                _ => e.DisplayText
            };
        };
        gorunum.RowCellStyle += (_, e) =>
        {
            if (e.Column.FieldName == nameof(TahlilKaydi.Durum) && gorunum.GetRow(e.RowHandle) is TahlilKaydi t)
            {
                e.Appearance.ForeColor = TahlilGorunumu.DurumRengi(t.Durum);
                e.Appearance.FontStyleDelta = FontStyle.Bold;
            }
        };
        gorunum.DoubleClick += (_, _) => BaskaModulAc(new TahlilTakibiModul());
        return gorunum;
    }

    public override void Yenile()
    {
        try
        {
            DashboardOzeti ozet = _servis.OzetGetir();
            KutulariDoldur(ozet);
            GunlukGrafigiCiz(ozet.SonGunler);
            EnSikGrafigiCiz(ozet.EnSikSemptomlar);

            _gridTahlil.DataSource = ozet.NormalDisiTahliller;
            _lblTahlilBaslik.Text = ozet.NormalDisiTahliller.Count == 0
                ? "✓ Tüm testlerin son sonuçları referans aralığında"
                : $"Referans aralığı dışındaki son tahlil sonuçları ({ozet.NormalDisiTahliller.Count})";
            _lblTahlilBaslik.Appearance.ForeColor = ozet.NormalDisiTahliller.Count == 0 ? Yesil : DXSkinColors.ForeColors.ControlText;
        }
        catch (Exception ex)
        {
            Mesaj.Hata(ex);
        }
    }

    private void KutulariDoldur(DashboardOzeti o)
    {
        string kaza = o.BuAyKazaSayisi == 0 ? "Son 30 günde gluten kazası yok, böyle devam!" : $"Son 30 günde {o.BuAyKazaSayisi} gluten kazası";
        _karsilama.Goster(SeriHedefi.Hesapla(o.KazasizGunSerisi), $"{DateTime.Today:d MMMM yyyy, dddd} · {kaza}");

        string karsilastirma = o.BuHaftaSemptomSayisi.CompareTo(o.GecenHaftaSemptomSayisi) switch
        {
            < 0 => $"Geçen haftadan az ({o.GecenHaftaSemptomSayisi}) ↓",
            > 0 => $"Geçen haftadan fazla ({o.GecenHaftaSemptomSayisi}) ↑",
            _ => $"Geçen haftayla aynı ({o.GecenHaftaSemptomSayisi})"
        };
        _kutuSemptom.Goster($"{o.BuHaftaSemptomSayisi}",
            o.BuHaftaSemptomSayisi == 0 ? karsilastirma
                                       : $"Ortalama şiddet {o.BuHaftaOrtalamaSiddet:0.0}/5 · {karsilastirma}",
            o.BuHaftaSemptomSayisi > o.GecenHaftaSemptomSayisi ? DXSkinColors.ForeColors.Critical
            : o.BuHaftaSemptomSayisi == 0 ? Yesil : Mavi);

        int disari = o.NormalDisiTahliller.Count;
        _kutuTahlil.Goster($"{disari}",
            disari == 0 ? "Son sonuçların hepsi normal" : string.Join(", ", o.NormalDisiTahliller.Select(t => t.TestAdi).Take(3)),
            disari == 0 ? Yesil : DXSkinColors.ForeColors.Critical);

        // Ürün sayısı yerine sonraki randevu gösterilir (sağlık takibi için daha anlamlı).
        if (o.SonrakiRandevu is { } r)
        {
            int kalan = (r.Baslangic.Date - DateTime.Today).Days;
            _kutuRandevu.Goster(kalan == 0 ? "Bugün" : kalan == 1 ? "Yarın" : $"{kalan} gün",
                $"{r.Baslangic:dd.MM HH:mm} · {r.Baslik}",
                kalan <= 2 ? DXSkinColors.ForeColors.Warning : Mavi);
        }
        else
            _kutuRandevu.Goster("—", "Planlanmış randevu yok. Eklemek için tıklayın.", Mavi);

        var tk = o.AktifTakviyeler;
        int alinan = tk.Count(d => d.BugunAlindi);
        var geciken = tk.Where(d => d.Gecikti).Select(d => d.Takviye.Ad).ToList();
        _kutuTakviye.Goster(tk.Count == 0 ? "—" : $"{alinan}/{tk.Count}",
            tk.Count == 0 ? "Takviye eklenmedi"
            : alinan == tk.Count ? "Hepsi alındı ✓"
            : geciken.Count > 0 ? "Saati geçti: " + string.Join(", ", geciken)
            : "Alınmayan: " + string.Join(", ", tk.Where(d => !d.BugunAlindi).Select(d => d.Takviye.Ad)),
            tk.Count == 0 ? Mavi : alinan == tk.Count ? Yesil : geciken.Count > 0 ? DXSkinColors.ForeColors.Warning : Mavi);
    }

    /// <summary>
    /// Son 30 gün: her gün için ortalama semptom şiddeti (çubuk);
    /// gluten kazası olan günler yarı saydam kırmızı şeritle gösterilir.
    /// </summary>
    private void GunlukGrafigiCiz(List<GunlukDurum> gunler)
    {
        _grafikGunluk.BeginInit();
        try
        {
            _grafikGunluk.Series.Clear();
            _grafikGunluk.Titles.Clear();
            _grafikGunluk.Titles.Add(GrafikBasligi($"Semptom şiddeti (1–5) · son {DashboardServisi.GrafikGunSayisi} gün"));

            var seri = new Series("Ortalama semptom şiddeti", ViewType.Bar) { ArgumentScaleType = ScaleType.DateTime };
            seri.ToolTipPointPattern = "{A:dd.MM.yyyy}: ortalama şiddet {V:0.0}";
            // Semptom olmayan günler çizilmez (eksende "0" çizgileri kalabalık yapıyordu);
            // eksen yine de 30 günün tamamını gösterir (aşağıda WholeRange).
            // Eksen saat ölçeğinde: çubuk günün tam ortasına (öğlen 12'ye) konur, kaza şeridi gece yarısından gece yarısına çizilir.
            foreach (GunlukDurum g in gunler.Where(g => g.SemptomSayisi > 0))
                seri.Points.Add(new SeriesPoint(g.Gun.AddHours(12), g.OrtalamaSiddet));
            if (seri.View is BarSeriesView cubuk)
            {
                cubuk.Color = Color.FromArgb(240, 170, 30);   // yıldızlarla uyumlu altın sarısı
                cubuk.FillStyle.FillMode = FillMode.Solid;
                cubuk.Border.Visibility = DefaultBoolean.False;
                cubuk.BarWidth = 14;   // saat cinsinden: günün yaklaşık %60'ı
            }
            _grafikGunluk.Series.Add(seri);
        }
        finally
        {
            _grafikGunluk.EndInit();
        }

        // Eksen ayarları seri eklendikten ve EndInit'ten sonra yapılır:
        // diyagram (eksenler) ancak o zaman oluşmuş olur.
        if (_grafikGunluk.Diagram is not XYDiagram d)
            return;
        d.AxisX.DateTimeScaleOptions.MeasureUnit = DateTimeMeasureUnit.Hour;
        d.AxisX.DateTimeScaleOptions.GridAlignment = DateTimeGridAlignment.Week;
        d.AxisX.DateTimeScaleOptions.AutoGrid = false;   // saat ölçeğinde de her hafta bir tarih etiketi
        d.AxisX.DateTimeScaleOptions.GridSpacing = 1;
        d.AxisX.Label.TextPattern = "{A:dd.MM}";
        if (gunler.Count > 0)
        {
            DateTime ilkGun = gunler[0].Gun, sonGun = gunler[^1].Gun.AddDays(1);
            d.AxisX.WholeRange.SetMinMaxValues(ilkGun, sonGun);
            d.AxisX.VisualRange.SetMinMaxValues(ilkGun, sonGun);
        }
        d.AxisY.WholeRange.SetMinMaxValues(0, 5);
        d.AxisY.VisualRange.SetMinMaxValues(0, 5);
        // Büyük ekranda DevExpress uçlara boşluk (-0,5 / 5,5) ve 0,5'lik ara çizgiler ekliyor; şiddet tam sayı olduğu için kapatılır.
        d.AxisY.WholeRange.AutoSideMargins = false;
        d.AxisY.WholeRange.SideMarginsValue = 0;
        d.AxisY.VisualRange.AutoSideMargins = false;
        d.AxisY.VisualRange.SideMarginsValue = 0;
        d.AxisY.NumericScaleOptions.AutoGrid = false;
        d.AxisY.NumericScaleOptions.GridSpacing = 1;
        SadeEksenler(d);

        // Gluten kazası olan gün: o günün tamamını kaplayan yarı saydam kırmızı şerit.
        d.AxisX.Strips.Clear();
        bool ilk = true;
        foreach (GunlukDurum g in gunler.Where(g => g.GlutenKazasi))
        {
            var serit = new Strip("Gluten kazası", g.Gun, g.Gun.AddDays(1))
            {
                Color = Color.FromArgb(45, 229, 57, 53),
                ShowInLegend = ilk,
                LegendText = "Gluten kazası olan gün"
            };
            serit.FillStyle.FillMode = FillMode.Solid;
            d.AxisX.Strips.Add(serit);
            ilk = false;
        }
    }

    private void EnSikGrafigiCiz(List<KeyValuePair<SemptomTipi, int>> enSik)
    {
        _grafikEnSik.BeginInit();
        try
        {
            _grafikEnSik.Series.Clear();
            _grafikEnSik.Titles.Clear();
            _grafikEnSik.Titles.Add(GrafikBasligi("En sık semptomlar (30 gün)"));
            if (enSik.Count == 0)
                return;

            var seri = new Series("Kez", ViewType.Bar);
            // Çubuklar yukarıdan aşağı en sıktan aza sıralansın diye ters sırayla eklenir (grafik yatay).
            foreach (var (tip, sayi) in Enumerable.Reverse(enSik))
                seri.Points.Add(new SeriesPoint(tip.Metin(), sayi));
            seri.LabelsVisibility = DefaultBoolean.True;
            seri.Label.TextPattern = "{V}";
            // Sayı beyaz kutu içinde değil, çubuğun ucunda sade yazı olarak.
            if (seri.Label is BarSeriesLabel etiket)
            {
                etiket.Position = BarSeriesLabelPosition.Top;
                etiket.Border.Visibility = DefaultBoolean.False;
                etiket.LineVisibility = DefaultBoolean.False;   // sayının önündeki küçük bağlantı çizgisi olmasın
                etiket.BackColor = Color.Transparent;
                etiket.TextColor = DXSkinColors.ForeColors.ControlText;
                etiket.Font = new Font(AppearanceObject.DefaultFont.FontFamily, 10f, FontStyle.Bold);
            }
            if (seri.View is BarSeriesView cubuk)
            {
                cubuk.Color = Tema.AnaYesil;
                cubuk.FillStyle.FillMode = FillMode.Solid;
                cubuk.Border.Visibility = DefaultBoolean.False;
                cubuk.BarWidth = 0.4;
            }
            _grafikEnSik.Series.Add(seri);
        }
        finally
        {
            _grafikEnSik.EndInit();
        }

        if (_grafikEnSik.Diagram is XYDiagram d)
        {
            d.Rotated = true;              // yatay çubuklar: uzun semptom adları okunur
            SadeEksenler(d);
            d.AxisY.Visibility = DefaultBoolean.False;
            d.AxisY.GridLines.Visible = false;
        }
    }

    /// <summary>Başlık sola hizalı, yarı kalın: modern panolardaki gibi.</summary>
    private static ChartTitle GrafikBasligi(string metin) => new()
    {
        Text = metin,
        Alignment = StringAlignment.Near,
        Font = new Font("Segoe UI Semibold", 12f),
        Indent = 4
    };

    /// <summary>Çerçeve ve eksen çizgilerini kaldırır, ızgara çizgilerini soluk ve kesikli yapar.</summary>
    private static void SadeEksenler(XYDiagram d)
    {
        d.DefaultPane.BorderVisible = false;
        d.DefaultPane.FillStyle.FillMode = FillMode.Solid;
        d.DefaultPane.BackColor = Color.Transparent;
        foreach (Axis eksen in new Axis[] { d.AxisX, d.AxisY })
        {
            eksen.Color = Color.Transparent;   // eksen çizgisi görünmesin, yazılar kalsın
            eksen.Tickmarks.Visible = false;
            eksen.Tickmarks.MinorVisible = false;
            eksen.Label.TextColor = DXSkinColors.ForeColors.DisabledText;
        }
        d.AxisX.GridLines.Visible = false;
        d.AxisY.GridLines.Visible = true;
        d.AxisY.GridLines.Color = Color.FromArgb(40, 128, 128, 128);
        d.AxisY.GridLines.LineStyle.DashStyle = DashStyle.Dash;
    }
}
