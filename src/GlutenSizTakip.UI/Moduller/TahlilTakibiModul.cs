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
/// Tahlil Takibi ekranı: üstte tahlil sonuçları (referans dışı olanlar renkli),
/// altta seçili testin zaman içindeki değişimini ve referans aralığını gösteren grafik.
/// </summary>
public class TahlilTakibiModul : ModulBase, ICrudModul, ITopluSilme, IExcelAktarim
{
    private const string ReferansSutunu = "Referans";   // "13 – 150" biçiminde hesaplanan sütun

    private readonly TahlilServisi _servis = new();
    private readonly TarihFiltreCubugu _filtre = new(varsayilanGun: 365);   // tahliller seyrek: son 1 yıl
    private readonly SplitContainerControl _bolme = new();
    private readonly GridControl _grid = new();
    private readonly GridView _gridView;
    private readonly ChartControl _grafik = new();

    private string? _grafiktekiTest;   // aynı test için grafiği tekrar tekrar çizmemek için

    public override string Baslik => "Tahlil Takibi";

    public override string Aciklama => "Sonuçlarınızı referans aralığıyla karşılaştırın, değişimi grafikte izleyin";

    public TahlilTakibiModul()
    {
        _gridView = Tablo.Hazirla(_grid, "Tahlillerde ara (ör. ferritin, B12)...", SeciliyiDuzenle, SeciliyiSil);
        _filtre.ListeleIstendi += (_, _) => Yenile();

        TabloyuHazirla();
        GrafigiHazirla();

        // Üstte tablo, altta grafik; aradaki çizgi sürüklenerek boyutlandırılabilir.
        _bolme.Dock = DockStyle.Fill;
        _bolme.Horizontal = false;
        _bolme.Panel1.MinSize = 150;    // tablo hiçbir zaman tamamen kapanmasın
        _bolme.Panel2.MinSize = 200;
        _bolme.SizeChanged += Bolme_SizeChanged;
        _bolme.Panel1.Controls.Add(_grid);
        _bolme.Panel2.Controls.Add(_grafik);

        Controls.Add(_bolme);
        Controls.Add(_filtre);
    }

    private bool _bolmeAyarlandi;

    /// <summary>
    /// Bölme çizgisini ekranın gerçek boyutu belli olduğunda (ilk kez yeterince büyüdüğünde)
    /// ortaya yakın konumlandırır. Açılışta boyut henüz küçük olduğu için orada ayarlanmaz.
    /// </summary>
    private void Bolme_SizeChanged(object? sender, EventArgs e)
    {
        if (_bolmeAyarlandi || _bolme.Height < 400)
            return;
        _bolme.SplitterPosition = _bolme.Height * 55 / 100;
        _bolmeAyarlandi = true;
    }

    private void TabloyuHazirla()
    {
        var referans = Tablo.Sutun(ReferansSutunu, "Referans aralığı", 130);
        referans.UnboundDataType = typeof(string);

        _gridView.Columns.AddRange(new[]
        {
            Tablo.Sutun(nameof(TahlilKaydi.Tarih), "Tarih", 100),
            Tablo.Sutun(nameof(TahlilKaydi.TestAdi), "Test", 160),
            Tablo.Sutun(nameof(TahlilKaydi.Deger), "Sonuç", 110),
            referans,
            Tablo.Sutun(nameof(TahlilKaydi.Durum), "Durum", 100),
            Tablo.Sutun(nameof(TahlilKaydi.KullaniciNotu), "Not", 220)
        });

        var tarih = _gridView.Columns[nameof(TahlilKaydi.Tarih)];
        Tablo.TarihSutunuYap(tarih, "sonuç");
        tarih.DisplayFormat.FormatString = "dd.MM.yyyy";   // tahlilde saat önemsiz

        // Sonucu birimiyle, referansı "alt – üst", durumu oklu metinle göster.
        _gridView.CustomUnboundColumnData += (_, e) =>
        {
            if (e.Column.FieldName == ReferansSutunu && e.IsGetData && e.Row is TahlilKaydi t)
                e.Value = $"{t.RefAlt:0.###} – {t.RefUst:0.###} {t.Birim}";
        };
        _gridView.CustomColumnDisplayText += (_, e) =>
        {
            if (e.Column.FieldName == nameof(TahlilKaydi.Durum) && e.Value is TahlilSonucDurumu durum)
                e.DisplayText = TahlilGorunumu.DurumMetni(durum);
            else if (e.Column.FieldName == nameof(TahlilKaydi.Deger)
                     && _grid.DataSource is List<TahlilKaydi> liste
                     && e.ListSourceRowIndex >= 0 && e.ListSourceRowIndex < liste.Count
                     && liste[e.ListSourceRowIndex] is var t)
                e.DisplayText = $"{t.Deger:0.###} {t.Birim}";
        };

        DurumEtiketi.Uygula<TahlilKaydi>(_gridView, nameof(TahlilKaydi.Durum), t => TahlilGorunumu.Etiket(t.Durum));

        // Seçili satır değişince o testin grafiği çizilir.
        _gridView.FocusedRowChanged += (_, _) => GrafigiCiz((_gridView.GetFocusedRow() as TahlilKaydi)?.TestAdi);
    }

