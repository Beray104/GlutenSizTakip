using System.ComponentModel;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using DevExpress.XtraEditors;
using GlutenSizTakip.Business.Servisler;

namespace GlutenSizTakip.UI.Ortak;

/// <summary>
/// Ana sayfanın üstündeki yeşil alan: günün saatine göre karşılama, hızlı ekleme düğmeleri
/// ve sağda kazasız gün serisinin hedefe ne kadar yaklaştığını gösteren halka.
/// </summary>
[DesignerCategory("Code")]
public class KarsilamaPaneli : YuvarlakKart
{
    private readonly FlowLayoutPanel _dugmeler = new()
    {
        BackColor = Color.Transparent,
        WrapContents = false
    };

    private SeriHedefi _seri = SeriHedefi.Hesapla(0);
    private string _altMetin = string.Empty;

    /// <summary>Halkaya veya yanındaki yazıya tıklanınca tetiklenir.</summary>
    public event EventHandler? SeriTiklandi;

    public KarsilamaPaneli() => Controls.Add(_dugmeler);

    /// <summary>Halka ve yazısının başladığı yer; soldaki yazılar buraya kadar uzanabilir.</summary>
    private int SeriSol => Width - Olcek(330);

    protected override Color KenarRengi => Color.Transparent;

    protected override Brush ZeminFircasi(Rectangle alan) =>
        new LinearGradientBrush(alan, Tema.KoyuYesil, Color.FromArgb(76, 160, 80), 15f);

    public void DugmeEkle(string metin, string ikon, Action tiklaninca)
    {
        var dugme = new SimpleButton { Text = metin, Size = new Size(Olcek(132), Olcek(34)), Margin = new Padding(0, 0, Olcek(8), 0) };
        dugme.Appearance.BackColor = Color.White;
        dugme.Appearance.ForeColor = Tema.KoyuYesil;
        dugme.Appearance.Options.UseBackColor = dugme.Appearance.Options.UseForeColor = true;
        dugme.ImageOptions.SvgImage = Ikonlar.Getir(ikon);
        dugme.ImageOptions.SvgImageSize = new Size(16, 16);
        dugme.ImageOptions.ImageToTextAlignment = ImageAlignToText.LeftCenter;   // ikon yazının hemen yanında dursun
        dugme.Click += (_, _) => tiklaninca();
        _dugmeler.Controls.Add(dugme);
    }

    public void Goster(SeriHedefi seri, string altMetin)
    {
        (_seri, _altMetin) = (seri, altMetin);
        Invalidate();
    }

    private static string Selam()
    {
        string selam = DateTime.Now.Hour switch
        {
            >= 5 and < 12 => "Günaydın",
            >= 12 and < 18 => "İyi günler",
            >= 18 and < 23 => "İyi akşamlar",
            _ => "İyi geceler"
        };
        return Oturum.Kullanici is { } k ? $"{selam}, {k.Ad}" : selam;
    }

    protected override void IcerikCiz(Graphics g, GraphicsPath kartYolu)
    {
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;

        using (var daire = new SolidBrush(Color.FromArgb(18, Color.White)))
        {
            GraphicsState durum = g.Save();
            g.SetClip(kartYolu);   // süs daireleri kartın yuvarlak köşelerinden taşmasın
            g.FillEllipse(daire, SeriSol - Olcek(90), -Olcek(120), Olcek(240), Olcek(240));
            g.FillEllipse(daire, Width - Olcek(170), Olcek(50), Olcek(260), Olcek(260));
            g.Restore(durum);
        }

        using var selamFontu = new Font("Segoe UI Semibold", 20f);
        using var altFont = new Font("Segoe UI", 10f);
        using var acik = new SolidBrush(Color.FromArgb(225, Color.White));
        using var tekSatir = new StringFormat(StringFormatFlags.NoWrap) { Trimming = StringTrimming.EllipsisCharacter };

        int sol = Olcek(22), genislik = SeriSol - sol - Olcek(10);
        g.DrawString(Selam(), selamFontu, Brushes.White, new RectangleF(sol - Olcek(4), Olcek(12), genislik, Olcek(40)), tekSatir);
        g.DrawString(_altMetin, altFont, acik, new RectangleF(sol, Olcek(52), genislik, Olcek(24)), tekSatir);

        HalkaCiz(g, acik);
    }

    private void HalkaCiz(Graphics g, Brush acik)
    {
        int cap = Height - Olcek(36), kalinlik = Olcek(10);
        var halka = new Rectangle(SeriSol, (Height - cap) / 2, cap, cap);
        using (var iz = new Pen(Color.FromArgb(60, Color.White), kalinlik))
            g.DrawEllipse(iz, halka);
        if (_seri.Oran > 0)
        {
            using var dolu = new Pen(Color.FromArgb(255, 213, 79), kalinlik) { StartCap = LineCap.Round, EndCap = LineCap.Round };
            g.DrawArc(dolu, halka, -90, (float)(360 * _seri.Oran));   // saat 12 yönünden başlar
        }

        using var sayiFontu = new Font("Segoe UI Semibold", 22f);
        using var kalinFont = new Font("Segoe UI Semibold", 12f);
        using var kucukFont = new Font("Segoe UI", 9.5f);
        using var ortala = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
        g.DrawString(_seri.Gun.ToString(), sayiFontu, Brushes.White, halka, ortala);

        int x = halka.Right + Olcek(18), orta = Height / 2;
        g.DrawString("Kazasız gün", kalinFont, Brushes.White, x, orta - Olcek(34));
        g.DrawString($"Hedef: {_seri.Hedef} gün", kucukFont, acik, x, orta - Olcek(6));
        g.DrawString($"{_seri.KalanGun} gün kaldı", kucukFont, acik, x, orta + Olcek(14));
    }

    protected override void OnLayout(LayoutEventArgs e)
    {
        base.OnLayout(e);
        int yukseklik = Olcek(34);
        _dugmeler.Bounds = new Rectangle(Olcek(22), Height - yukseklik - Olcek(16), Math.Max(0, SeriSol - Olcek(32)), yukseklik);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        Cursor = e.X >= SeriSol ? Cursors.Hand : Cursors.Default;
    }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);
        if (e.X >= SeriSol)
            SeriTiklandi?.Invoke(this, EventArgs.Empty);
    }
}
