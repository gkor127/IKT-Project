using EszkozFoglalo.Api.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EszkozFoglalo.Api.Controllers;

// Ezt a végpontot figyeli a monitorozás (Uptime Kuma)
[ApiController]
[Route("api/health")]
[AllowAnonymous]
public class HealthController : ControllerBase
{
    private readonly AppDbContext _db;

    public HealthController(AppDbContext db) => _db = db;

    [HttpGet]
    public async Task<IActionResult> Get()
    {
        var dbOk = await _db.Database.CanConnectAsync();
        var body = new { status = dbOk ? "ok" : "db_error", time = DateTime.UtcNow };
        return dbOk ? Ok(body) : StatusCode(503, body);
    }
}
