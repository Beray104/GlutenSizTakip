using System.ComponentModel;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using DevExpress.Utils.Svg;

namespace GlutenSizTakip.UI.Ortak;

/// <summary>
/// Ana sayfadaki özet kartı: renkli yuvarlak içinde ikon, küçük başlık, büyük değer ve açıklama.
/// Tıklanınca (Click) ilgili ekran açılır; fareyle üzerine gelinince kenarı renklenir.
/// </summary>
[DesignerCategory("Code")]
public class OzetKutusu : YuvarlakKart
{
    private readonly string _baslik;
    private readonly SvgImage? _ikon;
    private string _deger = "—";
    private string _detay = string.Empty;
    private Color _renk = Tema.AnaYesil;
    private bool _uzerinde;

    public OzetKutusu(string baslik, string ikon)
    {
        _baslik = baslik;
        _ikon = Ikonlar.Getir(ikon);
        Cursor = Cursors.Hand;
        AccessibleName = baslik;
    }

    protected override Color KenarRengi => _uzerinde ? _renk : base.KenarRengi;

    /// <summary>Kartın değerini, açıklamasını ve rengini günceller.</summary>
    public void Goster(string deger, string detay, Color renk)
    {
        (_deger, _detay, _renk) = (deger, detay, renk);
        AccessibleDescription = $"{deger}. {detay}";
        Invalidate();
    }

    protected override void IcerikCiz(Graphics g, GraphicsPath kartYolu)
    {
        g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
        int bosluk = Olcek(14), daire = Olcek(40), sol = bosluk + daire + Olcek(12);
        int genislik = Width - sol - Olcek(10);

        using (var zemin = new SolidBrush(Color.FromArgb(32, _renk)))
            g.FillEllipse(zemin, bosluk, bosluk, daire, daire);
        if (_ikon != null)
        {
            int boy = Olcek(20), pay = (daire - boy) / 2;
            using Image resim = new SvgBitmap(_ikon).Render(new Size(boy, boy), null);
            g.DrawImage(resim, bosluk + pay, bosluk + pay, boy, boy);
        }

        using var baslikFontu = new Font("Segoe UI", 9.5f);
        using var degerFontu = new Font("Segoe UI Semibold", 20f);
        using var detayFontu = new Font("Segoe UI", 9f);
        using var soluk = new SolidBrush(SolukYazi);
        using var renkli = new SolidBrush(_renk);
        using var tekSatir = new StringFormat(StringFormatFlags.NoWrap) { Trimming = StringTrimming.EllipsisCharacter };
        using var cokSatir = new StringFormat(StringFormatFlags.LineLimit) { Trimming = StringTrimming.EllipsisWord };

        int y = Olcek(10);
        g.DrawString(_baslik, baslikFontu, soluk, new RectangleF(sol, y, genislik, Olcek(20)), tekSatir);
        y += Olcek(18);
        g.DrawString(_deger, degerFontu, renkli, new RectangleF(sol - Olcek(3), y, genislik, Olcek(38)), tekSatir);
        y += Olcek(40);
        g.DrawString(_detay, detayFontu, soluk, new RectangleF(sol, y, genislik, Height - y - Olcek(6)), cokSatir);
    }

    protected override void OnMouseEnter(EventArgs e)
    {
        base.OnMouseEnter(e);
        _uzerinde = true;
        Invalidate();
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _uzerinde = false;
        Invalidate();
    }
}
