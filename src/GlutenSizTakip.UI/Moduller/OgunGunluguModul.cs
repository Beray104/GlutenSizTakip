using DevExpress.LookAndFeel;
using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Columns;
using DevExpress.XtraGrid.Views.Grid;
using GlutenSizTakip.Business.Servisler;
using GlutenSizTakip.Entities.Concrete;
using GlutenSizTakip.Entities.Enums;
using GlutenSizTakip.UI.Formlar;
using GlutenSizTakip.UI.Ortak;

namespace GlutenSizTakip.UI.Moduller;

/// <summary>
/// Öğün Günlüğü ekranı: seçilen tarih aralığındaki öğünleri listeler;
/// ekleme, düzenleme ve silme işlemlerini OgunServisi üzerinden yapar.
/// </summary>
public class OgunGunluguModul : ModulBase, ICrudModul
{
    private readonly OgunServisi _servis = new();

    private readonly DateEdit _dtBaslangic = new();
    private readonly DateEdit _dtBitis = new();
    private readonly LabelControl _lblOzet = new();
    private readonly GridControl _grid = new();
    private readonly GridView _gridView;

    public override string Baslik => "Öğün Günlüğü";

    public OgunGunluguModul()
    {
        _gridView = new GridView(_grid);
        ArayuzuOlustur();
    }

    private void ArayuzuOlustur()
    {
        // --- Üst filtre çubuğu ---
        var filtre = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 44,
            Padding = new Padding(0, 6, 0, 0),
            WrapContents = false
        };

        _dtBaslangic.Width = 120;
        _dtBitis.Width = 120;
        _dtBaslangic.DateTime = DateTime.Today.AddDays(-29);
        _dtBitis.DateTime = DateTime.Today;

        var btnListele = new SimpleButton { Text = "Listele", Width = 80 };
        btnListele.Click += (_, _) => Yenile();
        var btn7 = new SimpleButton { Text = "Son 7 gün", Width = 85 };
        btn7.Click += (_, _) => AralikSec(7);
        var btn30 = new SimpleButton { Text = "Son 30 gün", Width = 85 };
        btn30.Click += (_, _) => AralikSec(30);

        _lblOzet.Padding = new Padding(16, 4, 0, 0);
        _lblOzet.AutoSizeMode = LabelAutoSizeMode.Horizontal;

        filtre.Controls.AddRange(new Control[]
        {
            Etiket("Başlangıç:"), _dtBaslangic,
            Etiket("Bitiş:"), _dtBitis,
            btnListele, btn7, btn30, _lblOzet
        });

        // --- Tablo (GridControl) ---
        _grid.Dock = DockStyle.Fill;
        _grid.MainView = _gridView;
        _grid.ViewCollection.Add(_gridView);

        _gridView.OptionsBehavior.Editable = false;               // düzenleme ayrı pencerede
        _gridView.OptionsDetail.EnableMasterViewMode = false;     // Semptomlar listesi için alt tablo (⊞) açılmasın
        _gridView.OptionsView.ShowGroupPanel = true;              // sütun sürükleyerek gruplama
        _gridView.OptionsView.ShowFooter = true;
        _gridView.OptionsFind.AlwaysVisible = true;               // üstte arama kutusu
        _gridView.OptionsFind.FindNullPrompt = "Öğünlerde ara (ör. pilav, kahvaltı)...";
        _gridView.OptionsSelection.EnableAppearanceFocusedCell = false;
        _gridView.GroupPanelText = "Gruplamak için bir sütun başlığını buraya sürükleyin";

        _gridView.Columns.AddRange(new[]
        {
            Sutun(nameof(OgunKaydi.Tarih), "Tarih", 130),
            Sutun(nameof(OgunKaydi.OgunTipi), "Öğün", 110),
            Sutun(nameof(OgunKaydi.Aciklama), "Ne yendi?", 380),
            Sutun(nameof(OgunKaydi.GlutenKazasi), "Gluten kazası", 90),
            Sutun(nameof(OgunKaydi.KullaniciNotu), "Not", 200)
        });

