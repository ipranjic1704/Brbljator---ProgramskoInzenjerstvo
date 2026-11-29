using Brbljator.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Brbljator.Controllers;

[ApiController]
[Route("api/jezici")]
[Authorize]
public class JeziciController(BrbljatorDbContext db) : ControllerBase
{
    // GET /api/jezici – popis jezika za padajući izbornik
    [HttpGet]
    public async Task<IActionResult> Popis() =>
        Ok(await db.Jezici
            .OrderBy(j => j.Naziv)
            .Select(j => new { id = j.JezikID, naziv = j.Naziv })
            .ToListAsync());
}
