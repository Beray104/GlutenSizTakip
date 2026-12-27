using System.ComponentModel;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using DevExpress.XtraEditors;

namespace GlutenSizTakip.UI.Ortak;

/// <summary>
/// Ekranların üstündeki yeşil başlık şeridi: ekranın adı, kısa açıklaması ve sağda kayıt düğmeleri.
/// Çerçeveyi YuvarlakKart çizer; bu sınıf yalnızca zemini ve içini değiştirir.
/// </summary>
[DesignerCategory("Code")]
public class EkranBasligi : YuvarlakKart
{
    private readonly FlowLayoutPanel _dugmeler = new()
    {
        BackColor = Color.Transparent,
        FlowDirection = FlowDirection.RightToLeft,   // ilk eklenen düğme en sağda durur
        WrapContents = false
    };

    private string _baslik = string.Empty;
    private string _aciklama = string.Empty;

    public EkranBasligi() => Controls.Add(_dugmeler);

    protected override Color KenarRengi => Color.Transparent;

    protected override Brush ZeminFircasi(Rectangle alan) =>
        new LinearGradientBrush(alan, Tema.KoyuYesil, Color.FromArgb(76, 160, 80), 10f);

    /// <summary>Şeridin sağına düğme ekler; ana düğme beyaz, diğerleri açık yeşil görünür.</summary>
    public SimpleButton DugmeEkle(string metin, string ikon, bool anaDugme, Action tiklaninca)
    {
        var dugme = new SimpleButton
        {
            Text = metin,
            Size = new Size(Olcek(anaDugme ? 104 : 96), Olcek(34)),
            Margin = new Padding(Olcek(8), 0, 0, 0)
        };
        dugme.Appearance.BackColor = anaDugme ? Color.White : Color.FromArgb(214, 235, 215);
        dugme.Appearance.ForeColor = Tema.KoyuYesil;
        dugme.Appearance.Options.UseBackColor = dugme.Appearance.Options.UseForeColor = true;
        dugme.ImageOptions.SvgImage = Ikonlar.Getir(ikon);
        dugme.ImageOptions.SvgImageSize = new Size(16, 16);
        dugme.ImageOptions.ImageToTextAlignment = ImageAlignToText.LeftCenter;
        dugme.Click += (_, _) => tiklaninca();
        _dugmeler.Controls.Add(dugme);
        return dugme;
    }

    public void Goster(string baslik, string aciklama, bool dugmelerGorunsun)
    {
        (_baslik, _aciklama) = (baslik, aciklama);
        _dugmeler.Visible = dugmelerGorunsun;
        Invalidate();
    }

    protected override void IcerikCiz(Graphics g, GraphicsPath kartYolu)
    {
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;

        using (var halka = new Pen(Color.FromArgb(26, Color.White), Olcek(14)))
        {
            GraphicsState durum = g.Save();
            g.SetClip(kartYolu);   // süs halkaları yuvarlak köşelerden taşmasın
            int merkezX = Width - Olcek(110), merkezY = Height + Olcek(20);
            foreach (int yaricap in new[] { Olcek(60), Olcek(100), Olcek(140) })
                g.DrawEllipse(halka, merkezX - yaricap, merkezY - yaricap, 2 * yaricap, 2 * yaricap);
            g.Restore(durum);
        }

        using var baslikFontu = new Font("Segoe UI Semibold", 17f);
        using var altFont = new Font("Segoe UI", 9.5f);
        using var acik = new SolidBrush(Color.FromArgb(225, Color.White));
        using var tekSatir = new StringFormat(StringFormatFlags.NoWrap) { Trimming = StringTrimming.EllipsisCharacter };

        int sol = Olcek(22);
        int genislik = (_dugmeler.Visible ? _dugmeler.Left : Width) - sol - Olcek(10);
        g.DrawString(_baslik, baslikFontu, Brushes.White, new RectangleF(sol - Olcek(3), Olcek(10), genislik, Olcek(36)), tekSatir);
        g.DrawString(_aciklama, altFont, acik, new RectangleF(sol, Olcek(46), genislik, Olcek(22)), tekSatir);
    }

    protected override void OnLayout(LayoutEventArgs e)
    {
        base.OnLayout(e);
        int genislik = Olcek(330), yukseklik = Olcek(34);
        _dugmeler.Bounds = new Rectangle(Width - genislik - Olcek(20), (Height - yukseklik) / 2, genislik, yukseklik);
    }
}
