using Brbljator.Data;
using Brbljator.Models;
using Microsoft.EntityFrameworkCore;

namespace Brbljator.Services.Fraze;

// S: jedina odgovornost je pristup tablici Fraza
public class FrazaRepozitorij(BrbljatorDbContext db) : IFrazaCitanje, IFrazaPisanje
{
    public Task<List<FrazaPrikaz>> ZaKorisnikaAsync(int userId) =>
        db.Fraze
            .Where(f => f.UserID == userId && !f.Obrisana)
            .OrderByDescending(f => f.DatumUnosa)
            .Select(f => new FrazaPrikaz(f.FrazaID, f.Tekst, f.Znacenje, f.Situacija, f.JezikID, f.Jezik.Naziv))
            .ToListAsync();

    public Task<List<ParFraze>> ParoviAsync(int userId, int jezikId) =>
        db.Fraze
            .Where(f => f.UserID == userId && f.JezikID == jezikId && !f.Obrisana)
            .Select(f => new ParFraze(f.FrazaID, f.Tekst, f.Znacenje))
            .ToListAsync();

    public async Task DodajAsync(Fraza fraza)
    {
        db.Fraze.Add(fraza);
        await db.SaveChangesAsync();
    }

    // Korisnik smije mijenjati samo svoje fraze; tuđa ili obrisana fraza = ne postoji
    public Task<Fraza?> ZaIzmjenuAsync(int userId, int frazaId) =>
        db.Fraze.FirstOrDefaultAsync(f => f.FrazaID == frazaId && f.UserID == userId && !f.Obrisana);

    public Task SpremiAsync() => db.SaveChangesAsync();
}

public class JezikRepozitorij(BrbljatorDbContext db) : IJezikCitanje
{
    public Task<List<JezikPrikaz>> SviAsync() =>
        db.Jezici
            .OrderBy(j => j.Naziv)
            .Select(j => new JezikPrikaz(j.JezikID, j.Naziv))
            .ToListAsync();

    public Task<bool> PostojiAsync(int jezikId) => db.Jezici.AnyAsync(j => j.JezikID == jezikId);
}
