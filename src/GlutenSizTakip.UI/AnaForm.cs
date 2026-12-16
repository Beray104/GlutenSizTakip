using System.ComponentModel;
using DevExpress.XtraBars;
using DevExpress.XtraBars.Ribbon;
using DevExpress.XtraEditors;
using GlutenSizTakip.Business.Servisler;
using GlutenSizTakip.UI.Moduller;
using GlutenSizTakip.UI.Ortak;

namespace GlutenSizTakip.UI;

/// <summary>
/// Uygulamanın ana penceresi: üstte Ribbon menü, ortada açık modül, altta durum çubuğu.
/// Modüller (Öğün Günlüğü, Semptomlar...) ortadaki panele yüklenir.
/// </summary>
[DesignerCategory("Code")]
public class AnaForm : RibbonForm
{
    private readonly RibbonControl _ribbon = new();
    private readonly RibbonStatusBar _durumCubugu = new();
    private readonly PanelControl _modulPaneli = new();

    private BarButtonItem _btnYeni = null!;
    private BarButtonItem _btnDuzenle = null!;
    private BarButtonItem _btnSil = null!;
    private BarStaticItem _lblKazasizSeri = null!;

    private readonly OgunServisi _ogunServisi = new();
    private ModulBase? _aktifModul;

    public AnaForm()
    {
        ArayuzuOlustur();
        Load += (_, _) => ModulAc(new DashboardModul());
    }

    private void ArayuzuOlustur()
    {
        Text = "GlutenSiz Takip";
        Size = new Size(1200, 760);
        MinimumSize = new Size(900, 600);
        StartPosition = FormStartPosition.CenterScreen;

        // --- Ribbon: Ana Sayfa sekmesi ---
        _ribbon.ShowApplicationButton = DevExpress.Utils.DefaultBoolean.False;
        _ribbon.ToolbarLocation = RibbonQuickAccessToolbarLocation.Hidden;
        var sayfa = new RibbonPage("Ana Sayfa");
        _ribbon.Pages.Add(sayfa);

        // Modüller grubu: her düğme bir ekran açar.
        var grpModuller = new RibbonPageGroup("Modüller") { AllowTextClipping = false };
        grpModuller.ItemLinks.Add(Dugme("Ana Sayfa", Ikonlar.AnaSayfa, () => ModulAc(new DashboardModul()), buyuk: true));
        grpModuller.ItemLinks.Add(Dugme("Ürün Kontrol", Ikonlar.Barkod, () => ModulAc(new UrunKontrolModul()), buyuk: true));
        grpModuller.ItemLinks.Add(Dugme("Öğün Günlüğü", Ikonlar.Ogun, () => ModulAc(new OgunGunluguModul()), buyuk: true));
        grpModuller.ItemLinks.Add(Dugme("Semptomlar", Ikonlar.Semptom, () => ModulAc(new SemptomTakibiModul()), buyuk: true));
        grpModuller.ItemLinks.Add(Dugme("Tahliller", Ikonlar.Tahlil, () => ModulAc(new TahlilTakibiModul()), buyuk: true));
        grpModuller.ItemLinks.Add(Dugme("Takviyeler", Ikonlar.Takviye, () => ModulAc(new TakviyeModul()), buyuk: true));
        grpModuller.ItemLinks.Add(Dugme("Takvim", Ikonlar.Takvim, () => ModulAc(new TakvimModul()), buyuk: true));
        grpModuller.ItemLinks.Add(Dugme("Restoranlar", Ikonlar.Restoran, () => ModulAc(new RestoranModul()), buyuk: true));
        grpModuller.ItemLinks.Add(Dugme("Makaleler", Ikonlar.Makale, () => ModulAc(new MakaleModul()), buyuk: true));
        sayfa.Groups.Add(grpModuller);

        // Yapay zekâ grubu
        var grpYapayZeka = new RibbonPageGroup("Yapay Zekâ") { AllowTextClipping = false };
        grpYapayZeka.ItemLinks.Add(Dugme("Asistan", Ikonlar.Asistan, () => ModulAc(new AsistanModul()), buyuk: true));
        sayfa.Groups.Add(grpYapayZeka);

        var grpRapor = new RibbonPageGroup("Rapor") { AllowTextClipping = false };
        grpRapor.ItemLinks.Add(Dugme("Sağlık Raporu", Ikonlar.Pdf, RaporAc, buyuk: true));
        sayfa.Groups.Add(grpRapor);

        // Demo için örnek veri: ekranları (grafikler, rapor) dolu göstermek için.
        var grpOrnek = new RibbonPageGroup("Örnek Veri") { AllowTextClipping = false };
        grpOrnek.ItemLinks.Add(Dugme("Örnek veri ekle", Ikonlar.Ekle, OrnekVeriEkle));
        grpOrnek.ItemLinks.Add(Dugme("Örnek veriyi sil", Ikonlar.Sil, OrnekVeriSil));
        sayfa.Groups.Add(grpOrnek);

        // Kayıt grubu: açık modüle göre çalışır (ICrudModul).
        var grpKayit = new RibbonPageGroup("Kayıt") { AllowTextClipping = false };
        _btnYeni = Dugme("Yeni", Ikonlar.Ekle, () => (_aktifModul as ICrudModul)?.YeniKayit(), buyuk: true);
        _btnDuzenle = Dugme("Düzenle", Ikonlar.Duzenle, () => (_aktifModul as ICrudModul)?.SeciliyiDuzenle());
        _btnSil = Dugme("Sil", Ikonlar.Sil, () => (_aktifModul as ICrudModul)?.SeciliyiSil());
        grpKayit.ItemLinks.Add(_btnYeni);
        grpKayit.ItemLinks.Add(_btnDuzenle);
        grpKayit.ItemLinks.Add(_btnSil);
        grpKayit.ItemLinks.Add(Dugme("Yenile", Ikonlar.Yenile, () => _aktifModul?.Yenile()), beginGroup: true);
        sayfa.Groups.Add(grpKayit);

        // Görünüm grubu: DevExpress tema seçici (açık/koyu tema vb.).
        var grpGorunum = new RibbonPageGroup("Görünüm");
        var temaSecici = new SkinDropDownButtonItem();
        _ribbon.Items.Add(temaSecici);
        grpGorunum.ItemLinks.Add(temaSecici);
        sayfa.Groups.Add(grpGorunum);

        // --- Durum çubuğu ---
        _lblKazasizSeri = new BarStaticItem();
        _ribbon.Items.Add(_lblKazasizSeri);
        _durumCubugu.Ribbon = _ribbon;
        _durumCubugu.ItemLinks.Add(_lblKazasizSeri);

        // --- Modül paneli ---
        _modulPaneli.Dock = DockStyle.Fill;
        _modulPaneli.BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder;

        // Sıra önemli: önce doldurulan panel, sonra üst ve alt çubuklar eklenir.
        Controls.Add(_modulPaneli);
        Controls.Add(_durumCubugu);
        Controls.Add(_ribbon);
        Ribbon = _ribbon;
        StatusBar = _durumCubugu;
    }

