namespace GlutenSizTakip.Business.Servisler;

/// <summary>
/// Kazasız gün serisi ve ulaşılmaya çalışılan sıradaki hedef (7, 14, 30... gün).
/// Yalnızca iki sayı taşıdığı ve değişmediği için sınıf değil struct'tır.
/// </summary>
public readonly record struct SeriHedefi(int Gun, int Hedef)
{
    private static readonly int[] Hedefler = [7, 14, 30, 60, 90, 180, 365];

    /// <summary>Hedefin ne kadarı tamamlandı (0–1).</summary>
    public double Oran => Math.Clamp((double)Gun / Hedef, 0, 1);

    public int KalanGun => Hedef - Gun;

    /// <summary>Seriden büyük ilk hedefi seçer; bir yıl geçildiyse hedef yıl yıl büyür.</summary>
    public static SeriHedefi Hesapla(int gun)
    {
        int hedef = Hedefler.FirstOrDefault(h => h > gun);
        return new SeriHedefi(gun, hedef != 0 ? hedef : (gun / 365 + 1) * 365);
    }
}
