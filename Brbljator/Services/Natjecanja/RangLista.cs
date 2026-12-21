namespace Brbljator.Services.Natjecanja;

// SCRUM-81, SCRUM-82: kreiranje natjecanja i rang lista sudionika.
// Problem: sortiranje po broju točnih nije dovoljno – dvoje ljudi često ima isti rezultat,
// pa poredak ovisi o tome kojim redom su redci stigli iz baze i mijenja se pri svakom osvježavanju.
// Rješenje: poredak je potpuno određen (točni, pa vrijeme, pa ime) i izračun mjesta
// je čista funkcija, bez baze i bez EF-a, pa se može testirati izravno.

public record RezultatSudionika(
    int UserID,
    string KorisnickoIme,
    int BrojTocnih,
    int BrojPitanja,
    TimeSpan Trajanje);

public record MjestoNaRangListi(
    int Mjesto,
    int UserID,
    string KorisnickoIme,
    int BrojTocnih,
    int BrojPitanja,
    TimeSpan Trajanje,
    double Postotak);

public static class RangLista
{
    public static double Postotak(int tocnih, int pitanja) =>
        // Kviz bez pitanja ne smije srušiti prikaz dijeljenjem s nulom
        pitanja <= 0 ? 0 : Math.Round(100.0 * tocnih / pitanja, 1);

    // Mjesta se dodjeljuju kao u sportu: 1, 2, 2, 4 – dvoje izjednačenih dijeli mjesto,
    // a sljedeći preskače onoliko mjesta koliko ih je bilo izjednačeno.
    public static List<MjestoNaRangListi> Poredaj(IEnumerable<RezultatSudionika> rezultati)
    {
        var poredani = rezultati
            .OrderByDescending(r => r.BrojTocnih)
            .ThenBy(r => r.Trajanje)
            // Ime na kraju: bez njega bi dvoje s istim rezultatom i vremenom
            // mijenjalo poredak pri svakom dohvatu
            .ThenBy(r => r.KorisnickoIme, StringComparer.OrdinalIgnoreCase)
            .ToList();

        var lista = new List<MjestoNaRangListi>(poredani.Count);
        var mjesto = 0;

        for (var i = 0; i < poredani.Count; i++)
        {
            var r = poredani[i];

            // Izjednačeni su samo oni s istim brojem točnih i istim vremenom;
            // abecedni redoslijed ne razdvaja mjesta.
            var izjednacenSPrethodnim = i > 0
                && poredani[i - 1].BrojTocnih == r.BrojTocnih
                && poredani[i - 1].Trajanje == r.Trajanje;

            if (!izjednacenSPrethodnim)
                mjesto = i + 1;

            lista.Add(new MjestoNaRangListi(
                mjesto, r.UserID, r.KorisnickoIme, r.BrojTocnih, r.BrojPitanja, r.Trajanje,
                Postotak(r.BrojTocnih, r.BrojPitanja)));
        }

        return lista;
    }
}