        GridColumn tarih = _gridView.Columns[nameof(OgunKaydi.Tarih)];
        tarih.DisplayFormat.FormatType = FormatType.DateTime;
        tarih.DisplayFormat.FormatString = "dd.MM.yyyy HH:mm";
        tarih.SortOrder = DevExpress.Data.ColumnSortOrder.Descending;
        tarih.Summary.Add(DevExpress.Data.SummaryItemType.Count, nameof(OgunKaydi.Tarih), "{0} öğün");

        // Enum değerini Türkçe göster: "OgleYemegi" yerine "Öğle yemeği".
        _gridView.CustomColumnDisplayText += (_, e) =>
        {
            if (e.Column.FieldName == nameof(OgunKaydi.OgunTipi) && e.Value is OgunTipi tip)
                e.DisplayText = tip.Metin();
        };

        // Gluten kazası olan satırları kırmızı yazıyla vurgula (açık ve koyu temada okunur).
        _gridView.RowStyle += (_, e) =>
        {
            if (e.RowHandle >= 0 && _gridView.GetRow(e.RowHandle) is OgunKaydi { GlutenKazasi: true })
            {
                e.Appearance.ForeColor = DXSkinColors.ForeColors.Critical;
                e.Appearance.FontStyleDelta = FontStyle.Bold;
            }
        };

        // Satıra çift tıklayınca düzenle.
        _gridView.DoubleClick += (_, _) =>
        {
            var bilgi = _gridView.CalcHitInfo(_grid.PointToClient(MousePosition));
            if (bilgi.InRow) SeciliyiDuzenle();
        };

        // Delete tuşuyla sil.
        _grid.KeyDown += (_, e) => { if (e.KeyCode == Keys.Delete) SeciliyiSil(); };

        Controls.Add(_grid);
        Controls.Add(filtre);
    }

    private static LabelControl Etiket(string metin) =>
        new() { Text = metin, Padding = new Padding(4, 4, 2, 0), AutoSizeMode = LabelAutoSizeMode.Horizontal };

    private static GridColumn Sutun(string alan, string baslik, int genislik) =>
        new() { FieldName = alan, Caption = baslik, Visible = true, Width = genislik };

    private void AralikSec(int gun)
    {
        _dtBaslangic.DateTime = DateTime.Today.AddDays(-(gun - 1));
        _dtBitis.DateTime = DateTime.Today;
        Yenile();
    }

    public override void Yenile()
    {
        try
        {
            List<OgunKaydi> ogunler = _servis.Listele(_dtBaslangic.DateTime, _dtBitis.DateTime);
            _grid.DataSource = ogunler;
            _gridView.BestFitColumns();

            int kaza = ogunler.Count(o => o.GlutenKazasi);
            _lblOzet.Text = kaza == 0
                ? $"Bu aralıkta {ogunler.Count} öğün, gluten kazası yok"
                : $"Bu aralıkta {ogunler.Count} öğün, {kaza} gluten kazası";
        }
        catch (Exception ex)
        {
            Mesaj.Hata(ex);
        }
    }

    private OgunKaydi? SeciliOgun() => _gridView.GetFocusedRow() as OgunKaydi;

    public void YeniKayit()
    {
        using var form = new OgunDuzenleForm(_servis, null);
        if (form.ShowDialog(FindForm()) == DialogResult.OK)
        {
            Yenile();
            VeriDegistiBildir();
        }
    }

    public void SeciliyiDuzenle()
    {
        OgunKaydi? secili = SeciliOgun();
        if (secili == null)
        {
            Mesaj.Uyari("Düzenlemek için listeden bir öğün seçin.");
            return;
        }

        using var form = new OgunDuzenleForm(_servis, secili.Id);
        if (form.ShowDialog(FindForm()) == DialogResult.OK)
        {
            Yenile();
            VeriDegistiBildir();
        }
    }

    public void SeciliyiSil()
    {
        OgunKaydi? secili = SeciliOgun();
        if (secili == null)
        {
            Mesaj.Uyari("Silmek için listeden bir öğün seçin.");
            return;
        }

        if (!Mesaj.Onay($"Bu öğün silinsin mi?\n\n{secili}\n\nBu öğüne bağlı semptomlar silinmez, sadece öğünle bağlantıları kalkar."))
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
