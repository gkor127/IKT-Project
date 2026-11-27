using EszkozFoglalo.Api.Data;
using EszkozFoglalo.Api.Models;
using EszkozFoglalo.Api.Services;
using Microsoft.EntityFrameworkCore;

namespace EszkozFoglalo.Tests;

public class BookingServiceTests
{
    private static AppDbContext NewDb()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var db = new AppDbContext(options);
        db.Devices.Add(new Device { Id = 1, Name = "Projektor", Type = "projektor", StudentsCanBook = false });
        db.Devices.Add(new Device { Id = 2, Name = "Laptop", Type = "laptop", StudentsCanBook = true });
        db.Devices.Add(new Device { Id = 3, Name = "Hibás laptop", Type = "laptop", IsAvailable = false, StudentsCanBook = true });
        db.SaveChanges();
        return db;
    }

    private static readonly DateTime Holnap = DateTime.UtcNow.Date.AddDays(1);

    [Fact]
    public async Task Utkozo_foglalast_elutasit()
    {
        var service = new BookingService(NewDb());
        await service.CreateAsync(1, Role.Teacher, 1, Holnap.AddHours(8), Holnap.AddHours(10), null);

        var (booking, error) = await service.CreateAsync(2, Role.Teacher, 1, Holnap.AddHours(9), Holnap.AddHours(11), null);

        Assert.Null(booking);
        Assert.NotNull(error);
    }

    [Fact]
    public async Task Kozvetlenul_egymas_utani_foglalas_engedelyezett()
    {
        var service = new BookingService(NewDb());
        await service.CreateAsync(1, Role.Teacher, 1, Holnap.AddHours(8), Holnap.AddHours(10), null);

        var (booking, error) = await service.CreateAsync(2, Role.Teacher, 1, Holnap.AddHours(10), Holnap.AddHours(12), null);

        Assert.NotNull(booking);
        Assert.Null(error);
    }

    [Fact]
    public async Task Mas_eszkozre_ugyanakkor_lehet_foglalni()
    {
        var service = new BookingService(NewDb());
        await service.CreateAsync(1, Role.Teacher, 1, Holnap.AddHours(8), Holnap.AddHours(10), null);

        var (booking, _) = await service.CreateAsync(1, Role.Teacher, 2, Holnap.AddHours(8), Holnap.AddHours(10), null);

        Assert.NotNull(booking);
    }

    [Fact]
    public async Task Diak_nem_foglalhat_tiltott_eszkozt()
    {
        var service = new BookingService(NewDb());

        var (booking, error) = await service.CreateAsync(5, Role.Student, 1, Holnap.AddHours(8), Holnap.AddHours(9), null);

        Assert.Null(booking);
        Assert.NotNull(error);
    }

    [Fact]
    public async Task Javitas_alatti_eszkoz_nem_foglalhato()
    {
        var service = new BookingService(NewDb());

        var (booking, _) = await service.CreateAsync(1, Role.Teacher, 3, Holnap.AddHours(8), Holnap.AddHours(9), null);

        Assert.Null(booking);
    }

    [Fact]
    public async Task Veg_nem_lehet_kezdes_elott()
    {
        var service = new BookingService(NewDb());

        var (booking, _) = await service.CreateAsync(1, Role.Teacher, 1, Holnap.AddHours(10), Holnap.AddHours(9), null);

        Assert.Null(booking);
    }

    [Theory]
    [InlineData(8, 10, 9, 11, true)]
    [InlineData(8, 10, 10, 12, false)]
    [InlineData(8, 12, 9, 10, true)]
    [InlineData(8, 9, 10, 11, false)]
    public void Overlaps_helyesen_szamol(int aS, int aE, int bS, int bE, bool expected)
    {
        Assert.Equal(expected, BookingService.Overlaps(
            Holnap.AddHours(aS), Holnap.AddHours(aE), Holnap.AddHours(bS), Holnap.AddHours(bE)));
    }
}
