using System.Security.Claims;
using Brbljator.Data;
using Brbljator.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Brbljator.Controllers;

public record FrazaZahtjev(string? Tekst, string? Znacenje, string? Situacija, int JezikID);

[ApiController]
[Route("api/fraze")]
[Authorize]
public class FrazeController(BrbljatorDbContext db) : ControllerBase
{
    // ID uvijek uzimamo iz kolačića, nikad iz zahtjeva
    private int MojId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    // GET /api/fraze – samo fraze prijavljenog korisnika, najnovije prve
    [HttpGet]
    public async Task<IActionResult> Popis() =>
        Ok(await db.Fraze
            .Where(f => f.UserID == MojId)
            .OrderByDescending(f => f.DatumUnosa)
            .Select(f => new
            {
                id = f.FrazaID,
                tekst = f.Tekst,
                znacenje = f.Znacenje,
                situacija = f.Situacija,
                jezik = f.Jezik.Naziv
            })
            .ToListAsync());

    // POST /api/fraze – dodavanje nove fraze
    [HttpPost]
    public async Task<IActionResult> Dodaj(FrazaZahtjev zahtjev)
    {
        var fraza = new Fraza
        {
            UserID = MojId,
            JezikID = zahtjev.JezikID,
            Tekst = zahtjev.Tekst?.Trim() ?? "",
            Znacenje = zahtjev.Znacenje?.Trim() ?? "",
            Situacija = string.IsNullOrWhiteSpace(zahtjev.Situacija) ? null : zahtjev.Situacija.Trim()
        };

        if (!await db.Jezici.AnyAsync(j => j.JezikID == fraza.JezikID))
            return BadRequest(new { poruka = "Odaberite jezik." });

        var greska = await Provjeri(fraza);
        if (greska is not null)
            return BadRequest(new { poruka = greska });

        db.Fraze.Add(fraza);
        await db.SaveChangesAsync();
        return StatusCode(StatusCodes.Status201Created, new { id = fraza.FrazaID });
    }

    // Vraća poruku o grešci ili null ako se fraza smije spremiti.
    // Tekst, Znacenje i Situacija već su očišćeni od razmaka na rubovima.
    private async Task<string?> Provjeri(Fraza fraza)
    {
        if (fraza.Tekst.Length == 0 || fraza.Znacenje.Length == 0)
            return "Unesite frazu i prijevod.";

        // SQLite sam ne provjerava duljinu teksta
        if (fraza.Tekst.Length > 300 || fraza.Znacenje.Length > 300 || fraza.Situacija?.Length > 300)
            return "Svako polje smije imati najviše 300 znakova.";

        // Ista fraza smije se unijeti više puta, ali samo s različitim značenjem.
        // Usporedba je u memoriji jer SQLite ne zna usporediti velika i mala slova poput Č i č.
        var postojece = await db.Fraze
            .Where(f => f.UserID == fraza.UserID && f.JezikID == fraza.JezikID)
            .Select(f => new { f.Tekst, f.Znacenje })
            .ToListAsync();

        var vecPostoji = postojece.Any(f =>
            string.Equals(f.Tekst, fraza.Tekst, StringComparison.OrdinalIgnoreCase) &&
            string.Equals(f.Znacenje, fraza.Znacenje, StringComparison.OrdinalIgnoreCase));

        return vecPostoji ? "Već imate ovu frazu s istim značenjem." : null;
    }
}
