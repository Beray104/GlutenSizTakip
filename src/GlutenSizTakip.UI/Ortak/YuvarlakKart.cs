using System.ComponentModel;
using System.Drawing.Drawing2D;
using DevExpress.LookAndFeel;

namespace GlutenSizTakip.UI.Ortak;

/// <summary>
/// Yuvarlak köşeli, ince kenarlıklı kart. Ana sayfadaki grafik ve listeler bunun içine konur;
/// OzetKutusu ve KarsilamaPaneli de bundan türer.
/// </summary>
[DesignerCategory("Code")]
public class YuvarlakKart : Panel
{
    private const int KoseYaricapi = 12;

    public YuvarlakKart()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
        BackColor = Color.Transparent;   // köşelerin dışında sayfanın zemini görünsün
        Dock = DockStyle.Fill;
        Margin = new Padding(6);
        Padding = new Padding(12);
    }

    /// <summary>Kartın zemin rengi; açık ve koyu temada temanın kendi renginden alınır.</summary>
    public static Color Zemin => LookAndFeelHelper.GetSystemColor(UserLookAndFeel.Default, SystemColors.Window);

    protected static Color YaziRengi => LookAndFeelHelper.GetSystemColor(UserLookAndFeel.Default, SystemColors.WindowText);

    protected static Color SolukYazi => Color.FromArgb(150, YaziRengi);

    protected virtual Color KenarRengi => Color.FromArgb(28, YaziRengi);

    protected virtual Brush ZeminFircasi(Rectangle alan) => new SolidBrush(Zemin);

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var alan = new Rectangle(0, 0, Width - 1, Height - 1);
        if (alan.Width <= 0 || alan.Height <= 0)
            return;

        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using GraphicsPath yol = YuvarlakYol(alan, Olcek(KoseYaricapi));
        using Brush zemin = ZeminFircasi(alan);
        using var kenar = new Pen(KenarRengi);
        e.Graphics.FillPath(zemin, yol);
        IcerikCiz(e.Graphics, yol);
        e.Graphics.DrawPath(kenar, yol);
    }

    /// <summary>Alt sınıflar kartın içini burada çizer.</summary>
    protected virtual void IcerikCiz(Graphics g, GraphicsPath kartYolu) { }

    protected static GraphicsPath YuvarlakYol(Rectangle r, int yaricap)
    {
        int cap = Math.Min(yaricap * 2, Math.Min(r.Width, r.Height));
        var yol = new GraphicsPath();
        yol.AddArc(r.X, r.Y, cap, cap, 180, 90);
        yol.AddArc(r.Right - cap, r.Y, cap, cap, 270, 90);
        yol.AddArc(r.Right - cap, r.Bottom - cap, cap, cap, 0, 90);
        yol.AddArc(r.X, r.Bottom - cap, cap, cap, 90, 90);
        yol.CloseFigure();
        return yol;
    }

    protected int Olcek(int piksel) => LogicalToDeviceUnits(piksel);
}
