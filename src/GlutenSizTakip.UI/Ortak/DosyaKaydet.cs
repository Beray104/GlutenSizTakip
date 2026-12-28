using System.Diagnostics;
using System.IO;

namespace GlutenSizTakip.UI.Ortak;

/// <summary>
/// "Nereye kaydedilsin → yaz → açılsın mı?" akışı. Sağlık raporu, çölyak kartı ve Excel aktarımı aynı kodu kullanır;
/// dosyanın nasıl yazılacağını çağıran ekran verir.
/// </summary>
public static class DosyaKaydet
{
    public static void Pdf(IWin32Window? sahip, string baslik, string dosyaAdi, Action<string> yaz) =>
        Kaydet(sahip, baslik, "PDF dosyası (*.pdf)|*.pdf", dosyaAdi + ".pdf", yaz);

    public static void Excel(IWin32Window? sahip, string baslik, string dosyaAdi, Action<string> yaz) =>
        Kaydet(sahip, baslik, "Excel dosyası (*.xlsx)|*.xlsx", dosyaAdi + ".xlsx", yaz);

    public static void Resim(IWin32Window? sahip, string baslik, string dosyaAdi, Action<string> yaz) =>
        Kaydet(sahip, baslik, "Resim dosyası (*.png)|*.png", dosyaAdi + ".png", yaz);

    private static void Kaydet(IWin32Window? sahip, string baslik, string filtre, string dosyaAdi, Action<string> yaz)
    {
        using var pencere = new SaveFileDialog
        {
            Title = baslik,
            Filter = filtre,
            FileName = dosyaAdi,
            InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments)
        };
        if (pencere.ShowDialog(sahip) != DialogResult.OK)
            return;

        try
        {
            yaz(pencere.FileName);
            if (Mesaj.Onay($"Dosya kaydedildi:\n{pencere.FileName}\n\nŞimdi açılsın mı?"))
                Process.Start(new ProcessStartInfo(pencere.FileName) { UseShellExecute = true });
        }
        catch (IOException)
        {
            Mesaj.Uyari("Dosya yazılamadı. Aynı adlı dosya başka bir programda açıksa kapatıp yeniden deneyin.");
        }
        catch (Exception ex)
        {
            Mesaj.Hata(ex);
        }
    }
}
