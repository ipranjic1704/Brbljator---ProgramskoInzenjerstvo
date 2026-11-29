using System.Security.Claims;
using Brbljator.Services.Prijava;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Brbljator.Controllers;

// SCRUM-16 / SCRUM-45: samo korisnici s ulogom Admin (IsAdmin = true) smiju ovamo.
// Neprijavljeni dobiju 401, prijavljeni ne-admini 403.
[ApiController]
[Route("api/admin/korisnici")]
[Authorize(Roles = "Admin")]
public class AdminController(IAdminServis servis) : ControllerBase
{
    // SCRUM-44: GET /api/admin/korisnici – popis svih korisnika
    [HttpGet]
    public async Task<IActionResult> Popis() => Ok(await servis.SviAsync());

    // SCRUM-16: PUT /api/admin/korisnici/{id}/blokiran   tijelo: true ili false
    [HttpPut("{id:int}/blokiran")]
    public async Task<IActionResult> PostaviBlokiran(int id, [FromBody] bool blokiran)
    {
        var mojId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        return await servis.PostaviBlokiranAsync(mojId, id, blokiran) switch
        {
            RezultatBlokiranja.VlastitiRacun => BadRequest(new { poruka = "Ne možete blokirati vlastiti račun." }),
            RezultatBlokiranja.NePostoji => NotFound(new { poruka = "Korisnik ne postoji." }),
            _ => NoContent()
        };
    }
}
