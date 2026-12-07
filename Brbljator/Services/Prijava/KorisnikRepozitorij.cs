using Brbljator.Data;
using Brbljator.Models;
using Microsoft.EntityFrameworkCore;

namespace Brbljator.Services.Prijava;

// S: samo pristup tablici Korisnik
public class KorisnikRepozitorij(BrbljatorDbContext db) : ICitanjeZaPrijavu, IAdministracijaKorisnika, IRacuni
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

    public async Task<Korisnik?> NadjiAsync(int id) => await db.Korisnici.FindAsync(id);

    // "Ana" i "ana" smatraju se istim imenom (ime smije imati samo slova A–Z, pa ToLower radi i u SQLiteu)
    public Task<bool> ImeZauzetoAsync(string korisnickoIme, int osimId)
    {
        var trazeno = korisnickoIme.ToLower();
        return db.Korisnici.AnyAsync(k => k.IDUser != osimId && k.KorisnickoIme.ToLower() == trazeno);
    }

    public Task<bool> EmailZauzetAsync(string email, int osimId)
    {
        var trazeni = email.ToLower();
        return db.Korisnici.AnyAsync(k => k.IDUser != osimId && k.Email.ToLower() == trazeni);
    }

    public async Task SpremiAsync(Korisnik korisnik)
    {
        if (korisnik.IDUser == 0)
            db.Korisnici.Add(korisnik);

        await db.SaveChangesAsync();
    }
}
