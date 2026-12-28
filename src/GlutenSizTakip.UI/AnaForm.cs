using System.ComponentModel;
using DevExpress.XtraBars;
using DevExpress.XtraBars.FluentDesignSystem;
using DevExpress.XtraBars.Navigation;
using DevExpress.XtraEditors;
using GlutenSizTakip.Business.Servisler;
using GlutenSizTakip.UI.Moduller;
using GlutenSizTakip.UI.Ortak;

namespace GlutenSizTakip.UI;

/// <summary>
/// Uygulamanın ana penceresi: solda gruplu yan menü, üstte başlık çubuğu,
/// ortada açık modül ve başlık şeridi, altta oturum bilgisi. Modüller (Öğün Günlüğü, Semptomlar...) ortadaki panele yüklenir.
/// </summary>
[DesignerCategory("Code")]
public class AnaForm : FluentDesignForm
{
    private readonly FluentDesignFormControl _baslikCubugu = new();
    private readonly AccordionControl _menu = new();
    private readonly FluentDesignFormContainer _icerik = new();
    private readonly PanelControl _modulPaneli = new();
    private readonly EkranBasligi _ekranBasligi = new();
    private readonly Panel _baslikAlani = new();

    private SimpleButton[] _kayitDugmeleri = [];   // Yeni, Sil, Düzenle
    private SimpleButton _btnExcel = null!;
    private SimpleButton _btnSecilenleriSil = null!;
    private SimpleButton _btnVazgec = null!;
    private SecimModu? _secim;   // silinecek kayıtlar işaretlenirken dolu
    private readonly LabelControl _lblDurum = new();
    private readonly DashboardServisi _ozetServisi = new();

    /// <summary>Menüde ilgilenilmesi gereken kayıt sayısı gösterilen satırlar (ör. Tahliller → 2 referans dışı).</summary>
    private readonly Dictionary<Type, int> _uyariSayilari = new();

    /// <summary>Hangi modül türü menüdeki hangi satıra karşılık geliyor (açık ekranı menüde işaretlemek için).</summary>
    private readonly Dictionary<Type, AccordionControlElement> _menuSatirlari = new();

    private ModulBase? _aktifModul;
    private TakviyeHatirlatici? _hatirlatici;

    public AnaForm()
    {
        ArayuzuOlustur();
        Load += (_, _) => ModulAc(new DashboardModul());
        Shown += (_, _) => HatirlaticiyiBaslat();
        FormClosed += (_, _) => _hatirlatici?.Dispose();
    }

    /// <summary>Takviye saati gelince Windows bildirimi çıkar; bildirime tıklanınca Takviyeler ekranı öne gelir.</summary>
    private void HatirlaticiyiBaslat()
    {
        _hatirlatici = new TakviyeHatirlatici();
        _hatirlatici.Tiklandi += (_, _) =>
        {
            if (WindowState == FormWindowState.Minimized)
                WindowState = FormWindowState.Maximized;
            Activate();
            if (CanFocus)   // kayıt penceresi açıkken ekran değiştirilmez
                ModulAc(new TakviyeModul());
        };
        _hatirlatici.Baslat();
    }

    private void ArayuzuOlustur()
    {
        ((ISupportInitialize)_baslikCubugu).BeginInit();
        ((ISupportInitialize)_menu).BeginInit();
        SuspendLayout();

        Text = "GlutenSiz Takip";
        Size = new Size(1280, 800);
        MinimumSize = new Size(1180, 740);
        StartPosition = FormStartPosition.CenterScreen;
        WindowState = FormWindowState.Maximized;
        IconOptions.SvgImage = Tema.Logo();   // sol üst köşe ve görev çubuğu   // menü ve grafikler için ekranın tamamı kullanılsın

        YanMenuyuOlustur();
        BaslikCubugunuOlustur();

        // --- Orta alan: başlık şeridi, açık modül ve altında oturum bilgisi ---
        _modulPaneli.Dock = DockStyle.Fill;
        _modulPaneli.BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder;
        _lblDurum.Dock = DockStyle.Bottom;
        _lblDurum.AutoSizeMode = LabelAutoSizeMode.None;
        _lblDurum.Height = 28;
        _lblDurum.Padding = new Padding(16, 0, 0, 0);
        _lblDurum.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;
        EkranBasliginiHazirla();
        _icerik.Dock = DockStyle.Fill;
        _icerik.Controls.Add(_modulPaneli);
        _icerik.Controls.Add(_baslikAlani);
        _icerik.Controls.Add(_lblDurum);

        // Sıra önemli: önce doldurulan alan, sonra yan menü ve başlık çubuğu eklenir.
        Controls.Add(_icerik);
        Controls.Add(_menu);
        Controls.Add(_baslikCubugu);
        FluentDesignFormControl = _baslikCubugu;
        NavigationControl = _menu;

        ((ISupportInitialize)_menu).EndInit();
        ((ISupportInitialize)_baslikCubugu).EndInit();
        ResumeLayout(false);
    }

