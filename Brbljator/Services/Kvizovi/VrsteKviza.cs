using Brbljator.Models;

namespace Brbljator.Services.Kvizovi;

// Ocjena odgovora: ili je Tocno postavljen, ili Greska objašnjava zašto se ne može ocijeniti
public record Ocjena(bool? Tocno, string? Odgovor, string? Greska);

// L (Liskov): svaka vrsta kviza poštuje isti ugovor i servis ih koristi bez provjere tipa:
//  - ProvjeriFraze vraća null ili poruku, ne baca iznimku
//  - Pitanje uvijek vraća ID i tekst fraze
//  - Ocijeni vraća točno jedno od: Tocno ili Greska
//  - nijedna metoda ne mijenja fraze
public abstract class VrstaKviza
{
    public abstract TipKviza Tip { get; }

    public virtual int NajmanjePitanja => 1;

    public virtual string? ProvjeriFraze(List<Fraza> fraze) =>
        fraze.Count == 0 ? "Nemate nijednu frazu za odabrani jezik." : null;

    public virtual PitanjePrikaz Pitanje(Fraza fraza, List<Fraza> sve) =>
        new(fraza.FrazaID, fraza.Tekst, null, null);

    // Zajednički popis ponuđenih odgovora (koristi ga samo povezivanje)
    public virtual string[]? Ponudjeni(List<Fraza> odabrane) => null;

    public abstract Ocjena Ocijeni(OdgovorZahtjev zahtjev, Fraza fraza, List<Fraza> sve);

    protected static string[] Znacenja(List<Fraza> fraze) =>
        fraze.Select(f => f.Znacenje).Distinct(StringComparer.CurrentCultureIgnoreCase).ToArray();
}

public class FlipCardKviz : VrstaKviza
{
    public override TipKviza Tip => TipKviza.FlipCard;

    // Jedina vrsta kod koje se točan odgovor šalje unaprijed
    public override PitanjePrikaz Pitanje(Fraza fraza, List<Fraza> sve) =>
        new(fraza.FrazaID, fraza.Tekst, fraza.Znacenje, null);

    // Korisnik sam procjenjuje je li znao
    public override Ocjena Ocijeni(OdgovorZahtjev zahtjev, Fraza fraza, List<Fraza> sve) =>
        zahtjev.Znam is { } znam
            ? new Ocjena(znam, null, null)
            : new Ocjena(null, null, "Označite znate li frazu.");
}

// Zajedničko ocjenjivanje za vrste kod kojih odgovor provjerava server
public abstract class KvizSTekstualnimOdgovorom : VrstaKviza
{
    public override Ocjena Ocijeni(OdgovorZahtjev zahtjev, Fraza fraza, List<Fraza> sve)
    {
        var odgovor = zahtjev.Odgovor?.Trim() ?? "";
        if (odgovor.Length is 0 or > 300)
            return new Ocjena(null, null, "Unesite odgovor (najviše 300 znakova).");

        // Ista fraza može imati više prijevoda – priznaje se bilo koji od njih
        var trazena = Kviz.Normaliziraj(fraza.Tekst);
        var tocno = sve
            .Where(f => Kviz.Normaliziraj(f.Tekst) == trazena)
            .Select(f => f.Znacenje)
            .Append(fraza.Znacenje)
            .Select(Kviz.Normaliziraj)
            .Contains(Kviz.Normaliziraj(odgovor));

        return new Ocjena(tocno, odgovor, null);
    }
}

public class UpisivanjeKviz : KvizSTekstualnimOdgovorom
{
    public override TipKviza Tip => TipKviza.Upisivanje;
}

public class AbcdKviz : KvizSTekstualnimOdgovorom
{
    private const int BrojOpcija = 4;

    public override TipKviza Tip => TipKviza.Abcd;

    public override string? ProvjeriFraze(List<Fraza> fraze) =>
        base.ProvjeriFraze(fraze)
        ?? (Znacenja(fraze).Length < BrojOpcija
            ? "Za ABCD kviz trebaju barem 4 fraze s različitim prijevodima."
            : null);

    // Točan prijevod + 3 netočna, izmiješano
    public override PitanjePrikaz Pitanje(Fraza fraza, List<Fraza> sve)
    {
        var tekst = Kviz.Normaliziraj(fraza.Tekst);

        // Drugi prijevodi iste fraze ne smiju se ponuditi kao "netočni"
        var zabranjeni = sve
            .Where(f => Kviz.Normaliziraj(f.Tekst) == tekst)
            .Select(f => Kviz.Normaliziraj(f.Znacenje))
            .ToHashSet();

        var netocni = Mijesanje.Promijesaj(Znacenja(sve).Where(z => !zabranjeni.Contains(Kviz.Normaliziraj(z))))
            .Take(BrojOpcija - 1);

        return new(fraza.FrazaID, fraza.Tekst, null, Mijesanje.Promijesaj(netocni.Append(fraza.Znacenje)));
    }
}

public class PovezivanjeKviz : KvizSTekstualnimOdgovorom
{
    public override TipKviza Tip => TipKviza.Povezivanje;

    public override int NajmanjePitanja => 2;

    public override string? ProvjeriFraze(List<Fraza> fraze) =>
        base.ProvjeriFraze(fraze)
        ?? (Znacenja(fraze).Length < 2
            ? "Za povezivanje trebaju barem 2 fraze s različitim prijevodima."
            : null);

    // Prijevodi se šalju izmiješani, odvojeno od fraza
    public override string[]? Ponudjeni(List<Fraza> odabrane) =>
        Mijesanje.Promijesaj(odabrane.Select(f => f.Znacenje));
}

public static class Mijesanje
{
    public static T[] Promijesaj<T>(IEnumerable<T> izvor)
    {
        var niz = izvor.ToArray();
        Random.Shared.Shuffle(niz);
        return niz;
    }
}
