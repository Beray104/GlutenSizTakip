using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using GlutenSizTakip.Business.Servisler;
using GlutenSizTakip.UI.Ortak;

namespace GlutenSizTakip.UI.Moduller;

/// <summary>Yiyecek Analizi ekranı: hangi yiyeceklerden sonra semptom görüldüğünü sayılarıyla ve nedeniyle listeler.</summary>
public class SupheliYiyecekModul : ModulBase, IExcelAktarim
{
    /// <summary>Tabloda bir satır (görünüm modeli).</summary>
    private sealed record Satir(SupheliYiyecek Kayit)
    {
        public string Yiyecek => Kayit.Ad;
        public int Yenme => Kayit.YenmeSayisi;
        public string Semptomlu => $"{Kayit.SemptomluSayisi} (%{Kayit.Oran})";
        public int Baglanan => Kayit.BaglananSayisi;
        public string Durum => Kayit.Duzey switch
        {
            SupheDuzeyi.Supheli => "Şüpheli",
            SupheDuzeyi.Izlenmeli => "İzlenmeli",
            SupheDuzeyi.AzVeri => "Az veri",
            _ => "İlişki görünmüyor"
        };
        public string Neden => Kayit.Neden;
    }

    private readonly SupheliYiyecekServisi _servis = new();
    private readonly TarihFiltreCubugu _filtre = new(varsayilanGun: 90);
    private readonly GridControl _grid = new();
    private readonly GridView _gridView;

    public override string Baslik => "Yiyecek Analizi";

    public override string Aciklama => $"Yedikten sonraki {SupheliYiyecekAnalizi.PencereSaat} saat içinde semptom görülen yiyecekler";

    public GridView ExcelTablosu => _gridView;

    public SupheliYiyecekModul()
    {
        _gridView = Tablo.Hazirla(_grid, "Yiyeceklerde ara (ör. peynir)...", () => { }, () => { });
        _filtre.ListeleIstendi += (_, _) => Yenile();

        _gridView.Columns.AddRange(new[]
        {
            Tablo.Sutun(nameof(Satir.Yiyecek), "Yiyecek", 260),
            Tablo.Sutun(nameof(Satir.Durum), "Değerlendirme", 140),
            Tablo.Sutun(nameof(Satir.Yenme), "Kaç öğünde", 100),
            Tablo.Sutun(nameof(Satir.Semptomlu), "Ardından semptom", 140),
            Tablo.Sutun(nameof(Satir.Baglanan), "Sizin bağladığınız", 130),
            Tablo.Sutun(nameof(Satir.Neden), "Neden", 380)
        });
        foreach (string alan in new[] { nameof(Satir.Yenme), nameof(Satir.Semptomlu), nameof(Satir.Baglanan) })
            _gridView.Columns[alan].AppearanceCell.TextOptions.HAlignment = HorzAlignment.Center;
        _gridView.Columns[nameof(Satir.Yiyecek)].Summary.Add(DevExpress.Data.SummaryItemType.Count, nameof(Satir.Yiyecek), "{0} yiyecek");

        DurumEtiketi.Uygula<Satir>(_gridView, nameof(Satir.Durum), s => s.Kayit.Duzey switch
        {
            SupheDuzeyi.Supheli => EtiketTuru.Olumsuz,
            SupheDuzeyi.Izlenmeli => EtiketTuru.Dikkat,
            SupheDuzeyi.IliskiYok => EtiketTuru.Olumlu,
            _ => EtiketTuru.Notr
        });

        var uyari = new LabelControl
        {
            Text = "Bu liste kayıtlarınızı sayarak hazırlanır, kanıt değildir. Bir yiyeceği beslenmenizden çıkarmadan önce doktorunuza veya diyetisyeninize danışın.",
            Dock = DockStyle.Bottom,
            AutoSizeMode = LabelAutoSizeMode.None,
            Height = LogicalToDeviceUnits(32),
            Padding = new Padding(4, 8, 4, 4),
            ForeColor = Color.Gray
        };

        Controls.Add(_grid);
        Controls.Add(_filtre);
        Controls.Add(uyari);
    }

    public override void Yenile()
    {
        try
        {
            List<SupheliYiyecek> sonuc = _servis.Analiz(_filtre.Baslangic, _filtre.Bitis);
            _grid.DataSource = sonuc.Select(y => new Satir(y)).ToList();

            int supheli = sonuc.Count(y => y.Duzey == SupheDuzeyi.Supheli), izlenmeli = sonuc.Count(y => y.Duzey == SupheDuzeyi.Izlenmeli);
            _filtre.Ozet = sonuc.Count == 0
                ? "Bu aralıkta öğün kaydı yok"
                : $"{sonuc.Count} yiyecek · {supheli} şüpheli · {izlenmeli} izlenmeli";
        }
        catch (Exception ex)
        {
            Mesaj.Hata(ex);
        }
    }
}
