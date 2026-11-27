using EszkozFoglalo.Api.Data;
using EszkozFoglalo.Api.Dtos;
using EszkozFoglalo.Api.Models;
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

    public DevicesController(AppDbContext db) => _db = db;

    [HttpGet]
    public async Task<IEnumerable<Device>> GetAll([FromQuery] string? type)
    {
        var query = _db.Devices.AsQueryable();
        if (!string.IsNullOrWhiteSpace(type))
            query = query.Where(d => d.Type == type);
        return await query.OrderBy(d => d.Name).ToListAsync();
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<Device>> Get(int id)
        => await _db.Devices.FindAsync(id) is { } d ? d : NotFound();

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<Device>> Create(DeviceRequest req)
    {
        var device = new Device
        {
            Name = req.Name,
            Type = req.Type,
            Location = req.Location,
            IsAvailable = req.IsAvailable,
            StudentsCanBook = req.StudentsCanBook
        };
        _db.Devices.Add(device);
        await _db.SaveChangesAsync();
        return CreatedAtAction(nameof(Get), new { id = device.Id }, device);
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Update(int id, DeviceRequest req)
    {
        var device = await _db.Devices.FindAsync(id);
        if (device is null) return NotFound();

        device.Name = req.Name;
        device.Type = req.Type;
        device.Location = req.Location;
        device.IsAvailable = req.IsAvailable;
        device.StudentsCanBook = req.StudentsCanBook;
        await _db.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int id)
    {
        var device = await _db.Devices.FindAsync(id);
        if (device is null) return NotFound();

        _db.Devices.Remove(device);
        await _db.SaveChangesAsync();
        return NoContent();
    }
}
