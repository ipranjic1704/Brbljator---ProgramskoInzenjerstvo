using System.Security.Claims;
using Brbljator.Services.Kvizovi;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Brbljator.Controllers;

// S: kontroler se bavi samo HTTP-om
[ApiController]
[Route("api/kvizovi")]
[Authorize]
public class KvizoviController(IStvaranjeKviza stvaranje, IOdgovaranjeNaKviz odgovaranje) : ControllerBase
{
    private int MojId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    // POST /api/kvizovi – stvara kviz i vraća sva pitanja odjednom
    [HttpPost]
    public async Task<IActionResult> Novi(NoviKvizZahtjev zahtjev) =>
        Odgovor(await stvaranje.StvoriAsync(MojId, zahtjev), StatusCodes.Status201Created);

    // POST /api/kvizovi/{id}/odgovori – provjera jednog odgovora
    [HttpPost("{id:int}/odgovori")]
    public async Task<IActionResult> Odgovori(int id, OdgovorZahtjev zahtjev) =>
        Odgovor(await odgovaranje.OdgovoriAsync(MojId, id, zahtjev), StatusCodes.Status200OK);

    private IActionResult Odgovor<T>(Rezultat<T> rezultat, int statusUspjeha) => rezultat.Status switch
    {
        StatusRezultata.Uspjeh => StatusCode(statusUspjeha, rezultat.Vrijednost),
        StatusRezultata.NijePronadjeno => NotFound(new { poruka = rezultat.Poruka }),
        StatusRezultata.VecOdgovoreno => Conflict(new { poruka = rezultat.Poruka }),
        _ => BadRequest(new { poruka = rezultat.Poruka })
    };
}
