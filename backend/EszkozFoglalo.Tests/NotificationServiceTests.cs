using EszkozFoglalo.Api.Data;
using EszkozFoglalo.Api.Models;
using EszkozFoglalo.Api.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace EszkozFoglalo.Tests;

public class NotificationServiceTests
{
    private static (AppDbContext db, EmailQueue queue, NotificationService service) Setup()
    {
        var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        db.Roles.AddRange(new Role { Id = 1, Name = RoleNames.Student }, new Role { Id = 3, Name = RoleNames.Admin });
        db.Users.AddRange(
            new User { Id = 1, FullName = "Diák Dani", Email = "dani@iskola.local", RoleId = 1 },
            new User { Id = 2, FullName = "Admin Anna", Email = "anna@iskola.local", RoleId = 3 },
            new User { Id = 3, FullName = "Admin Béla", Email = "bela@iskola.local", RoleId = 3 },
            new User { Id = 4, FullName = "Letiltott Admin", Email = "tiltott@iskola.local", RoleId = 3, IsActive = false });
        db.Devices.Add(new Device { Id = 1, Name = "Projektor", SerialNumber = "P1", Type = "projektor" });
        db.Rooms.Add(new Room { Id = 1, Name = "101" });
        db.SaveChanges();

        var queue = new EmailQueue();
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["APP_URL"] = "https://foglalo.iskola.local" })
            .Build();
        return (db, queue, new NotificationService(db, queue, config));
    }

    private static List<EmailMessage> Drain(EmailQueue q)
    {
        var list = new List<EmailMessage>();
        while (q.TryDequeue(out var m)) list.Add(m);
        return list;
    }

    private static Ticket AddTicket(AppDbContext db, int? assigneeId = null)
    {
        var t = new Ticket { DeviceId = 1, ReporterId = 1, AssigneeId = assigneeId, Title = "Nem kapcsol be", Description = "Semmi" };
        db.Tickets.Add(t);
        db.SaveChanges();
        return t;
    }

    [Fact]
    public async Task Foglalas_visszaigazolas_a_foglalonak()
    {
        var (db, queue, service) = Setup();
        var b = new Booking { UserId = 1, DeviceId = 1, StartTime = DateTime.UtcNow.AddDays(1), EndTime = DateTime.UtcNow.AddDays(1).AddHours(1) };
        db.Bookings.Add(b);
        db.SaveChanges();

        await service.BookingCreatedAsync(b);

        var mail = Assert.Single(Drain(queue));
        Assert.Equal("dani@iskola.local", mail.To);
        Assert.Contains("Projektor", mail.Subject);
        Assert.Contains("https://foglalo.iskola.local", mail.Body);
    }

    [Fact]
    public async Task Uj_jegy_minden_aktiv_adminnak()
    {
        var (db, queue, service) = Setup();
        var t = AddTicket(db);

        await service.TicketCreatedAsync(t);

        var cimzettek = Drain(queue).Select(m => m.To).OrderBy(x => x).ToList();
        Assert.Equal(new[] { "anna@iskola.local", "bela@iskola.local" }, cimzettek);
    }

    [Fact]
    public async Task Statuszvaltas_a_bejelentonek()
    {
        var (db, queue, service) = Setup();
        var t = AddTicket(db);
        t.Status = TicketStatus.Resolved;

        await service.TicketStatusChangedAsync(t, "Kicseréltük az izzót");

        var mail = Assert.Single(Drain(queue));
        Assert.Equal("dani@iskola.local", mail.To);
        Assert.Contains("Megoldva", mail.Subject);
        Assert.Contains("izzót", mail.Body);
    }

    [Fact]
    public async Task Admin_megjegyzese_a_bejelentonek_megy()
    {
        var (db, queue, service) = Setup();
        var t = AddTicket(db, assigneeId: 2);

        await service.CommentAddedAsync(t, 2, "Holnap megnézem");

        Assert.Equal("dani@iskola.local", Assert.Single(Drain(queue)).To);
    }

    [Fact]
    public async Task Bejelento_megjegyzese_a_felelos_adminnak_megy()
    {
        var (db, queue, service) = Setup();
        var t = AddTicket(db, assigneeId: 2);

        await service.CommentAddedAsync(t, 1, "Még mindig rossz");

        Assert.Equal("anna@iskola.local", Assert.Single(Drain(queue)).To);
    }

    [Fact]
    public async Task Felelos_nelkul_a_bejelento_megjegyzese_nem_megy_senkinek()
    {
        var (db, queue, service) = Setup();
        var t = AddTicket(db);

        await service.CommentAddedAsync(t, 1, "Hahó");

        Assert.Empty(Drain(queue));
    }

    [Fact]
    public void Idopont_budapesti_idoben()
    {
        // 2026.07.01. 10:00 UTC = 12:00 nyári időszámítás szerint
        Assert.Equal("2026.07.01. 12:00", NotificationService.Format(new DateTime(2026, 7, 1, 10, 0, 0, DateTimeKind.Utc)));
    }
}
