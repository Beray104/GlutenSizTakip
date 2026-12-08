using DevExpress.XtraEditors;
using GlutenSizTakip.DataAccess.DisServisler;
using GlutenSizTakip.DataAccess.Repositories;
using GlutenSizTakip.Entities.Exceptions;

namespace GlutenSizTakip.UI.Ortak;

/// <summary>
/// Kullanıcıya gösterilen tüm mesaj kutuları buradan geçer.
/// Böylece uygulamanın her yerinde aynı görünüm ve aynı dil kullanılır.
/// </summary>
public static class Mesaj
{
    public static void Bilgi(string metin) =>
        XtraMessageBox.Show(metin, "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);

    public static void Uyari(string metin) =>
        XtraMessageBox.Show(metin, "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);

    public static bool Onay(string soru) =>
        XtraMessageBox.Show(soru, "Onay", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;

    /// <summary>
    /// Bir hatayı türüne göre uygun mesajla gösterir:
    /// - DogrulamaHatasi: kullanıcının düzeltebileceği giriş hatası (uyarı)
    /// - VeriErisimHatasi: veritabanı sorunu (hata)
    /// - Diğerleri: beklenmeyen hata
    /// </summary>
    /// <summary>Asıl sebebi bulmak için iç içe hataların mesajlarını sıralar.</summary>
    private static string IcHatalar(Exception ex)
    {
        var satirlar = new List<string>();
        for (Exception? e = ex.InnerException; e != null; e = e.InnerException)
            satirlar.Add($"• {e.GetType().Name}: {e.Message}");
        return satirlar.Count == 0 ? "(yok)" : string.Join("\n", satirlar);
    }

    public static void Hata(Exception ex)
    {
        switch (ex)
        {
            case DogrulamaHatasi dogrulama:
                Uyari(dogrulama.Message);
                break;
            case VeriErisimHatasi veri:
                XtraMessageBox.Show($"{veri.Message}\n\nTeknik ayrıntı:\n{IcHatalar(veri)}", "Veritabanı hatası",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                break;
            case DisServisHatasi dis:
                Uyari(dis.Message);
                break;
            default:
                XtraMessageBox.Show($"Beklenmeyen bir hata oluştu:\n{ex.Message}", "Hata",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                break;
        }
    }
}
