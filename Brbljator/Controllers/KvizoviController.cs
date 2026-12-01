using System.Security.Claims;
using Brbljator.Data;
using Brbljator.Models;
using Brbljator.Services.Kvizovi;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Brbljator.Controllers;

public record NoviKvizZahtjev(TipKviza? Tip, int JezikID, int? BrojPitanja);

[ApiController]
[Route("api/kvizovi")]
[Authorize]
public class KvizoviController(
    BrbljatorDbContext db,
    IEnumerable<ProvjeraOdgovora> provjere,
    IEnumerable<IReakcijaNaZavrsenKviz> reakcije) : ControllerBase
{
    private const int ZadaniBrojPitanja = 10;
    private const int NajvisePitanja = 20;
    private const int BrojOpcija = 4;

    private int MojId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    // POST /api/kvizovi – stvara kviz i vraća sva pitanja odjednom
    [HttpPost]
    public async Task<IActionResult> Novi(NoviKvizZahtjev zahtjev)
    {
        if (zahtjev.Tip is not { } tip || !Enum.IsDefined(tip))
            return BadRequest(new { poruka = "Odaberite tip kviza." });

        // Jedan upit za sve fraze (zahtjev: kviz se učitava za najviše 2 sekunde)
        var fraze = await db.Fraze
            .AsNoTracking()
            .Where(f => f.UserID == MojId && f.JezikID == zahtjev.JezikID && !f.Obrisana)
            .ToListAsync();

        var znacenja = fraze.Select(f => f.Znacenje).Distinct(StringComparer.CurrentCultureIgnoreCase).ToArray();

        var greska = tip switch
        {
            _ when fraze.Count == 0 => "Nemate nijednu frazu za odabrani jezik.",
            TipKviza.Abcd when znacenja.Length < BrojOpcija => "Za ABCD kviz trebaju barem 4 fraze s različitim prijevodima.",
            TipKviza.Povezivanje when znacenja.Length < 2 => "Za povezivanje trebaju barem 2 fraze s različitim prijevodima.",
            _ => null
        };
        if (greska is not null)
            return BadRequest(new { poruka = greska });

        // Nasumičan odabir; ista fraza (isti tekst) pojavljuje se najviše jednom
        var broj = Math.Clamp(zahtjev.BrojPitanja ?? ZadaniBrojPitanja,
            tip == TipKviza.Povezivanje ? 2 : 1, NajvisePitanja);
        var odabrane = Promijesaj(fraze)
            .DistinctBy(f => Kviz.Normaliziraj(f.Tekst))
            .Take(broj)
            .ToList();

        var kviz = new Kviz
        {
            UserID = MojId,
            JezikID = zahtjev.JezikID,
            Tip = tip,
            Pitanja = odabrane.Select((f, i) => new KvizFraza { FrazaID = f.FrazaID, RedniBroj = i + 1 }).ToList()
        };
        db.Kvizovi.Add(kviz);
        await db.SaveChangesAsync();

        // Točan odgovor šalje se unaprijed samo za FlipCard
        var pitanja = odabrane.Select(f => new
        {
            frazaId = f.FrazaID,
            tekst = f.Tekst,
            znacenje = tip == TipKviza.FlipCard ? f.Znacenje : null,
            opcije = tip == TipKviza.Abcd ? Opcije(f, fraze, znacenja) : null
        });

        // Kod povezivanja prijevodi se šalju izmiješani, odvojeno od fraza
        var ponudjeni = tip == TipKviza.Povezivanje
            ? Promijesaj(odabrane.Select(f => f.Znacenje))
            : null;

        return StatusCode(StatusCodes.Status201Created, new { id = kviz.KvizID, tip, pitanja, ponudjeni });
    }

    // POST /api/kvizovi/{id}/odgovori – provjera jednog odgovora
    [HttpPost("{id:int}/odgovori")]
    public async Task<IActionResult> Odgovori(int id, OdgovorZahtjev zahtjev)
    {
        var kviz = await db.Kvizovi
            .Include(k => k.Pitanja)
            .ThenInclude(p => p.Fraza)
            .FirstOrDefaultAsync(k => k.KvizID == id && k.UserID == MojId);

        var pitanje = kviz?.Pitanja.FirstOrDefault(p => p.FrazaID == zahtjev.FrazaID);
        if (kviz is null || pitanje is null)
            return NotFound(new { poruka = "Pitanje ne postoji." });

        if (pitanje.Tocno is not null)
            return Conflict(new { poruka = "Na ovo pitanje već je odgovoreno." });

        // L: kontroler ne zna koju konkretnu provjeru koristi
        var provjera = provjere.Single(p => p.Podrzava(kviz.Tip));
        var rezultat = provjera.Provjeri(zahtjev, await Prihvaceni(pitanje.Fraza, kviz.JezikID));
        if (rezultat.Greska is not null)
            return BadRequest(new { poruka = rezultat.Greska });

        pitanje.Odgovor = rezultat.Odgovor;
        pitanje.Tocno = rezultat.Tocno;

        var zavrsen = kviz.Pitanja.All(p => p.Tocno is not null);
        if (zavrsen)
            kviz.DatumZavrsetka = DateTime.UtcNow;

        // Odgovor i reakcije na završen kviz spremaju se zajedno ili nikako
        await using var transakcija = await db.Database.BeginTransactionAsync();
        await db.SaveChangesAsync();
        if (zavrsen)
        {
            foreach (var reakcija in reakcije)
                await reakcija.ObradiAsync(kviz);
        }
        await transakcija.CommitAsync();

        return Ok(new { tocno = pitanje.Tocno, tocanOdgovor = pitanje.Fraza.Znacenje, zavrsen });
    }

    // Ista fraza može imati više prijevoda – priznaje se bilo koji od njih
    private async Task<List<string>> Prihvaceni(Fraza fraza, int jezikId)
    {
        var mojeFraze = await db.Fraze
            .AsNoTracking()
            .Where(f => f.UserID == MojId && f.JezikID == jezikId && !f.Obrisana)
            .ToListAsync();

        var trazena = Kviz.Normaliziraj(fraza.Tekst);
        return mojeFraze
            .Where(f => Kviz.Normaliziraj(f.Tekst) == trazena)
            .Select(f => f.Znacenje)
            .Append(fraza.Znacenje)
            .ToList();
    }

    // Točan prijevod + 3 netočna, izmiješano
    private static string[] Opcije(Fraza fraza, List<Fraza> sve, string[] znacenja)
    {
        var tekst = Kviz.Normaliziraj(fraza.Tekst);

        // Drugi prijevodi iste fraze ne smiju se ponuditi kao "netočni"
        var zabranjeni = sve
            .Where(f => Kviz.Normaliziraj(f.Tekst) == tekst)
            .Select(f => Kviz.Normaliziraj(f.Znacenje))
            .ToHashSet();

        var netocni = Promijesaj(znacenja.Where(z => !zabranjeni.Contains(Kviz.Normaliziraj(z))))
            .Take(BrojOpcija - 1);

        return Promijesaj(netocni.Append(fraza.Znacenje));
    }

    private static T[] Promijesaj<T>(IEnumerable<T> izvor)
    {
        var niz = izvor.ToArray();
        Random.Shared.Shuffle(niz);
        return niz;
    }
}
