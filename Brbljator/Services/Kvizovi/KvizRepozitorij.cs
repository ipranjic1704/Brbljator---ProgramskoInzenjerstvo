using Brbljator.Data;
using Brbljator.Models;
using Microsoft.EntityFrameworkCore;

namespace Brbljator.Services.Kvizovi;

// S: samo pristup bazi
public class FrazeZaKviz(BrbljatorDbContext db) : IFrazeZaKviz
{
    // Jedan upit za sve fraze (zahtjev: kviz se učitava za najviše 2 sekunde)
    public Task<List<Fraza>> DohvatiAsync(int userId, int jezikId) =>
        db.Fraze
            .AsNoTracking()
            .Where(f => f.UserID == userId && f.JezikID == jezikId && !f.Obrisana)
            .ToListAsync();
}

public class KvizRepozitorij(BrbljatorDbContext db) : IKvizRepozitorij
{
    public Task<Kviz?> NadjiAsync(int kvizId, int userId) =>
        db.Kvizovi
            .Include(k => k.Pitanja)
            .ThenInclude(p => p.Fraza)
            .FirstOrDefaultAsync(k => k.KvizID == kvizId && k.UserID == userId);

    public async Task DodajAsync(Kviz kviz)
    {
        db.Kvizovi.Add(kviz);
        await db.SaveChangesAsync();
    }

    public Task SpremiAsync() => db.SaveChangesAsync();
}
