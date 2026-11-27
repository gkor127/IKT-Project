using EszkozFoglalo.Api.Data;
using EszkozFoglalo.Api.Models;
using EszkozFoglalo.Api.Services;
using Microsoft.EntityFrameworkCore;

namespace EszkozFoglalo.Tests;

public class BookingServiceTests
{
    private const string Tanar = RoleNames.Teacher;
    private const string Diak = RoleNames.Student;

    private static AppDbContext NewDb()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var db = new AppDbContext(options);
        db.Devices.Add(new Device { Id = 1, Name = "Projektor", Type = "projektor", SerialNumber = "P1" });
        db.Devices.Add(new Device { Id = 2, Name = "Laptop", Type = "laptop", SerialNumber = "L1", StudentBookable = true });
        db.Devices.Add(new Device { Id = 3, Name = "Hibás laptop", Type = "laptop", SerialNumber = "L2",
            Status = DeviceStatus.UnderRepair, StudentBookable = true });
        db.Rooms.Add(new Room { Id = 1, Name = "101", Building = "A", Capacity = 30 });
        db.Rooms.Add(new Room { Id = 2, Name = "Tanári", Building = "A", IsBookable = false });
        db.SaveChanges();
        return db;
    }

    private static readonly DateTime Holnap = DateTime.UtcNow.Date.AddDays(1);
    private static DateTime H(int ora) => Holnap.AddHours(ora);

    [Fact]
    public async Task Utkozo_foglalast_elutasit()
    {
        var service = new BookingService(NewDb());
        await service.CreateAsync(1, Tanar, 1, null, H(8), H(10), null);

        var (booking, error) = await service.CreateAsync(2, Tanar, 1, null, H(9), H(11), null);

        Assert.Null(booking);
        Assert.Equal(BookingService.ConflictMessage, error);
    }

    [Fact]
    public async Task Lemondott_foglalas_nem_utkozik()
    {
        var db = NewDb();
        var service = new BookingService(db);
        var (elso, _) = await service.CreateAsync(1, Tanar, 1, null, H(8), H(10), null);
        elso!.Status = BookingStatus.Cancelled;
        await db.SaveChangesAsync();

        var (booking, _) = await service.CreateAsync(2, Tanar, 1, null, H(8), H(10), null);

        Assert.NotNull(booking);
    }

    [Fact]
    public async Task Kozvetlenul_egymas_utani_foglalas_engedelyezett()
    {
        var service = new BookingService(NewDb());
        await service.CreateAsync(1, Tanar, 1, null, H(8), H(10), null);

        var (booking, error) = await service.CreateAsync(2, Tanar, 1, null, H(10), H(12), null);

        Assert.NotNull(booking);
        Assert.Null(error);
    }

    [Fact]
    public async Task Mas_eszkozre_ugyanakkor_lehet_foglalni()
    {
        var service = new BookingService(NewDb());
        await service.CreateAsync(1, Tanar, 1, null, H(8), H(10), null);

        var (booking, _) = await service.CreateAsync(1, Tanar, 2, null, H(8), H(10), null);

        Assert.NotNull(booking);
    }

    [Fact]
    public async Task Terem_utkozes_is_ellenorzott()
    {
        var service = new BookingService(NewDb());
        await service.CreateAsync(1, Tanar, null, 1, H(8), H(10), null);

        var (booking, error) = await service.CreateAsync(2, Tanar, null, 1, H(9), H(10), null);

        Assert.Null(booking);
        Assert.Equal(BookingService.ConflictMessage, error);
    }

    [Fact]
    public async Task Ugyanaz_az_id_eszkoz_es_terem_nem_utkozik()
    {
        var service = new BookingService(NewDb());
        await service.CreateAsync(1, Tanar, 1, null, H(8), H(10), null);

        var (booking, _) = await service.CreateAsync(1, Tanar, null, 1, H(8), H(10), null);

        Assert.NotNull(booking);
    }

    [Fact]
    public async Task Eszkoz_es_terem_egyszerre_nem_adhato_meg()
    {
        var service = new BookingService(NewDb());

        var (booking, _) = await service.CreateAsync(1, Tanar, 1, 1, H(8), H(10), null);

        Assert.Null(booking);
    }

    [Fact]
    public async Task Sem_eszkoz_sem_terem_hibas()
    {
        var service = new BookingService(NewDb());

        var (booking, _) = await service.CreateAsync(1, Tanar, null, null, H(8), H(10), null);

        Assert.Null(booking);
    }

    [Fact]
    public async Task Diak_nem_foglalhat_tiltott_eszkozt()
    {
        var service = new BookingService(NewDb());

        var (booking, error) = await service.CreateAsync(5, Diak, 1, null, H(8), H(9), null);

        Assert.Null(booking);
        Assert.NotNull(error);
    }

    [Fact]
    public async Task Diak_foglalhat_engedelyezett_eszkozt()
    {
        var service = new BookingService(NewDb());

        var (booking, _) = await service.CreateAsync(5, Diak, 2, null, H(8), H(9), null);

        Assert.NotNull(booking);
    }

    [Fact]
    public async Task Diak_nem_foglalhat_termet()
    {
        var service = new BookingService(NewDb());

        var (booking, _) = await service.CreateAsync(5, Diak, null, 1, H(8), H(9), null);

        Assert.Null(booking);
    }

    [Fact]
    public async Task Nem_foglalhato_terem_elutasitva()
    {
        var service = new BookingService(NewDb());

        var (booking, _) = await service.CreateAsync(1, Tanar, null, 2, H(8), H(9), null);

        Assert.Null(booking);
    }

    [Fact]
    public async Task Javitas_alatti_eszkoz_nem_foglalhato()
    {
        var service = new BookingService(NewDb());

        var (booking, _) = await service.CreateAsync(1, Tanar, 3, null, H(8), H(9), null);

        Assert.Null(booking);
    }

    [Fact]
    public async Task Veg_nem_lehet_kezdes_elott()
    {
        var service = new BookingService(NewDb());

        var (booking, _) = await service.CreateAsync(1, Tanar, 1, null, H(10), H(9), null);

        Assert.Null(booking);
    }

    [Fact]
    public async Task Multbeli_foglalas_elutasitva()
    {
        var service = new BookingService(NewDb());

        var (booking, _) = await service.CreateAsync(1, Tanar, 1, null, H(-48), H(-47), null);

        Assert.Null(booking);
    }

    [Theory]
    [InlineData(8, 10, 9, 11, true)]
    [InlineData(8, 10, 10, 12, false)]
    [InlineData(8, 12, 9, 10, true)]
    [InlineData(8, 9, 10, 11, false)]
    public void Overlaps_helyesen_szamol(int aS, int aE, int bS, int bE, bool expected)
    {
        Assert.Equal(expected, BookingService.Overlaps(H(aS), H(aE), H(bS), H(bE)));
    }
}
