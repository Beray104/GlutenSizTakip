using DevExpress.LookAndFeel;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using GlutenSizTakip.Business.Servisler;
using GlutenSizTakip.Entities.Concrete;
using GlutenSizTakip.Entities.Enums;
using GlutenSizTakip.UI.Formlar;
using GlutenSizTakip.UI.Ortak;

namespace GlutenSizTakip.UI.Moduller;

/// <summary>
/// Semptom Takibi ekranı: semptomları şiddetleri (yıldız) ve ilişkili oldukları
/// öğünle birlikte listeler; ekleme, düzenleme ve silme SemptomServisi üzerinden yapılır.
/// </summary>
public class SemptomTakibiModul : ModulBase, ICrudModul, ITopluSilme, IExcelAktarim
{
    private const string OgunSutunu = "OgunBilgisi";   // tabloda öğünü gösteren hesaplanan sütun

    private readonly SemptomServisi _servis = new();
    private readonly TarihFiltreCubugu _filtre = new();
    private readonly GridControl _grid = new();
    private readonly GridView _gridView;

    public override string Baslik => "Semptom Takibi";

    public override string Aciklama => "Semptomlarınızı şiddetiyle kaydedin, öğünlerle ilişkisini izleyin";

    public SemptomTakibiModul()
    {
        _gridView = Tablo.Hazirla(_grid, "Semptomlarda ara (ör. şişkinlik, ağrı)...", SeciliyiDuzenle, SeciliyiSil);
        _filtre.ListeleIstendi += (_, _) => Yenile();

        var ogunSutunu = Tablo.Sutun(OgunSutunu, "İlişkili öğün", 300);
        ogunSutunu.UnboundDataType = typeof(string);   // veritabanında yok, satırdaki öğünden üretilir

        _gridView.Columns.AddRange(new[]
        {
            Tablo.Sutun(nameof(SemptomKaydi.Tarih), "Tarih", 130),
            Tablo.Sutun(nameof(SemptomKaydi.SemptomTipi), "Semptom", 130),
            Tablo.Sutun(nameof(SemptomKaydi.Siddet), "Şiddet", 110),
            ogunSutunu,
            Tablo.Sutun(nameof(SemptomKaydi.KullaniciNotu), "Not", 200)
        });
        Tablo.TarihSutunuYap(_gridView.Columns[nameof(SemptomKaydi.Tarih)], "semptom");

        // Yıldızlar okunur olsun: büyük, sola yaslı ve altın sarısı.
        var siddetSutunu = _gridView.Columns[nameof(SemptomKaydi.Siddet)];
        siddetSutunu.AppearanceCell.Font = new Font("Segoe UI Symbol", 12f);
        siddetSutunu.AppearanceCell.ForeColor = Color.FromArgb(230, 160, 0);
        siddetSutunu.AppearanceCell.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Near;
        siddetSutunu.AppearanceHeader.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Near;

        // Ortalama şiddeti tablonun altında göster.
        _gridView.Columns[nameof(SemptomKaydi.Siddet)].Summary.Add(
            DevExpress.Data.SummaryItemType.Average, nameof(SemptomKaydi.Siddet), "ort. {0:0.0}");

        // Hesaplanan "İlişkili öğün" sütununun değeri.
        _gridView.CustomUnboundColumnData += (_, e) =>
        {
            if (e.Column.FieldName == OgunSutunu && e.IsGetData && e.Row is SemptomKaydi s)
                e.Value = s.Ogun == null ? "" : $"{s.Ogun.Tarih:dd.MM HH:mm} · {s.Ogun.OgunTipi.Metin()}: {s.Ogun.Aciklama}";
        };

        // Enum'u Türkçe, şiddeti yıldızla göster.
        _gridView.CustomColumnDisplayText += (_, e) =>
        {
            if (e.Column.FieldName == nameof(SemptomKaydi.SemptomTipi) && e.Value is SemptomTipi tip)
                e.DisplayText = tip.Metin();
            else if (e.Column.FieldName == nameof(SemptomKaydi.Siddet) && e.Value is int siddet)
                e.DisplayText = Yildizlar(siddet);
        };

        // Şiddeti 4 ve 5 olan satırları vurgula; öğünü gluten kazası olanları da kırmızı yap.
        _gridView.RowStyle += (_, e) =>
        {
            if (e.RowHandle < 0 || _gridView.GetRow(e.RowHandle) is not SemptomKaydi s)
                return;
            if (s.Siddet >= 4)
                e.Appearance.FontStyleDelta = FontStyle.Bold;
            if (s.Ogun is { GlutenKazasi: true })
                e.Appearance.ForeColor = DXSkinColors.ForeColors.Critical;
        };

        Controls.Add(_grid);
        Controls.Add(_filtre);
    }

    /// <summary>Şiddeti ★★★☆☆ biçiminde metne çevirir.</summary>
    public static string Yildizlar(int siddet) =>
        new string('★', siddet) + new string('☆', SemptomKaydi.EnYuksekSiddet - siddet);

    public override void Yenile()
    {
        try
        {
            List<SemptomKaydi> semptomlar = _servis.Listele(_filtre.Baslangic, _filtre.Bitis);
            _grid.DataSource = semptomlar;
            _gridView.BestFitColumns();

            if (semptomlar.Count == 0)
            {
                _filtre.Ozet = "Bu aralıkta semptom kaydı yok";
                return;
            }

            var enSik = _servis.EnSikSemptomlar(_filtre.Baslangic, _filtre.Bitis).First();
            double ortalama = semptomlar.Average(s => s.Siddet);
            _filtre.Ozet = $"Bu aralıkta {semptomlar.Count} semptom · ort. şiddet {ortalama:0.0} · " +
                           $"en sık: {enSik.Key.Metin()} ({enSik.Value} kez)";
        }
        catch (Exception ex)
        {
            Mesaj.Hata(ex);
        }
    }

    private SemptomKaydi? SeciliSemptom() => _gridView.GetFocusedRow() as SemptomKaydi;

    public void YeniKayit()
    {
        using var form = new SemptomDuzenleForm(_servis, null);
        if (form.ShowDialog(FindForm()) == DialogResult.OK)
        {
            Yenile();
            VeriDegistiBildir();
        }
    }

    public void SeciliyiDuzenle()
    {
        SemptomKaydi? secili = SeciliSemptom();
        if (secili == null)
        {
            Mesaj.Uyari("Düzenlemek için listeden bir semptom seçin.");
            return;
        }

        using var form = new SemptomDuzenleForm(_servis, secili.Id);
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

    public void KaydiSil(object satir) => _servis.Sil(((SemptomKaydi)satir).Id);

    public void SeciliyiSil()
    {
        SemptomKaydi? secili = SeciliSemptom();
        if (secili == null)
        {
            Mesaj.Uyari("Silmek için listeden bir semptom seçin.");
            return;
        }

        if (!Mesaj.Onay($"Bu semptom kaydı silinsin mi?\n\n{secili}"))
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
