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
/// Takviye Takibi ekranı: kullanılan takviyeler, bugün alınıp alınmadığı (tek tıkla işaretlenir)
/// ve son 30 gündeki uyum oranı. Saati geçtiği hâlde alınmayanlar turuncu gösterilir.
/// </summary>
public class TakviyeModul : ModulBase, ICrudModul, ITopluSilme, IExcelAktarim
{
    /// <summary>Tabloda bir satır (görünüm modeli): takviye bilgisi + bugünkü durum + uyum.</summary>
    private sealed class Satir
    {
        public int Id { get; init; }
        public bool Bugun { get; init; }
        public string Ad { get; init; } = "";
        public string? Doz { get; init; }
        public string Saat { get; init; } = "";
        public DateTime Baslangic { get; init; }
        public int Uyum { get; init; }
        public string UyumMetni { get; init; } = "";
        public string Durum { get; init; } = "";
        public string? Not { get; init; }
        public bool Aktif { get; init; }
        public bool Gecikti { get; init; }
        public required Takviye Takviye { get; init; }
    }

    private readonly TakviyeServisi _servis = new();
    private readonly GridControl _grid = new();
    private readonly GridView _gridView;
    private readonly LabelControl _lblOzet = new();

    public override string Baslik => "Takviye Takibi";

    public override string Aciklama => "Bugün alınacakları işaretleyin, düzenli kullanımı izleyin";

    public TakviyeModul()
    {
        _gridView = Tablo.Hazirla(_grid, "Takviyelerde ara (ör. demir, D vitamini)...", SeciliyiDuzenle, SeciliyiSil);

        var tik = new RepositoryItemCheckEdit { DisplayValueChecked = "Evet", DisplayValueUnchecked = "Hayır" };   // Excel çıktısında görünen yazı
        tik.CheckBoxOptions.Style = DevExpress.XtraEditors.Controls.CheckBoxStyle.SvgCheckBox1;
        var ilerleme = new RepositoryItemProgressBar { ShowTitle = true, Minimum = 0, Maximum = 100, PercentView = true };
        _grid.RepositoryItems.AddRange(new RepositoryItem[] { tik, ilerleme });

        _gridView.Columns.AddRange(new[]
        {
            Tablo.Sutun(nameof(Satir.Bugun), "Bugün alındı", 90),
            Tablo.Sutun(nameof(Satir.Ad), "Takviye", 160),
            Tablo.Sutun(nameof(Satir.Doz), "Doz", 110),
            Tablo.Sutun(nameof(Satir.Saat), "Saat", 70),
            Tablo.Sutun(nameof(Satir.Uyum), $"Son {TakviyeServisi.UyumGunSayisi} gün uyum", 160),
            Tablo.Sutun(nameof(Satir.UyumMetni), "Alınan gün", 90),
            Tablo.Sutun(nameof(Satir.Baslangic), "Başlangıç", 90),
            Tablo.Sutun(nameof(Satir.Durum), "Durum", 90),
            Tablo.Sutun(nameof(Satir.Not), "Not", 220)
        });
        _gridView.Columns[nameof(Satir.Bugun)].ColumnEdit = tik;
        _gridView.Columns[nameof(Satir.Uyum)].ColumnEdit = ilerleme;
        _gridView.Columns[nameof(Satir.Baslangic)].DisplayFormat.FormatType = FormatType.DateTime;
        _gridView.Columns[nameof(Satir.Baslangic)].DisplayFormat.FormatString = "dd.MM.yyyy";
        _gridView.Columns[nameof(Satir.Ad)].Summary.Add(DevExpress.Data.SummaryItemType.Count, nameof(Satir.Ad), "{0} takviye");
        _gridView.Columns[nameof(Satir.Bugun)].ToolTip = "İşaretlemek veya geri almak için kutuya tıklayın";

        // "Bugün alındı" kutusuna tek tıklama: işaretle / geri al.
        _gridView.RowCellClick += (_, e) =>
        {
            if (!SecimModu.AcikMi(_gridView) && e.Column?.FieldName == nameof(Satir.Bugun) && _gridView.GetRow(e.RowHandle) is Satir s)
                BugunDegistir(s);
        };

        _gridView.RowStyle += (_, e) =>
        {
            if (e.RowHandle < 0 || _gridView.GetRow(e.RowHandle) is not Satir s)
                return;
            e.HighPriority = true;   // renk seçili (odaklı) satırda da görünsün
            if (!s.Aktif)
                e.Appearance.ForeColor = DXSkinColors.ForeColors.DisabledText;
        };
        DurumEtiketi.Uygula<Satir>(_gridView, nameof(Satir.Durum), s =>
            !s.Aktif ? EtiketTuru.Notr : s.Gecikti ? EtiketTuru.Dikkat : EtiketTuru.Olumlu);

        // Üstte bugünün özeti
        var ust = new PanelControl { Dock = DockStyle.Top, Height = 44, BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder };
        _lblOzet.Dock = DockStyle.Fill;
        _lblOzet.Padding = new Padding(4, 10, 0, 0);
        _lblOzet.Appearance.Font = new Font(AppearanceObject.DefaultFont.FontFamily, 11f, FontStyle.Bold);
        ust.Controls.Add(_lblOzet);

        Controls.Add(_grid);
        Controls.Add(ust);
    }