    private void GrafigiHazirla()
    {
        _grafik.Dock = DockStyle.Fill;
        _grafik.Legend.Visibility = DefaultBoolean.True;
        _grafik.Legend.AlignmentHorizontal = LegendAlignmentHorizontal.RightOutside;   // grafiğin dışında: son noktaları kapatmasın
        _grafik.Legend.AlignmentVertical = LegendAlignmentVertical.Top;
        _grafik.EmptyChartText.Text = "Grafiği görmek için listeden bir tahlil seçin";
    }

    /// <summary>
    /// Seçili testin tüm geçmişini (filtreden bağımsız) çizgi grafik olarak çizer.
    /// Son kaydın referans aralığı yeşil bant olarak gösterilir; bandın dışındaki noktalar dikkat ister.
    /// </summary>
    private void GrafigiCiz(string? testAdi)
    {
        if (string.Equals(testAdi, _grafiktekiTest, StringComparison.CurrentCultureIgnoreCase))
            return;
        _grafiktekiTest = testAdi;

        _grafik.BeginInit();
        try
        {
            _grafik.Series.Clear();
            _grafik.Titles.Clear();
            if (testAdi == null)
                return;

            List<TahlilKaydi> gecmis = _servis.TestGecmisi(testAdi);
            if (gecmis.Count == 0)
                return;
            TahlilKaydi son = gecmis[^1];

            var seri = new Series(testAdi, ViewType.Line) { ArgumentScaleType = ScaleType.DateTime };
            foreach (TahlilKaydi t in gecmis)
            {
                // Referans dışı noktalar durum rengiyle (düşük turuncu, yüksek kırmızı) boyanır.
                var nokta = new SeriesPoint(t.Tarih, (double)t.Deger);
                if (t.Durum != TahlilSonucDurumu.Normal)
                    nokta.Color = TahlilGorunumu.DurumRengi(t.Durum);
                seri.Points.Add(nokta);
            }
            seri.LabelsVisibility = DefaultBoolean.True;
            seri.Label.TextPattern = "{V:0.###}";
            if (seri.View is LineSeriesView cizgi)
            {
                cizgi.MarkerVisibility = DefaultBoolean.True;
                cizgi.LineMarkerOptions.Size = 9;
            }
            _grafik.Series.Add(seri);

            _grafik.Titles.Add(new ChartTitle
            {
                Text = $"{testAdi} geçmişi ({gecmis.Count} sonuç)",
                Font = new Font(AppearanceObject.DefaultFont.FontFamily, 11f, FontStyle.Bold)
            });

            if (_grafik.Diagram is XYDiagram diyagram)
                DiyagramiAyarla(diyagram, gecmis, son);
        }
        catch (Exception ex)
        {
            Mesaj.Hata(ex);
        }
        finally
        {
            _grafik.EndInit();
        }
    }

