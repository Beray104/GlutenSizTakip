using DevExpress.XtraGrid.Localization;

namespace GlutenSizTakip.UI.Ortak;

/// <summary>
/// DevExpress tablosunun (GridControl) kendi yazılarını Türkçeye çevirir.
/// GridLocalizer'dan kalıtım alır ve sadece metni döndüren metodu override eder;
/// listede olmayan yazılar İngilizce kalır.
/// </summary>
public class TurkceGridYazilari : GridLocalizer
{
    private static readonly Dictionary<GridStringId, string> Yazilar = new()
    {
        [GridStringId.FindControlFindButton] = "Ara",
        [GridStringId.FindControlClearButton] = "Temizle",
        [GridStringId.GridGroupPanelText] = "Gruplamak için bir sütun başlığını buraya sürükleyin",
        [GridStringId.MenuColumnSortAscending] = "Artan sırala",
        [GridStringId.MenuColumnSortDescending] = "Azalan sırala",
        [GridStringId.MenuColumnClearSorting] = "Sıralamayı kaldır",
        [GridStringId.MenuColumnGroup] = "Bu sütuna göre grupla",
        [GridStringId.MenuColumnUnGroup] = "Gruplamayı kaldır",
        [GridStringId.MenuColumnShowColumn] = "Sütunu göster",
        [GridStringId.MenuColumnRemoveColumn] = "Sütunu gizle",
        [GridStringId.MenuColumnBestFit] = "En uygun genişlik",
        [GridStringId.MenuColumnBestFitAllColumns] = "Tüm sütunlara en uygun genişlik",
        [GridStringId.MenuColumnFilterEditor] = "Filtre düzenleyici...",
        [GridStringId.MenuColumnFindFilterShow] = "Arama kutusunu göster",
        [GridStringId.MenuColumnFindFilterHide] = "Arama kutusunu gizle",
        [GridStringId.MenuGroupPanelFullExpand] = "Tümünü aç",
        [GridStringId.MenuGroupPanelFullCollapse] = "Tümünü kapat",
        [GridStringId.MenuGroupPanelClearGrouping] = "Gruplamayı temizle",
        [GridStringId.GridNewRowText] = "Yeni satır eklemek için tıklayın",
        [GridStringId.PopupFilterAll] = "(Tümü)",
        [GridStringId.PopupFilterBlanks] = "(Boş)",
        [GridStringId.PopupFilterNonBlanks] = "(Dolu)",
        [GridStringId.FindNullPrompt] = "Aramak için yazın..."
    };

    public override string GetLocalizedString(GridStringId id) =>
        Yazilar.TryGetValue(id, out string? metin) ? metin : base.GetLocalizedString(id);
}
