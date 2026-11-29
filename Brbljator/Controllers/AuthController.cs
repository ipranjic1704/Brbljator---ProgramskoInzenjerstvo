using Brbljator.Services.Prijava;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Brbljator.Controllers;

// S: kontroler se bavi samo HTTP-om
[ApiController]
[Route("api/auth")]
public class AuthController(IPrijavaServis prijava, IKolacicServis kolacic) : ControllerBase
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
