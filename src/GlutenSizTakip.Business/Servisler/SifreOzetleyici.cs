using System.Security.Cryptography;

namespace GlutenSizTakip.Business.Servisler;

/// <summary>
/// Şifreyi PBKDF2 ile geri çevrilemeyen bir özete dönüştürür.
/// Tuz (salt): aynı şifre iki kez kullanılsa bile özetler farklı çıkar.
/// Çok sayıda tekrar: şifreyi deneyerek bulmayı yavaşlatır.
/// </summary>
public static class SifreOzetleyici
{
    public const int TuzUzunlugu = 16;
    public const int OzetUzunlugu = 32;
    private const int TekrarSayisi = 600_000;

    public static (byte[] Ozet, byte[] Tuz) Olustur(string sifre)
    {
        byte[] tuz = RandomNumberGenerator.GetBytes(TuzUzunlugu);
        return (Hesapla(sifre, tuz), tuz);
    }

    /// <summary>Girilen şifrenin özeti kayıtlı özetle aynı mı?</summary>
    public static bool Dogrula(string sifre, byte[] ozet, byte[] tuz) =>
        CryptographicOperations.FixedTimeEquals(Hesapla(sifre, tuz), ozet);

    private static byte[] Hesapla(string sifre, byte[] tuz) =>
        Rfc2898DeriveBytes.Pbkdf2(sifre, tuz, TekrarSayisi, HashAlgorithmName.SHA256, OzetUzunlugu);
}
