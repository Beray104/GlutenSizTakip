namespace GlutenSizTakip.DataAccess.Repositories;

/// <summary>
/// Veritabanı işlemi başarısız olduğunda fırlatılır.
/// Asıl teknik hata (InnerException) saklanır; kullanıcıya sadece Message gösterilir.
/// </summary>
public class VeriErisimHatasi : Exception
{
    public VeriErisimHatasi(string mesaj, Exception? icHata = null) : base(mesaj, icHata)
    {
    }
}
