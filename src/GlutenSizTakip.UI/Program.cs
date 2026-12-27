using System.Globalization;
using GlutenSizTakip.UI.Formlar;
using GlutenSizTakip.UI.Ortak;

namespace GlutenSizTakip.UI;

internal static class Program
{
    /// <summary>Uygulamanın başlangıç noktası.</summary>
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();

        // Tarih ve sayılar Türkçe biçimde görünsün (05.12.2026, 12,5 gibi).
        var turkce = new CultureInfo("tr-TR");
        CultureInfo.DefaultThreadCurrentCulture = turkce;
        CultureInfo.DefaultThreadCurrentUICulture = turkce;
        Thread.CurrentThread.CurrentCulture = turkce;
        Thread.CurrentThread.CurrentUICulture = turkce;
        DevExpress.XtraGrid.Localization.GridLocalizer.Active = new TurkceGridYazilari();
        Tema.Uygula();   // yeşil vurgu ve zemin rengi

        // Beklenmeyen bir hata uygulamayı kapatmasın, kullanıcıya mesaj olarak gösterilsin.
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, e) => Mesaj.Hata(e.Exception);

        // Giriş penceresi veritabanını da hazırlar; giriş yapılmadan ana pencere açılmaz.
        using (var giris = new GirisForm())
        {
            if (giris.ShowDialog() != DialogResult.OK)
                return;
            Oturum.Kullanici = giris.GirisYapan;
        }

        Application.Run(new AnaForm());
    }
}
