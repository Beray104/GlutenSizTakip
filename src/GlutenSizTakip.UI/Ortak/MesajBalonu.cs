using System.ComponentModel;
using DevExpress.Utils;
using DevExpress.XtraEditors;

namespace GlutenSizTakip.UI.Ortak;

/// <summary>
/// Sohbet ekranındaki tek bir mesaj balonu.
/// Kullanıcının mesajları sağda mavi, asistanınkiler solda gri görünür.
/// Balon satırın tamamını kaplar; içindeki yazı kutusu metne göre boyutlanıp sağa veya sola yaslanır.
/// </summary>
[DesignerCategory("Code")]
public class MesajBalonu : Panel
{
    private static readonly Color KullaniciRengi = Color.FromArgb(0, 120, 212);
    private static readonly Color AsistanRengi = Color.FromArgb(236, 238, 241);
    private const int IcBosluk = 10;

    private readonly LabelControl _yazi = new();
    private readonly bool _sagda;

    public string Metin => _yazi.Text;

    public MesajBalonu(string metin, bool kullanicidan, DateTime? zaman = null, bool soluk = false)
    {
        _sagda = kullanicidan;
        Margin = new Padding(0, 4, 0, 4);

        _yazi.Text = metin;
        _yazi.AutoSizeMode = LabelAutoSizeMode.None;
        _yazi.Padding = new Padding(IcBosluk);
        _yazi.Appearance.TextOptions.WordWrap = WordWrap.Wrap;
        _yazi.Appearance.Font = new Font(AppearanceObject.DefaultFont.FontFamily, 10f, soluk ? FontStyle.Italic : FontStyle.Regular);
        _yazi.Appearance.BackColor = kullanicidan ? KullaniciRengi : AsistanRengi;
        _yazi.Appearance.ForeColor = kullanicidan ? Color.White : (soluk ? Color.Gray : Color.FromArgb(30, 30, 30));
        if (zaman is DateTime z)
            _yazi.ToolTip = z.ToString("dd.MM.yyyy HH:mm");

        // Sağ tık → Kopyala (asistanın cevabını başka yere almak için).
        var menu = new ContextMenuStrip();
        menu.Items.Add("Kopyala", null, (_, _) => Clipboard.SetText(_yazi.Text));
        _yazi.ContextMenuStrip = menu;

        Controls.Add(_yazi);
    }

    /// <summary>Balonu verilen satır genişliğine göre boyutlandırır ve yerleştirir.</summary>
    public void Yerlestir(int satirGenisligi)
    {
        int enFazla = Math.Max(200, (int)(satirGenisligi * 0.72));
        Font yazitipi = _yazi.Appearance.Font;
        var bayrak = TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl;

        Size olcu = TextRenderer.MeasureText(_yazi.Text, yazitipi, new Size(enFazla - 2 * IcBosluk, 0), bayrak);
        int genislik = Math.Min(enFazla, olcu.Width + 2 * IcBosluk + 4);
        Size son = TextRenderer.MeasureText(_yazi.Text, yazitipi, new Size(genislik - 2 * IcBosluk - 4, 0), bayrak);

        _yazi.Size = new Size(genislik, son.Height + 2 * IcBosluk + 2);
        _yazi.Location = new Point(_sagda ? satirGenisligi - genislik : 0, 0);
        Size = new Size(satirGenisligi, _yazi.Height);
    }
}
