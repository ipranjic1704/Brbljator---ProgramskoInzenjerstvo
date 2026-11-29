using System.Security.Claims;
using Brbljator.Services.Fraze;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Brbljator.Controllers;

// S: kontroler se bavi samo HTTP-om
[ApiController]
[Route("api/fraze")]
[Authorize]
public class FrazeController(IFrazaServis servis) : ControllerBase
{
    // ID uvijek uzimamo iz kolačića, nikad iz zahtjeva
    private int MojId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    // GET /api/fraze – samo fraze prijavljenog korisnika, najnovije prve
    [HttpGet]
    public async Task<IActionResult> Popis() => Ok(await servis.PopisAsync(MojId));

    // POST /api/fraze – dodavanje nove fraze
    [HttpPost]
    public async Task<IActionResult> Dodaj(FrazaZahtjev zahtjev)
    {
        var rezultat = await servis.DodajAsync(MojId, zahtjev);

        return rezultat.Greska is null
            ? StatusCode(StatusCodes.Status201Created, new { id = rezultat.Id })
            : BadRequest(new { poruka = rezultat.Greska });
    }
}
