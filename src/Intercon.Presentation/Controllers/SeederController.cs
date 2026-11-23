using Intercon.Infrastructure.Persistence.DataSeeder;
using Microsoft.AspNetCore.Mvc;

namespace Intercon.Presentation.Controllers;

[Route("api/[controller]")]
[ApiController]
[Microsoft.AspNetCore.Mvc.NonController] // Legacy demo data must never be exposed publicly.
public class SeederController(DataBaseSeeder seeder) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Seed()
    {
        await seeder.Seed();

        return Ok();
    }
}
