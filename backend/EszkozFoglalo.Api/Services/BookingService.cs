using EszkozFoglalo.Api.Data;
using EszkozFoglalo.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace EszkozFoglalo.Api.Services;

// A foglalás üzleti logikája külön osztályban van, így könnyen tesztelhető.
public class BookingService
{
    private readonly AppDbContext _db;

    public BookingService(AppDbContext db) => _db = db;

    // Két időszak akkor ütközik, ha az egyik a másik vége előtt kezdődik
    // ÉS a másik vége után ér véget. (Egymás után közvetlenül szabad foglalni.)
    public static bool Overlaps(DateTime aStart, DateTime aEnd, DateTime bStart, DateTime bEnd)
        => aStart < bEnd && bStart < aEnd;

    public async Task<(Booking? booking, string? error)> CreateAsync(int userId, Role role, int deviceId,
        DateTime start, DateTime end, string? note)
    {
        if (end <= start)
            return (null, "A foglalás vége nem lehet korábban, mint a kezdete.");

        if (start < DateTime.UtcNow.AddMinutes(-5))
            return (null, "Múltbeli időpontra nem lehet foglalni.");

        var device = await _db.Devices.FindAsync(deviceId);
        if (device is null)
            return (null, "Nincs ilyen eszköz.");

        if (!device.IsAvailable)
            return (null, "Az eszköz jelenleg nem foglalható (pl. javítás alatt van).");

        if (role == Role.Student && !device.StudentsCanBook)
            return (null, "Ezt az eszközt diák nem foglalhatja.");

        var conflict = await _db.Bookings.AnyAsync(b =>
            b.DeviceId == deviceId && b.Start < end && start < b.End);
        if (conflict)
            return (null, "Erre az időszakra már van foglalás.");

        var booking = new Booking
        {
            DeviceId = deviceId,
            UserId = userId,
            Start = start,
            End = end,
            Note = note
        };
        _db.Bookings.Add(booking);
        await _db.SaveChangesAsync();
        return (booking, null);
    }
}
