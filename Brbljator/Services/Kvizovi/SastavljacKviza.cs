using Brbljator.Models;
using Brbljator.Services.Postavke;

namespace Brbljator.Services.Kvizovi;

// Izabrane fraze, pitanja za preglednik i (samo kod povezivanja) ponuđeni prijevodi
public record SastavljeniKviz(List<Fraza> Odabrane, List<PitanjeKviza> Pitanja, string[]? Ponudjeni, string? Greska);

// FACTORY METHOD (kreacijski obrazac)
// Problem: KvizoviController je imao logiku za svaki tip kviza razbacanu na četiri mjesta
// (switch za minimalni broj fraza, "znacenje samo za FlipCard", "opcije samo za ABCD",
// "ponuđeni samo za povezivanje"). Novi tip kviza značio je izmjenu na svim tim mjestima.
// Rješenje: zajednički tijek sastavljanja je u nadklasi (Sastavi), a KOJE pitanje nastaje
// odlučuje podklasa kroz metodu KreirajPitanje. Novi tip kviza = nova podklasa + jedna registracija.
public abstract class SastavljacKviza
{
    public abstract TipKviza Tip { get; }

    // Koliko različitih prijevoda tip kviza treba i što reći ako ih nema dovoljno
    protected virtual int TrebaPrijevoda => 1;
    protected virtual string PorukaPremaloFraza => "Nemate dovoljno fraza za ovaj tip kviza.";
    protected virtual int NajmanjePitanja => 1;

    // poredane = sve fraze redom kojim ih je posložila strategija odabira (IOdabirPitanja)
    public SastavljeniKviz Sastavi(List<Fraza> sve, IEnumerable<Fraza> poredane, int? trazeniBroj)
    {
        if (sve.Count == 0)
            return Greska("Nemate nijednu frazu za odabrani jezik.");

        var znacenja = sve.Select(f => f.Znacenje).Distinct(StringComparer.CurrentCultureIgnoreCase).ToArray();
        if (znacenja.Length < TrebaPrijevoda)
            return Greska(PorukaPremaloFraza);

        // SINGLETON (Ivanov dio): zadani i najveći broj pitanja iz zajedničkih postavki
        var postavke = PostavkeBrbljatora.Instance;
        var broj = Math.Clamp(trazeniBroj ?? postavke.ZadaniBrojPitanja, NajmanjePitanja, postavke.NajvisePitanja);

        // Ista fraza (isti tekst) pojavljuje se najviše jednom
        var odabrane = poredane
            .DistinctBy(f => Kviz.Normaliziraj(f.Tekst))
            .Take(broj)
            .ToList();

        // Nadklasa ne zna kakvo pitanje nastaje – to odlučuje podklasa
        var pitanja = odabrane.Select(f => KreirajPitanje(f, sve, znacenja)).ToList();

        return new SastavljeniKviz(odabrane, pitanja, Ponudjeni(odabrane), null);
    }

    // Factory method
    protected abstract PitanjeKviza KreirajPitanje(Fraza fraza, List<Fraza> sve, string[] znacenja);

    protected virtual string[]? Ponudjeni(List<Fraza> odabrane) => null;

    private static SastavljeniKviz Greska(string poruka) => new([], [], null, poruka);
}

public class FlipCardSastavljac : SastavljacKviza
{
    public override TipKviza Tip => TipKviza.FlipCard;

    // Točan odgovor šalje se unaprijed samo za FlipCard (korisnik sam procjenjuje je li znao)
    protected override PitanjeKviza KreirajPitanje(Fraza fraza, List<Fraza> sve, string[] znacenja) =>
        new(fraza.FrazaID, fraza.Tekst, fraza.Znacenje, null);
}

public class UpisivanjeSastavljac : SastavljacKviza
{
    public override TipKviza Tip => TipKviza.Upisivanje;

    protected override PitanjeKviza KreirajPitanje(Fraza fraza, List<Fraza> sve, string[] znacenja) =>
        new(fraza.FrazaID, fraza.Tekst, null, null);
}

public class AbcdSastavljac : SastavljacKviza
{
    private static int BrojOpcija => PostavkeBrbljatora.Instance.BrojOpcijaAbcd;

    public override TipKviza Tip => TipKviza.Abcd;
    protected override int TrebaPrijevoda => BrojOpcija;
    protected override string PorukaPremaloFraza => $"Za ABCD kviz trebaju barem {BrojOpcija} fraze s različitim prijevodima.";

    // Točan prijevod + netočni, izmiješano
    protected override PitanjeKviza KreirajPitanje(Fraza fraza, List<Fraza> sve, string[] znacenja)
    {
        var tekst = Kviz.Normaliziraj(fraza.Tekst);

        // Drugi prijevodi iste fraze ne smiju se ponuditi kao "netočni"
        var zabranjeni = sve
            .Where(f => Kviz.Normaliziraj(f.Tekst) == tekst)
            .Select(f => Kviz.Normaliziraj(f.Znacenje))
            .ToHashSet();

        var netocni = Mijesalica.Promijesaj(znacenja.Where(z => !zabranjeni.Contains(Kviz.Normaliziraj(z))))
            .Take(BrojOpcija - 1);

        return new(fraza.FrazaID, fraza.Tekst, null, Mijesalica.Promijesaj(netocni.Append(fraza.Znacenje)));
    }
}

public class PovezivanjeSastavljac : SastavljacKviza
{
    public override TipKviza Tip => TipKviza.Povezivanje;
    protected override int TrebaPrijevoda => 2;
    protected override string PorukaPremaloFraza => "Za povezivanje trebaju barem 2 fraze s različitim prijevodima.";
    protected override int NajmanjePitanja => 2;

    protected override PitanjeKviza KreirajPitanje(Fraza fraza, List<Fraza> sve, string[] znacenja) =>
        new(fraza.FrazaID, fraza.Tekst, null, null);

    // Prijevodi se šalju izmiješani, odvojeno od fraza
    protected override string[] Ponudjeni(List<Fraza> odabrane) =>
        Mijesalica.Promijesaj(odabrane.Select(f => f.Znacenje));
}

public static class Mijesalica
{
    public static T[] Promijesaj<T>(IEnumerable<T> izvor)
    {
        var niz = izvor.ToArray();
        Random.Shared.Shuffle(niz);
        return niz;
    }
}
