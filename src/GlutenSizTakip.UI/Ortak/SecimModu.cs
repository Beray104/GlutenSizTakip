using DevExpress.XtraGrid.Views.Base;
using DevExpress.XtraGrid.Views.Grid;

namespace GlutenSizTakip.UI.Ortak;

/// <summary>
/// Bir tabloda geçici "seçim modu": açılınca satırların başına onay kutusu gelir,
/// kullanıcı istediği kadar kaydı işaretler. Bitince tablo eski hâline döner.
/// </summary>
public sealed class SecimModu
{
    private readonly GridView _tablo;

    /// <summary>İşaretli kayıt sayısı değişince tetiklenir (düğmedeki sayı güncellensin diye).</summary>
    public event EventHandler? SecimDegisti;

    public SecimModu(GridView tablo)
    {
        _tablo = tablo;
        _tablo.OptionsSelection.MultiSelect = true;
        _tablo.OptionsSelection.MultiSelectMode = GridMultiSelectMode.CheckBoxRowSelect;
        _tablo.OptionsSelection.ResetSelectionClickOutsideCheckboxSelector = false;   // satıra tıklamak işaretleri silmesin
        _tablo.OptionsSelection.CheckBoxSelectorColumnWidth = 44;
        _tablo.ClearSelection();   // hiçbir kayıt kendiliğinden işaretli gelmesin
        _tablo.SelectionChanged += Tablo_SelectionChanged;
    }

    /// <summary>Tabloda seçim modu açık mı? Açıkken çift tıklama ve Delete tuşu çalışmaz.</summary>
    public static bool AcikMi(GridView tablo) => tablo.OptionsSelection.MultiSelect;

    public List<object> Secilenler =>
        _tablo.GetSelectedRows().Where(satir => satir >= 0).Select(satir => _tablo.GetRow(satir)).ToList();

    public void Bitir()
    {
        _tablo.SelectionChanged -= Tablo_SelectionChanged;
        _tablo.ClearSelection();
        _tablo.OptionsSelection.MultiSelectMode = GridMultiSelectMode.RowSelect;
        _tablo.OptionsSelection.MultiSelect = false;
    }

    private void Tablo_SelectionChanged(object? sender, DevExpress.Data.SelectionChangedEventArgs e) =>
        SecimDegisti?.Invoke(this, EventArgs.Empty);
}
