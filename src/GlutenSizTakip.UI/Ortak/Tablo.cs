using DevExpress.Utils;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Columns;
using DevExpress.XtraGrid.Views.Grid;

namespace GlutenSizTakip.UI.Ortak;

/// <summary>
/// Tüm ekranlardaki tabloların (GridControl) ortak ayarları.
/// Her ekran aynı görünür ve aynı şekilde davranır: salt okunur, arama kutulu,
/// sütuna göre gruplanabilir, çift tıklayınca düzenleme açılır.
/// </summary>
public static class Tablo
{
    /// <summary>Bir GridControl'ü ve görünümünü uygulamanın standart ayarlarıyla hazırlar.</summary>
    public static GridView Hazirla(GridControl grid, string aramaIpucu, Action ciftTiklaninca, Action silTusunaBasilinca)
    {
        var gorunum = new GridView(grid);
        grid.Dock = DockStyle.Fill;
        grid.MainView = gorunum;
        grid.ViewCollection.Add(gorunum);

        gorunum.OptionsBehavior.Editable = false;               // düzenleme ayrı pencerede
        gorunum.OptionsDetail.EnableMasterViewMode = false;     // ilişkili listeler için alt tablo (⊞) açılmasın
        gorunum.OptionsView.ShowFooter = true;
        gorunum.OptionsFind.AlwaysVisible = true;               // üstte arama kutusu
        gorunum.OptionsFind.FindNullPrompt = aramaIpucu;
        FerahGorunum(gorunum);

        // Satıra çift tıklayınca düzenle.
        gorunum.DoubleClick += (_, _) =>
        {
            if (SecimModu.AcikMi(gorunum)) return;   // kutu işaretlerken düzenleme penceresi açılmasın
            var bilgi = gorunum.CalcHitInfo(grid.PointToClient(Control.MousePosition));
            if (bilgi.InRow) ciftTiklaninca();
        };

        // Delete tuşuyla sil.
        grid.KeyDown += (_, e) => { if (e.KeyCode == Keys.Delete && !SecimModu.AcikMi(gorunum)) silTusunaBasilinca(); };

        return gorunum;
    }

    /// <summary>
    /// Yüksek satırlar, dikey çizgisiz sade tablo. Gruplama paneli gizlidir;
    /// sütun başlığına sağ tıklanarak yine açılabilir.
    /// </summary>
    public static void FerahGorunum(GridView gorunum)
    {
        gorunum.RowHeight = 36;
        gorunum.ColumnPanelRowHeight = 38;
        gorunum.OptionsView.ShowGroupPanel = false;
        gorunum.OptionsView.ShowIndicator = false;
        gorunum.OptionsView.ShowVerticalLines = DefaultBoolean.False;
        gorunum.OptionsSelection.EnableAppearanceFocusedCell = false;
        gorunum.FocusRectStyle = DrawFocusRectStyle.None;
        gorunum.Appearance.HeaderPanel.FontStyleDelta = FontStyle.Bold;
        gorunum.Appearance.HeaderPanel.ForeColor = Tema.KoyuYesil;
        gorunum.Appearance.FocusedRow.BackColor = gorunum.Appearance.HideSelectionRow.BackColor = Tema.MenuZemini;
    }

    /// <summary>Tabloyu ekranda göründüğü yazılarla (Türkçe durum adları, yıldızlar) .xlsx dosyasına yazar.</summary>
    public static void ExceleYaz(GridView gorunum, string yol, string sayfaAdi) =>
        gorunum.ExportToXlsx(yol, new DevExpress.XtraPrinting.XlsxExportOptionsEx
        {
            ExportType = DevExpress.Export.ExportType.WYSIWYG,
            TextExportMode = DevExpress.XtraPrinting.TextExportMode.Text,
            SheetName = sayfaAdi
        });

    public static GridColumn Sutun(string alan, string baslik, int genislik) =>
        new() { FieldName = alan, Caption = baslik, Visible = true, Width = genislik };

    /// <summary>Tarih sütununu "05.12.2026 18:44" biçiminde, yeniden eskiye sıralı gösterir.</summary>
    public static void TarihSutunuYap(GridColumn sutun, string ozetBirimi)
    {
        sutun.DisplayFormat.FormatType = FormatType.DateTime;
        sutun.DisplayFormat.FormatString = "dd.MM.yyyy HH:mm";
        sutun.SortOrder = DevExpress.Data.ColumnSortOrder.Descending;
        sutun.Summary.Add(DevExpress.Data.SummaryItemType.Count, sutun.FieldName, "{0} " + ozetBirimi);
    }
}
