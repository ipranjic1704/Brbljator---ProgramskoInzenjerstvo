using Brbljator.Models;
using Microsoft.AspNetCore.Identity;

namespace Brbljator.Services.Prijava;

public class HasherLozinke : IProvjeraLozinke
{
    private readonly PasswordHasher<Korisnik> hasher = new();

    public bool Odgovara(Korisnik korisnik, string lozinka) =>
        hasher.VerifyHashedPassword(korisnik, korisnik.LozinkaHash, lozinka) != PasswordVerificationResult.Failed;
}

// L (Liskov): svaka provjera poštuje isti ugovor:
//  - vraća null ako prijava smije dalje, inače poruku za korisnika
//  - ne mijenja korisnika
//  - ne baca iznimku zbog pogrešnog unosa
public abstract class ProvjeraPrijave
{
    public const string PorukaPogresnaPrijava = "Pogrešno korisničko ime ili lozinka.";

    public abstract string? Provjeri(Korisnik korisnik, string lozinka);
}

public class ProvjeraIspravneLozinke(IProvjeraLozinke lozinke) : ProvjeraPrijave
{
    public override string? Provjeri(Korisnik korisnik, string lozinka) =>
        lozinke.Odgovara(korisnik, lozinka) ? null : PorukaPogresnaPrijava;
}

public class ProvjeraBlokiranogRacuna : ProvjeraPrijave
{
    public override string? Provjeri(Korisnik korisnik, string lozinka) =>
        korisnik.Blokiran ? "Vaš račun je blokiran. Obratite se administratoru." : null;
}
