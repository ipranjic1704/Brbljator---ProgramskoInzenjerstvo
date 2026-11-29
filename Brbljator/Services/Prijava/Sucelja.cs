using Brbljator.Models;

namespace Brbljator.Services.Prijava;

public record LoginZahtjev(string? KorisnickoIme, string? Lozinka);

public record KorisnikPrikaz(int Id, string KorisnickoIme, string Email, bool IsAdmin, bool Blokiran);

// Korisnik je postavljen ako je prijava uspjela, inače Poruka sadrži razlog
public record RezultatPrijave(Korisnik? Korisnik, string? Poruka);

public enum RezultatBlokiranja { Uspjeh, VlastitiRacun, NePostoji }

// I (Interface Segregation): prijava i administracija imaju odvojena sučelja,
// pa prijava nema pristup blokiranju, a administracija lozinkama
public interface ICitanjeZaPrijavu
{
    Task<Korisnik?> NadjiAsync(string imeIliEmail);
}

public interface IAdministracijaKorisnika
{
    Task<List<KorisnikPrikaz>> SviAsync();
    Task<bool> PostaviBlokiranAsync(int id, bool blokiran);
}

public interface IProvjeraLozinke
{
    bool Odgovara(Korisnik korisnik, string lozinka);
}

public interface IPrijavaServis
{
    Task<RezultatPrijave> PrijaviAsync(string imeIliEmail, string lozinka);
}

public interface IKolacicServis
{
    Task IzdajAsync(HttpContext kontekst, Korisnik korisnik);
    Task PonistiAsync(HttpContext kontekst);
}

public interface IAdminServis
{
    Task<List<KorisnikPrikaz>> SviAsync();
    Task<RezultatBlokiranja> PostaviBlokiranAsync(int mojId, int id, bool blokiran);
}
