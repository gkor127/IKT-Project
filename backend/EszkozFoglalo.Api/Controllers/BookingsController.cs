using EszkozFoglalo.Api.Data;
using EszkozFoglalo.Api.Dtos;
using EszkozFoglalo.Api.Models;
using EszkozFoglalo.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EszkozFoglalo.Api.Controllers;

[ApiController]
[Route("api/bookings")]
[Authorize]
public class BookingsController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly BookingService _service;
    private readonly NotificationService _notify;

    public BookingsController(AppDbContext db, BookingService service, NotificationService notify)
    {
        _db = db;
        _service = service;
        _notify = notify;
    }

    // Aktív foglalások egy időszakra (a naptárnézethez). Alapból a mai naptól 30 nap.
    [HttpGet]
    public async Task<IEnumerable<BookingDto>> GetAll([FromQuery] DateTime? from, [FromQuery] DateTime? to,
        [FromQuery] int? deviceId, [FromQuery] int? roomId, [FromQuery] bool mine = false)
    {
        var start = (from ?? DateTime.UtcNow.Date).ToUniversalTime();
        var end = (to ?? start.AddDays(30)).ToUniversalTime();

        var query = _db.Bookings
            .Include(b => b.Device)
            .Include(b => b.Room)
            .Include(b => b.User)
            .Where(b => b.Status == BookingStatus.Active && b.StartTime < end && start < b.EndTime);

        if (deviceId is not null) query = query.Where(b => b.DeviceId == deviceId);
        if (roomId is not null) query = query.Where(b => b.RoomId == roomId);
        if (mine)
        {
            var userId = this.CurrentUserId();
            query = query.Where(b => b.UserId == userId);
        }

        var list = await query.OrderBy(b => b.StartTime).ToListAsync();
        return list.Select(b => new BookingDto(b.Id, b.DeviceId, b.RoomId,
            b.Device?.Name ?? (b.Room is null ? "?" : $"Terem: {b.Room.Name}"),
            b.UserId, b.User!.FullName, b.StartTime, b.EndTime, b.Status.ToString(), b.Note));
    }

    [HttpPost]
    public async Task<IActionResult> Create(BookingRequest req)
    {
        var (booking, error) = await _service.CreateAsync(
            this.CurrentUserId(), this.CurrentRole(), req.DeviceId, req.RoomId,
            req.StartTime.ToUniversalTime(), req.EndTime.ToUniversalTime(), req.Note);

        if (error is not null)
            return error == BookingService.ConflictMessage ? Conflict(new { message = error }) : BadRequest(new { message = error });

        await _notify.BookingCreatedAsync(booking!);
        return Created($"/api/bookings/{booking!.Id}", new { booking.Id });
    }

    // Lemondás: a saját foglalást lehet, az admin bármelyiket. Nem töröljük, csak lemondottra állítjuk.
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Cancel(int id)
    {
        var booking = await _db.Bookings.FindAsync(id);
        if (booking is null) return NotFound();

        if (booking.UserId != this.CurrentUserId() && !this.IsAdmin())
            return Forbid();

        booking.Status = BookingStatus.Cancelled;
        await _db.SaveChangesAsync();

        if (booking.UserId != this.CurrentUserId())
            await _notify.BookingCancelledByAdminAsync(booking);
        return NoContent();
    }
}