    /// <summary>Soldaki gruplu menü. Hamburger düğmesiyle daraltılınca sadece ikonlar kalır.</summary>
    private void YanMenuyuOlustur()
    {
        _menu.Dock = DockStyle.Left;
        _menu.ViewType = AccordionControlViewType.HamburgerMenu;
        _menu.Width = 290;
        _menu.ExpandElementMode = ExpandElementMode.Multiple;
        _menu.AllowItemSelection = true;   // açık ekran menüde vurgulu görünsün
        Tema.MenuyuBoya(_menu);
        _menu.CustomDrawElement += Menu_UyariSayisiCiz;
        _menu.ElementClick += (_, e) =>
        {
            if (e.Element.Tag is Action islem)
            {
                try { islem(); }
                catch (Exception ex) { Mesaj.Hata(ex); }
            }
            // İşlem satırı (rapor, örnek veri) ekran açmaz; vurgu açık ekranın satırına döner.
            if (!_menuSatirlari.ContainsValue(e.Element))
                BeginInvoke(AcikEkraniVurgula);
        };

        _menu.Elements.Add(LogoSatiri());
        _menu.Elements.Add(Grup("Günlük takip",
            ModulSatiri<DashboardModul>("Ana Sayfa", Ikonlar.AnaSayfa),
            ModulSatiri<UrunKontrolModul>("Ürün Kontrol", Ikonlar.Barkod),
            ModulSatiri<OgunGunluguModul>("Öğün Günlüğü", Ikonlar.Ogun),
            ModulSatiri<SemptomTakibiModul>("Semptomlar", Ikonlar.Semptom),
            ModulSatiri<SupheliYiyecekModul>("Yiyecek Analizi", Ikonlar.Analiz)));
        _menu.Elements.Add(Grup("Sağlık",
            ModulSatiri<TahlilTakibiModul>("Tahliller", Ikonlar.Tahlil),
            ModulSatiri<TakviyeModul>("Takviyeler", Ikonlar.Takviye),
            ModulSatiri<TakvimModul>("Takvim", Ikonlar.Takvim)));
        _menu.Elements.Add(Grup("Dışarıda ve bilgi",
            ModulSatiri<RestoranModul>("Restoranlar", Ikonlar.Restoran),
            ModulSatiri<ColyakKartiModul>("Çölyak Kartı", Ikonlar.Kart),
            ModulSatiri<MakaleModul>("Makaleler", Ikonlar.Makale)));
        _menu.Elements.Add(Grup("Yapay zekâ ve rapor",
            ModulSatiri<AsistanModul>("Asistan", Ikonlar.Asistan),
            IslemSatiri("Sağlık Raporu (PDF)", Ikonlar.Pdf, RaporAc)));
    }

    /// <summary>Menünün en üstünde büyük logo ve uygulama adı; tıklanınca ana sayfa açılır. Menü daralınca sadece logo kalır.</summary>
    private AccordionControlElement LogoSatiri()
    {
        Action anaSayfa = () => ModulAc(new DashboardModul());
        // Satırın kendi yazısı ve ikonu yok; menü açıkken yerini aşağıdaki büyük başlık kontrolü alır.
        var satir = new AccordionControlElement(ElementStyle.Item)
        {
            Hint = "Ana sayfaya dön",
            Tag = anaSayfa
        };
        satir.ImageOptions.SvgImageSize = new Size(24, 24);
        // Menü daraltılınca başlık kontrolü gizlenir; o zaman satırda küçük logo görünsün.
        _menu.StateChanged += (_, _) =>
            satir.ImageOptions.SvgImage = _menu.OptionsMinimizing.State == AccordionControlState.Minimized ? Tema.Logo() : null;

        // Menü açıkken satırın yerine büyük logo ve uygulama adı gösterilir.
        // Ayrı bir kontrol olduğu için boyutu diğer satırların hizasını etkilemez.
        var baslik = new LabelControl
        {
            Text = "GlutenSiz Takip",
            AutoSizeMode = LabelAutoSizeMode.None,
            Height = 76,
            Width = 255,   // menü genişliğine yakın: başlık satırın tamamını kaplasın
            Cursor = Cursors.Hand,
            ImageAlignToText = ImageAlignToText.LeftCenter,
            Padding = new Padding(0),
            Appearance =
            {
                Font = new Font(DevExpress.Utils.AppearanceObject.DefaultFont.FontFamily, 12.5f, FontStyle.Bold),
                ForeColor = Tema.AnaYesil,
                BackColor = Color.Transparent
            }
        };
        baslik.ImageOptions.SvgImage = Tema.Logo();
        baslik.ImageOptions.SvgImageSize = new Size(52, 52);
        baslik.IndentBetweenImageAndText = 10;
        baslik.Click += (_, _) => anaSayfa();
        satir.HeaderControl = baslik;
        return satir;
    }

