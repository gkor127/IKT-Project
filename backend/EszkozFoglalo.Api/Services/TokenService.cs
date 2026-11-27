using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using EszkozFoglalo.Api.Models;
using Microsoft.IdentityModel.Tokens;

namespace EszkozFoglalo.Api.Services;

public class TokenService
{
    public const string Issuer = "eszkozfoglalo";
    private readonly IConfiguration _config;

    public TokenService(IConfiguration config) => _config = config;

    // A user.Role-nak betöltve kell lennie (Include)
    public string CreateToken(User user)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_config["JWT_SECRET"]!));
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Name, user.FullName),
            new Claim(ClaimTypes.Email, user.Email),
            new Claim(ClaimTypes.Role, user.Role!.Name)
        };

        var token = new JwtSecurityToken(
            issuer: Issuer,
            audience: Issuer,
            claims: claims,
            expires: DateTime.UtcNow.AddHours(8),
            signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256));

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
