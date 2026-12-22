using GlutenSizTakip.DataAccess.Repositories;
using GlutenSizTakip.Entities.Concrete;
using GlutenSizTakip.Entities.Exceptions;

namespace GlutenSizTakip.Business.Servisler;

/// <summary>
/// Kullanıcı kaydı ve giriş. Uygulama kişisel olduğu için tek kullanıcı vardır:
/// ilk açılışta kayıt oluşturulur, sonraki açılışlarda şifreyle girilir.
/// </summary>
public class KullaniciServisi
{
    public const int EnKisaSifre = 6;

    private readonly IRepository<Kullanici> _repo;

    public KullaniciServisi() : this(new Repository<Kullanici>()) { }

    public KullaniciServisi(IRepository<Kullanici> repo) => _repo = repo;

    /// <summary>Kayıtlı kullanıcı; uygulama ilk kez açılıyorsa null.</summary>
    public Kullanici? KayitliKullanici() => _repo.Listele().FirstOrDefault();

    public Kullanici KayitOl(string ad, string sifre, string sifreTekrari)
    {
        if (KayitliKullanici() != null)
            throw new DogrulamaHatasi(nameof(Kullanici), "Bu bilgisayarda zaten kayıtlı bir kullanıcı var.");

        var kullanici = new Kullanici { Ad = ad };   // ad kuralları varlığın içinde kontrol edilir
        if (sifre.Length < EnKisaSifre)
            throw new DogrulamaHatasi("Sifre", $"Şifre en az {EnKisaSifre} karakter olmalıdır.");
        if (sifre != sifreTekrari)
            throw new DogrulamaHatasi("SifreTekrari", "Şifreler birbiriyle aynı değil.");

        (kullanici.SifreOzeti, kullanici.SifreTuzu) = SifreOzetleyici.Olustur(sifre);
        return _repo.Ekle(kullanici);
    }

    /// <summary>Ad ve şifre doğruysa kullanıcıyı döner. Hangisinin yanlış olduğu bilerek söylenmez.</summary>
    public Kullanici GirisYap(string ad, string sifre)
    {
        Kullanici? kullanici = KayitliKullanici();
        if (kullanici == null
            || !string.Equals(kullanici.Ad, ad.Trim(), StringComparison.CurrentCultureIgnoreCase)
            || !SifreOzetleyici.Dogrula(sifre, kullanici.SifreOzeti, kullanici.SifreTuzu))
            throw new DogrulamaHatasi("Giris", "Kullanıcı adı veya şifre hatalı.");
        return kullanici;
    }
}