    private static AccordionControlElement Grup(string baslik, params AccordionControlElement[] satirlar)
    {
        var grup = new AccordionControlElement(ElementStyle.Group) { Text = baslik, Expanded = true };
        grup.Elements.AddRange(satirlar);
        return grup;
    }

    /// <summary>Tıklanınca T türündeki ekranı açan menü satırı.</summary>
    private AccordionControlElement ModulSatiri<T>(string metin, string svgResim) where T : ModulBase, new()
    {
        var satir = IslemSatiri(metin, svgResim, () => ModulAc(new T()));
        _menuSatirlari[typeof(T)] = satir;
        return satir;
    }

    /// <summary>Tıklanınca bir işlem yapan menü satırı (ör. rapor penceresi, örnek veri).</summary>
    private static AccordionControlElement IslemSatiri(string metin, string svgResim, Action tiklaninca)
    {
        var satir = new AccordionControlElement(ElementStyle.Item) { Text = metin, Tag = tiklaninca };
        satir.ImageOptions.SvgImage = Ikonlar.Getir(svgResim);
        satir.ImageOptions.SvgImageSize = new Size(20, 20);
        return satir;
    }

    /// <summary>Başlık çubuğu: örnek veri menüsü, yenileme düğmesi.</summary>
    private void BaslikCubugunuOlustur()
    {
        // Demo araçları ana menüde yer kaplamasın diye başlık çubuğunda açılır menü olarak durur.
        var ornekVeri = new BarSubItem { Caption = "Örnek veri", Alignment = BarItemLinkAlignment.Right, PaintStyle = BarItemPaintStyle.CaptionGlyph };
        ornekVeri.ImageOptions.SvgImage = Ikonlar.Getir(Ikonlar.Makale);
        ornekVeri.ImageOptions.SvgImageSize = new Size(16, 16);
        _baslikCubugu.Items.Add(ornekVeri);
        ornekVeri.AddItem(BaslikDugmesi("Örnek veri ekle", Ikonlar.Ekle, OrnekVeriEkle));
        ornekVeri.AddItem(BaslikDugmesi("Örnek veriyi sil", Ikonlar.Sil, OrnekVeriSil));

        BarButtonItem btnYenile = BaslikDugmesi("Yenile", Ikonlar.Yenile, () => _aktifModul?.Yenile());

        // Sağa hizalı öğeler sağdan sola dizilir: ekranda "Örnek veri  Yenile" görünsün diye ters sırayla eklenir.
        _baslikCubugu.TitleItemLinks.Add(btnYenile);
        _baslikCubugu.TitleItemLinks.Add(ornekVeri);
    }

