using System.ComponentModel;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using DevExpress.Utils.Svg;

namespace GlutenSizTakip.UI.Ortak;

/// <summary>
/// Giriş ekranının sol yarısı: yeşil geçişli zemin, logo, uygulama adı ve kısa tanıtım.
/// Hazır kontrol yerine kendi çizimini yapar (OnPaint override).
/// </summary>
[DesignerCategory("Code")]
public class MarkaPaneli : Control
{
    private static readonly string[] Ozellikler =
    [
        "Ürünün içindekileri kontrol edin",
        "Öğün, semptom ve tahlillerinizi izleyin",
        "Doktorunuza hazır raporla gidin"
    ];

    private Image? _logo;

    public MarkaPaneli()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        if (Width == 0 || Height == 0)
            return;

        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;

        using (var zemin = new LinearGradientBrush(ClientRectangle, Color.FromArgb(76, 160, 80), Tema.KoyuYesil, 60f))
            g.FillRectangle(zemin, ClientRectangle);

        // Köşelerde yarı saydam daireler: düz zemine derinlik katar.
        using (var daire = new SolidBrush(Color.FromArgb(22, Color.White)))
        {
            g.FillEllipse(daire, Olcek(-90), Olcek(-110), Olcek(260), Olcek(260));
            g.FillEllipse(daire, Width - Olcek(150), Height - Olcek(170), Olcek(280), Olcek(280));
            g.FillEllipse(daire, Width - Olcek(80), Height - Olcek(260), Olcek(130), Olcek(130));
        }

        int sol = Olcek(40);
        int logoBoyu = Olcek(84);
        _logo ??= LogoCiz(logoBoyu);
        if (_logo != null)
            g.DrawImage(_logo, sol, Olcek(70), logoBoyu, logoBoyu);

        using var baslikFontu = new Font("Segoe UI Semibold", 22f);
        using var altFont = new Font("Segoe UI", 11f);
        using var maddeFontu = new Font("Segoe UI", 10f);
        using var acikYazi = new SolidBrush(Color.FromArgb(225, 255, 255, 255));

        g.DrawString("GlutenSiz Takip", baslikFontu, Brushes.White, sol - Olcek(5), Olcek(172));
        g.DrawString("Çölyakla yaşamak daha kolay olsun.", altFont, acikYazi, sol - Olcek(2), Olcek(220));

        int y = Olcek(290);
        foreach (string ozellik in Ozellikler)
        {
            OnayIsareti(g, sol, y);
            g.DrawString(ozellik, maddeFontu, Brushes.White, sol + Olcek(30), y);
            y += Olcek(36);
        }
    }

    private void OnayIsareti(Graphics g, int x, int y)
    {
        using var zemin = new SolidBrush(Color.FromArgb(55, Color.White));
        using var kalem = new Pen(Color.White, Olcek(2)) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
        g.FillEllipse(zemin, x, y, Olcek(20), Olcek(20));
        g.DrawLines(kalem,
        [
            new Point(x + Olcek(6), y + Olcek(10)),
            new Point(x + Olcek(9), y + Olcek(13)),
            new Point(x + Olcek(14), y + Olcek(7))
        ]);
    }

    private static Image? LogoCiz(int boyut)
    {
        SvgImage? svg = Tema.Logo();
        return svg == null ? null : new SvgBitmap(svg).Render(new Size(boyut, boyut), null);
    }

    /// <summary>Ekran ölçeği %100 değilse (ör. %125, %150) ölçüleri orantılı büyütür.</summary>
    private int Olcek(int piksel) => LogicalToDeviceUnits(piksel);

    protected override void Dispose(bool disposing)
    {
        if (disposing)
            _logo?.Dispose();
        base.Dispose(disposing);
    }
}
