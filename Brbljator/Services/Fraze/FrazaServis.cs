using Brbljator.Models;

namespace Brbljator.Services.Fraze;

// S: priprema podataka i redoslijed koraka, bez HTTP-a i bez upita na bazu
// D (Dependency Inversion): ovisi samo o sučeljima
public class FrazaServis(IFrazaCitanje citanje, IFrazaPisanje pisanje, IValidatorFraze validator) : IFrazaServis
{
    // DECORATOR: filtri se slažu prema onome što je korisnik odabrao.
    // Dekoratori nastaju ovdje, a ne u DI spremniku, jer svaki ovisi o vrijednostima iz zahtjeva.
    public Task<List<FrazaPrikaz>> PopisAsync(int userId, UpitFraza upit)
    {
        IPopisFraza popis = new SveFraze(citanje);

        if (upit.JezikID is { } jezikId)
            popis = new FilterPoJeziku(popis, jezikId);

        if (!string.IsNullOrWhiteSpace(upit.Pretraga))
            popis = new FilterPretrage(popis, upit.Pretraga.Trim());

        if (upit.SortiranoPoJeziku)
            popis = new SortiranjePoJeziku(popis);

        return popis.DohvatiAsync(userId);
    }

    public async Task<RezultatDodavanja> DodajAsync(int userId, FrazaZahtjev zahtjev)
    {
        var fraza = Pripremi(userId, zahtjev);

        var greska = await validator.ProvjeriAsync(fraza);
        if (greska is not null)
            return new RezultatDodavanja(null, greska);

        await pisanje.DodajAsync(fraza);
        return new RezultatDodavanja(fraza.FrazaID, null);
    }

    // SCRUM-51: uređivanje prolazi kroz ista pravila kao i dodavanje
    public async Task<RezultatIzmjene> UrediAsync(int userId, int frazaId, FrazaZahtjev zahtjev)
    {
        var fraza = await pisanje.ZaIzmjenuAsync(userId, frazaId);
        if (fraza is null)
            return new RezultatIzmjene(StatusIzmjene.NePostoji);

        // Provjerava se kopija, da se praćena fraza ne promijeni ako unos nije ispravan
        var izmjena = Pripremi(userId, zahtjev);
        izmjena.FrazaID = frazaId;

        var greska = await validator.ProvjeriAsync(izmjena);
        if (greska is not null)
            return new RezultatIzmjene(StatusIzmjene.Neispravno, greska);

        fraza.JezikID = izmjena.JezikID;
        fraza.Tekst = izmjena.Tekst;
        fraza.Znacenje = izmjena.Znacenje;
        fraza.Situacija = izmjena.Situacija;
        await pisanje.SpremiAsync();

        return new RezultatIzmjene(StatusIzmjene.Uspjeh);
    }

    // SCRUM-52: fraza se samo označi kao obrisana, da rezultati starih kvizova ostanu točni
    public async Task<bool> ObrisiAsync(int userId, int frazaId)
    {
        var fraza = await pisanje.ZaIzmjenuAsync(userId, frazaId);
        if (fraza is null)
            return false;

        fraza.Obrisana = true;
        await pisanje.SpremiAsync();
        return true;
    }

    private static Fraza Pripremi(int userId, FrazaZahtjev zahtjev) => new()
    {
        UserID = userId,
        JezikID = zahtjev.JezikID,
        Tekst = zahtjev.Tekst?.Trim() ?? "",
        Znacenje = zahtjev.Znacenje?.Trim() ?? "",
        Situacija = string.IsNullOrWhiteSpace(zahtjev.Situacija) ? null : zahtjev.Situacija.Trim()
    };
}