    /// <summary>Ekranların üstündeki yeşil şerit: açık ekranın adı ve kayıt düğmeleri (sağdan sola eklenir).</summary>
    private void EkranBasliginiHazirla()
    {
        _baslikAlani.Dock = DockStyle.Top;
        _baslikAlani.Height = LogicalToDeviceUnits(92);
        _baslikAlani.Padding = new Padding(LogicalToDeviceUnits(10), LogicalToDeviceUnits(8), LogicalToDeviceUnits(10), LogicalToDeviceUnits(4));
        _baslikAlani.Controls.Add(_ekranBasligi);

        _kayitDugmeleri =
        [
            _ekranBasligi.DugmeEkle("Yeni", Ikonlar.Ekle, true, () => KayitIslemi(m => m.YeniKayit())),
            _ekranBasligi.DugmeEkle("Sil", Ikonlar.Sil, false, SilmeyiBaslat),
            _ekranBasligi.DugmeEkle("Düzenle", Ikonlar.Duzenle, false, () => KayitIslemi(m => m.SeciliyiDuzenle()))
        ];
        _btnExcel = _ekranBasligi.DugmeEkle("Excel", Ikonlar.Excel, false, ExceleAktar);
        _btnSecilenleriSil = _ekranBasligi.DugmeEkle("Seçilenleri sil", Ikonlar.Sil, true, SecilenleriSil);
        _btnSecilenleriSil.Width = LogicalToDeviceUnits(170);
        _btnVazgec = _ekranBasligi.DugmeEkle("Vazgeç", Ikonlar.Geri, false, SecimiBitir);
        _btnSecilenleriSil.Visible = _btnVazgec.Visible = false;
    }

    /// <summary>Sil düğmesi: tablolu ekranlarda kutucuklu seçim modunu açar, takvimde seçili randevuyu siler.</summary>
    private void SilmeyiBaslat()
    {
        if (_aktifModul is not ITopluSilme modul)
        {
            KayitIslemi(m => m.SeciliyiSil());
            return;
        }
        if (modul.SilmeTablosu.DataRowCount == 0)
        {
            Mesaj.Uyari("Listede silinecek kayıt yok.");
            return;
        }

        _secim = new SecimModu(modul.SilmeTablosu);
        _secim.SecimDegisti += (_, _) => SecimSayisiniGoster();
        SecimDugmeleriniGoster(true);
        SecimSayisiniGoster();
        _ekranBasligi.Goster(_aktifModul.Baslik, "Silmek istediğiniz kayıtların kutucuğunu işaretleyin", dugmelerGorunsun: true);
    }

    private void SecimSayisiniGoster()
    {
        int sayi = _secim?.Secilenler.Count ?? 0;
        _btnSecilenleriSil.Text = $"Seçilenleri sil ({sayi})";
        _btnSecilenleriSil.Enabled = sayi > 0;
    }

    private void SecimDugmeleriniGoster(bool secimAcik)
    {
        foreach (SimpleButton dugme in _kayitDugmeleri)
            dugme.Visible = !secimAcik && _aktifModul is ICrudModul;
        _btnExcel.Visible = !secimAcik && _aktifModul is IExcelAktarim;
        _btnSecilenleriSil.Visible = _btnVazgec.Visible = secimAcik;
    }

    /// <summary>Açık ekranın adını ve o ekranın desteklediği düğmeleri başlık şeridinde gösterir.</summary>
    private void SeridiGuncelle(ModulBase modul)
    {
        SecimDugmeleriniGoster(false);
        _ekranBasligi.Goster(modul.Baslik, modul.Aciklama, dugmelerGorunsun: modul is ICrudModul or IExcelAktarim);
    }

    /// <summary>Açık ekrandaki tabloyu göründüğü gibi (filtre ve sıralamasıyla) Excel dosyasına yazar.</summary>
    private void ExceleAktar()
    {
        if (_aktifModul is not IExcelAktarim modul)
            return;
        if (modul.ExcelTablosu.DataRowCount == 0)
        {
            Mesaj.Uyari("Listede aktarılacak kayıt yok.");
            return;
        }
        DosyaKaydet.Excel(this, "Listeyi Excel'e aktar", $"{_aktifModul.Baslik} {DateTime.Today:yyyy-MM-dd}",
            yol => Tablo.ExceleYaz(modul.ExcelTablosu, yol, _aktifModul.Baslik));
    }

    private void SecimiBitir()
    {
        if (_secim == null)
            return;
        _secim.Bitir();
        _secim = null;
        if (_aktifModul != null)
            SeridiGuncelle(_aktifModul);
    }

