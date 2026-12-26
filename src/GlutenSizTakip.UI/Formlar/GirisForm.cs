using System.ComponentModel;
using DevExpress.XtraEditors;
using GlutenSizTakip.Business.Servisler;
using GlutenSizTakip.Entities.Concrete;
using GlutenSizTakip.Entities.Exceptions;
using GlutenSizTakip.UI.Ortak;

namespace GlutenSizTakip.UI.Formlar;

/// <summary>
/// Uygulamanın ilk penceresi. Önce veritabanını arka planda hazırlar, sonra
/// kayıtlı kullanıcı varsa giriş, yoksa (ilk açılış) kayıt ekranına dönüşür.
/// </summary>
[DesignerCategory("Code")]
public class GirisForm : XtraForm
{
    private const int MarkaGenisligi = 360;
    private const int AlanGenisligi = 340;

    private readonly KullaniciServisi _servis = new();

    private readonly LabelControl _lblBaslik = new();
    private readonly LabelControl _lblAciklama = new();
    private readonly TextEdit _txtAd = new();
    private readonly TextEdit _txtSifre = new();
    private readonly TextEdit _txtTekrar = new();
    private readonly CheckEdit _chkGoster = new() { Text = "Şifreyi göster" };
    private readonly LabelControl _lblHata = new();
    private readonly SimpleButton _btnDevam = new();
    private readonly MarqueeProgressBarControl _ilerleme = new();

    private bool _ilkKayit;

    /// <summary>Giriş başarılıysa kullanıcı; pencere kapatıldıysa null.</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Kullanici? GirisYapan { get; private set; }

    public GirisForm()
    {
        Text = "GlutenSiz Takip";
        IconOptions.SvgImage = Tema.Logo();
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(Olcek(800), Olcek(500));

        ArayuzuOlustur();
        Shown += async (_, _) => await HazirlaAsync();
    }

    private void ArayuzuOlustur()
    {
        Controls.Add(new MarkaPaneli { Bounds = new Rectangle(0, 0, Olcek(MarkaGenisligi), ClientSize.Height) });

        _lblBaslik.Appearance.Font = new Font("Segoe UI Semibold", 20f);
        _lblBaslik.Appearance.ForeColor = Tema.KoyuYesil;
        _lblAciklama.Appearance.Font = new Font("Segoe UI", 10f);
        _lblAciklama.Appearance.ForeColor = Color.Gray;
        _lblHata.Appearance.Font = new Font("Segoe UI", 9.5f);
        _lblHata.Appearance.ForeColor = Color.FromArgb(198, 40, 40);

        AlanHazirla(_txtAd, "Kullanıcı adı");
        AlanHazirla(_txtSifre, "Şifre");
        AlanHazirla(_txtTekrar, "Şifre (tekrar)");
        _txtAd.Properties.MaxLength = Kullanici.AdUzunlugu;
        SifreyiGizle(true);
        _chkGoster.CheckedChanged += (_, _) => SifreyiGizle(!_chkGoster.Checked);

        _btnDevam.Appearance.Font = new Font("Segoe UI Semibold", 11f);
        _btnDevam.Appearance.BackColor = Tema.AnaYesil;
        _btnDevam.Appearance.ForeColor = Color.White;
        _btnDevam.Appearance.Options.UseBackColor = true;
        _btnDevam.Appearance.Options.UseForeColor = true;
        _btnDevam.Click += async (_, _) => await DevamEtAsync();
        AcceptButton = _btnDevam;   // Enter tuşu da çalışsın

        foreach (LabelControl etiket in new[] { _lblBaslik, _lblAciklama, _lblHata })
            etiket.AutoSizeMode = LabelAutoSizeMode.None;

        Controls.AddRange([_lblBaslik, _lblAciklama, _txtAd, _txtSifre, _txtTekrar, _chkGoster, _lblHata, _btnDevam, _ilerleme]);
        BeklemeEkrani("Hazırlanıyor", "Veritabanı açılıyor, bu birkaç saniye sürebilir.");
    }

    private static void AlanHazirla(TextEdit alan, string ipucu)
    {
        alan.Properties.AutoHeight = false;
        alan.Properties.Appearance.Font = new Font("Segoe UI", 11f);
        alan.Properties.NullValuePrompt = ipucu;
        alan.Properties.NullValuePromptShowForEmptyValue = true;
        alan.Properties.ShowNullValuePrompt = ShowNullValuePromptOptions.EmptyValue | ShowNullValuePromptOptions.EditorFocused;
        alan.AccessibleName = ipucu;
    }

    private void SifreyiGizle(bool gizle) =>
        _txtSifre.Properties.UseSystemPasswordChar = _txtTekrar.Properties.UseSystemPasswordChar = gizle;

