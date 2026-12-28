using System.Drawing.Imaging;
using System.Drawing.Printing;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using GlutenSizTakip.Business.Servisler;
using GlutenSizTakip.UI.Ortak;

namespace GlutenSizTakip.UI.Moduller;

/// <summary>
/// Çölyak Kartı ekranı: solda dil ve isim seçimi, sağda kartın önizlemesi.
/// Önizleme, resim ve yazıcı çıktısını aynı <see cref="ColyakKarti"/> çizdiği için ekranda görülen kart birebir alınır.
/// </summary>
public class ColyakKartiModul : ModulBase
{
    private readonly RadioGroup _diller = new() { Dock = DockStyle.Fill, Margin = new Padding(0, 4, 0, 12) };
    private readonly TextEdit _txtAd = new() { Dock = DockStyle.Fill, Margin = new Padding(0, 4, 0, 16) };
    private readonly ColyakKarti _kart = new();

    public override string Baslik => "Çölyak Kartı";

    public override string Aciklama => $"Restoranda gösterin: ne yiyip ne yiyemediğinizi {KartMetni.Diller.Count} dilde anlatır";

    public ColyakKartiModul()
    {
        foreach (KartMetni metin in KartMetni.Diller)
            _diller.Properties.Items.Add(new RadioGroupItem(metin, metin.Dil));
        _diller.Properties.Columns = 1;
        _diller.SelectedIndex = 0;
        _diller.SelectedIndexChanged += (_, _) => Yenile();

        _txtAd.Properties.MaxLength = 40;
        _txtAd.Properties.NullValuePrompt = "İsteğe bağlı";
        _txtAd.EditValueChanged += (_, _) => Yenile();

        var secenekler = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 8, BackColor = Color.Transparent };
        foreach (int yukseklik in new[] { 24, 200, 24, 46, 44, 44, 60 })
            secenekler.RowStyles.Add(new RowStyle(SizeType.Absolute, LogicalToDeviceUnits(yukseklik)));
        secenekler.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        secenekler.Controls.Add(new LabelControl { Text = "Kartın dili" }, 0, 0);
        secenekler.Controls.Add(_diller, 0, 1);
        secenekler.Controls.Add(new LabelControl { Text = "Kartta görünecek ad" }, 0, 2);
        secenekler.Controls.Add(_txtAd, 0, 3);
        secenekler.Controls.Add(Dugme("Resim olarak kaydet", Ikonlar.Resim, ResimKaydet), 0, 4);
        secenekler.Controls.Add(Dugme("Yazdır", Ikonlar.Yazdir, Yazdir), 0, 5);
        secenekler.Controls.Add(new LabelControl
        {
            Text = "Resmi telefonunuza gönderip garsona gösterebilirsiniz.",
            AutoSizeMode = LabelAutoSizeMode.Vertical,
            Dock = DockStyle.Top,
            ForeColor = Color.Gray
        }, 0, 6);

        var solKart = new YuvarlakKart { Padding = new Padding(18) };
        solKart.Controls.Add(secenekler);

        var duzen = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
        duzen.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, LogicalToDeviceUnits(300)));
        duzen.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        duzen.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        duzen.Controls.Add(solKart, 0, 0);
        duzen.Controls.Add(_kart, 1, 0);
        Controls.Add(duzen);
    }

    private static SimpleButton Dugme(string metin, string ikon, Action tiklaninca)
    {
        var dugme = new SimpleButton { Text = metin, Dock = DockStyle.Fill, Margin = new Padding(0, 0, 0, 8) };
        dugme.ImageOptions.SvgImage = Ikonlar.Getir(ikon);
        dugme.ImageOptions.SvgImageSize = new Size(18, 18);
        dugme.ImageOptions.ImageToTextAlignment = ImageAlignToText.LeftCenter;
        dugme.Click += (_, _) => tiklaninca();
        return dugme;
    }

    private KartMetni SeciliMetin => KartMetni.Diller[Math.Max(0, _diller.SelectedIndex)];

    /// <summary>Bu ekran veritabanı kullanmaz; yalnızca seçilen dil ve adla kart yeniden çizilir.</summary>
    public override void Yenile() => _kart.Goster(SeciliMetin, _txtAd.Text);

    private void ResimKaydet() =>
        DosyaKaydet.Resim(FindForm(), "Kartı resim olarak kaydet", $"Colyak_Karti_{SeciliMetin.Dil}", yol =>
        {
            using Bitmap resim = _kart.ResimOlustur();
            resim.Save(yol, ImageFormat.Png);
        });

    private void Yazdir()
    {
        try
        {
            using var belge = new PrintDocument { DocumentName = $"Çölyak Kartı ({SeciliMetin.Dil})" };
            belge.DefaultPageSettings.Landscape = true;
            belge.PrintPage += (_, e) => _kart.Ciz(e.Graphics!, e.MarginBounds);
            using var pencere = new PrintDialog { Document = belge, UseEXDialog = true };
            if (pencere.ShowDialog(FindForm()) == DialogResult.OK)
                belge.Print();
        }
        catch (Exception ex)
        {
            Mesaj.Hata(ex);
        }
    }
}