    /// <summary>İşaretlenen kayıtları onay alıp siler; vazgeçilirse işaretler durur.</summary>
    private void SecilenleriSil()
    {
        if (_aktifModul is not ITopluSilme modul || _secim?.Secilenler is not { Count: > 0 } secilenler)
            return;

        const int gosterilecek = 5;
        string liste = string.Join("\n", secilenler.Take(gosterilecek).Select(s => "• " + modul.KayitAdi(s)));
        if (secilenler.Count > gosterilecek)
            liste += $"\n• ... ve {secilenler.Count - gosterilecek} kayıt daha";
        string uyari = modul.SilmeUyarisi.Length == 0 ? "" : "\n\n" + modul.SilmeUyarisi;
        if (!Mesaj.Onay($"{secilenler.Count} kayıt silinsin mi? Bu işlem geri alınamaz.\n\n{liste}{uyari}"))
            return;

        try
        {
            foreach (object satir in secilenler)
                modul.KaydiSil(satir);
        }
        catch (Exception ex) { Mesaj.Hata(ex); }
        finally
        {
            // Hata olsa bile o ana kadar silinenler listeden düşsün.
            SecimiBitir();
            AktifModuluYenile();
        }
    }

    /// <summary>Açık ekran kayıt işlemlerini destekliyorsa verilen işlemi onda çalıştırır.</summary>
    private void KayitIslemi(Action<ICrudModul> islem)
    {
        try
        {
            if (_aktifModul is ICrudModul modul)
                islem(modul);
        }
        catch (Exception ex) { Mesaj.Hata(ex); }
    }

    /// <summary>Menü satırının sağına, ilgilenilmesi gereken kayıt varsa kırmızı sayı rozeti çizer.</summary>
    private void Menu_UyariSayisiCiz(object sender, CustomDrawElementEventArgs e)
    {
        Type? tur = _menuSatirlari.FirstOrDefault(s => s.Value == e.Element).Key;
        if (tur == null || !_uyariSayilari.TryGetValue(tur, out int sayi) || sayi == 0
            || _menu.OptionsMinimizing.State == AccordionControlState.Minimized)
            return;

        e.DrawHeaderBackground();
        e.DrawImage();
        e.DrawText();
        Rectangle satir = e.ObjectInfo.HeaderBounds;
        int yukseklik = LogicalToDeviceUnits(20), genislik = LogicalToDeviceUnits(28);
        var rozet = new Rectangle(satir.Right - genislik - LogicalToDeviceUnits(14), satir.Y + (satir.Height - yukseklik) / 2, genislik, yukseklik);
        e.Cache.FillRoundedRectangle(Color.FromArgb(211, 47, 47), rozet, new DevExpress.Utils.Drawing.CornerRadius(yukseklik / 2));
        using var font = new Font("Segoe UI Semibold", 8.5f);
        using var ortala = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
        e.Cache.DrawString(sayi.ToString(), font, Brushes.White, rozet, ortala);
        e.Handled = true;
    }

    private BarButtonItem BaslikDugmesi(string metin, string svgResim, Action tiklaninca)
    {
        var dugme = new BarButtonItem
        {
            Caption = metin,
            PaintStyle = BarItemPaintStyle.CaptionGlyph,
            Alignment = BarItemLinkAlignment.Right
        };
        dugme.ImageOptions.SvgImage = Ikonlar.Getir(svgResim);
        dugme.ImageOptions.SvgImageSize = new Size(16, 16);
        dugme.ItemClick += (_, _) =>
        {
            try { tiklaninca(); }
            catch (Exception ex) { Mesaj.Hata(ex); }
        };
        _baslikCubugu.Items.Add(dugme);
        return dugme;
    }

    /// <summary>Verilen modülü ortadaki panele yükler, eskisini kapatır.</summary>
    private void ModulAc(ModulBase modul)
    {
        try
        {
            SecimiBitir();   // yarım kalan seçim yeni ekrana taşınmasın
            _modulPaneli.SuspendLayout();
            if (_aktifModul != null)
            {
                _aktifModul.VeriDegisti -= Modul_VeriDegisti;
                _aktifModul.BaskaModulIstendi -= Modul_BaskaModulIstendi;
                _modulPaneli.Controls.Remove(_aktifModul);
                _aktifModul.Dispose();
            }

            _aktifModul = modul;
            modul.VeriDegisti += Modul_VeriDegisti;
            modul.BaskaModulIstendi += Modul_BaskaModulIstendi;
            _modulPaneli.Controls.Add(modul);
            _modulPaneli.ResumeLayout();

            Text = $"GlutenSiz Takip – {modul.Baslik}";
            SeridiGuncelle(modul);
            _baslikAlani.Visible = modul is not DashboardModul;   // ana sayfanın kendi karşılama alanı var

            AcikEkraniVurgula();   // ana sayfadaki bir kutucukla açıldıysa da doğru satır vurgulansın

            modul.Yenile();
            DurumCubugunuGuncelle();
        }
        catch (Exception ex)
        {
            Mesaj.Hata(ex);
        }
    }

