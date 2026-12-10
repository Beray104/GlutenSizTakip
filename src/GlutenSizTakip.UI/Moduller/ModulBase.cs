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
/// Ana penceredeki Ribbon düğmeleri, açık modül bu arayüzü uyguluyorsa aktif olur.
/// </summary>
public interface ICrudModul
{
    void YeniKayit();
    void SeciliyiDuzenle();
    void SeciliyiSil();
}
