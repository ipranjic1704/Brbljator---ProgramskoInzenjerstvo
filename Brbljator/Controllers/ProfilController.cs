using System.Security.Claims;
using Brbljator.Services.Prijava;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Brbljator.Controllers;

// SCRUM-15: profil prijavljenog korisnika
[ApiController]
[Route("api/profil")]
[Authorize]
public class ProfilController(
    IRacuni racuni,
    IzmjenaRacuna<ProfilZahtjev> uredjivanje,
    IKolacicServis kolacic) : ControllerBase
{
    private int MojId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    // GET /api/profil – trenutni podaci za formu
    [HttpGet]
    public async Task<IActionResult> Moj()
    {
        var korisnik = await racuni.NadjiAsync(MojId);
        return korisnik is null
            ? NotFound(new { poruka = "Korisnik ne postoji." })
            : Ok(new ProfilPrikaz(korisnik.KorisnickoIme, korisnik.Email));
    }

    // PUT /api/profil – promjena imena, e-maila ili lozinke
    [HttpPut]
    public async Task<IActionResult> Uredi(ProfilUnos unos)
    {
        var rezultat = await uredjivanje.IzvrsiAsync(new ProfilZahtjev(MojId, unos));
        if (rezultat.Korisnik is not { } korisnik)
            return BadRequest(new { poruka = rezultat.Greska });

        // Novo korisničko ime mora se vidjeti i u kolačiću
        await kolacic.IzdajAsync(HttpContext, korisnik);
        return NoContent();
    }
}
