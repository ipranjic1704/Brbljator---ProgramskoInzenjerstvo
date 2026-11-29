using Brbljator.Models;

namespace Brbljator.Services.Kvizovi;

// S: samo stvaranje kviza
// O (Open/Closed): servis ne zna koje vrste postoje, dobiva ih sve preko IEnumerable
// D (Dependency Inversion): ovisi o sučeljima i apstraktnoj klasi
public class StvaranjeKviza(
    IFrazeZaKviz fraze,
    IKvizRepozitorij kvizovi,
    IEnumerable<VrstaKviza> vrste) : IStvaranjeKviza
{
    private const int ZadaniBrojPitanja = 10;
    private const int NajvisePitanja = 20;

    public async Task<Rezultat<KvizPrikaz>> StvoriAsync(int userId, NoviKvizZahtjev zahtjev)
    {
        var vrsta = vrste.FirstOrDefault(v => v.Tip == zahtjev.Tip);
        if (vrsta is null)
            return Rezultat<KvizPrikaz>.Greska(StatusRezultata.Neispravno, "Odaberite tip kviza.");

        var sve = await fraze.DohvatiAsync(userId, zahtjev.JezikID);

        var greska = vrsta.ProvjeriFraze(sve);
        if (greska is not null)
            return Rezultat<KvizPrikaz>.Greska(StatusRezultata.Neispravno, greska);

        // Nasumičan odabir; ista fraza (isti tekst) pojavljuje se najviše jednom
        var broj = Math.Clamp(zahtjev.BrojPitanja ?? ZadaniBrojPitanja, vrsta.NajmanjePitanja, NajvisePitanja);
        var odabrane = Mijesanje.Promijesaj(sve)
            .DistinctBy(f => Kviz.Normaliziraj(f.Tekst))
            .Take(broj)
            .ToList();

        var kviz = new Kviz
        {
            UserID = userId,
            JezikID = zahtjev.JezikID,
            Tip = vrsta.Tip,
            Pitanja = odabrane.Select((f, i) => new KvizFraza { FrazaID = f.FrazaID, RedniBroj = i + 1 }).ToList()
        };
        await kvizovi.DodajAsync(kviz);

        return Rezultat<KvizPrikaz>.Uspjeh(new KvizPrikaz(
            kviz.KvizID,
            kviz.Tip,
            odabrane.Select(f => vrsta.Pitanje(f, sve)).ToList(),
            vrsta.Ponudjeni(odabrane)));
    }
}

// S: samo ocjenjivanje i bilježenje odgovora
public class OdgovaranjeNaKviz(
    IFrazeZaKviz fraze,
    IKvizRepozitorij kvizovi,
    IEnumerable<VrstaKviza> vrste) : IOdgovaranjeNaKviz
{
    public async Task<Rezultat<OdgovorPrikaz>> OdgovoriAsync(int userId, int kvizId, OdgovorZahtjev zahtjev)
    {
        var kviz = await kvizovi.NadjiAsync(kvizId, userId);

        var pitanje = kviz?.Pitanja.FirstOrDefault(p => p.FrazaID == zahtjev.FrazaID);
        if (kviz is null || pitanje is null)
            return Rezultat<OdgovorPrikaz>.Greska(StatusRezultata.NijePronadjeno, "Pitanje ne postoji.");

        if (pitanje.Tocno is not null)
            return Rezultat<OdgovorPrikaz>.Greska(StatusRezultata.VecOdgovoreno, "Na ovo pitanje već je odgovoreno.");

        var vrsta = vrste.First(v => v.Tip == kviz.Tip);
        var ocjena = vrsta.Ocijeni(zahtjev, pitanje.Fraza, await fraze.DohvatiAsync(userId, kviz.JezikID));
        if (ocjena.Tocno is not { } tocno)
            return Rezultat<OdgovorPrikaz>.Greska(StatusRezultata.Neispravno, ocjena.Greska!);

        pitanje.Tocno = tocno;
        pitanje.Odgovor = ocjena.Odgovor;

        var zavrsen = kviz.Pitanja.All(p => p.Tocno is not null);
        if (zavrsen)
            kviz.DatumZavrsetka = DateTime.UtcNow;

        await kvizovi.SpremiAsync();

        return Rezultat<OdgovorPrikaz>.Uspjeh(new OdgovorPrikaz(tocno, pitanje.Fraza.Znacenje, zavrsen));
    }
}
