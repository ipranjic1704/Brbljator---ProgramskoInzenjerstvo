using Brbljator.Data;
using Brbljator.Models;
using Microsoft.EntityFrameworkCore;

namespace Brbljator.Services.Prijava;

// S: samo pristup tablici Korisnik
public class KorisnikRepozitorij(BrbljatorDbContext db) : ICitanjeZaPrijavu, IAdministracijaKorisnika
{
    public Task<Korisnik?> NadjiAsync(string imeIliEmail) =>
        db.Korisnici.FirstOrDefaultAsync(k => k.KorisnickoIme == imeIliEmail || k.Email == imeIliEmail);

    public Task<List<KorisnikPrikaz>> SviAsync() =>
        db.Korisnici
            .OrderBy(k => k.KorisnickoIme)
            .Select(k => new KorisnikPrikaz(k.IDUser, k.KorisnickoIme, k.Email, k.IsAdmin, k.Blokiran))
            .ToListAsync();

    public async Task<bool> PostaviBlokiranAsync(int id, bool blokiran)
    {
        var korisnik = await db.Korisnici.FindAsync(id);
        if (korisnik is null)
            return false;

        korisnik.Blokiran = blokiran;
        await db.SaveChangesAsync();
        return true;
    }
}
