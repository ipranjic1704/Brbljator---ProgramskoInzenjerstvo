using Brbljator.Data;
using Brbljator.Models;
using Microsoft.EntityFrameworkCore;

namespace Brbljator.Services.Statistike;

// S: jedina odgovornost je pristup tablici NizUcenja
public class NizUcenjaRepozitorij(BrbljatorDbContext db) : INizUcenjaCitanje, INizUcenjaPisanje
{
    public async Task<NizPrikaz> ZaKorisnikaAsync(int userId, DateOnly danas)
    {
        var niz = await db.NizoviUcenja.AsNoTracking().FirstOrDefaultAsync(n => n.UserID == userId);
        if (niz is null)
            return new NizPrikaz(0, 0);

        // Niz je prekinut ako korisnik nije učio ni danas ni jučer
        var aktivan = niz.ZadnjiDan >= danas.AddDays(-1);
        return new NizPrikaz(aktivan ? niz.TrenutniNiz : 0, niz.NajduljiNiz);
    }

    public async Task<NizUcenja> NadjiIliStvoriAsync(int userId)
    {
        var niz = await db.NizoviUcenja.FindAsync(userId);
        if (niz is null)
        {
            niz = new NizUcenja { UserID = userId };
            db.NizoviUcenja.Add(niz);
        }

        return niz;
    }

    public Task SpremiAsync() => db.SaveChangesAsync();
}
