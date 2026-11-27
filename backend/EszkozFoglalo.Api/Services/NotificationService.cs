using EszkozFoglalo.Api.Data;
using EszkozFoglalo.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace EszkozFoglalo.Api.Services;

// Milyen eseménynél ki kap e-mailt. A szövegek itt vannak egy helyen.
public class NotificationService
{
    private static readonly TimeZoneInfo Budapest = FindBudapest();

    private readonly AppDbContext _db;
    private readonly EmailQueue _queue;
    private readonly string _appUrl;

    public NotificationService(AppDbContext db, EmailQueue queue, IConfiguration config)
    {
        _db = db;
        _queue = queue;
        _appUrl = (config["APP_URL"] ?? "").TrimEnd('/');
    }

    private static TimeZoneInfo FindBudapest()
    {
        try { return TimeZoneInfo.FindSystemTimeZoneById("Europe/Budapest"); }
        catch (TimeZoneNotFoundException) { return TimeZoneInfo.Utc; }
    }

    public static string Format(DateTime utc)
        => TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), Budapest).ToString("yyyy.MM.dd. HH:mm");

    private string Footer => string.IsNullOrEmpty(_appUrl)
        ? "\n\n– Eszközfoglaló rendszer"
        : $"\n\nMegnyitás: {_appUrl}\n– Eszközfoglaló rendszer";

    private void Send(string to, string subject, string body)
        => _queue.Enqueue(new EmailMessage(to, $"[Eszközfoglaló] {subject}", body + Footer));

    public async Task BookingCreatedAsync(Booking booking)
    {
        var b = await _db.Bookings.Include(x => x.User).Include(x => x.Device).Include(x => x.Room)
            .FirstAsync(x => x.Id == booking.Id);
        var mit = b.Device?.Name ?? $"{b.Room!.Name} terem";
        Send(b.User!.Email, $"Foglalás visszaigazolva: {mit}",
            $"Kedves {b.User.FullName}!\n\nA foglalásod rögzítettük.\n\n" +
            $"Mit: {mit}\nKezdés: {Format(b.StartTime)}\nVége: {Format(b.EndTime)}" +
            (string.IsNullOrWhiteSpace(b.Note) ? "" : $"\nMegjegyzés: {b.Note}"));
    }

    // Ha az admin mondja le más foglalását, a foglaló értesítést kap
    public async Task BookingCancelledByAdminAsync(Booking booking)
    {
        var b = await _db.Bookings.Include(x => x.User).Include(x => x.Device).Include(x => x.Room)
            .FirstAsync(x => x.Id == booking.Id);
        var mit = b.Device?.Name ?? $"{b.Room!.Name} terem";
        Send(b.User!.Email, $"Foglalás lemondva: {mit}",
            $"Kedves {b.User.FullName}!\n\nA rendszergazda lemondta a foglalásodat.\n\n" +
            $"Mit: {mit}\nKezdés: {Format(b.StartTime)}\nVége: {Format(b.EndTime)}");
    }

    // Új hibajegy: minden aktív admin kap értesítést
    public async Task TicketCreatedAsync(Ticket ticket)
    {
        var t = await _db.Tickets.Include(x => x.Device).Include(x => x.Reporter).FirstAsync(x => x.Id == ticket.Id);
        var admins = await _db.Users
            .Where(u => u.IsActive && u.Role!.Name == RoleNames.Admin)
            .Select(u => u.Email)
            .ToListAsync();

        foreach (var email in admins)
            Send(email, $"Új hibajegy #{t.Id}: {t.Title}",
                $"Új hibabejelentés érkezett.\n\nEszköz: {t.Device!.Name} ({t.Device.SerialNumber})\n" +
                $"Prioritás: {Labels.Priority(t.Priority)}\nBejelentő: {t.Reporter!.FullName}\n\n{t.Description}");
    }

    public async Task TicketStatusChangedAsync(Ticket ticket, string? comment)
    {
        var t = await _db.Tickets.Include(x => x.Device).Include(x => x.Reporter).FirstAsync(x => x.Id == ticket.Id);
        Send(t.Reporter!.Email, $"#{t.Id} hibajegy: {Labels.Status(t.Status)}",
            $"Kedves {t.Reporter.FullName}!\n\nA(z) „{t.Title}” hibajegyed ({t.Device!.Name}) új állapota: {Labels.Status(t.Status)}." +
            (string.IsNullOrWhiteSpace(comment) ? "" : $"\n\nMegjegyzés: {comment}"));
    }

    // Megjegyzés: a másik fél kap értesítést (admin írt -> bejelentő; bejelentő írt -> felelős admin)
    public async Task CommentAddedAsync(Ticket ticket, int authorId, string content)
    {
        var t = await _db.Tickets.Include(x => x.Reporter).Include(x => x.Assignee).FirstAsync(x => x.Id == ticket.Id);
        var author = await _db.Users.FindAsync(authorId);

        var recipient = authorId == t.ReporterId ? t.Assignee : t.Reporter;
        if (recipient is null || recipient.Id == authorId || !recipient.IsActive) return;

        Send(recipient.Email, $"Új megjegyzés a #{t.Id} hibajegyhez",
            $"{author?.FullName} megjegyzést írt a(z) „{t.Title}” hibajegyhez:\n\n{content}");
    }
}

public static class Labels
{
    public static string Status(TicketStatus s) => s switch
    {
        TicketStatus.New => "Új",
        TicketStatus.InProgress => "Folyamatban",
        TicketStatus.Resolved => "Megoldva",
        TicketStatus.Rejected => "Elutasítva",
        _ => s.ToString()
    };

    public static string Priority(TicketPriority p) => p switch
    {
        TicketPriority.Low => "Alacsony",
        TicketPriority.Medium => "Közepes",
        TicketPriority.High => "Magas",
        _ => p.ToString()
    };
}
