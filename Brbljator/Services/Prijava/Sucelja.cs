using Brbljator.Models;

namespace Brbljator.Services.Prijava;

public record LoginZahtjev(string? KorisnickoIme, string? Lozinka);

public record KorisnikPrikaz(int Id, string KorisnickoIme, string Email, bool IsAdmin, bool Blokiran);

// Korisnik je postavljen ako je prijava uspjela, inače Poruka sadrži razlog
public record RezultatPrijave(Korisnik? Korisnik, string? Poruka);

public enum RezultatBlokiranja { Uspjeh, VlastitiRacun, NePostoji }

// SCRUM-13: podaci s ekrana za registraciju
public record RegistracijaZahtjev(string? KorisnickoIme, string? Email, string? Lozinka);

// SCRUM-15: podaci s ekrana profila; NovaLozinka je prazna ako se lozinka ne mijenja
public record ProfilUnos(string? KorisnickoIme, string? Email, string? TrenutnaLozinka, string? NovaLozinka);

// UserId se uzima iz kolačića, nikad iz zahtjeva
public record ProfilZahtjev(int UserId, ProfilUnos Unos);

public record ProfilPrikaz(string KorisnickoIme, string Email);

// Korisnik je postavljen ako je izmjena računa uspjela, inače Greska sadrži razlog
public record RezultatRacuna(Korisnik? Korisnik, string? Greska);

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

// Registracija i uređivanje profila
public interface IRacuni
{
    Task<Korisnik?> NadjiAsync(int id);
    Task<bool> ImeZauzetoAsync(string korisnickoIme, int osimId);
    Task<bool> EmailZauzetAsync(string email, int osimId);

    // Novi korisnik (IDUser = 0) se dodaje, postojeći se samo sprema
    Task SpremiAsync(Korisnik korisnik);
}

// ADAPTER: naše sučelje za lozinke (implementacija je PasswordHasherAdapter)
public interface IHashLozinke
{
    string Hash(string lozinka);
    bool Odgovara(string hash, string lozinka);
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
