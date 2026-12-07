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

    // GET /api/fraze?jezikId=1&pretraga=hello&sortiranje=jezik
    // Bez parametara: sve fraze prijavljenog korisnika, najnovije prve
    [HttpGet]
    public async Task<IActionResult> Popis(
        [FromQuery] int? jezikId, [FromQuery] string? pretraga, [FromQuery] string? sortiranje) =>
        Ok(await servis.PopisAsync(MojId, new UpitFraza(jezikId, pretraga, sortiranje == "jezik")));

    // POST /api/fraze – dodavanje nove fraze
    [HttpPost]
    public async Task<IActionResult> Dodaj(FrazaZahtjev zahtjev)
    {
        var rezultat = await servis.DodajAsync(MojId, zahtjev);

        return rezultat.Greska is null
            ? StatusCode(StatusCodes.Status201Created, new { id = rezultat.Id })
            : BadRequest(new { poruka = rezultat.Greska });
    }

    // SCRUM-19: PUT /api/fraze/{id} – uređivanje fraze
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Uredi(int id, FrazaZahtjev zahtjev)
    {
        var rezultat = await servis.UrediAsync(MojId, id, zahtjev);

        return rezultat.Status switch
        {
            StatusIzmjene.NePostoji => NotFound(new { poruka = "Fraza ne postoji." }),
            StatusIzmjene.Neispravno => BadRequest(new { poruka = rezultat.Greska }),
            _ => NoContent()
        };
    }

    // SCRUM-19: DELETE /api/fraze/{id} – brisanje fraze
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Obrisi(int id) =>
        await servis.ObrisiAsync(MojId, id)
            ? NoContent()
            : NotFound(new { poruka = "Fraza ne postoji." });
}
