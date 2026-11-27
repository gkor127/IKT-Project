using EszkozFoglalo.Api.Models;

namespace EszkozFoglalo.Api.Data;

// Kezdő adatok: egy admin felhasználó és néhány minta eszköz.
// Az admin jelszavát az ADMIN_PASSWORD környezeti változóból vesszük.
public static class SeedData
{
    public static void Run(AppDbContext db, IConfiguration config)
    {
        if (!db.Users.Any())
        {
            var adminPassword = config["ADMIN_PASSWORD"] ?? "Admin123!";
            db.Users.Add(new User
            {
                Email = (config["ADMIN_EMAIL"] ?? "admin@iskola.local").ToLower(),
                Name = "Rendszergazda",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(adminPassword),
                Role = Role.Admin
            });
        }

        if (!db.Devices.Any())
        {
            db.Devices.AddRange(
                new Device { Name = "Epson projektor #1", Type = "projektor", Location = "101-es terem" },
                new Device { Name = "Dell laptop #1", Type = "laptop", Location = "Informatika szertár", StudentsCanBook = true },
                new Device { Name = "Számítógépterem", Type = "terem", Location = "2. emelet, 205" }
            );
        }

        db.SaveChanges();
    }
}
