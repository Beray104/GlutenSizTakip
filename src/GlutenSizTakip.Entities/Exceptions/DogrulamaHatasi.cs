namespace GlutenSizTakip.Entities.Exceptions;

/// <summary>
/// Kullanıcının girdiği bir değer kurallara uymadığında fırlatılır.
/// Exception sınıfından kalıtım alır; arayüz bu hatayı yakalayıp
/// kullanıcıya anlaşılır bir mesaj gösterir.
/// </summary>
public class DogrulamaHatasi : Exception
{
    /// <summary>Hatanın hangi alanda olduğu (ör. "Siddet").</summary>
    public string AlanAdi { get; }

    public DogrulamaHatasi(string alanAdi, string mesaj) : base(mesaj)
    {
        AlanAdi = alanAdi;
    }
}
