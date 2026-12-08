using Brbljator.Services.Prijava;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Brbljator.Controllers;

// S: kontroler se bavi samo HTTP-om
[ApiController]
[Route("api/auth")]
public class AuthController(
    IPrijavaServis prijava,
    IKolacicServis kolacic,
    IzmjenaRacuna<RegistracijaZahtjev> registracija) : ControllerBase
{
    // SCRUM-14: POST /api/auth/login
    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginZahtjev zahtjev)
    {
        if (string.IsNullOrWhiteSpace(zahtjev.KorisnickoIme) || string.IsNullOrEmpty(zahtjev.Lozinka))
            return BadRequest(new { poruka = "Unesite korisničko ime i lozinku." });

        var rezultat = await prijava.PrijaviAsync(zahtjev.KorisnickoIme, zahtjev.Lozinka);
        if (rezultat.Korisnik is not { } korisnik)
            return Unauthorized(new { poruka = rezultat.Poruka });

        await kolacic.IzdajAsync(HttpContext, korisnik);
        return Ok(new { id = korisnik.IDUser, korisnickoIme = korisnik.KorisnickoIme, isAdmin = korisnik.IsAdmin });
    }

    // SCRUM-13: POST /api/auth/registracija – novi korisnik je odmah prijavljen
    [HttpPost("registracija")]
    public async Task<IActionResult> Registracija(RegistracijaZahtjev zahtjev)
    {
        var rezultat = await registracija.IzvrsiAsync(zahtjev);
        if (rezultat.Korisnik is not { } korisnik)
            return BadRequest(new { poruka = rezultat.Greska });

        await kolacic.IzdajAsync(HttpContext, korisnik);
        return StatusCode(StatusCodes.Status201Created, new { id = korisnik.IDUser, korisnickoIme = korisnik.KorisnickoIme });
    }

    // POST /api/auth/logout
    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        await kolacic.PonistiAsync(HttpContext);
        return NoContent();
    }

    // GET /api/auth/ja – tko je trenutno prijavljen
    [Authorize]
    [HttpGet("ja")]
    public IActionResult Ja() =>
        Ok(new { korisnickoIme = User.Identity!.Name, isAdmin = User.IsInRole("Admin") });
}
