using EszkozFoglalo.Api.Data;
using EszkozFoglalo.Api.Dtos;
using EszkozFoglalo.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EszkozFoglalo.Api.Controllers;

// Felhasználókezelés – csak adminnak
[ApiController]
[Route("api/users")]
[Authorize(Roles = RoleNames.Admin)]
public class UsersController : ControllerBase
{
    private readonly AppDbContext _db;

    public UsersController(AppDbContext db) => _db = db;

    private static UserDto ToDto(User u) => new(u.Id, u.Email, u.FullName, u.Role!.Name, u.IsActive, u.CreatedAt);

    [HttpGet]
    public async Task<IEnumerable<UserDto>> GetAll([FromQuery] string? role)
    {
        var query = _db.Users.Include(u => u.Role).AsQueryable();
        if (!string.IsNullOrWhiteSpace(role)) query = query.Where(u => u.Role!.Name == role);
        return (await query.OrderBy(u => u.FullName).ToListAsync()).Select(ToDto);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<UserDto>> Get(int id)
    {
        var user = await _db.Users.Include(u => u.Role).FirstOrDefaultAsync(u => u.Id == id);
        return user is null ? NotFound() : ToDto(user);
    }

    [HttpPost]
    public async Task<ActionResult<UserDto>> Create(UserCreateRequest req)
    {
        var email = req.Email.ToLower();
        if (await _db.Users.AnyAsync(u => u.Email == email))
            return Conflict(new { message = "Ezzel az e-mail címmel már van felhasználó." });

        var role = await _db.Roles.FirstOrDefaultAsync(r => r.Name == req.Role);
        if (role is null) return BadRequest(new { message = "Ismeretlen szerepkör." });

        var user = new User
        {
            Email = email,
            FullName = req.FullName,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(req.Password),
            RoleId = role.Id,
            Role = role
        };
        _db.Users.Add(user);
        await _db.SaveChangesAsync();
        return CreatedAtAction(nameof(Get), new { id = user.Id }, ToDto(user));
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, UserUpdateRequest req)
    {
        var user = await _db.Users.Include(u => u.Role).FirstOrDefaultAsync(u => u.Id == id);
        if (user is null) return NotFound();

        var role = await _db.Roles.FirstOrDefaultAsync(r => r.Name == req.Role);
        if (role is null) return BadRequest(new { message = "Ismeretlen szerepkör." });

        // Az admin saját magát nem tilthatja le és nem fokozhatja le (különben kizárhatná magát)
        if (id == this.CurrentUserId() && (!req.IsActive || role.Name != RoleNames.Admin))
            return BadRequest(new { message = "Saját magadat nem tilthatod le és nem fokozhatod le." });

        user.FullName = req.FullName;
        user.RoleId = role.Id;
        user.IsActive = req.IsActive;
        if (!string.IsNullOrEmpty(req.NewPassword))
            user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(req.NewPassword);

        await _db.SaveChangesAsync();
        return NoContent();
    }

    // Törlés helyett letiltás javasolt (a jegyek bejelentője megmarad); törölni csak akkor lehet, ha nincs jegye
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        if (id == this.CurrentUserId())
            return BadRequest(new { message = "Saját magadat nem törölheted." });

        var user = await _db.Users.FindAsync(id);
        if (user is null) return NotFound();

        var hasTickets = await _db.Tickets.AnyAsync(t => t.ReporterId == id)
                         || await _db.TicketComments.AnyAsync(c => c.UserId == id);
        if (hasTickets)
            return Conflict(new { message = "A felhasználónak vannak hibajegyei vagy megjegyzései. Tiltsd le inkább." });

        _db.Users.Remove(user);
        await _db.SaveChangesAsync();
        return NoContent();
    }
}
