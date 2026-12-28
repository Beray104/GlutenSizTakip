using GlutenSizTakip.Business.Servisler;

namespace GlutenSizTakip.UI.Ortak;

/// <summary>
/// Saati geçtiği hâlde alınmamış takviyeler için Windows bildirimi gösterir. Uygulama açık olduğu sürece dakikada bir bakar;
/// her takviye günde bir kez hatırlatılır. Bildirime tıklanınca <see cref="Tiklandi"/> tetiklenir.
/// </summary>
public sealed class TakviyeHatirlatici : IDisposable
{
    private readonly TakviyeServisi _servis = new();
    private readonly System.Windows.Forms.Timer _zamanlayici = new() { Interval = 60_000 };
    private readonly NotifyIcon _bildirim;

    /// <summary>Hangi takviye en son hangi gün hatırlatıldı.</summary>
    private readonly Dictionary<int, DateTime> _hatirlatilanlar = new();

    public event EventHandler? Tiklandi;

    public TakviyeHatirlatici()
    {
        _bildirim = new NotifyIcon
        {
            Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath),
            Text = "GlutenSiz Takip",
            Visible = true
        };
        _bildirim.BalloonTipClicked += (_, _) => Tiklandi?.Invoke(this, EventArgs.Empty);
        _bildirim.DoubleClick += (_, _) => Tiklandi?.Invoke(this, EventArgs.Empty);
        _zamanlayici.Tick += (_, _) => KontrolEt();
    }

    public void Baslat()
    {
        KontrolEt();   // uygulama kapalıyken saati geçenler açılışta hatırlatılsın
        _zamanlayici.Start();
    }

    private void KontrolEt()
    {
        try
        {
            List<string> yeniler = YeniGecikenler(_servis.DurumlariGetir());
            if (yeniler.Count > 0)
                _bildirim.ShowBalloonTip(10_000, "Takviye zamanı", string.Join("\n", yeniler), ToolTipIcon.Info);
        }
        catch
        {
            // Hatırlatma yan bir özellik: veritabanına ulaşılamazsa kullanıcının işi bölünmez, bir dakika sonra yeniden denenir.
        }
    }

    /// <summary>Gecikenlerden bugün henüz hatırlatılmamış olanları seçer ve hatırlatıldı olarak not eder.</summary>
    private List<string> YeniGecikenler(IEnumerable<TakviyeDurumu> durumlar)
    {
        List<TakviyeDurumu> yeniler = durumlar
            .Where(d => d.Gecikti && _hatirlatilanlar.GetValueOrDefault(d.Takviye.Id) != DateTime.Today)
            .ToList();
        foreach (TakviyeDurumu d in yeniler)
            _hatirlatilanlar[d.Takviye.Id] = DateTime.Today;
        return yeniler.Select(d => d.Takviye.Ozet).ToList();
    }

    public void Dispose()
    {
        _zamanlayici.Dispose();
        _bildirim.Visible = false;   // simge görev çubuğunda asılı kalmasın
        _bildirim.Dispose();
    }
}
