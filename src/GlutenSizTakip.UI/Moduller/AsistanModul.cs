using DevExpress.LookAndFeel;
using DevExpress.XtraEditors;
using GlutenSizTakip.Business.Servisler;
using GlutenSizTakip.Entities.Concrete;
using GlutenSizTakip.Entities.Enums;
using GlutenSizTakip.UI.Ortak;

namespace GlutenSizTakip.UI.Moduller;

/// <summary>
/// Yapay zekâ asistanı ekranı: mesajlaşma uygulaması gibi balonlu sohbet.
/// Cevap beklenirken ekran donmaz (async); sohbet geçmişi veritabanında saklanır.
/// </summary>
public class AsistanModul : ModulBase
{
    private static readonly string[] HazirSorular =
    {
        "Son 7 günümü yorumla",
        "Semptomlarım hangi öğünlerle ilişkili olabilir?",
        "Tahlil sonuçlarımı açıkla",
        "Glutensiz bir akşam yemeği öner"
    };

    private readonly AsistanServisi _servis = new();

    private readonly FlowLayoutPanel _akis = new()
    {
        Dock = DockStyle.Fill,
        FlowDirection = FlowDirection.TopDown,
        WrapContents = false,
        AutoScroll = true,
        Padding = new Padding(8)
    };
    private readonly MemoEdit _txtSoru = new();
    private readonly SimpleButton _btnGonder = new() { Text = "Gönder", Dock = DockStyle.Right, Width = 100 };
    private readonly List<SimpleButton> _hazirSoruDugmeleri = new();
    private bool _bekleniyor;

    public override string Baslik => "Asistan";

    public override string Aciklama => "Kayıtlarınızı bilen yapay zekâ yardımcınız; teşhis koymaz";

    public AsistanModul()
    {
        _akis.Resize += (_, _) => BalonlariYerlestir();

        Controls.Add(_akis);
        Controls.Add(AltPaneliOlustur());
        Controls.Add(UstBilgiOlustur());
    }

    private Control UstBilgiOlustur()
    {
        var panel = new PanelControl { Dock = DockStyle.Top, Height = 40 };

        var bilgi = new LabelControl
        {
            Text = $"Asistan son {AsistanServisi.BaglamGunSayisi} günlük öğün, semptom ve tahlil kayıtlarını görerek cevap verir. " +
                   $"Doktor tavsiyesi yerine geçmez.   (Model: {_servis.ModelAdi})",
            Dock = DockStyle.Fill,
            Padding = new Padding(6, 10, 0, 0)
        };
        bilgi.Appearance.ForeColor = DXSkinColors.ForeColors.DisabledText;

        var btnTemizle = new SimpleButton { Text = "Sohbeti temizle", Dock = DockStyle.Right, Width = 130 };
        btnTemizle.ImageOptions.SvgImage = Ikonlar.Getir(Ikonlar.Sil);
        btnTemizle.ImageOptions.SvgImageSize = new Size(16, 16);
        btnTemizle.Click += (_, _) => SohbetiTemizle();

        panel.Controls.Add(bilgi);
        panel.Controls.Add(btnTemizle);
        return panel;
    }

    private Control AltPaneliOlustur()
    {
        var panel = new PanelControl { Dock = DockStyle.Bottom, Height = 118, Padding = new Padding(6) };

        // Hazır soru düğmeleri
        var hazirlar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 36, WrapContents = false };
        foreach (string soru in HazirSorular)
        {
            var dugme = new SimpleButton { Text = soru, AutoSize = true, Margin = new Padding(0, 2, 6, 2) };
            dugme.Click += (_, _) => Gonder(soru);
            _hazirSoruDugmeleri.Add(dugme);
            hazirlar.Controls.Add(dugme);
        }

