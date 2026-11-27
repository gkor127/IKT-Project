using System.Security.Claims;
using EszkozFoglalo.Api.Models;
using Microsoft.AspNetCore.Mvc;

namespace EszkozFoglalo.Api.Controllers;

// Segédfüggvények a bejelentkezett felhasználó adataihoz
public static class ControllerExtensions
{
    public static int CurrentUserId(this ControllerBase c)
        => int.Parse(c.User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    public static Role CurrentRole(this ControllerBase c)
        => Enum.Parse<Role>(c.User.FindFirstValue(ClaimTypes.Role)!);
}
