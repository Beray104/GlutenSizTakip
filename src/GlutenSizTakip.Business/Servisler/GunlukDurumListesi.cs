using System.Collections;

namespace GlutenSizTakip.Business.Servisler;

/// <summary>
/// Art arda gelen günlerin durumları. İndeksleyici sayesinde bir güne
/// sırayla (<c>gunler[0]</c>) veya tarihle (<c>gunler[DateTime.Today]</c>) ulaşılır.
/// </summary>
public sealed class GunlukDurumListesi : IReadOnlyList<GunlukDurum>
{
    private readonly List<GunlukDurum> _gunler;

    /// <param name="gunler">Eskiden yeniye sıralı, arada boş gün bırakmayan liste.</param>
    public GunlukDurumListesi(IEnumerable<GunlukDurum> gunler) => _gunler = gunler.ToList();

    public int Count => _gunler.Count;

    public GunlukDurum this[int sira] => _gunler[sira];

    /// <summary>Verilen günün durumu; gün listede yoksa semptomsuz ve kazasız bir gün döner.</summary>
    public GunlukDurum this[DateTime tarih]
    {
        get
        {
            // Günler art arda geldiği için sıra, ilk günden kaç gün geçtiğidir; listeyi aramaya gerek yok.
            int sira = Count == 0 ? -1 : (tarih.Date - _gunler[0].Gun).Days;
            return sira >= 0 && sira < Count ? _gunler[sira] : new GunlukDurum(tarih.Date, 0, 0, false);
        }
    }

    public IEnumerator<GunlukDurum> GetEnumerator() => _gunler.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