    public override void Yenile()
    {
        try
        {
            List<TakviyeDurumu> durumlar = _servis.DurumlariGetir();
            _grid.DataSource = durumlar.Select(d => new Satir
            {
                Id = d.Takviye.Id,
                Bugun = d.BugunAlindi,
                Ad = d.Takviye.Ad,
                Doz = d.Takviye.Doz,
                Saat = d.Takviye.Saat?.ToString(@"hh\:mm") ?? "",
                Baslangic = d.Takviye.BaslangicTarihi,
                Uyum = d.UyumYuzdesi ?? 0,
                UyumMetni = d.BeklenenGun == 0 ? "—" : $"{d.AlinanGun}/{d.BeklenenGun}",
                Durum = !d.Takviye.Aktif ? "Bıraktı" : d.BugunAlindi ? "✓ Alındı" : d.Gecikti ? "Saati geçti" : "Bekliyor",
                Not = d.Takviye.Not,
                Aktif = d.Takviye.Aktif,
                Gecikti = d.Gecikti,
                Takviye = d.Takviye
            }).ToList();

            var aktifler = durumlar.Where(d => d.Takviye.Aktif).ToList();
            int alinan = aktifler.Count(d => d.BugunAlindi);
            int geciken = aktifler.Count(d => d.Gecikti);
            if (aktifler.Count == 0)
            {
                _lblOzet.Text = "Henüz takviye eklenmedi. Yukarıdaki \"Yeni\" ile ekleyebilirsiniz.";
                _lblOzet.Appearance.ForeColor = DXSkinColors.ForeColors.ControlText;
            }
            else if (alinan == aktifler.Count)
            {
                _lblOzet.Text = $"✓ Bugünkü takviyelerin hepsi alındı ({alinan}/{aktifler.Count})";
                _lblOzet.Appearance.ForeColor = TahlilGorunumu.Yesil;
            }
            else
            {
                _lblOzet.Text = $"Bugün {alinan}/{aktifler.Count} takviye alındı" +
                                (geciken > 0 ? $" · {geciken} tanesinin saati geçti" : "") +
                                "   (işaretlemek için \"Bugün alındı\" kutusuna tıklayın)";
                _lblOzet.Appearance.ForeColor = geciken > 0 ? DXSkinColors.ForeColors.Warning : DXSkinColors.ForeColors.ControlText;
            }
        }
        catch (Exception ex)
        {
            Mesaj.Hata(ex);
        }
    }

    private void BugunDegistir(Satir s)
    {
        try
        {
            if (s.Bugun)
                _servis.BugunkuAlimiGeriAl(s.Id);
            else
                _servis.BugunAlindiIsaretle(s.Id);

            int odak = _gridView.FocusedRowHandle;
            Yenile();
            _gridView.FocusedRowHandle = odak;
            VeriDegistiBildir();
        }
        catch (Exception ex)
        {
            Mesaj.Hata(ex);
        }
    }

    private Satir? SeciliSatir() => _gridView.GetFocusedRow() as Satir;

    public void YeniKayit()
    {
        using var form = new TakviyeDuzenleForm(_servis, null);
        if (form.ShowDialog(FindForm()) == DialogResult.OK)
        {
            Yenile();
            VeriDegistiBildir();
        }
    }

    public void SeciliyiDuzenle()
    {
        Satir? secili = SeciliSatir();
        if (secili == null)
        {
            Mesaj.Uyari("Düzenlemek için listeden bir takviye seçin.");
            return;
        }

        using var form = new TakviyeDuzenleForm(_servis, secili.Id);
        if (form.ShowDialog(FindForm()) == DialogResult.OK)
        {
            Yenile();
            VeriDegistiBildir();
        }
    }

    public GridView ExcelTablosu => _gridView;

    // --- Toplu silme (ITopluSilme) ---
    public GridView SilmeTablosu => _gridView;

    public string SilmeUyarisi => "Takviyelerin tüm alım geçmişi de silinir.";

    public string KayitAdi(object satir) => ((Satir)satir).Takviye.Ozet;

    public void KaydiSil(object satir) => _servis.Sil(((Satir)satir).Id);

    public void SeciliyiSil()
    {
        Satir? secili = SeciliSatir();
        if (secili == null)
        {
            Mesaj.Uyari("Silmek için listeden bir takviye seçin.");
            return;
        }

        if (!Mesaj.Onay($"\"{secili.Takviye.Ozet}\" ve tüm alım geçmişi silinsin mi?\n\n" +
                        "İpucu: Takviyeyi bıraktıysanız silmek yerine düzenleyip \"Hâlâ kullanıyorum\" işaretini kaldırabilirsiniz; geçmiş korunur."))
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
