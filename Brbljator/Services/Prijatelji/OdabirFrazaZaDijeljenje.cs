using Brbljator.Models;

namespace Brbljator.Services.Prijatelji;

// SCRUM-79, SCRUM-80: odabir fraza za dijeljenje i kopiranje fraza prijatelju.
// Problem: prijatelju se smije poslati samo ono što on još nema, inače mu se baza
// napuni duplikatima i kvizovi postanu ponavljanje istog pitanja.
// Rješenje: priprema kopija je čista funkcija nad dvije liste – ulazi odabrane fraze
// i fraze primatelja, izlaze nove fraze spremne za Add() i izvještaj za korisnika.
// Bez EF-a, pa se ponašanje može testirati bez baze.

// Izvještaj se vraća korisniku ("Kopirano 3, preskočeno 2 jer ih prijatelj već ima")
public record IzvjestajDijeljenja(List<Fraza> Kopije, int PreskoceniDuplikati, int PreskoceneObrisane)
{
    public int Kopirano => Kopije.Count;
}

public static class OdabirFrazaZaDijeljenje
{
    // Usporedba je u memoriji jer SQLite ne zna usporediti velika i mala slova poput Č i č
    // (isti razlog kao u PraviloBezDuplikata).
    private static string Kljuc(Fraza f) =>
        $"{f.JezikID}|{f.Tekst.Trim().ToLowerInvariant()}|{f.Znacenje.Trim().ToLowerInvariant()}";

    public static IzvjestajDijeljenja Pripremi(
        int primateljId,
        IEnumerable<Fraza> odabrane,
        IEnumerable<Fraza> primateljeve)
    {
        // Obrisane fraze primatelja i dalje zauzimaju "mjesto": ne kopiramo ih ponovno,
        // jer bi inače ista fraza postojala dvaput kad primatelj vrati staru.
        var vecIma = primateljeve.Select(Kljuc).ToHashSet();

        var kopije = new List<Fraza>();
        var duplikati = 0;
        var obrisane = 0;

        foreach (var fraza in odabrane)
        {
            // Obrisana fraza pošiljatelja ne dijeli se dalje
            if (fraza.Obrisana)
            {
                obrisane++;
                continue;
            }

            var kljuc = Kljuc(fraza);

            // HashSet.Add vraća false ako je ključ već unutra, pa isti poziv
            // hvata i duplikate kod primatelja i duplikate unutar samog odabira
            if (!vecIma.Add(kljuc))
            {
                duplikati++;
                continue;
            }

            // Nova fraza, a ne ista instanca: primatelj je njezin vlasnik i smije je uređivati
            kopije.Add(new Fraza
            {
                UserID = primateljId,
                JezikID = fraza.JezikID,
                Tekst = fraza.Tekst.Trim(),
                Znacenje = fraza.Znacenje.Trim(),
                Situacija = fraza.Situacija,
                DatumUnosa = DateTime.UtcNow
            });
        }

        return new IzvjestajDijeljenja(kopije, duplikati, obrisane);
    }
}
