using GlutenSizTakip.DataAccess.Context;
using GlutenSizTakip.DataAccess.Repositories;
using Microsoft.EntityFrameworkCore;

namespace GlutenSizTakip.Business.Servisler;

/// <summary>
/// Uygulama açılırken veritabanını hazırlar: veritabanı yoksa oluşturur,
/// eksik migration varsa uygular. Böylece proje başka bir bilgisayarda
/// ilk kez çalıştırıldığında da elle bir şey yapmak gerekmez.
/// </summary>
public static class VeritabaniServisi
{
    private const int DenemeSayisi = 3;

    public static void Hazirla()
    {
        // LocalDB uykudan uyanırken ilk bağlantı başarısız olabilir; birkaç kez denenir.
        for (int deneme = 1; ; deneme++)
        {
            try
            {
                using var db = new GlutenSizContext();
                db.Database.Migrate();
                return;
            }
            catch (Exception ex) when (deneme < DenemeSayisi)
            {
                System.Diagnostics.Debug.WriteLine($"Veritabanı denemesi {deneme} başarısız: {ex.Message}");
                Thread.Sleep(TimeSpan.FromSeconds(2));
            }
            catch (Exception ex)
            {
                throw new VeriErisimHatasi(
                    "Veritabanı hazırlanamadı. SQL Server LocalDB'nin kurulu olduğundan emin olun.", ex);
            }
        }
    }
}
