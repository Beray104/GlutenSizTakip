using GlutenSizTakip.Entities.Abstract;
using GlutenSizTakip.Entities.Enums;
using GlutenSizTakip.Entities.Exceptions;

namespace GlutenSizTakip.Entities.Concrete;

/// <summary>
/// Yapay zekâ asistanıyla yapılan sohbetteki tek bir mesaj (kullanıcının sorusu veya asistanın cevabı).
/// Sohbet geçmişi saklandığı için asistan önceki mesajları hatırlayarak cevap verebilir.
/// </summary>
public class SohbetMesaji : IEntity
{
    public const int EnFazlaUzunluk = 8000;

    private string _icerik = string.Empty;

    public int Id { get; set; }

    public DateTime Tarih { get; set; } = DateTime.Now;

    /// <summary>Mesajı kimin yazdığı.</summary>
    public SohbetRolu Rol { get; set; }

    public string Icerik
    {
        get => _icerik;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new DogrulamaHatasi(nameof(Icerik), "Mesaj boş olamaz.");
            string temiz = value.Trim();
            if (temiz.Length > EnFazlaUzunluk)
                throw new DogrulamaHatasi(nameof(Icerik), $"Mesaj en fazla {EnFazlaUzunluk} karakter olabilir.");
            _icerik = temiz;
        }
    }

    public override string ToString() => $"{Tarih:dd.MM HH:mm} {Rol}: {Icerik}";
}
