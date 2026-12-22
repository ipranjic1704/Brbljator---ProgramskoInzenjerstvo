namespace Brbljator.Services.Prijatelji;

// SCRUM-77, SCRUM-78: pretraga korisnika i slanje/prihvaćanje zahtjeva za prijateljstvo.
// Ista ideja kao PravilaRacuna: sva pravila na jednom mjestu, bez ovisnosti o bazi,
// pa ih mogu koristiti i kontroler i servis i testovi.
// Svaka Provjeri* metoda vraća null ako je sve u redu, inače poruku za korisnika.

public enum StatusPrijateljstva
{
    Zatrazeno,
    Prihvaceno,
    Odbijeno
}

public static class PravilaPrijateljstva
{
    public const int NajkraciUpit = 2;
    public const int NajduljiUpit = 50;

    // SCRUM-77: pretraga po korisničkom imenu
    // Isti oblik zapisa kao PravilaRacuna.NormalizirajIme, da se upit i spremljeno ime poklope
    public static string NormalizirajUpit(string upit) => upit.Trim().ToLowerInvariant();

    public static string? ProvjeriUpit(string upit)
    {
        var ocisceno = upit.Trim();

        if (ocisceno.Length < NajkraciUpit)
            return $"Upišite barem {NajkraciUpit} znaka za pretragu.";

        return ocisceno.Length > NajduljiUpit
            ? $"Upit smije imati najviše {NajduljiUpit} znakova."
            : null;
    }

    // Prijateljstvo je uzajamno, pa par (1, 2) i par (2, 1) moraju biti isti redak u bazi.
    // Uvijek se sprema uređeni par, čime nestaje mogućnost dvostrukog zapisa.
    public static (int Manji, int Veci) Par(int prviId, int drugiId) =>
        prviId < drugiId ? (prviId, drugiId) : (drugiId, prviId);

    // SCRUM-78: slanje zahtjeva
    // postojeci je status već spremljenog prijateljstva ili null ako veze još nema
    public static string? ProvjeriZahtjev(int posiljateljId, int primateljId, StatusPrijateljstva? postojeci)
    {
        if (posiljateljId == primateljId)
            return "Ne možete dodati sami sebe.";

        return postojeci switch
        {
            StatusPrijateljstva.Prihvaceno => "Već ste prijatelji.",
            StatusPrijateljstva.Zatrazeno => "Zahtjev je već poslan i čeka odgovor.",
            // Odbijen zahtjev smije se poslati ponovno
            _ => null
        };
    }

    // SCRUM-78: prihvaćanje zahtjeva
    // Na zahtjev smije odgovoriti samo onaj kome je poslan, inače bi pošiljatelj
    // mogao sam sebi odobriti prijateljstvo.
    public static string? ProvjeriOdgovor(int primateljId, int prijavljeniId, StatusPrijateljstva status)
    {
        if (status != StatusPrijateljstva.Zatrazeno)
            return "Nema zahtjeva koji čeka odgovor.";

        return primateljId != prijavljeniId
            ? "Na zahtjev smije odgovoriti samo primatelj."
            : null;
    }
}
