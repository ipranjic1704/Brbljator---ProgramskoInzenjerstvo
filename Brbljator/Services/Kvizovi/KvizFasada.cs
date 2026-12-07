using Brbljator.Models;

namespace Brbljator.Services.Kvizovi;

// FACADE (strukturni obrazac)
// Problem: KvizoviController je sam radio s bazom, birao fraze, slagao pitanja za svaki tip,
// provjeravao odgovore, otvarao transakciju i pozivao reakcije na završen kviz (~200 linija).
// Rješenje: fasada je jedna jednostavna ulazna točka u podsustav kviza. Kontroler zna samo za tri metode,
// a fasada zna koga treba pitati i kojim redom. Pravi posao i dalje rade podsustavi:
//   IKvizPodaci (baza), IOdabirPitanja (Strategy), SastavljacKviza (Factory Method),
//   ProvjeraOdgovora (provjera odgovora), IReakcijaNaZavrsenKviz (Observer, Ivanov dio).
public class KvizFasada(
    IKvizPodaci podaci,
    IEnumerable<IOdabirPitanja> odabiri,
    IEnumerable<SastavljacKviza> sastavljaci,
    IEnumerable<ProvjeraOdgovora> provjere,
    IEnumerable<IReakcijaNaZavrsenKviz> reakcije)
{
    // POST /api/kvizovi
    public async Task<RezultatNovogKviza> NoviAsync(int userId, NoviKvizZahtjev zahtjev)
    {
        if (zahtjev.Tip is not { } tip || !Enum.IsDefined(tip))
            return new RezultatNovogKviza(null, "Odaberite tip kviza.");

        var nacin = zahtjev.Odabir ?? NacinOdabira.Nasumicno;
        if (!Enum.IsDefined(nacin))
            return new RezultatNovogKviza(null, "Odaberite način odabira pitanja.");

        // 1. fraze iz baze
        var fraze = await podaci.FrazeAsync(userId, zahtjev.JezikID);

        // 2. STRATEGY: redoslijed fraza ovisi o načinu koji je korisnik odabrao
        var poredane = await odabiri.Single(o => o.Nacin == nacin).PoredajAsync(userId, zahtjev.JezikID, fraze);

        // 3. FACTORY METHOD: sastavljač za odabrani tip stvara pitanja
        var sastavljeno = sastavljaci.Single(s => s.Tip == tip).Sastavi(fraze, poredane, zahtjev.BrojPitanja);
        if (sastavljeno.Greska is not null)
            return new RezultatNovogKviza(null, sastavljeno.Greska);

        // 4. spremanje kviza
        var kviz = new Kviz
        {
            UserID = userId,
            JezikID = zahtjev.JezikID,
            Tip = tip,
            Pitanja = sastavljeno.Odabrane
                .Select((f, i) => new KvizFraza { FrazaID = f.FrazaID, RedniBroj = i + 1 })
                .ToList()
        };
        await podaci.DodajAsync(kviz);

        return new RezultatNovogKviza(new KvizZaPrikaz(kviz.KvizID, tip, sastavljeno.Pitanja, sastavljeno.Ponudjeni), null);
    }

    // POST /api/kvizovi/{id}/odgovori
    public async Task<RezultatOdgovora> OdgovoriAsync(int userId, int kvizId, OdgovorZahtjev zahtjev)
    {
        var kviz = await podaci.SPitanjimaAsync(kvizId, userId);
        var pitanje = kviz?.Pitanja.FirstOrDefault(p => p.FrazaID == zahtjev.FrazaID);
        if (kviz is null || pitanje is null)
            return new RezultatOdgovora(StatusOdgovora.NePostoji);

        if (pitanje.Tocno is not null)
            return new RezultatOdgovora(StatusOdgovora.VecOdgovoreno);

        // Fasada ne zna koju konkretnu provjeru koristi
        var provjera = provjere.Single(p => p.Podrzava(kviz.Tip));
        var rezultat = provjera.Provjeri(zahtjev, await PrihvaceniAsync(userId, kviz.JezikID, pitanje.Fraza));
        if (rezultat.Greska is not null)
            return new RezultatOdgovora(StatusOdgovora.Neispravno, Greska: rezultat.Greska);

        pitanje.Odgovor = rezultat.Odgovor;
        pitanje.Tocno = rezultat.Tocno;

        var zavrsen = kviz.Pitanja.All(p => p.Tocno is not null);
        if (zavrsen)
            kviz.DatumZavrsetka = DateTime.UtcNow;

        // Odgovor i reakcije na završen kviz spremaju se zajedno ili nikako
        await using var transakcija = await podaci.ZapocniTransakcijuAsync();
        await podaci.SpremiAsync();
        if (zavrsen)
        {
            // OBSERVER: obavijesti sve pretplatnike (statistika, niz učenja...) – fasada ne zna tko su
            foreach (var reakcija in reakcije)
                await reakcija.ObradiAsync(kviz);
        }
        await transakcija.CommitAsync();

        return new RezultatOdgovora(StatusOdgovora.Uspjeh, pitanje.Tocno, pitanje.Fraza.Znacenje, zavrsen);
    }

    // SCRUM-25: GET /api/kvizovi/{id}/rezultat
    public async Task<RezultatKviza?> RezultatAsync(int userId, int kvizId)
    {
        var kviz = await podaci.SPitanjimaAsync(kvizId, userId);
        if (kviz is null)
            return null;

        var pitanja = kviz.Pitanja
            .OrderBy(p => p.RedniBroj)
            .Select(p => new StavkaRezultata(p.Fraza.Tekst, p.Fraza.Znacenje, p.Odgovor, p.Tocno))
            .ToList();

        // SCRUM-65: postotak riješenosti
        var tocnih = pitanja.Count(p => p.Tocno == true);
        var postotak = pitanja.Count == 0 ? 0 : (int)Math.Round(100.0 * tocnih / pitanja.Count);

        return new RezultatKviza(kviz.Tip, kviz.DatumZavrsetka is not null, pitanja.Count, tocnih, postotak, pitanja);
    }

    // Ista fraza može imati više prijevoda – priznaje se bilo koji od njih
    private async Task<List<string>> PrihvaceniAsync(int userId, int jezikId, Fraza fraza)
    {
        var trazena = Kviz.Normaliziraj(fraza.Tekst);
        var mojeFraze = await podaci.FrazeAsync(userId, jezikId);

        return mojeFraze
            .Where(f => Kviz.Normaliziraj(f.Tekst) == trazena)
            .Select(f => f.Znacenje)
            .Append(fraza.Znacenje)
            .ToList();
    }
}
