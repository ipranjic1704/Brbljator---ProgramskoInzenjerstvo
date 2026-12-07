namespace Brbljator.Services.Fraze;

// DECORATOR (strukturni obrazac), SCRUM-20 i SCRUM-21
// Problem: popis fraza može se filtrirati po jeziku, pretraživati i sortirati, u bilo kojoj kombinaciji.
// Jedna metoda s parametrom za svaku opciju rasla bi sa svakom novom opcijom (if za if),
// a zasebna klasa za svaku kombinaciju dala bi 2^n klasa.
// Rješenje: svaki filtar omata prethodni popis i ima isto sučelje, pa se slažu u runtimeu:
//     new SortiranjePoJeziku(new FilterPretrage(new FilterPoJeziku(new SveFraze(repo), 1), "hello"))

// Komponenta: zajedničko sučelje osnovnog popisa i svih filtera
public interface IPopisFraza
{
    Task<List<FrazaPrikaz>> DohvatiAsync(int userId);
}

// Osnovna komponenta: sve fraze korisnika, najnovije prve
public class SveFraze(IFrazaCitanje citanje) : IPopisFraza
{
    public Task<List<FrazaPrikaz>> DohvatiAsync(int userId) => citanje.ZaKorisnikaAsync(userId);
}

// Bazni dekorator: JE popis fraza (implementira IPopisFraza) i IMA popis fraza (unutarnji)
public abstract class FilterFraza(IPopisFraza unutarnji) : IPopisFraza
{
    protected IPopisFraza Unutarnji { get; } = unutarnji;

    public abstract Task<List<FrazaPrikaz>> DohvatiAsync(int userId);
}

// SCRUM-53: samo fraze odabranog jezika
public class FilterPoJeziku(IPopisFraza unutarnji, int jezikId) : FilterFraza(unutarnji)
{
    public override async Task<List<FrazaPrikaz>> DohvatiAsync(int userId)
    {
        var fraze = await Unutarnji.DohvatiAsync(userId);   // delegiraj...
        return fraze.Where(f => f.JezikId == jezikId).ToList();   // ...pa dodaj svoje
    }
}

// SCRUM-56: pretraga po tekstu i prijevodu
// Usporedba je u memoriji jer SQLite ne zna izjednačiti velika i mala slova poput Č i č
public class FilterPretrage(IPopisFraza unutarnji, string pojam) : FilterFraza(unutarnji)
{
    public override async Task<List<FrazaPrikaz>> DohvatiAsync(int userId)
    {
        var fraze = await Unutarnji.DohvatiAsync(userId);
        return fraze
            .Where(f => f.Tekst.Contains(pojam, StringComparison.CurrentCultureIgnoreCase) ||
                        f.Znacenje.Contains(pojam, StringComparison.CurrentCultureIgnoreCase))
            .ToList();
    }
}

// SCRUM-20: sortiranje po jeziku, unutar jezika abecedno
public class SortiranjePoJeziku(IPopisFraza unutarnji) : FilterFraza(unutarnji)
{
    public override async Task<List<FrazaPrikaz>> DohvatiAsync(int userId)
    {
        var fraze = await Unutarnji.DohvatiAsync(userId);
        return fraze
            .OrderBy(f => f.Jezik, StringComparer.CurrentCulture)
            .ThenBy(f => f.Tekst, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
    }
}
