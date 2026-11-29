using System.Security.Claims;
using Brbljator.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace Brbljator.Services.Prijava;

// S: samo odluka smije li se korisnik prijaviti
// O (Open/Closed): nova provjera je nova klasa, bez izmjene ovog servisa
public class PrijavaServis(ICitanjeZaPrijavu korisnici, IEnumerable<ProvjeraPrijave> provjere) : IPrijavaServis
{
    public async Task<RezultatPrijave> PrijaviAsync(string imeIliEmail, string lozinka)
    {
        var korisnik = await korisnici.NadjiAsync(imeIliEmail.Trim());

        // Ista poruka kao za pogrešnu lozinku – ne otkrivamo koji računi postoje
        if (korisnik is null)
            return new RezultatPrijave(null, ProvjeraPrijave.PorukaPogresnaPrijava);

        foreach (var provjera in provjere)
        {
            var poruka = provjera.Provjeri(korisnik, lozinka);
            if (poruka is not null)
                return new RezultatPrijave(null, poruka);
        }

        return new RezultatPrijave(korisnik, null);
    }
}

// S: samo izdavanje i poništavanje kolačića
public class KolacicServis : IKolacicServis
{
    public Task IzdajAsync(HttpContext kontekst, Korisnik korisnik)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, korisnik.IDUser.ToString()),
            new(ClaimTypes.Name, korisnik.KorisnickoIme)
        };
        if (korisnik.IsAdmin)
            claims.Add(new(ClaimTypes.Role, "Admin"));

        var identitet = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        return kontekst.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identitet));
    }

    public Task PonistiAsync(HttpContext kontekst) =>
        kontekst.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
}

// S: pravila administracije korisnika
public class AdminServis(IAdministracijaKorisnika korisnici) : IAdminServis
{
    public Task<List<KorisnikPrikaz>> SviAsync() => korisnici.SviAsync();

    public async Task<RezultatBlokiranja> PostaviBlokiranAsync(int mojId, int id, bool blokiran)
    {
        if (id == mojId)
            return RezultatBlokiranja.VlastitiRacun;

        return await korisnici.PostaviBlokiranAsync(id, blokiran)
            ? RezultatBlokiranja.Uspjeh
            : RezultatBlokiranja.NePostoji;
    }
}
