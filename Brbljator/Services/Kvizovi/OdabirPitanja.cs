using Brbljator.Models;

namespace Brbljator.Services.Kvizovi;

// STRATEGY (ponašajni obrazac)
// Problem: fraze za kviz birale su se samo nasumično, a SCRUM-24 traži da korisnik "uči na greškama".
// Dodavanje if (nacin == ...) u kod koji sastavlja kviz raslo bi sa svakim novim načinom odabira.
// Rješenje: svaki način odabira je zasebna, zamjenjiva klasa s istim sučeljem.
// Korisnik bira način u kviz.html, KvizFasada uzme odgovarajuću strategiju,
// a sastavljanje kviza (SastavljacKviza) ostaje isto.
public interface IOdabirPitanja
{
    NacinOdabira Nacin { get; }

    // Vraća sve fraze poredane po prioritetu; sastavljač uzme prvih N
    Task<IEnumerable<Fraza>> PoredajAsync(int userId, int jezikId, List<Fraza> fraze);
}

public class NasumicanOdabir : IOdabirPitanja
{
    public NacinOdabira Nacin => NacinOdabira.Nasumicno;

    public Task<IEnumerable<Fraza>> PoredajAsync(int userId, int jezikId, List<Fraza> fraze) =>
        Task.FromResult<IEnumerable<Fraza>>(Mijesalica.Promijesaj(fraze));
}

// Prvo fraze na koje je korisnik najčešće odgovorio netočno
public class OdabirPoGreskama(IKvizPodaci podaci) : IOdabirPitanja
{
    public NacinOdabira Nacin => NacinOdabira.PoGreskama;

    public async Task<IEnumerable<Fraza>> PoredajAsync(int userId, int jezikId, List<Fraza> fraze)
    {
        var greske = await podaci.GreskePoFraziAsync(userId, jezikId);

        // Miješanje prije sortiranja: fraze s istim brojem grešaka dolaze nasumičnim redom
        return Mijesalica.Promijesaj(fraze)
            .OrderByDescending(f => greske.GetValueOrDefault(f.FrazaID));
    }
}
