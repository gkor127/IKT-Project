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

    public BookingsController(AppDbContext db, BookingService service)
    {
        _db = db;
        _service = service;
    }

    // Foglalások egy időszakra (a naptárnézethez). Alapból a következő 30 nap.
    [HttpGet]
    public async Task<IEnumerable<BookingDto>> GetAll([FromQuery] DateTime? from, [FromQuery] DateTime? to,
        [FromQuery] int? deviceId, [FromQuery] bool mine = false)
    {
        var start = from ?? DateTime.UtcNow.Date;
        var end = to ?? start.AddDays(30);

        var query = _db.Bookings
            .Include(b => b.Device)
            .Include(b => b.User)
            .Where(b => b.Start < end && start < b.End);

        if (deviceId is not null) query = query.Where(b => b.DeviceId == deviceId);
        if (mine)
        {
            var userId = this.CurrentUserId();
            query = query.Where(b => b.UserId == userId);
        }

        return await query.OrderBy(b => b.Start)
            .Select(b => new BookingDto(b.Id, b.DeviceId, b.Device!.Name, b.UserId, b.User!.Name, b.Start, b.End, b.Note))
            .ToListAsync();
    }

    [HttpPost]
    public async Task<IActionResult> Create(BookingRequest req)
    {
        var (booking, error) = await _service.CreateAsync(
            this.CurrentUserId(), this.CurrentRole(), req.DeviceId,
            req.Start.ToUniversalTime(), req.End.ToUniversalTime(), req.Note);

        if (error is not null)
            return error.Contains("már van foglalás") ? Conflict(new { message = error }) : BadRequest(new { message = error });

        return Created($"/api/bookings/{booking!.Id}", new { booking.Id });
    }

    // Lemondani a saját foglalást lehet, az admin bármelyiket
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var booking = await _db.Bookings.FindAsync(id);
        if (booking is null) return NotFound();

        if (booking.UserId != this.CurrentUserId() && this.CurrentRole() != Role.Admin)
            return Forbid();

        _db.Bookings.Remove(booking);
        await _db.SaveChangesAsync();
        return NoContent();
    }
}
