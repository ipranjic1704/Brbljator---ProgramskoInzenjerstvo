using Brbljator.Models;

namespace Brbljator.Services.Prijava;

// BUILDER (kreacijski obrazac)
// Problem: korisnik se prije stvarao u dva koraka:
//     var admin = new Korisnik { KorisnickoIme = "admin", ... };
//     admin.LozinkaHash = hasher.HashPassword(admin, "admin123");
// Ako netko zaboravi drugi korak ili napiše LozinkaHash = "admin123", u bazu ide čista lozinka.
// Object initializer to ne može spriječiti, a ne provjerava ni oblik imena i e-maila.
// Rješenje: korisnik se gradi korak po korak, a Build() provjeri sva pravila i UVIJEK hashira lozinku.
// Neispravan korisnik nikad ne nastane.
//
//     new KorisnikBuilder(hash).KorisnickoIme("ana").Email("ana@mail.hr").Lozinka("tajna123").Build();
public class KorisnikBuilder(IHashLozinke hash)
{
    private string korisnickoIme = "";
    private string email = "";
    private string? lozinka;
    private bool admin;

    // Svaka metoda vraća this, pa se pozivi ulančavaju
    public KorisnikBuilder KorisnickoIme(string ime)
    {
        korisnickoIme = PravilaRacuna.NormalizirajIme(ime);
        return this;
    }

    public KorisnikBuilder Email(string adresa)
    {
        email = PravilaRacuna.NormalizirajEmail(adresa);
        return this;
    }

    // Čista lozinka čuva se samo u builderu, do poziva Build()
    public KorisnikBuilder Lozinka(string cista)
    {
        lozinka = cista;
        return this;
    }

    public KorisnikBuilder KaoAdmin()
    {
        admin = true;
        return this;
    }

    public Korisnik Build()
    {
        // Pozivatelj (npr. Registracija) mora prije provjeriti unos;
        // iznimka ovdje znači grešku u kodu, a ne pogrešan unos korisnika
        var greska = PravilaRacuna.ProvjeriIme(korisnickoIme)
                     ?? PravilaRacuna.ProvjeriEmail(email)
                     ?? (lozinka is null ? "Lozinka nije postavljena." : PravilaRacuna.ProvjeriLozinku(lozinka));
        if (greska is not null)
            throw new InvalidOperationException(greska);

        return new Korisnik
        {
            KorisnickoIme = korisnickoIme,
            Email = email,
            LozinkaHash = hash.Hash(lozinka!),
            IsAdmin = admin
        };
    }
}