        // Yazı kutusu + Gönder. Enter gönderir, Shift+Enter yeni satır açar.
        _txtSoru.Dock = DockStyle.Fill;
        _txtSoru.Properties.MaxLength = 2000;
        _txtSoru.Properties.NullValuePrompt = "Sorunuzu yazın (Enter: gönder, Shift+Enter: yeni satır)";
        _txtSoru.Properties.ScrollBars = ScrollBars.Vertical;
        _txtSoru.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter && !e.Shift)
            {
                e.SuppressKeyPress = true;
                Gonder(_txtSoru.Text);
            }
        };

        _btnGonder.ImageOptions.SvgImage = Ikonlar.Getir(Ikonlar.Gonder);
        _btnGonder.ImageOptions.SvgImageSize = new Size(16, 16);
        _btnGonder.Click += (_, _) => Gonder(_txtSoru.Text);

        var yaziSatiri = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, 4, 0, 0) };
        yaziSatiri.Controls.Add(_txtSoru);
        yaziSatiri.Controls.Add(new Panel { Dock = DockStyle.Right, Width = 6 });   // kutu ile düğme arası boşluk
        yaziSatiri.Controls.Add(_btnGonder);

        panel.Controls.Add(yaziSatiri);
        panel.Controls.Add(hazirlar);
        return panel;
    }

    public override void Yenile()
    {
        try
        {
            _akis.SuspendLayout();
            foreach (Control c in _akis.Controls.Cast<Control>().ToList())
                c.Dispose();
            _akis.Controls.Clear();

            if (!_servis.Hazir)
            {
                BalonEkle("Yapay zekâ asistanı için Gemini API anahtarı gerekli. " +
                          "appsettings.local.json dosyasına \"GeminiApiAnahtari\" ekleyip uygulamayı yeniden başlatın.",
                          kullanicidan: false, soluk: true);
                GirisiEtkinlestir(false);
                return;
            }

            List<SohbetMesaji> gecmis = _servis.Gecmis();
            if (gecmis.Count == 0)
                BalonEkle("Merhaba! Ben GlutenSiz Takip asistanıyım. Glutensiz beslenme, etiket okuma ya da " +
                          "kendi öğün, semptom ve tahlil kayıtların hakkında sorabilirsin. " +
                          "Aşağıdaki hazır sorulardan birini de seçebilirsin.",
                          kullanicidan: false, soluk: true);
            foreach (SohbetMesaji m in gecmis)
                BalonEkle(m.Icerik, m.Rol == SohbetRolu.Kullanici, m.Tarih);
        }
        catch (Exception ex)
        {
            Mesaj.Hata(ex);
        }
        finally
        {
            _akis.ResumeLayout();
            EnAltaKaydir();
        }
    }

    /// <summary>Soruyu gönderir; cevap gelene kadar "yazıyor..." balonu gösterir.</summary>
    private async void Gonder(string soru)
    {
        soru = soru.Trim();
        if (_bekleniyor || soru.Length == 0)
            return;

        _bekleniyor = true;
        GirisiEtkinlestir(false);
        _txtSoru.Text = "";

        MesajBalonu soruBalonu = BalonEkle(soru, kullanicidan: true, DateTime.Now);
        MesajBalonu yaziyor = BalonEkle("Asistan yazıyor...", kullanicidan: false, soluk: true);
        EnAltaKaydir();

        try
        {
            SohbetMesaji cevap = await _servis.SoruSorAsync(soru);
            BalonuKaldir(yaziyor);
            BalonEkle(cevap.Icerik, kullanicidan: false, cevap.Tarih);
        }
        catch (Exception ex)
        {
            // Soru kaydedilmedi: balonu kaldır, metni kutuya geri koy ki kullanıcı tekrar deneyebilsin.
            BalonuKaldir(yaziyor);
            BalonuKaldir(soruBalonu);
            _txtSoru.Text = soru;
            Mesaj.Hata(ex);
        }
        finally
        {
            _bekleniyor = false;
            GirisiEtkinlestir(true);
            EnAltaKaydir();
            _txtSoru.Focus();
        }
    }

    private void SohbetiTemizle()
    {
        if (_bekleniyor || !Mesaj.Onay("Tüm sohbet geçmişi silinsin mi?"))
            return;
        try
        {
            _servis.GecmisiTemizle();
            Yenile();
        }
        catch (Exception ex)
        {
            Mesaj.Hata(ex);
        }
    }

    private MesajBalonu BalonEkle(string metin, bool kullanicidan, DateTime? zaman = null, bool soluk = false)
    {
        var balon = new MesajBalonu(metin, kullanicidan, zaman, soluk);
        balon.Yerlestir(SatirGenisligi());
        _akis.Controls.Add(balon);
        return balon;
    }

    private void BalonuKaldir(MesajBalonu balon)
    {
        _akis.Controls.Remove(balon);
        balon.Dispose();
    }

    /// <summary>Kaydırma çubuğuna yer bırakarak bir balon satırının genişliği.</summary>
    private int SatirGenisligi() =>
        Math.Max(300, _akis.ClientSize.Width - _akis.Padding.Horizontal - SystemInformation.VerticalScrollBarWidth - 4);

    private void BalonlariYerlestir()
    {
        int genislik = SatirGenisligi();
        _akis.SuspendLayout();
        foreach (MesajBalonu balon in _akis.Controls.OfType<MesajBalonu>())
            balon.Yerlestir(genislik);
        _akis.ResumeLayout();
    }

    private void EnAltaKaydir()
    {
        if (_akis.Controls.Count > 0)
            _akis.ScrollControlIntoView(_akis.Controls[^1]);
    }

    private void GirisiEtkinlestir(bool etkin)
    {
        _txtSoru.Enabled = _btnGonder.Enabled = etkin;
        foreach (SimpleButton d in _hazirSoruDugmeleri)
            d.Enabled = etkin;
    }
}
