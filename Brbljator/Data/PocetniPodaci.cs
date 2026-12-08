using Brbljator.Services.Prijava;

namespace Brbljator.Data;

// Testni korisnici da se prijava može isprobati odmah nakon git clone.
public static class PocetniPodaci
{
    public static void Dodaj(BrbljatorDbContext db)
    {
        if (db.Korisnici.Any()) return;   // već postoje – ne dodaj ponovno

        // BUILDER + ADAPTER: isti put stvaranja korisnika kao kod registracije
        var hash = new PasswordHasherAdapter();

        db.Korisnici.AddRange(
            new KorisnikBuilder(hash)
                .KorisnickoIme("admin")
                .Email("admin@brbljator.test")
                .Lozinka("admin123")
                .KaoAdmin()
                .Build(),
            new KorisnikBuilder(hash)
                .KorisnickoIme("test")
                .Email("test@brbljator.test")
                .Lozinka("test123")
                .Build());

        db.SaveChanges();
    }
}
