using EszkozFoglalo.Api.Models;

namespace EszkozFoglalo.Api.Data;

// Kezdő adatok: egy admin felhasználó, valamint (kérésre) minta termek és eszközök.
// Az admin adatait az ADMIN_EMAIL és ADMIN_PASSWORD környezeti változóból vesszük.
public static class SeedData
{
    public static void Run(AppDbContext db, IConfiguration config)
    {
        if (!db.Users.Any())
        {
            var adminRole = db.Roles.Single(r => r.Name == RoleNames.Admin);
            db.Users.Add(new User
            {
                Email = (config["ADMIN_EMAIL"] ?? "admin@iskola.local").ToLower(),
                FullName = "Rendszergazda",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(config["ADMIN_PASSWORD"] ?? "Admin123!"),
                RoleId = adminRole.Id
            });
        }

        // Mintaadatok csak akkor, ha SEED_SAMPLE_DATA=true (fejlesztéshez, bemutatóhoz)
        if (config["SEED_SAMPLE_DATA"] == "true" && !db.Rooms.Any())
        {
            var r101 = new Room { Name = "101", Building = "A épület", Floor = 1, Capacity = 30 };
            var r205 = new Room { Name = "205 – Számítógépterem", Building = "A épület", Floor = 2, Capacity = 24 };
            db.Rooms.AddRange(r101, r205);
            db.Devices.AddRange(
                new Device { Name = "Epson projektor #1", Type = "projektor", SerialNumber = "EPS-0001", Room = r101, QrCode = "minta0000001" },
                new Device { Name = "Dell laptop #1", Type = "laptop", SerialNumber = "DELL-0001", StudentBookable = true, QrCode = "minta0000002" },
                new Device { Name = "Dell laptop #2", Type = "laptop", SerialNumber = "DELL-0002", StudentBookable = true, QrCode = "minta0000003" });
        }

        db.SaveChanges();
    }
}
