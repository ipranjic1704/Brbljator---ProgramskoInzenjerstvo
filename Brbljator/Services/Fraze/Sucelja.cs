using Brbljator.Models;

namespace Brbljator.Services.Fraze;

public record FrazaZahtjev(string? Tekst, string? Znacenje, string? Situacija, int JezikID);

public record FrazaPrikaz(int Id, string Tekst, string Znacenje, string? Situacija, int JezikId, string Jezik);

// Id služi da pravilo o duplikatima kod uređivanja preskoči frazu koja se uređuje
public record ParFraze(int Id, string Tekst, string Znacenje);

public record JezikPrikaz(int Id, string Naziv);

// SCRUM-20 / SCRUM-21: što je korisnik odabrao iznad tablice fraza
public record UpitFraza(int? JezikID, string? Pretraga, bool SortiranoPoJeziku);

// Id je postavljen ako je fraza spremljena, inače Greska sadrži razlog
public record RezultatDodavanja(int? Id, string? Greska);

public enum StatusIzmjene { Uspjeh, NePostoji, Neispravno }

public record RezultatIzmjene(StatusIzmjene Status, string? Greska = null);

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

    // Fraza koju EF prati, da se izmjena spremi sa SpremiAsync
    Task<Fraza?> ZaIzmjenuAsync(int userId, int frazaId);

    Task SpremiAsync();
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
    Task<List<FrazaPrikaz>> PopisAsync(int userId, UpitFraza upit);
    Task<RezultatDodavanja> DodajAsync(int userId, FrazaZahtjev zahtjev);
    Task<RezultatIzmjene> UrediAsync(int userId, int frazaId, FrazaZahtjev zahtjev);
    Task<bool> ObrisiAsync(int userId, int frazaId);
}
