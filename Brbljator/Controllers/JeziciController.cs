using Brbljator.Services.Fraze;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Brbljator.Controllers;

[ApiController]
[Route("api/jezici")]
[Authorize]
public class JeziciController(IJezikCitanje jezici) : ControllerBase
{
    // GET /api/jezici – popis jezika za padajući izbornik
    [HttpGet]
    public async Task<IActionResult> Popis() => Ok(await jezici.SviAsync());
}
