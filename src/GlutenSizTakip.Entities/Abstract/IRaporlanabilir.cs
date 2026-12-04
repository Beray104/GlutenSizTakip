namespace GlutenSizTakip.Entities.Abstract;

/// <summary>
/// Doktora götürülecek PDF rapora girebilen kayıtların uyguladığı arayüz.
/// Rapor ekranı kaydın türünü bilmeden bu iki üyeyi kullanır.
/// </summary>
public interface IRaporlanabilir
{
    /// <summary>Raporda bu kaydın hangi bölümde yer alacağı (ör. "Semptomlar").</summary>
    string RaporBolumu { get; }

    /// <summary>Raporda görünecek tek satırlık metin.</summary>
    string RaporSatiri();
}