    private static void DiyagramiAyarla(XYDiagram diyagram, List<TahlilKaydi> gecmis, TahlilKaydi son)
    {
        // X ekseni: günlük tarih.
        diyagram.AxisX.DateTimeScaleOptions.MeasureUnit = DateTimeMeasureUnit.Day;
        diyagram.AxisX.Label.TextPattern = "{A:dd.MM.yy}";

        // Y ekseni: hem değerleri hem referans bandını kapsasın.
        double enAz = (double)Math.Min(gecmis.Min(t => t.Deger), son.RefAlt);
        double enCok = (double)Math.Max(gecmis.Max(t => t.Deger), son.RefUst);
        double pay = Math.Max((enCok - enAz) * 0.15, 1);
        diyagram.AxisY.WholeRange.AlwaysShowZeroLevel = false;
        diyagram.AxisY.WholeRange.SetMinMaxValues(Math.Max(0, enAz - pay), enCok + pay);
        diyagram.AxisY.VisualRange.SetMinMaxValues(Math.Max(0, enAz - pay), enCok + pay);
        diyagram.AxisY.Title.Text = son.Birim;
        diyagram.AxisY.Title.Visibility = string.IsNullOrWhiteSpace(son.Birim) ? DefaultBoolean.False : DefaultBoolean.True;

        // Referans aralığı: yarı saydam yeşil bant.
        diyagram.AxisY.Strips.Clear();
        var bant = new Strip("Referans aralığı", (double)son.RefAlt, (double)son.RefUst)
        {
            Color = Color.FromArgb(50, 40, 160, 70),
            ShowInLegend = true,
            LegendText = $"Referans aralığı ({son.RefAlt:0.###} – {son.RefUst:0.###})"
        };
        bant.FillStyle.FillMode = FillMode.Solid;
        diyagram.AxisY.Strips.Add(bant);
    }

    public override void Yenile()
    {
        try
        {
            List<TahlilKaydi> tahliller = _servis.Listele(_filtre.Baslangic, _filtre.Bitis);
            _grid.DataSource = tahliller;
            _gridView.BestFitColumns();

            // Liste değişti: grafiği seçili satıra göre yeniden çiz.
            _grafiktekiTest = null;
            GrafigiCiz((_gridView.GetFocusedRow() as TahlilKaydi)?.TestAdi);

            int disarida = tahliller.Count(t => t.Durum != TahlilSonucDurumu.Normal);
            _filtre.Ozet = tahliller.Count == 0
                ? "Bu aralıkta tahlil sonucu yok"
                : $"Bu aralıkta {tahliller.Count} sonuç · {disarida} tanesi referans aralığı dışında";
        }
        catch (Exception ex)
        {
            Mesaj.Hata(ex);
        }
    }

    private TahlilKaydi? SeciliTahlil() => _gridView.GetFocusedRow() as TahlilKaydi;

    public void YeniKayit()
    {
        using var form = new TahlilDuzenleForm(_servis, null);
        if (form.ShowDialog(FindForm()) == DialogResult.OK)
        {
            Yenile();
            VeriDegistiBildir();
        }
    }

    public void SeciliyiDuzenle()
    {
        TahlilKaydi? secili = SeciliTahlil();
        if (secili == null)
        {
            Mesaj.Uyari("Düzenlemek için listeden bir tahlil seçin.");
            return;
        }

        using var form = new TahlilDuzenleForm(_servis, secili.Id);
        if (form.ShowDialog(FindForm()) == DialogResult.OK)
        {
            Yenile();
            VeriDegistiBildir();
        }
    }

    public GridView ExcelTablosu => _gridView;

    // --- Toplu silme (ITopluSilme) ---
    public GridView SilmeTablosu => _gridView;

    public string SilmeUyarisi => "";

    public string KayitAdi(object satir) => satir.ToString()!;

    public void KaydiSil(object satir) => _servis.Sil(((TahlilKaydi)satir).Id);

    public void SeciliyiSil()
    {
        TahlilKaydi? secili = SeciliTahlil();
        if (secili == null)
        {
            Mesaj.Uyari("Silmek için listeden bir tahlil seçin.");
            return;
        }

        if (!Mesaj.Onay($"Bu tahlil sonucu silinsin mi?\n\n{secili}"))
            return;

        try
        {
            _servis.Sil(secili.Id);
            Yenile();
            VeriDegistiBildir();
        }
        catch (Exception ex)
        {
            Mesaj.Hata(ex);
        }
    }
}
