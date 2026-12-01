using System.Security.Claims;
using Brbljator.Services.Statistike;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Brbljator.Controllers;

// SCRUM-27: ukupna statistika prijavljenog korisnika
[ApiController]
[Route("api/statistika")]
[Authorize]
public class StatistikaController(IStatistikaCitanje statistika) : ControllerBase
{
    private int MojId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    // GET /api/statistika – po jedan redak za svaki jezik
    [HttpGet]
    public async Task<IActionResult> Moja() => Ok(await statistika.ZaKorisnikaAsync(MojId));
}
