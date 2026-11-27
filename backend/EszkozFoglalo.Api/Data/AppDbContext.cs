using EszkozFoglalo.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace EszkozFoglalo.Api.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<User> Users => Set<User>();
    public DbSet<Device> Devices => Set<Device>();
    public DbSet<Booking> Bookings => Set<Booking>();
    public DbSet<Ticket> Tickets => Set<Ticket>();
    public DbSet<TicketComment> TicketComments => Set<TicketComment>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<User>().HasIndex(u => u.Email).IsUnique();

        // Enumokat szövegként tároljuk, olvashatóbb az adatbázisban
        b.Entity<User>().Property(u => u.Role).HasConversion<string>();
        b.Entity<Ticket>().Property(t => t.Status).HasConversion<string>();
        b.Entity<Ticket>().Property(t => t.Priority).HasConversion<string>();

        b.Entity<Booking>().HasIndex(x => new { x.DeviceId, x.Start, x.End });
    }
}
