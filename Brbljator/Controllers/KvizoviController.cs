using System.Security.Claims;
using Brbljator.Services.Kvizovi;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Brbljator.Controllers;

// S: kontroler se bavi samo HTTP-om; sav posao oko kviza radi KvizFasada
[ApiController]
[Route("api/kvizovi")]
[Authorize]
public class KvizoviController(KvizFasada fasada) : ControllerBase
{
    private int MojId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    // POST /api/kvizovi – stvara kviz i vraća sva pitanja odjednom
    [HttpPost]
    public async Task<IActionResult> Novi(NoviKvizZahtjev zahtjev)
    {
        var rezultat = await fasada.NoviAsync(MojId, zahtjev);

        return rezultat.Kviz is { } kviz
            ? StatusCode(StatusCodes.Status201Created, kviz)
            : BadRequest(new { poruka = rezultat.Greska });
    }

    // POST /api/kvizovi/{id}/odgovori – provjera jednog odgovora
    [HttpPost("{id:int}/odgovori")]
    public async Task<IActionResult> Odgovori(int id, OdgovorZahtjev zahtjev)
    {
        var rezultat = await fasada.OdgovoriAsync(MojId, id, zahtjev);

        return rezultat.Status switch
        {
            StatusOdgovora.NePostoji => NotFound(new { poruka = "Pitanje ne postoji." }),
            StatusOdgovora.VecOdgovoreno => Conflict(new { poruka = "Na ovo pitanje već je odgovoreno." }),
            StatusOdgovora.Neispravno => BadRequest(new { poruka = rezultat.Greska }),
            _ => Ok(new { tocno = rezultat.Tocno, tocanOdgovor = rezultat.TocanOdgovor, zavrsen = rezultat.Zavrsen })
        };
    }

    // SCRUM-25: GET /api/kvizovi/{id}/rezultat – rezultat na kraju kviza
    [HttpGet("{id:int}/rezultat")]
    public async Task<IActionResult> Rezultat(int id) =>
        await fasada.RezultatAsync(MojId, id) is { } rezultat
            ? Ok(rezultat)
            : NotFound(new { poruka = "Kviz ne postoji." });
}
