using EszkozFoglalo.Api.Data;
using EszkozFoglalo.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EszkozFoglalo.Api.Controllers;

public record CountItem(string Name, int Count);

public record StatsDto(
    int DeviceCount,
    int RoomCount,
    int UserCount,
    int ActiveBookingsNext7Days,
    int OpenTickets,
    double? AvgResolveHours,
    List<CountItem> DevicesByStatus,
    List<CountItem> OpenTicketsByPriority,
    List<CountItem> MostBookedDevices,
    List<CountItem> MostFaultyDevices);

// Admin statisztika az elmúlt N napra (alapból 30)
[ApiController]
[Route("api/stats")]
[Authorize(Roles = RoleNames.Admin)]
public class StatsController : ControllerBase
{
    private readonly AppDbContext _db;

    public StatsController(AppDbContext db) => _db = db;

    [HttpGet]
    public async Task<StatsDto> Get([FromQuery] int days = 30)
    {
        days = Math.Clamp(days, 1, 365);
        var now = DateTime.UtcNow;
        var since = now.AddDays(-days);

        var devicesByStatus = await _db.Devices
            .GroupBy(d => d.Status)
            .Select(g => new { g.Key, Count = g.Count() })
            .ToListAsync();

        var openByPriority = await _db.Tickets
            .Where(t => t.Status == TicketStatus.New || t.Status == TicketStatus.InProgress)
            .GroupBy(t => t.Priority)
            .Select(g => new { g.Key, Count = g.Count() })
            .ToListAsync();

        // Névtelen típusba vetítünk, mert a record konstruktorára rendezést az EF nem tudja SQL-re fordítani
        var mostBooked = (await _db.Bookings
                .Where(b => b.DeviceId != null && b.Status == BookingStatus.Active && b.StartTime >= since)
                .GroupBy(b => b.Device!.Name)
                .Select(g => new { Name = g.Key, Count = g.Count() })
                .OrderByDescending(x => x.Count).Take(5)
                .ToListAsync())
            .Select(x => new CountItem(x.Name, x.Count)).ToList();

        var mostFaulty = (await _db.Tickets
                .Where(t => t.CreatedAt >= since)
                .GroupBy(t => t.Device!.Name)
                .Select(g => new { Name = g.Key, Count = g.Count() })
                .OrderByDescending(x => x.Count).Take(5)
                .ToListAsync())
            .Select(x => new CountItem(x.Name, x.Count)).ToList();

        // Átlagos megoldási idő órában (a lezárt jegyekből) – memóriában számolva, adatbázistól függetlenül
        var resolved = await _db.Tickets
            .Where(t => t.ResolvedAt != null && t.Status == TicketStatus.Resolved && t.CreatedAt >= since)
            .Select(t => new { t.CreatedAt, t.ResolvedAt })
            .ToListAsync();
        double? avgHours = resolved.Count == 0
            ? null
            : Math.Round(resolved.Average(t => (t.ResolvedAt!.Value - t.CreatedAt).TotalHours), 1);

        return new StatsDto(
            DeviceCount: await _db.Devices.CountAsync(),
            RoomCount: await _db.Rooms.CountAsync(),
            UserCount: await _db.Users.CountAsync(u => u.IsActive),
            ActiveBookingsNext7Days: await _db.Bookings.CountAsync(b =>
                b.Status == BookingStatus.Active && b.EndTime >= now && b.StartTime <= now.AddDays(7)),
            OpenTickets: openByPriority.Sum(x => x.Count),
            AvgResolveHours: avgHours,
            DevicesByStatus: devicesByStatus.Select(x => new CountItem(x.Key.ToString(), x.Count)).ToList(),
            OpenTicketsByPriority: openByPriority.Select(x => new CountItem(x.Key.ToString(), x.Count)).ToList(),
            MostBookedDevices: mostBooked,
            MostFaultyDevices: mostFaulty);
    }
}