    /// <summary>Veritabanını arka planda açar; pencere bu sırada donmaz.</summary>
    private async Task HazirlaAsync()
    {
        try
        {
            Kullanici? kayitli = await Task.Run(() =>
            {
                VeritabaniServisi.Hazirla();
                return _servis.KayitliKullanici();
            });
            if (!IsDisposed)
                FormuGoster(kayitli);
        }
        catch (Exception ex)
        {
            if (IsDisposed)
                return;
            Mesaj.Hata(ex);
            Close();
        }
    }

    private void FormuGoster(Kullanici? kayitli)
    {
        _ilkKayit = kayitli == null;
        _lblBaslik.Text = _ilkKayit ? "Hoş geldiniz" : $"Merhaba, {kayitli!.Ad}";
        _lblAciklama.Text = _ilkKayit
            ? "Başlamak için bir kullanıcı adı ve şifre belirleyin."
            : "Devam etmek için şifrenizi girin.";
        _btnDevam.Text = _ilkKayit ? "Hesabı oluştur" : "Giriş yap";
        if (!_ilkKayit)
            _txtAd.Text = kayitli!.Ad;

        _ilerleme.Visible = false;
        _txtAd.Visible = _txtSifre.Visible = _chkGoster.Visible = _btnDevam.Visible = _lblHata.Visible = true;
        _txtTekrar.Visible = _ilkKayit;

        // Alanlar yukarıdan aşağıya dizilir; tekrar alanı yalnızca kayıtta yer kaplar.
        int y = _ilkKayit ? 80 : 105;
        y = Yerlestir(_lblBaslik, y, 40, 2);
        y = Yerlestir(_lblAciklama, y, 24, 24);
        y = Yerlestir(_txtAd, y, 42, 12);
        y = Yerlestir(_txtSifre, y, 42, 12);
        if (_ilkKayit)
            y = Yerlestir(_txtTekrar, y, 42, 12);
        y = Yerlestir(_chkGoster, y, 24, 8);
        y = Yerlestir(_lblHata, y, 24, 6);
        Yerlestir(_btnDevam, y, 44, 0);

        (_ilkKayit ? _txtAd : _txtSifre).Focus();
    }

    private void BeklemeEkrani(string baslik, string aciklama)
    {
        _lblBaslik.Text = baslik;
        _lblAciklama.Text = aciklama;
        _txtAd.Visible = _txtSifre.Visible = _txtTekrar.Visible = false;
        _chkGoster.Visible = _btnDevam.Visible = _lblHata.Visible = false;
        _ilerleme.Visible = true;

        int y = Yerlestir(_lblBaslik, 185, 40, 2);
        y = Yerlestir(_lblAciklama, y, 24, 22);
        Yerlestir(_ilerleme, y, 8, 0);
    }

    /// <summary>Kontrolü sağ yarıda ortalar ve bir sonraki kontrolün üst konumunu döner.</summary>
    private int Yerlestir(Control kontrol, int ust, int yukseklik, int bosluk)
    {
        int sagGenislik = ClientSize.Width - Olcek(MarkaGenisligi);
        int sol = Olcek(MarkaGenisligi) + (sagGenislik - Olcek(AlanGenisligi)) / 2;
        kontrol.Bounds = new Rectangle(sol, Olcek(ust), Olcek(AlanGenisligi), Olcek(yukseklik));
        return ust + yukseklik + bosluk;
    }

    private async Task DevamEtAsync()
    {
        _lblHata.Text = string.Empty;
        _btnDevam.Enabled = false;
        (string ad, string sifre, string tekrar) = (_txtAd.Text, _txtSifre.Text, _txtTekrar.Text);
        try
        {
            // Şifre özeti bilerek yavaş hesaplanır; pencere donmasın diye arka planda yapılır.
            (Kullanici? kullanici, string? hata) = await Task.Run(() => KullaniciyiAl(ad, sifre, tekrar));
            if (kullanici != null)
            {
                GirisYapan = kullanici;
                DialogResult = DialogResult.OK;
                return;
            }
            _lblHata.Text = hata;
            _txtSifre.Focus();
            _txtSifre.SelectAll();
        }
        catch (Exception ex)
        {
            Mesaj.Hata(ex);
        }
        finally
        {
            _btnDevam.Enabled = true;
        }
    }

    /// <summary>
    /// Kayıt veya giriş yapar. Giriş hatası (kısa şifre, yanlış şifre...) burada yakalanıp metne çevrilir;
    /// arka plan görevinin dışına hata olarak taşmaz.
    /// </summary>
    private (Kullanici? Kullanici, string? Hata) KullaniciyiAl(string ad, string sifre, string tekrar)
    {
        try
        {
            return (_ilkKayit ? _servis.KayitOl(ad, sifre, tekrar) : _servis.GirisYap(ad, sifre), null);
        }
        catch (DogrulamaHatasi ex)
        {
            return (null, ex.Message);
        }
    }

    private int Olcek(int piksel) => LogicalToDeviceUnits(piksel);
}
