using Brbljator.Models;
using Brbljator.Services.Postavke;

namespace Brbljator.Services.Fraze;

// L (Liskov): svaka izvedena klasa poštuje isti ugovor i može zamijeniti bilo koju drugu:
//  - vraća null ako je fraza ispravna, inače poruku za korisnika
//  - ne mijenja frazu
//  - ne baca iznimku zbog neispravnog unosa
//  - ne ovisi o tome jesu li se druga pravila izvršila
public abstract class PraviloFraze
{
    public abstract Task<string?> ProvjeriAsync(Fraza fraza);
}

public class PraviloJezikPostoji(IJezikCitanje jezici) : PraviloFraze
{
    public override async Task<string?> ProvjeriAsync(Fraza fraza) =>
        await jezici.PostojiAsync(fraza.JezikID) ? null : "Odaberite jezik.";
}

public class PraviloObaveznaPolja : PraviloFraze
{
    public override Task<string?> ProvjeriAsync(Fraza fraza) =>
        Task.FromResult<string?>(fraza.Tekst.Length == 0 || fraza.Znacenje.Length == 0
            ? "Unesite frazu i prijevod."
            : null);
}

// SQLite sam ne provjerava duljinu teksta
public class PraviloDuljina : PraviloFraze
{
    // SINGLETON: granica se čita iz zajedničkih postavki, a ne iz lokalne konstante
    private static int Najvise => PostavkeBrbljatora.Instance.MaksDuljinaTeksta;

    public override Task<string?> ProvjeriAsync(Fraza fraza) =>
        Task.FromResult<string?>(
            fraza.Tekst.Length > Najvise || fraza.Znacenje.Length > Najvise || fraza.Situacija?.Length > Najvise
                ? $"Svako polje smije imati najviše {Najvise} znakova."
                : null);
}

// Ista fraza smije se unijeti više puta, ali samo s različitim značenjem
public class PraviloBezDuplikata(IFrazaCitanje fraze) : PraviloFraze
{
    public override async Task<string?> ProvjeriAsync(Fraza fraza)
    {
        // Usporedba je u memoriji jer SQLite ne zna usporediti velika i mala slova poput Č i č
        var postojece = await fraze.ParoviAsync(fraza.UserID, fraza.JezikID);

        // Kod uređivanja fraza se ne uspoređuje sama sa sobom (nova fraza ima FrazaID = 0)
        var vecPostoji = postojece.Any(p =>
            p.Id != fraza.FrazaID &&
            string.Equals(p.Tekst, fraza.Tekst, StringComparison.OrdinalIgnoreCase) &&
            string.Equals(p.Znacenje, fraza.Znacenje, StringComparison.OrdinalIgnoreCase));

        return vecPostoji ? "Već imate ovu frazu s istim značenjem." : null;
    }
}

// O (Open/Closed): validator ne zna koja pravila postoje.
// Novo pravilo = nova klasa + jedna registracija, bez izmjene ovog koda.
public class ValidatorFraze(IEnumerable<PraviloFraze> pravila) : IValidatorFraze
{
    // Pravila se izvršavaju redom kojim su registrirana; vraća se prva greška
    public async Task<string?> ProvjeriAsync(Fraza fraza)
    {
        foreach (var pravilo in pravila)
        {
            var greska = await pravilo.ProvjeriAsync(fraza);
            if (greska is not null)
                return greska;
        }

        return null;
    }
}
