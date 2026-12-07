using System.Text.RegularExpressions;

namespace Brbljator.Services.Prijava;

// SCRUM-38: pravila za korisničko ime, e-mail i lozinku na jednom mjestu.
// Koriste ih i KorisnikBuilder (Builder) i IzmjenaRacuna (Template Method).
// Svaka metoda vraća null ako je vrijednost ispravna, inače poruku za korisnika.
public static partial class PravilaRacuna
{
    public const int NajkraceIme = 3;
    public const int NajduljeIme = 50;
    public const int NajduljiEmail = 100;
    public const int NajkracaLozinka = 6;
    public const int NajduljaLozinka = 100;

    // Samo slova bez dijakritika: SQLite usporedbu velikih i malih slova radi samo za A–Z
    [GeneratedRegex("^[A-Za-z0-9._-]+$")]
    private static partial Regex DozvoljenoIme();

    [GeneratedRegex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$")]
    private static partial Regex OblikEmaila();

    public static string? ProvjeriIme(string ime) =>
        ime.Length < NajkraceIme || ime.Length > NajduljeIme || !DozvoljenoIme().IsMatch(ime)
            ? $"Korisničko ime mora imati {NajkraceIme}–{NajduljeIme} znakova: slova bez dijakritika, brojke, točka, crtica ili podvlaka."
            : null;

    public static string? ProvjeriEmail(string email) =>
        email.Length > NajduljiEmail || !OblikEmaila().IsMatch(email)
            ? "Unesite ispravnu e-mail adresu."
            : null;

    public static string? ProvjeriLozinku(string lozinka)
    {
        if (lozinka.Length < NajkracaLozinka || lozinka.Length > NajduljaLozinka)
            return $"Lozinka mora imati {NajkracaLozinka}–{NajduljaLozinka} znakova.";

        if (!lozinka.Any(char.IsLetter) || !lozinka.Any(char.IsDigit))
            return "Lozinka mora sadržavati barem jedno slovo i jednu brojku.";

        return null;
    }

    // Isti oblik zapisa pri registraciji i pri izmjeni profila
    public static string NormalizirajIme(string ime) => ime.Trim();
    public static string NormalizirajEmail(string email) => email.Trim().ToLowerInvariant();
}
