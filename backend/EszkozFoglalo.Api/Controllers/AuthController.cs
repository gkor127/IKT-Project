using EszkozFoglalo.Api.Data;
using EszkozFoglalo.Api.Dtos;
using EszkozFoglalo.Api.Models;
using EszkozFoglalo.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EszkozFoglalo.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly TokenService _tokens;

    public AuthController(AppDbContext db, TokenService tokens)
    {
        _db = db;
        _tokens = tokens;
    }

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<ActionResult<LoginResponse>> Login(LoginRequest req)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Email == req.Email.ToLower());
        if (user is null || !BCrypt.Net.BCrypt.Verify(req.Password, user.PasswordHash))
            return Unauthorized(new { message = "Hibás e-mail cím vagy jelszó." });

        return new LoginResponse(_tokens.CreateToken(user), user.Name, user.Role.ToString());
    }

    // Új felhasználót csak az admin hozhat létre
    [HttpPost("register")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Register(RegisterRequest req)
    {
        var email = req.Email.ToLower();
        if (await _db.Users.AnyAsync(u => u.Email == email))
            return Conflict(new { message = "Ezzel az e-mail címmel már van felhasználó." });

        var user = new User
        {
            Email = email,
            Name = req.Name,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(req.Password),
            Role = req.Role
        };
        _db.Users.Add(user);
        await _db.SaveChangesAsync();
        return Created($"/api/users/{user.Id}", new { user.Id, user.Email, user.Name, Role = user.Role.ToString() });
    }

    [HttpGet("me")]
    [Authorize]
    public IActionResult Me() => Ok(new
    {
        Id = this.CurrentUserId(),
        Name = User.Identity!.Name,
        Role = this.CurrentRole().ToString()
    });
}
