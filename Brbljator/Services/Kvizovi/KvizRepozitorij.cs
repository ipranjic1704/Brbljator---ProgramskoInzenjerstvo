using Brbljator.Data;
using Brbljator.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Brbljator.Services.Kvizovi;

// S: jedina odgovornost je pristup tablicama Kviz, KvizFraza i Fraza za potrebe kviza
public class KvizRepozitorij(BrbljatorDbContext db) : IKvizPodaci
{
    // Jedan upit za sve fraze (zahtjev: kviz se učitava za najviše 2 sekunde)
    public Task<List<Fraza>> FrazeAsync(int userId, int jezikId) =>
        db.Fraze
            .AsNoTracking()
            .Where(f => f.UserID == userId && f.JezikID == jezikId && !f.Obrisana)
            .ToListAsync();

    public Task<Dictionary<int, int>> GreskePoFraziAsync(int userId, int jezikId) =>
        db.KvizFraze
            .Where(kf => kf.Kviz.UserID == userId && kf.Kviz.JezikID == jezikId && kf.Tocno == false)
            .GroupBy(kf => kf.FrazaID)
            .Select(g => new { FrazaID = g.Key, Broj = g.Count() })
            .ToDictionaryAsync(x => x.FrazaID, x => x.Broj);

    public async Task DodajAsync(Kviz kviz)
    {
        db.Kvizovi.Add(kviz);
        await db.SaveChangesAsync();
    }

    // Korisnik vidi samo svoje kvizove
    public Task<Kviz?> SPitanjimaAsync(int kvizId, int userId) =>
        db.Kvizovi
            .Include(k => k.Pitanja)
            .ThenInclude(p => p.Fraza)
            .FirstOrDefaultAsync(k => k.KvizID == kvizId && k.UserID == userId);

    public Task<IDbContextTransaction> ZapocniTransakcijuAsync() => db.Database.BeginTransactionAsync();

    public Task SpremiAsync() => db.SaveChangesAsync();
}
