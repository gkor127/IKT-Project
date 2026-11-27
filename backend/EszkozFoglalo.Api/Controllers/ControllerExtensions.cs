using System.Security.Claims;
using EszkozFoglalo.Api.Models;
using Microsoft.AspNetCore.Mvc;

namespace EszkozFoglalo.Api.Controllers;

// Segédfüggvények a bejelentkezett felhasználó adataihoz
public static class ControllerExtensions
{
    public static int CurrentUserId(this ControllerBase c)
        => int.Parse(c.User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    public static string CurrentRole(this ControllerBase c)
        => c.User.FindFirstValue(ClaimTypes.Role)!;

    public static bool IsAdmin(this ControllerBase c)
        => c.CurrentRole() == RoleNames.Admin;
}
