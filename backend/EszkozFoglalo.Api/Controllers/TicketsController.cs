using EszkozFoglalo.Api.Data;
using EszkozFoglalo.Api.Dtos;
using EszkozFoglalo.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EszkozFoglalo.Api.Controllers;

[ApiController]
[Route("api/tickets")]
[Authorize]
public class TicketsController : ControllerBase
{
    private readonly AppDbContext _db;

    public TicketsController(AppDbContext db) => _db = db;

    // Admin minden jegyet lát, más csak a sajátját
    [HttpGet]
    public async Task<IEnumerable<TicketDto>> GetAll([FromQuery] TicketStatus? status)
    {
        var query = _db.Tickets.Include(t => t.Device).Include(t => t.Reporter).AsQueryable();

        if (this.CurrentRole() != Role.Admin)
        {
            var userId = this.CurrentUserId();
            query = query.Where(t => t.ReporterId == userId);
        }
        if (status is not null) query = query.Where(t => t.Status == status);

        return await query.OrderByDescending(t => t.CreatedAt)
            .Select(t => new TicketDto(t.Id, t.DeviceId, t.Device!.Name, t.Reporter!.Name, t.Description,
                t.Priority.ToString(), t.Status.ToString(), t.CreatedAt))
            .ToListAsync();
    }

    [HttpPost]
    public async Task<IActionResult> Create(TicketRequest req)
    {
        if (await _db.Devices.FindAsync(req.DeviceId) is null)
            return BadRequest(new { message = "Nincs ilyen eszköz." });

        var ticket = new Ticket
        {
            DeviceId = req.DeviceId,
            ReporterId = this.CurrentUserId(),
            Description = req.Description,
            Priority = req.Priority
        };
        _db.Tickets.Add(ticket);
        await _db.SaveChangesAsync();
        return Created($"/api/tickets/{ticket.Id}", new { ticket.Id });
    }

    // Státuszváltás: Új -> Folyamatban -> Megoldva / Elutasítva
    [HttpPatch("{id:int}/status")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> ChangeStatus(int id, TicketStatusRequest req)
    {
        var ticket = await _db.Tickets.FindAsync(id);
        if (ticket is null) return NotFound();

        if (!IsValidTransition(ticket.Status, req.Status))
            return BadRequest(new { message = $"Nem lehet {ticket.Status} állapotból {req.Status} állapotba váltani." });

        ticket.Status = req.Status;
        if (!string.IsNullOrWhiteSpace(req.Comment))
            _db.TicketComments.Add(new TicketComment { TicketId = id, AuthorId = this.CurrentUserId(), Text = req.Comment });

        await _db.SaveChangesAsync();
        return NoContent();
    }

    public static bool IsValidTransition(TicketStatus from, TicketStatus to) => (from, to) switch
    {
        (TicketStatus.New, TicketStatus.InProgress) => true,
        (TicketStatus.New, TicketStatus.Rejected) => true,
        (TicketStatus.InProgress, TicketStatus.Resolved) => true,
        (TicketStatus.InProgress, TicketStatus.Rejected) => true,
        _ => false
    };
}
