using System.Security.Claims;
using Brbljator.Services.Statistike;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Brbljator.Controllers;

// SCRUM-27: ukupna statistika prijavljenog korisnika
[ApiController]
[Route("api/statistika")]
[Authorize]
public class StatistikaController(IStatistikaCitanje statistika, INizUcenjaCitanje nizovi) : ControllerBase
{
    private int MojId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    // GET /api/statistika – po jedan redak za svaki jezik
    [HttpGet]
    public async Task<IActionResult> Moja() => Ok(await statistika.ZaKorisnikaAsync(MojId));

    // GET /api/statistika/niz – koliko dana zaredom korisnik uči
    [HttpGet("niz")]
    public async Task<IActionResult> Niz() =>
        Ok(await nizovi.ZaKorisnikaAsync(MojId, DateOnly.FromDateTime(DateTime.Now)));
}
