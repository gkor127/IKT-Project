using EszkozFoglalo.Api.Data;
using EszkozFoglalo.Api.Dtos;
using EszkozFoglalo.Api.Models;
using EszkozFoglalo.Api.Services;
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
    private readonly PhotoStorage _photos;
    private readonly NotificationService _notify;

    public TicketsController(AppDbContext db, PhotoStorage photos, NotificationService notify)
    {
        _db = db;
        _photos = photos;
        _notify = notify;
    }

    // Admin minden jegyet lát, más csak a sajátját
    [HttpGet]
    public async Task<IEnumerable<TicketDto>> GetAll([FromQuery] TicketStatus? status, [FromQuery] int? deviceId)
    {
        var query = _db.Tickets.Include(t => t.Device).Include(t => t.Reporter).Include(t => t.Assignee).AsQueryable();

        if (!this.IsAdmin())
        {
            var userId = this.CurrentUserId();
            query = query.Where(t => t.ReporterId == userId);
        }
        if (status is not null) query = query.Where(t => t.Status == status);
        if (deviceId is not null) query = query.Where(t => t.DeviceId == deviceId);

        return await query.OrderByDescending(t => t.CreatedAt)
            .Select(t => new TicketDto(t.Id, t.DeviceId, t.Device!.Name, t.Title, t.Reporter!.FullName,
                t.Assignee == null ? null : t.Assignee.FullName,
                t.Priority.ToString(), t.Status.ToString(), t.CreatedAt, t.ResolvedAt))
            .ToListAsync();
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<TicketDetailDto>> Get(int id)
    {
        var t = await _db.Tickets
            .Include(x => x.Device).Include(x => x.Reporter).Include(x => x.Assignee)
            .Include(x => x.Comments).ThenInclude(c => c.User)
            .FirstOrDefaultAsync(x => x.Id == id);
        if (t is null) return NotFound();
        if (!this.IsAdmin() && t.ReporterId != this.CurrentUserId()) return Forbid();

        return new TicketDetailDto(t.Id, t.DeviceId, t.Device!.Name, t.Title, t.Description,
            t.ReporterId, t.Reporter!.FullName, t.AssigneeId, t.Assignee?.FullName,
            t.Priority.ToString(), t.Status.ToString(), t.CreatedAt, t.ResolvedAt, t.PhotoPath != null,
            t.Comments.OrderBy(c => c.CreatedAt)
                .Select(c => new CommentDto(c.Id, c.User!.FullName, c.Content, c.CreatedAt)).ToList());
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
            Title = req.Title,
            Description = req.Description,
            Priority = req.Priority
        };
        _db.Tickets.Add(ticket);
        await _db.SaveChangesAsync();
        await _notify.TicketCreatedAsync(ticket);
        return Created($"/api/tickets/{ticket.Id}", new { ticket.Id });
    }

    // Státuszváltás: Új -> Folyamatban -> Megoldva / Elutasítva
    [HttpPatch("{id:int}/status")]
    [Authorize(Roles = RoleNames.Admin)]
    public async Task<IActionResult> ChangeStatus(int id, TicketStatusRequest req)
    {
        var ticket = await _db.Tickets.FindAsync(id);
        if (ticket is null) return NotFound();

        if (!IsValidTransition(ticket.Status, req.Status))
            return BadRequest(new { message = $"Nem lehet {ticket.Status} állapotból {req.Status} állapotba váltani." });

        ticket.Status = req.Status;
        if (req.Status is TicketStatus.Resolved or TicketStatus.Rejected)
            ticket.ResolvedAt = DateTime.UtcNow;

        // Ha még nincs felelőse, aki elkezdte intézni, az lesz
        if (req.Status == TicketStatus.InProgress && ticket.AssigneeId is null)
            ticket.AssigneeId = this.CurrentUserId();

        if (!string.IsNullOrWhiteSpace(req.Comment))
            _db.TicketComments.Add(new TicketComment { TicketId = id, UserId = this.CurrentUserId(), Content = req.Comment });

        await _db.SaveChangesAsync();
        await _notify.TicketStatusChangedAsync(ticket, req.Comment);
        return NoContent();
    }

    [HttpPatch("{id:int}/assign")]
    [Authorize(Roles = RoleNames.Admin)]
    public async Task<IActionResult> Assign(int id, TicketAssignRequest req)
    {
        var ticket = await _db.Tickets.FindAsync(id);
        if (ticket is null) return NotFound();

        if (req.AssigneeId is not null)
        {
            var isAdmin = await _db.Users.AnyAsync(u => u.Id == req.AssigneeId && u.Role!.Name == RoleNames.Admin);
            if (!isAdmin) return BadRequest(new { message = "Jegyet csak adminhoz lehet rendelni." });
        }

        ticket.AssigneeId = req.AssigneeId;
        await _db.SaveChangesAsync();
        return NoContent();
    }

    // Megjegyzést a bejelentő és az admin írhat
    [HttpPost("{id:int}/comments")]
    public async Task<IActionResult> AddComment(int id, CommentRequest req)
    {
        var ticket = await _db.Tickets.FindAsync(id);
        if (ticket is null) return NotFound();
        if (!this.IsAdmin() && ticket.ReporterId != this.CurrentUserId()) return Forbid();

        var comment = new TicketComment { TicketId = id, UserId = this.CurrentUserId(), Content = req.Content };
        _db.TicketComments.Add(comment);
        await _db.SaveChangesAsync();
        await _notify.CommentAddedAsync(ticket, comment.UserId, comment.Content);
        return Created($"/api/tickets/{id}", new { comment.Id });
    }

    // Fotó feltöltése (a bejelentő vagy admin). Új fotó felülírja a régit.
    [HttpPost("{id:int}/photo")]
    [RequestSizeLimit(PhotoStorage.MaxBytes + 64 * 1024)]
    public async Task<IActionResult> UploadPhoto(int id, IFormFile file)
    {
        var ticket = await _db.Tickets.FindAsync(id);
        if (ticket is null) return NotFound();
        if (!this.IsAdmin() && ticket.ReporterId != this.CurrentUserId()) return Forbid();

        var (fileName, error) = await _photos.SaveAsync(file);
        if (error is not null) return BadRequest(new { message = error });

        _photos.Delete(ticket.PhotoPath);
        ticket.PhotoPath = fileName;
        await _db.SaveChangesAsync();
        return NoContent();
    }

    // A fotót csak az láthatja, aki a jegyet is (ezért nem statikus fájlként szolgáljuk ki)
    [HttpGet("{id:int}/photo")]
    public async Task<IActionResult> GetPhoto(int id)
    {
        var ticket = await _db.Tickets.FindAsync(id);
        if (ticket is null || ticket.PhotoPath is null) return NotFound();
        if (!this.IsAdmin() && ticket.ReporterId != this.CurrentUserId()) return Forbid();

        var path = _photos.GetPath(ticket.PhotoPath);
        if (path is null) return NotFound();
        return PhysicalFile(path, PhotoStorage.MimeFromFileName(path));
    }

    [HttpDelete("{id:int}/photo")]
    public async Task<IActionResult> DeletePhoto(int id)
    {
        var ticket = await _db.Tickets.FindAsync(id);
        if (ticket is null) return NotFound();
        if (!this.IsAdmin() && ticket.ReporterId != this.CurrentUserId()) return Forbid();

        _photos.Delete(ticket.PhotoPath);
        ticket.PhotoPath = null;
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
