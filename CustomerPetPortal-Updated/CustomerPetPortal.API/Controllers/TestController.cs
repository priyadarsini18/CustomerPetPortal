using CustomerPetPortal.API.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CustomerPetPortal.API.Controllers;

[ApiController]
[Route("api/test")]
[Produces("application/json")]
public class TestController(AppDbContext db) : ControllerBase
{
    [HttpGet("db")]
    public async Task<IActionResult> CheckDatabase(CancellationToken ct)
    {
        var canConnect = await db.Database.CanConnectAsync(ct);
        if (!canConnect)
            return StatusCode(StatusCodes.Status503ServiceUnavailable, new { connected = false, message = "Unable to connect to Supabase PostgreSQL." });

        var counts = new
        {
            users = await db.Users.CountAsync(ct),
            customers = await db.Customers.CountAsync(ct),
            pets = await db.Pets.CountAsync(ct),
            quotes = await db.Quotes.CountAsync(ct),
            policies = await db.Policies.CountAsync(ct),
            claims = await db.Claims.CountAsync(ct)
        };

        return Ok(new
        {
            connected = true,
            provider = "Supabase PostgreSQL",
            counts,
            checkedAtUtc = DateTime.UtcNow
        });
    }
}
