namespace GlutenSizTakip.Entities.Enums;

/// <summary>Bir ürünün gluten açısından durumu.</summary>
public enum GlutenDurumu
{
    Bilinmiyor = 0,
    Glutensiz = 1,
    Riskli = 2,
    GlutenIcerir = 3
}

/// <summary>Ürün bilgisinin nereden geldiği.</summary>
public enum UrunKaynagi
{
    Manuel = 0,
    OpenFoodFacts = 1,
    YapayZeka = 2
}

public enum OgunTipi
{
    Kahvalti = 0,
    OgleYemegi = 1,
    AksamYemegi = 2,
    AraOgun = 3
}

public enum SemptomTipi
{
    Siskinlik = 0,
    KarinAgrisi = 1,
    Ishal = 2,
    Kabizlik = 3,
    Yorgunluk = 4,
    BasAgrisi = 5,
    Bulanti = 6,
    CiltDokuntusu = 7,
    Diger = 99
}

/// <summary>Tahlil değerinin laboratuvarın referans aralığına göre durumu.</summary>
public enum TahlilSonucDurumu
{
    Dusuk = 0,
    Normal = 1,
    Yuksek = 2
}

/// <summary>Sohbet mesajını kimin yazdığı.</summary>
public enum SohbetRolu
{
    Kullanici = 0,
    Asistan = 1
}

/// <summary>Takvimdeki randevunun türü (renk ve simge buna göre seçilir).</summary>
public enum RandevuTuru
{
    DoktorKontrolu = 0,
    Tahlil = 1,
    Diyetisyen = 2,
    Endoskopi = 3,
    Diger = 99
}

/// <summary>Restoranda sorulan bir kontrolün cevabı. Sorulmadıysa Bilinmiyor kalır.</summary>
public enum KontrolDurumu
{
    Bilinmiyor = 0,
    Evet = 1,
    Hayir = 2
}

/// <summary>
/// Restoranın çapraz bulaş riski. Bilerek "güvenli" değeri yoktur: en iyi sonuç düşük risktir.
/// </summary>
public enum BulasRiski
{
    Bilinmiyor = 0,
    Dusuk = 1,
    Orta = 2,
    Yuksek = 3
}
