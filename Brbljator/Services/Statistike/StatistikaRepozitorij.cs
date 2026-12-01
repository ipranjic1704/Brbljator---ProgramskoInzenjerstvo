using Brbljator.Data;
using Brbljator.Models;
using Microsoft.EntityFrameworkCore;

namespace Brbljator.Services.Statistike;

// S: jedina odgovornost je pristup tablici Statistika
public class StatistikaRepozitorij(BrbljatorDbContext db) : IStatistikaCitanje, IStatistikaPisanje
{
    public Task<List<StatistikaPrikaz>> ZaKorisnikaAsync(int userId) =>
        db.Statistike
            .Where(s => s.UserID == userId)
            .OrderBy(s => s.Jezik.Naziv)
            .Select(s => new StatistikaPrikaz(s.Jezik.Naziv, s.BrojKvizova, s.BrojPitanja, s.BrojTocnih, s.ZadnjiKviz))
            .ToListAsync();

    public async Task ZabiljeziKvizAsync(int userId, int jezikId, int brojPitanja, int brojTocnih)
    {
        var statistika = await db.Statistike.FindAsync(userId, jezikId);
        if (statistika is null)
        {
            statistika = new Statistika { UserID = userId, JezikID = jezikId };
            db.Statistike.Add(statistika);
        }

        statistika.BrojKvizova++;
        statistika.BrojPitanja += brojPitanja;
        statistika.BrojTocnih += brojTocnih;
        statistika.ZadnjiKviz = DateTime.UtcNow;

        await db.SaveChangesAsync();
    }
}