    /// <summary>Ribbon'a eklenecek bir düğme oluşturur.</summary>
    private BarButtonItem Dugme(string metin, string svgResim, Action tiklaninca, bool buyuk = false)
    {
        var dugme = new BarButtonItem(_ribbon.Manager, metin)
        {
            RibbonStyle = buyuk ? RibbonItemStyles.Large : RibbonItemStyles.SmallWithText
        };
        dugme.ImageOptions.SvgImage = Ikonlar.Getir(svgResim);
        dugme.ItemClick += (_, _) =>
        {
            try { tiklaninca(); }
            catch (Exception ex) { Mesaj.Hata(ex); }
        };
        return dugme;
    }

    /// <summary>Verilen modülü ortadaki panele yükler, eskisini kapatır.</summary>
    private void ModulAc(ModulBase modul)
    {
        try
        {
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
            bool crud = modul is ICrudModul;
            _btnYeni.Enabled = _btnDuzenle.Enabled = _btnSil.Enabled = crud;

            modul.Yenile();
            DurumCubugunuGuncelle();
        }
        catch (Exception ex)
        {
            Mesaj.Hata(ex);
        }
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
            int seri = _ogunServisi.KazasizGunSerisi();
            _lblKazasizSeri.Caption = $"🌾 Kazasız gün serisi: {seri} gün";
        }
        catch
        {
            _lblKazasizSeri.Caption = "Kazasız gün serisi hesaplanamadı";
        }
    }
}
