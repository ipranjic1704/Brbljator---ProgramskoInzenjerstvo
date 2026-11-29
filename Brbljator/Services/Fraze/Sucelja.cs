using Brbljator.Models;

namespace Brbljator.Services.Fraze;

public record FrazaZahtjev(string? Tekst, string? Znacenje, string? Situacija, int JezikID);

public record FrazaPrikaz(int Id, string Tekst, string Znacenje, string? Situacija, string Jezik);

public record ParFraze(string Tekst, string Znacenje);

public record JezikPrikaz(int Id, string Naziv);

// Id je postavljen ako je fraza spremljena, inače Greska sadrži razlog
public record RezultatDodavanja(int? Id, string? Greska);

// I (Interface Segregation): čitanje i pisanje su odvojeni,
// pa klasa koja samo čita ne ovisi o metodama za spremanje.
public interface IFrazaCitanje
{
    Task<List<FrazaPrikaz>> ZaKorisnikaAsync(int userId);
    Task<List<ParFraze>> ParoviAsync(int userId, int jezikId);
}

public interface IFrazaPisanje
{
    Task DodajAsync(Fraza fraza);
}

public interface IJezikCitanje
{
    Task<List<JezikPrikaz>> SviAsync();
    Task<bool> PostojiAsync(int jezikId);
}

public interface IValidatorFraze
{
    Task<string?> ProvjeriAsync(Fraza fraza);
}

public interface IFrazaServis
{
    Task<List<FrazaPrikaz>> PopisAsync(int userId);
    Task<RezultatDodavanja> DodajAsync(int userId, FrazaZahtjev zahtjev);
}