    private void AcikEkraniVurgula()
    {
        if (_aktifModul != null && _menuSatirlari.TryGetValue(_aktifModul.GetType(), out AccordionControlElement? satir))
            _menu.SelectedElement = satir;
    }

    private void Modul_VeriDegisti(object? sender, EventArgs e) => DurumCubugunuGuncelle();

    private void OrnekVeriEkle()
    {
        var servis = new DenemeVerisiServisi();
        if (servis.OrnekVeriVarMi())
        {
            Mesaj.Uyari("Örnek veri zaten eklenmiş. Yeniden eklemek için önce \"Örnek veriyi sil\" düğmesini kullanın.");
            return;
        }
        if (!Mesaj.Onay($"Son {DenemeVerisiServisi.GunSayisi} güne ait örnek öğün, semptom, tahlil, ürün, takviye, randevu ve hayalî restoran kayıtları eklenecek.\n" +
                        $"Kendi kayıtlarınız silinmez; örnek kayıtların notunda \"{DenemeVerisiServisi.Isaret}\" yazar ve " +
                        "istediğiniz zaman \"Örnek veriyi sil\" ile kaldırılabilir.\n\nDevam edilsin mi?"))
            return;

        Cursor = Cursors.WaitCursor;
        DenemeVerisiSonucu sonuc;
        try { sonuc = servis.Ekle(); }
        finally { Cursor = Cursors.Default; }

        AktifModuluYenile();
        Mesaj.Bilgi($"{sonuc.Toplam} örnek kayıt eklendi:\n" +
                    $"• {sonuc.Ogun} öğün\n• {sonuc.Semptom} semptom\n• {sonuc.Tahlil} tahlil\n• {sonuc.Urun} ürün\n• {sonuc.Takviye} takviye (45 günlük alım geçmişiyle)\n• {sonuc.Randevu} randevu\n• {sonuc.Restoran} hayalî restoran (yorumlarıyla)");
    }

    private void OrnekVeriSil()
    {
        if (!Mesaj.Onay($"Notunda \"{DenemeVerisiServisi.Isaret}\" yazan tüm örnek kayıtlar ve örnek ürünler silinecek.\n" +
                        "Kendi girdiğiniz kayıtlara dokunulmaz; ancak örnek takviye ve restoranlara eklediğiniz alım ve yorumlar da silinir.\n\nDevam edilsin mi?"))
            return;

        Cursor = Cursors.WaitCursor;
        int adet;
        try { adet = new DenemeVerisiServisi().Sil(); }
        finally { Cursor = Cursors.Default; }

        AktifModuluYenile();
        Mesaj.Bilgi(adet == 0 ? "Silinecek örnek kayıt bulunamadı." : $"{adet} örnek kayıt silindi.");
    }

    private void AktifModuluYenile()
    {
        _aktifModul?.Yenile();
        DurumCubugunuGuncelle();
    }

    /// <summary>Doktora götürülecek PDF sağlık raporunun penceresini açar.</summary>
    private void RaporAc()
    {
        using var form = new Formlar.RaporForm();
        form.ShowDialog(this);
    }

    /// <summary>
    /// Bir modül (ör. ana sayfa kutucuğu) başka ekran istediğinde onu açar.
    /// BeginInvoke: istek, kapatılacak modülün kendi olayının içinden gelir;
    /// modülü o olay bitmeden kapatmamak için açma işlemi bir sonraki adıma bırakılır.
    /// </summary>
    private void Modul_BaskaModulIstendi(object? sender, ModulBase yeniModul) =>
        BeginInvoke(() => ModulAc(yeniModul));

    private void DurumCubugunuGuncelle()
    {
        try
        {
            DashboardOzeti ozet = _ozetServisi.OzetGetir();
            _lblDurum.Text = $"{Oturum.Kullanici?.Ad}   ·   Giriş: {Oturum.GirisZamani:HH:mm}   ·   Kazasız gün serisi: {ozet.KazasizGunSerisi} gün";

            _uyariSayilari[typeof(TahlilTakibiModul)] = ozet.NormalDisiTahliller.Count;
            _uyariSayilari[typeof(TakviyeModul)] = ozet.AktifTakviyeler.Count(t => t.Gecikti);
            _menu.Invalidate();
        }
        catch
        {
            _lblDurum.Text = "Özet bilgiler hesaplanamadı";
        }
    }
}
