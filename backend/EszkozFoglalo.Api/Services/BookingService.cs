using EszkozFoglalo.Api.Data;
using EszkozFoglalo.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace EszkozFoglalo.Api.Services;

// A foglalás üzleti logikája külön osztályban van, így könnyen tesztelhető.
public class BookingService
{
    public const string ConflictMessage = "Erre az időszakra már van foglalás.";

    private readonly AppDbContext _db;

    public BookingService(AppDbContext db) => _db = db;

    // Két időszak akkor ütközik, ha az egyik a másik vége előtt kezdődik
    // ÉS a másik vége után ér véget. (Egymás után közvetlenül szabad foglalni.)
    public static bool Overlaps(DateTime aStart, DateTime aEnd, DateTime bStart, DateTime bEnd)
        => aStart < bEnd && bStart < aEnd;

    public async Task<(Booking? booking, string? error)> CreateAsync(int userId, string role,
        int? deviceId, int? roomId, DateTime start, DateTime end, string? note)
    {
        if ((deviceId is null) == (roomId is null))
            return (null, "Pontosan egy eszközt vagy egy termet kell választani.");

        if (end <= start)
            return (null, "A foglalás vége nem lehet korábban, mint a kezdete.");

        if (start < DateTime.UtcNow.AddMinutes(-5))
            return (null, "Múltbeli időpontra nem lehet foglalni.");

        if ((end - start).TotalHours > 24 * 14)
            return (null, "Egy foglalás legfeljebb 14 napos lehet.");

        if (deviceId is not null)
        {
            var device = await _db.Devices.FindAsync(deviceId);
            if (device is null)
                return (null, "Nincs ilyen eszköz.");
            if (device.Status != DeviceStatus.Available)
                return (null, "Az eszköz jelenleg nem foglalható (javítás alatt vagy kivezetve).");
            if (role == RoleNames.Student && !device.StudentBookable)
                return (null, "Ezt az eszközt diák nem foglalhatja.");
        }
        else
        {
            var room = await _db.Rooms.FindAsync(roomId);
            if (room is null)
                return (null, "Nincs ilyen terem.");
            if (!room.IsBookable)
                return (null, "Ez a terem nem foglalható.");
            if (role == RoleNames.Student)
                return (null, "Termet diák nem foglalhat.");
        }

        var conflict = await _db.Bookings.AnyAsync(b =>
            b.Status == BookingStatus.Active &&
            b.DeviceId == deviceId && b.RoomId == roomId &&
            b.StartTime < end && start < b.EndTime);
        if (conflict)
            return (null, ConflictMessage);

        var booking = new Booking
        {
            UserId = userId,
            DeviceId = deviceId,
            RoomId = roomId,
            StartTime = start,
            EndTime = end,
            Note = note
        };
        _db.Bookings.Add(booking);
        await _db.SaveChangesAsync();
        return (booking, null);
    }
}
