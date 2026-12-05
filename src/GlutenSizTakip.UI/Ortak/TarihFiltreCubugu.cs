using System.ComponentModel;
using DevExpress.XtraEditors;

namespace GlutenSizTakip.UI.Ortak;

/// <summary>
/// Modüllerin üstündeki "Başlangıç – Bitiş – Listele – Son 7 gün – Son 30 gün" çubuğu.
/// Öğün, semptom ve tahlil ekranları aynı çubuğu kullanır; kod bir kez yazılır.
/// Kullanıcı listelemek istediğinde ListeleIstendi olayı tetiklenir.
/// </summary>
[DesignerCategory("Code")]
public class TarihFiltreCubugu : FlowLayoutPanel
{
    private readonly DateEdit _dtBaslangic = new() { Width = 120 };
    private readonly DateEdit _dtBitis = new() { Width = 120 };
    private readonly LabelControl _lblOzet = new()
    {
        Padding = new Padding(16, 4, 0, 0),
        AutoSizeMode = LabelAutoSizeMode.Horizontal
    };

    /// <summary>Listele veya hazır aralık düğmelerinden birine basıldığında tetiklenir.</summary>
    public event EventHandler? ListeleIstendi;

    public DateTime Baslangic => _dtBaslangic.DateTime;
    public DateTime Bitis => _dtBitis.DateTime;

    /// <summary>Çubuğun sağındaki özet metni (ör. "Bu aralıkta 5 öğün").</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string Ozet
    {
        get => _lblOzet.Text;
        set => _lblOzet.Text = value;
    }

    public TarihFiltreCubugu(int varsayilanGun = 30)
    {
        Dock = DockStyle.Top;
        Height = 44;
        Padding = new Padding(0, 6, 0, 0);
        WrapContents = false;

        AralikAyarla(varsayilanGun);

        var btnListele = new SimpleButton { Text = "Listele", Width = 80 };
        btnListele.Click += (_, _) => ListeleIstendi?.Invoke(this, EventArgs.Empty);

        Controls.AddRange(new Control[]
        {
            Etiket("Başlangıç:"), _dtBaslangic,
            Etiket("Bitiş:"), _dtBitis,
            btnListele, AralikDugmesi("Son 7 gün", 7), AralikDugmesi("Son 30 gün", 30), _lblOzet
        });
    }

    private void AralikAyarla(int gun)
    {
        _dtBaslangic.DateTime = DateTime.Today.AddDays(-(gun - 1));
        _dtBitis.DateTime = DateTime.Today;
    }

    private SimpleButton AralikDugmesi(string metin, int gun)
    {
        var dugme = new SimpleButton { Text = metin, Width = 85 };
        dugme.Click += (_, _) =>
        {
            AralikAyarla(gun);
            ListeleIstendi?.Invoke(this, EventArgs.Empty);
        };
        return dugme;
    }

    private static LabelControl Etiket(string metin) =>
        new() { Text = metin, Padding = new Padding(4, 4, 2, 0), AutoSizeMode = LabelAutoSizeMode.Horizontal };
}
