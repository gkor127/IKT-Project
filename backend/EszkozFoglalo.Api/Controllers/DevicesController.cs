using EszkozFoglalo.Api.Data;
using EszkozFoglalo.Api.Dtos;
using EszkozFoglalo.Api.Models;
using EszkozFoglalo.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EszkozFoglalo.Api.Controllers;

[ApiController]
[Route("api/devices")]
[Authorize]
public class DevicesController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly PhotoStorage _photos;

    public DevicesController(AppDbContext db, PhotoStorage photos)
    {
        _db = db;
        _photos = photos;
    }

    private static string NewQrCode() => Guid.NewGuid().ToString("N")[..12];

    private static DeviceDto ToDto(Device d) => new(d.Id, d.Name, d.Type, d.SerialNumber, d.RoomId, d.Room?.Name,
        d.Status.ToString(), d.StudentBookable, d.QrCode);

    [HttpGet]
    public async Task<IEnumerable<DeviceDto>> GetAll([FromQuery] string? type, [FromQuery] DeviceStatus? status)
    {
        var query = _db.Devices.Include(d => d.Room).AsQueryable();
        if (!string.IsNullOrWhiteSpace(type)) query = query.Where(d => d.Type == type);
        if (status is not null) query = query.Where(d => d.Status == status);
        return (await query.OrderBy(d => d.Name).ToListAsync()).Select(ToDto);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<DeviceDto>> Get(int id)
    {
        var device = await _db.Devices.Include(d => d.Room).FirstOrDefaultAsync(d => d.Id == id);
        return device is null ? NotFound() : ToDto(device);
    }

    // QR-kódból (pl. az eszközre ragasztott matricáról) keresés
    [HttpGet("by-qr/{code}")]
    public async Task<ActionResult<DeviceDto>> GetByQr(string code)
    {
        var device = await _db.Devices.Include(d => d.Room).FirstOrDefaultAsync(d => d.QrCode == code);
        return device is null ? NotFound() : ToDto(device);
    }

    [HttpPost]
    [Authorize(Roles = RoleNames.Admin)]
    public async Task<ActionResult<DeviceDto>> Create(DeviceRequest req)
    {
        if (await _db.Devices.AnyAsync(d => d.SerialNumber == req.SerialNumber))
            return Conflict(new { message = "Ezzel a sorozatszámmal már van eszköz." });
        if (req.RoomId is not null && await _db.Rooms.FindAsync(req.RoomId) is null)
            return BadRequest(new { message = "Nincs ilyen terem." });

        var device = new Device { QrCode = NewQrCode() };
        Apply(device, req);
        _db.Devices.Add(device);
        await _db.SaveChangesAsync();
        return CreatedAtAction(nameof(Get), new { id = device.Id }, ToDto(device));
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = RoleNames.Admin)]
    public async Task<IActionResult> Update(int id, DeviceRequest req)
    {
        var device = await _db.Devices.FindAsync(id);
        if (device is null) return NotFound();
        if (await _db.Devices.AnyAsync(d => d.SerialNumber == req.SerialNumber && d.Id != id))
            return Conflict(new { message = "Ezzel a sorozatszámmal már van eszköz." });
        if (req.RoomId is not null && await _db.Rooms.FindAsync(req.RoomId) is null)
            return BadRequest(new { message = "Nincs ilyen terem." });

        Apply(device, req);
        device.QrCode ??= NewQrCode();   // régebbi eszközöknek is legyen QR-kódja
        await _db.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = RoleNames.Admin)]
    public async Task<IActionResult> Delete(int id)
    {
        var device = await _db.Devices.FindAsync(id);
        if (device is null) return NotFound();

        // A hibajegyek az eszközzel együtt törlődnek (cascade), a fotóikat a lemezről is törölni kell
        var photos = await _db.Tickets
            .Where(t => t.DeviceId == id && t.PhotoPath != null)
            .Select(t => t.PhotoPath)
            .ToListAsync();

        _db.Devices.Remove(device);
        await _db.SaveChangesAsync();

        foreach (var p in photos) _photos.Delete(p);
        return NoContent();
    }

    private static void Apply(Device d, DeviceRequest req)
    {
        d.Name = req.Name;
        d.Type = req.Type;
        d.SerialNumber = req.SerialNumber;
        d.RoomId = req.RoomId;
        d.Status = req.Status;
        d.StudentBookable = req.StudentBookable;
    }
}
