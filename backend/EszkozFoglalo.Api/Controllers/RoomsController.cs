using EszkozFoglalo.Api.Data;
using EszkozFoglalo.Api.Dtos;
using EszkozFoglalo.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EszkozFoglalo.Api.Controllers;

[ApiController]
[Route("api/rooms")]
[Authorize]
public class RoomsController : ControllerBase
{
    private readonly AppDbContext _db;

    public RoomsController(AppDbContext db) => _db = db;

    private static RoomDto ToDto(Room r) => new(r.Id, r.Name, r.Building, r.Floor, r.Capacity, r.IsBookable);

    [HttpGet]
    public async Task<IEnumerable<RoomDto>> GetAll()
        => (await _db.Rooms.OrderBy(r => r.Building).ThenBy(r => r.Name).ToListAsync()).Select(ToDto);

    [HttpGet("{id:int}")]
    public async Task<ActionResult<RoomDto>> Get(int id)
        => await _db.Rooms.FindAsync(id) is { } r ? ToDto(r) : NotFound();

    [HttpPost]
    [Authorize(Roles = RoleNames.Admin)]
    public async Task<ActionResult<RoomDto>> Create(RoomRequest req)
    {
        var room = new Room();
        Apply(room, req);
        _db.Rooms.Add(room);
        await _db.SaveChangesAsync();
        return CreatedAtAction(nameof(Get), new { id = room.Id }, ToDto(room));
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = RoleNames.Admin)]
    public async Task<IActionResult> Update(int id, RoomRequest req)
    {
        var room = await _db.Rooms.FindAsync(id);
        if (room is null) return NotFound();
        Apply(room, req);
        await _db.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = RoleNames.Admin)]
    public async Task<IActionResult> Delete(int id)
    {
        var room = await _db.Rooms.FindAsync(id);
        if (room is null) return NotFound();
        _db.Rooms.Remove(room);
        await _db.SaveChangesAsync();
        return NoContent();
    }

    private static void Apply(Room room, RoomRequest req)
    {
        room.Name = req.Name;
        room.Building = req.Building;
        room.Floor = req.Floor;
        room.Capacity = req.Capacity;
        room.IsBookable = req.IsBookable;
    }
}
