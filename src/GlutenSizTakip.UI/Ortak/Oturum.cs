using GlutenSizTakip.Entities.Concrete;

namespace GlutenSizTakip.UI.Ortak;

/// <summary>Giriş yapan kullanıcı; giriş ekranında atanır, uygulama kapanana kadar geçerlidir.</summary>
public static class Oturum
{
    public static Kullanici? Kullanici { get; set; }
}
