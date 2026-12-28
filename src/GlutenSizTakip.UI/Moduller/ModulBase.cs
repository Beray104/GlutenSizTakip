using System.ComponentModel;
using DevExpress.XtraEditors;

namespace GlutenSizTakip.UI.Moduller;

/// <summary>
/// Ana pencerede gösterilen her ekranın (Öğün Günlüğü, Semptomlar, Tahliller...) atası.
/// Ana pencere modülün hangisi olduğunu bilmeden Baslik ve Yenile() ile çalışır.
/// </summary>
[DesignerCategory("Code")]
public abstract class ModulBase : XtraUserControl
{
    protected ModulBase()
    {
        Dock = DockStyle.Fill;
        Padding = new Padding(8);
    }

    /// <summary>Pencere başlığında ve menüde görünen ad.</summary>
    public abstract string Baslik { get; }

    /// <summary>Başlık şeridinde ekran adının altında görünen kısa açıklama; her ekran kendininkini yazar.</summary>
    public virtual string Aciklama => string.Empty;

    /// <summary>Ekrandaki verileri veritabanından yeniden yükler.</summary>
    public abstract void Yenile();

    /// <summary>
    /// Modülde bir kayıt eklendiğinde, değiştiğinde veya silindiğinde tetiklenir.
    /// Ana pencere bunu dinleyerek alt bilgi çubuğunu (ör. kazasız gün serisi) günceller.
    /// </summary>
    public event EventHandler? VeriDegisti;

    protected void VeriDegistiBildir() => VeriDegisti?.Invoke(this, EventArgs.Empty);

    /// <summary>
    /// Modül başka bir ekranın açılmasını istediğinde tetiklenir (ör. ana sayfadaki kutucuğa tıklanınca).
    /// Modül ana pencereyi tanımaz; sadece isteğini bildirir, ana pencere ekranı açar.
    /// </summary>
    public event EventHandler<ModulBase>? BaskaModulIstendi;

    protected void BaskaModulAc(ModulBase modul) => BaskaModulIstendi?.Invoke(this, modul);
}

/// <summary>
/// Ekle / Düzenle / Sil işlemlerini destekleyen modüller bu arayüzü uygular.
/// Ana penceredeki Yeni / Düzenle / Sil düğmeleri, açık modül bu arayüzü uyguluyorsa görünür.
/// </summary>
public interface ICrudModul
{
    void YeniKayit();
    void SeciliyiDuzenle();
    void SeciliyiSil();
}

/// <summary>Tablosu Excel'e aktarılabilen ekranlar bu arayüzü uygular; ana pencere "Excel" düğmesini buna göre gösterir.</summary>
public interface IExcelAktarim
{
    DevExpress.XtraGrid.Views.Grid.GridView ExcelTablosu { get; }
}

/// <summary>
/// Kayıtları tabloda listeleyen ve birden fazlasını birlikte silebilen ekranlar bu arayüzü uygular.
/// Ana pencere hangi tür kaydın silindiğini bilmez; tabloyu seçim moduna alır, işaretlenenleri ekrana geri verir.
/// </summary>
public interface ITopluSilme
{
    DevExpress.XtraGrid.Views.Grid.GridView SilmeTablosu { get; }

    /// <summary>Onay sorusunda gösterilen ek uyarı (ör. "yorumları da silinir"); yoksa boş.</summary>
    string SilmeUyarisi { get; }

    /// <summary>Tablodaki satırın onay sorusunda görünen adı.</summary>
    string KayitAdi(object satir);

    void KaydiSil(object satir);
}
