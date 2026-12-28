using System.ComponentModel;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using GlutenSizTakip.Business.Servisler;

namespace GlutenSizTakip.UI.Ortak;

/// <summary>
/// Restoranda gösterilecek çölyak kartı. Tek çizim metodu ekrandaki önizlemede, resim dosyasında ve yazıcıda kullanılır;
/// dil değişince yalnızca <see cref="KartMetni"/> değişir, tasarım aynı kalır.
/// </summary>
[DesignerCategory("Code")]
public class ColyakKarti : YuvarlakKart
{
    /// <summary>Kartın çizildiği sabit boyut (yatay A5 oranı); hedefe göre büyütülür veya küçültülür.</summary>
    public static readonly Size Boyut = new(1480, 1050);

    private static readonly Color Kirmizi = Color.FromArgb(183, 28, 28);

    private KartMetni _metin = KartMetni.Diller[0];
    private string _ad = string.Empty;

    public void Goster(KartMetni metin, string ad)
    {
        (_metin, _ad) = (metin, ad.Trim());
        Invalidate();
    }

    protected override void IcerikCiz(Graphics g, GraphicsPath kartYolu) =>
        Ciz(g, Rectangle.Inflate(ClientRectangle, -Olcek(20), -Olcek(20)));

    /// <summary>Kartı verilen alana, oranını bozmadan ve ortalayarak çizer.</summary>
    public void Ciz(Graphics g, RectangleF alan)
    {
        float oran = Math.Min(alan.Width / Boyut.Width, alan.Height / Boyut.Height);
        if (oran <= 0)
            return;

        GraphicsState durum = g.Save();
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.AntiAlias;
        g.TranslateTransform(alan.X + (alan.Width - Boyut.Width * oran) / 2, alan.Y + (alan.Height - Boyut.Height * oran) / 2);
        g.ScaleTransform(oran, oran);
        KartiCiz(g);
        g.Restore(durum);
    }

    /// <summary>Kartın beyaz zeminli resmi; telefona gönderilip gösterilebilir.</summary>
    public Bitmap ResimOlustur()
    {
        const int kenar = 40;
        var resim = new Bitmap(Boyut.Width + 2 * kenar, Boyut.Height + 2 * kenar);
        using Graphics g = Graphics.FromImage(resim);
        g.Clear(Color.White);
        Ciz(g, new RectangleF(kenar, kenar, Boyut.Width, Boyut.Height));
        return resim;
    }

    private void KartiCiz(Graphics g)
    {
        int genislik = Boyut.Width;
        var ust = new Rectangle(0, 0, genislik, 190);
        using (var zemin = new LinearGradientBrush(ust, Tema.KoyuYesil, Color.FromArgb(76, 160, 80), 10f))
            KutuCiz(g, ust, zemin);
        bool adVar = _ad.Length > 0;
        Yaz(g, _metin.Baslik, new RectangleF(30, adVar ? 18 : 0, genislik - 60, adVar ? 110 : 190), 62, true, Color.White, ortala: true);
        if (adVar)
            Yaz(g, _ad, new RectangleF(30, 122, genislik - 60, 50), 32, false, Color.White, ortala: true);

        Yaz(g, _metin.Aciklama, new RectangleF(20, 210, genislik - 40, 130), 40, true, Color.FromArgb(33, 33, 33), ortala: true);

        int yarim = (genislik - 30) / 2;
        ListeCiz(g, new Rectangle(0, 360, yarim, 340), Color.FromArgb(253, 236, 234), Kirmizi, carpi: true, _metin.YiyememBasligi, _metin.Yiyemem);
        ListeCiz(g, new Rectangle(yarim + 30, 360, yarim, 340), Color.FromArgb(232, 245, 233), Tema.AnaYesil, carpi: false, _metin.YiyebilirimBasligi, _metin.Yiyebilirim);

        Yaz(g, _metin.Rica, new RectangleF(30, 725, genislik - 60, 210), 38, false, Color.FromArgb(33, 33, 33), ortala: true);
        Yaz(g, _metin.Tesekkur, new RectangleF(30, 945, genislik - 60, 90), 42, true, Tema.AnaYesil, ortala: true);
    }

    private static void ListeCiz(Graphics g, Rectangle kutu, Color zeminRengi, Color renk, bool carpi, string baslik, string icerik)
    {
        using (var zemin = new SolidBrush(zeminRengi))
            KutuCiz(g, kutu, zemin);

        using (var kalem = new Pen(renk, 9) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
        {
            int x = kutu.X + 36, y = kutu.Y + 36;
            if (carpi)
            {
                g.DrawLine(kalem, x, y, x + 34, y + 34);
                g.DrawLine(kalem, x + 34, y, x, y + 34);
            }
            else
                g.DrawLines(kalem, [new Point(x, y + 18), new Point(x + 14, y + 34), new Point(x + 40, y)]);
        }
        Yaz(g, baslik, new RectangleF(kutu.X + 92, kutu.Y + 20, kutu.Width - 110, 66), 42, true, renk, ortala: false);
        Yaz(g, icerik, new RectangleF(kutu.X + 32, kutu.Y + 100, kutu.Width - 56, kutu.Height - 110), 34, false, Color.FromArgb(33, 33, 33), ortala: false);
    }

    private static void KutuCiz(Graphics g, Rectangle kutu, Brush zemin)
    {
        using GraphicsPath yol = YuvarlakYol(kutu, 28);
        g.FillPath(zemin, yol);
    }

    /// <summary>Yazıyı kutuya sığdırır: uzun dillerde taşarsa punto sığana kadar küçültülür.</summary>
    private static void Yaz(Graphics g, string metin, RectangleF kutu, float punto, bool kalin, Color renk, bool ortala)
    {
        using var bicim = new StringFormat
        {
            Alignment = ortala ? StringAlignment.Center : StringAlignment.Near,
            LineAlignment = ortala ? StringAlignment.Center : StringAlignment.Near
        };
        using var firca = new SolidBrush(renk);
        for (float boy = punto; ; boy -= 2)
        {
            using var font = new Font("Segoe UI", boy, kalin ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel);
            if (boy > 18 && g.MeasureString(metin, font, (int)kutu.Width, bicim).Height > kutu.Height)
                continue;
            g.DrawString(metin, font, firca, kutu, bicim);
            return;
        }
    }
}
