using System.ComponentModel;
using DevExpress.LookAndFeel;
using DevExpress.Utils;
using DevExpress.XtraEditors;

namespace GlutenSizTakip.UI.Ortak;

/// <summary>
/// Ana sayfadaki özet kutucuğu: küçük başlık, büyük renkli değer ve altında açıklama.
/// Solunda renkli bir şerit vardır; tıklanınca ilgili ekran açılır (Tiklandi olayı).
/// </summary>
[DesignerCategory("Code")]
public class OzetKutusu : PanelControl
{
    private readonly Panel _serit = new() { Dock = DockStyle.Left, Width = 6 };
    private readonly LabelControl _lblBaslik = new();
    private readonly LabelControl _lblDeger = new();
    private readonly LabelControl _lblDetay = new();

    /// <summary>Kutucuğun herhangi bir yerine tıklanınca tetiklenir.</summary>
    public event EventHandler? Tiklandi;

    public OzetKutusu(string baslik)
    {
        Dock = DockStyle.Fill;
        Margin = new Padding(6);
        Cursor = Cursors.Hand;

        _lblBaslik.Text = baslik;
        _lblBaslik.Appearance.ForeColor = DXSkinColors.ForeColors.ControlText;
        _lblBaslik.Appearance.Font = new Font(AppearanceObject.DefaultFont.FontFamily, 9.5f);
        _lblBaslik.AutoSizeMode = LabelAutoSizeMode.None;
        _lblBaslik.Appearance.TextOptions.Trimming = Trimming.EllipsisCharacter;   // dar ekranda "..." ile kısalsın

        _lblDeger.Appearance.Font = new Font(AppearanceObject.DefaultFont.FontFamily, 24f, FontStyle.Bold);
        _lblDeger.AutoSizeMode = LabelAutoSizeMode.None;
        _lblDeger.Height = 46;

        _lblDetay.AutoSizeMode = LabelAutoSizeMode.None;
        _lblDetay.Appearance.TextOptions.WordWrap = WordWrap.Wrap;
        _lblDetay.Appearance.TextOptions.VAlignment = VertAlignment.Top;
        _lblDetay.Appearance.ForeColor = DXSkinColors.ForeColors.DisabledText;

        var icerik = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, Padding = new Padding(10, 10, 6, 4) };
        icerik.RowStyles.Add(new RowStyle(SizeType.Absolute, 26));
        icerik.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
        icerik.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        _lblBaslik.Dock = _lblDeger.Dock = _lblDetay.Dock = DockStyle.Fill;
        icerik.Controls.Add(_lblBaslik, 0, 0);
        icerik.Controls.Add(_lblDeger, 0, 1);
        icerik.Controls.Add(_lblDetay, 0, 2);

        Controls.Add(icerik);
        Controls.Add(_serit);

        // Tıklama, kutucuğun içindeki her parçadan gelse de aynı olayı tetiklesin.
        foreach (Control c in new Control[] { this, icerik, _serit, _lblBaslik, _lblDeger, _lblDetay })
        {
            c.Cursor = Cursors.Hand;
            c.Click += (_, _) => Tiklandi?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>Kutucuğun değerini, açıklamasını ve rengini günceller.</summary>
    public void Goster(string deger, string detay, Color renk)
    {
        _lblDeger.Text = deger;
        _lblDeger.Appearance.ForeColor = renk;
        _lblDetay.Text = detay;
        _serit.BackColor = renk;
    }
}
