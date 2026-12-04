using GlutenSizTakip.DataAccess.Context;
using GlutenSizTakip.Entities.Concrete;
using Microsoft.EntityFrameworkCore;

namespace GlutenSizTakip.DataAccess.Repositories;

/// <summary>
/// Semptomlar için özel repository. Genel Repository'den kalıtım alır ve
/// sadece temel sorguyu override eder: semptom okunurken bağlı olduğu öğün de gelir.
/// Böylece ekranda "Karın ağrısı – Öğle yemeği: pilav" gibi gösterilebilir.
/// </summary>
public class SemptomRepository : Repository<SemptomKaydi>
{
    protected override IQueryable<SemptomKaydi> Sorgu(GlutenSizContext db) =>
        base.Sorgu(db).Include(s => s.Ogun);
}
