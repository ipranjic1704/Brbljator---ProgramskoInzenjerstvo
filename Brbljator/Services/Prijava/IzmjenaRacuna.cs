using Brbljator.Models;

namespace Brbljator.Services.Prijava;

// TEMPLATE METHOD (ponašajni obrazac)
// Problem: registracija (SCRUM-13) i uređivanje profila (SCRUM-15) imaju isti tijek:
//     provjeri unos -> pripremi korisnika -> provjeri jesu li ime i e-mail slobodni -> spremi
// Kopiran tijek u dvije klase znači da se bug (npr. provjera jedinstvenosti e-maila) popravi samo u jednoj.
// Rješenje: nadklasa određuje redoslijed koraka u IzvrsiAsync, a podklase popunjavaju korake koji se razlikuju.
public abstract class IzmjenaRacuna<TZahtjev>(IRacuni racuni)
{
    protected IRacuni Racuni { get; } = racuni;

    // Template method: nije virtual, pa podklasa ne može promijeniti redoslijed koraka
    public async Task<RezultatRacuna> IzvrsiAsync(TZahtjev zahtjev)
    {
        // 1. razlikuje se: što se sve provjerava u unosu
        var greska = Validiraj(zahtjev);
        if (greska is not null)
            return new RezultatRacuna(null, greska);

        // 2. razlikuje se: novi korisnik ili izmjena postojećeg
        var priprema = await PripremiAsync(zahtjev);
        if (priprema.Korisnik is not { } korisnik)
            return priprema;

        // 3. isto za sve: ime i e-mail ne smije imati nitko drugi
        greska = await ProvjeriJedinstvenostAsync(korisnik);
        if (greska is not null)
            return new RezultatRacuna(null, greska);

        // 4. isto za sve: spremanje
        await Racuni.SpremiAsync(korisnik);
        return new RezultatRacuna(korisnik, null);
    }

    protected abstract string? Validiraj(TZahtjev zahtjev);

    protected abstract Task<RezultatRacuna> PripremiAsync(TZahtjev zahtjev);

    private async Task<string?> ProvjeriJedinstvenostAsync(Korisnik korisnik)
    {
        if (await Racuni.ImeZauzetoAsync(korisnik.KorisnickoIme, korisnik.IDUser))
            return "Korisničko ime je zauzeto.";

        if (await Racuni.EmailZauzetAsync(korisnik.Email, korisnik.IDUser))
            return "Račun s ovom e-mail adresom već postoji.";

        return null;
    }
}

// SCRUM-13: registracija novog korisnika
public class Registracija(IRacuni racuni, IHashLozinke hash) : IzmjenaRacuna<RegistracijaZahtjev>(racuni)
{
    protected override string? Validiraj(RegistracijaZahtjev zahtjev) =>
        PravilaRacuna.ProvjeriIme(PravilaRacuna.NormalizirajIme(zahtjev.KorisnickoIme ?? ""))
        ?? PravilaRacuna.ProvjeriEmail(PravilaRacuna.NormalizirajEmail(zahtjev.Email ?? ""))
        ?? PravilaRacuna.ProvjeriLozinku(zahtjev.Lozinka ?? "");

    // SCRUM-37: BUILDER jamči da lozinka u bazu ide samo kao hash
    protected override Task<RezultatRacuna> PripremiAsync(RegistracijaZahtjev zahtjev)
    {
        var korisnik = new KorisnikBuilder(hash)
            .KorisnickoIme(zahtjev.KorisnickoIme!)
            .Email(zahtjev.Email!)
            .Lozinka(zahtjev.Lozinka!)
            .Build();

        return Task.FromResult(new RezultatRacuna(korisnik, null));
    }
}

// SCRUM-15: promjena imena, e-maila ili lozinke
public class UredjivanjeProfila(IRacuni racuni, IHashLozinke hash) : IzmjenaRacuna<ProfilZahtjev>(racuni)
{
    protected override string? Validiraj(ProfilZahtjev zahtjev)
    {
        var unos = zahtjev.Unos;
        if (string.IsNullOrEmpty(unos.TrenutnaLozinka))
            return "Unesite trenutnu lozinku.";

        return PravilaRacuna.ProvjeriIme(PravilaRacuna.NormalizirajIme(unos.KorisnickoIme ?? ""))
               ?? PravilaRacuna.ProvjeriEmail(PravilaRacuna.NormalizirajEmail(unos.Email ?? ""))
               ?? (string.IsNullOrEmpty(unos.NovaLozinka) ? null : PravilaRacuna.ProvjeriLozinku(unos.NovaLozinka));
    }

    // SCRUM-43: izmjene se primjenjuju na korisnika iz baze; spremaju se tek u koraku 4.
    // Ako korak 3 ne prođe, izmjene se ne spremaju jer DbContext živi samo do kraja zahtjeva.
    protected override async Task<RezultatRacuna> PripremiAsync(ProfilZahtjev zahtjev)
    {
        var korisnik = await Racuni.NadjiAsync(zahtjev.UserId);
        if (korisnik is null)
            return new RezultatRacuna(null, "Korisnik ne postoji.");

        // Bilo koja izmjena traži trenutnu lozinku (zaštita ako je netko ostao prijavljen na tuđem računalu)
        var unos = zahtjev.Unos;
        if (!hash.Odgovara(korisnik.LozinkaHash, unos.TrenutnaLozinka!))
            return new RezultatRacuna(null, "Trenutna lozinka nije točna.");

        korisnik.KorisnickoIme = PravilaRacuna.NormalizirajIme(unos.KorisnickoIme!);
        korisnik.Email = PravilaRacuna.NormalizirajEmail(unos.Email!);
        if (!string.IsNullOrEmpty(unos.NovaLozinka))
            korisnik.LozinkaHash = hash.Hash(unos.NovaLozinka);

        return new RezultatRacuna(korisnik, null);
    }
}
