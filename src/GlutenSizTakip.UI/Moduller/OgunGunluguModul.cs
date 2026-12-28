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
/// Öğün Günlüğü ekranı: seçilen tarih aralığındaki öğünleri listeler;
/// ekleme, düzenleme ve silme işlemlerini OgunServisi üzerinden yapar.
/// </summary>
public class OgunGunluguModul : ModulBase, ICrudModul, ITopluSilme, IExcelAktarim
{
    private readonly OgunServisi _servis = new();
    private readonly TarihFiltreCubugu _filtre = new();
    private readonly GridControl _grid = new();
    private readonly GridView _gridView;

    public override string Baslik => "Öğün Günlüğü";

    public override string Aciklama => "Yediklerinizi kaydedin, gluten kazalarını işaretleyin";

    public OgunGunluguModul()
    {
        _gridView = Tablo.Hazirla(_grid, "Öğünlerde ara (ör. pilav, kahvaltı)...", SeciliyiDuzenle, SeciliyiSil);
        _filtre.ListeleIstendi += (_, _) => Yenile();

        _gridView.Columns.AddRange(new[]
        {
            Tablo.Sutun(nameof(OgunKaydi.Tarih), "Tarih", 130),
            Tablo.Sutun(nameof(OgunKaydi.OgunTipi), "Öğün", 110),
            Tablo.Sutun(nameof(OgunKaydi.Aciklama), "Ne yendi?", 380),
            Tablo.Sutun(nameof(OgunKaydi.GlutenKazasi), "Gluten kazası", 90),
            Tablo.Sutun(nameof(OgunKaydi.KullaniciNotu), "Not", 200)
        });
        Tablo.TarihSutunuYap(_gridView.Columns[nameof(OgunKaydi.Tarih)], "öğün");

        // Enum değerini Türkçe göster: "OgleYemegi" yerine "Öğle yemeği".
        _gridView.CustomColumnDisplayText += (_, e) =>
        {
            if (e.Column.FieldName == nameof(OgunKaydi.OgunTipi) && e.Value is OgunTipi tip)
                e.DisplayText = tip.Metin();
            else if (e.Column.FieldName == nameof(OgunKaydi.GlutenKazasi) && e.Value is bool kaza)
                e.DisplayText = kaza ? "⚠ Kaza" : "";
        };

        // Gluten kazası onay kutusu yerine kırmızı etiketle gösterilir; kazasız öğünde hücre boş kalır.
        DurumEtiketi.Uygula<OgunKaydi>(_gridView, nameof(OgunKaydi.GlutenKazasi),
            o => o.GlutenKazasi ? EtiketTuru.Olumsuz : null);

        Controls.Add(_grid);
        Controls.Add(_filtre);
    }

    public override void Yenile()
    {
        try
        {
            List<OgunKaydi> ogunler = _servis.Listele(_filtre.Baslangic, _filtre.Bitis);
            _grid.DataSource = ogunler;
            _gridView.BestFitColumns();

            int kaza = ogunler.Count(o => o.GlutenKazasi);
            _filtre.Ozet = kaza == 0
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

    public GridView ExcelTablosu => _gridView;

    // --- Toplu silme (ITopluSilme) ---
    public GridView SilmeTablosu => _gridView;

    public string SilmeUyarisi => "Öğünlere bağlı semptomlar silinmez, sadece öğünle bağlantıları kalkar.";

    public string KayitAdi(object satir) => satir.ToString()!;

    public void KaydiSil(object satir) => _servis.Sil(((OgunKaydi)satir).Id);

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
