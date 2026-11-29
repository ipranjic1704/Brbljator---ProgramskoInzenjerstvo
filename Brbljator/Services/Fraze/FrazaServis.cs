using Brbljator.Models;

namespace Brbljator.Services.Fraze;

// S: priprema podataka i redoslijed koraka, bez HTTP-a i bez upita na bazu
// D (Dependency Inversion): ovisi samo o sučeljima
public class FrazaServis(IFrazaCitanje citanje, IFrazaPisanje pisanje, IValidatorFraze validator) : IFrazaServis
{
    public Task<List<FrazaPrikaz>> PopisAsync(int userId) => citanje.ZaKorisnikaAsync(userId);

    public async Task<RezultatDodavanja> DodajAsync(int userId, FrazaZahtjev zahtjev)
    {
        var fraza = new Fraza
        {
            UserID = userId,
            JezikID = zahtjev.JezikID,
            Tekst = zahtjev.Tekst?.Trim() ?? "",
            Znacenje = zahtjev.Znacenje?.Trim() ?? "",
            Situacija = string.IsNullOrWhiteSpace(zahtjev.Situacija) ? null : zahtjev.Situacija.Trim()
        };

        var greska = await validator.ProvjeriAsync(fraza);
        if (greska is not null)
            return new RezultatDodavanja(null, greska);

        await pisanje.DodajAsync(fraza);
        return new RezultatDodavanja(fraza.FrazaID, null);
    }
}
