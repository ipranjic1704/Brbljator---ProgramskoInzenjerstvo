using Brbljator.Models;

namespace Brbljator.Services.Prijava;

// L (Liskov): svaka provjera poštuje isti ugovor:
//  - vraća null ako prijava smije dalje, inače poruku za korisnika
//  - ne mijenja korisnika
//  - ne baca iznimku zbog pogrešnog unosa
public abstract class ProvjeraPrijave
{
    public const string PorukaPogresnaPrijava = "Pogrešno korisničko ime ili lozinka.";

    public abstract string? Provjeri(Korisnik korisnik, string lozinka);
}

// Ovisi o našem sučelju IHashLozinke, a ne o Microsoftovom PasswordHasheru (vidi PasswordHasherAdapter)
public class ProvjeraIspravneLozinke(IHashLozinke lozinke) : ProvjeraPrijave
{
    public override string? Provjeri(Korisnik korisnik, string lozinka) =>
        lozinke.Odgovara(korisnik.LozinkaHash, lozinka) ? null : PorukaPogresnaPrijava;
}

public class ProvjeraBlokiranogRacuna : ProvjeraPrijave
{
    public override string? Provjeri(Korisnik korisnik, string lozinka) =>
        korisnik.Blokiran ? "Vaš račun je blokiran. Obratite se administratoru." : null;
}
