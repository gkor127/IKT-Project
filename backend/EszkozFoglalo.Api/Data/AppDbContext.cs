using EszkozFoglalo.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace EszkozFoglalo.Api.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Role> Roles => Set<Role>();
    public DbSet<User> Users => Set<User>();
    public DbSet<Room> Rooms => Set<Room>();
    public DbSet<Device> Devices => Set<Device>();
    public DbSet<Booking> Bookings => Set<Booking>();
    public DbSet<Ticket> Tickets => Set<Ticket>();
    public DbSet<TicketComment> TicketComments => Set<TicketComment>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        // Szerepkörök fix adatként (Diák, Tanár, Admin)
        b.Entity<Role>(e =>
        {
            e.Property(r => r.Name).HasMaxLength(50);
            e.HasIndex(r => r.Name).IsUnique();
            e.HasData(
                new Role { Id = 1, Name = RoleNames.Student },
                new Role { Id = 2, Name = RoleNames.Teacher },
                new Role { Id = 3, Name = RoleNames.Admin });
        });

        b.Entity<User>(e =>
        {
            e.Property(u => u.FullName).HasMaxLength(100);
            e.Property(u => u.Email).HasMaxLength(200);
            e.HasIndex(u => u.Email).IsUnique();
            e.HasOne(u => u.Role).WithMany().HasForeignKey(u => u.RoleId).OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<Room>(e =>
        {
            e.Property(r => r.Name).HasMaxLength(100);
            e.Property(r => r.Building).HasMaxLength(100);
        });

        b.Entity<Device>(e =>
        {
            e.Property(d => d.Name).HasMaxLength(100);
            e.Property(d => d.Type).HasMaxLength(50);
            e.Property(d => d.SerialNumber).HasMaxLength(100);
            e.HasIndex(d => d.SerialNumber).IsUnique();
            e.Property(d => d.Status).HasConversion<string>().HasMaxLength(20);
            e.HasOne(d => d.Room).WithMany().HasForeignKey(d => d.RoomId).OnDelete(DeleteBehavior.SetNull);
        });

        b.Entity<Booking>(e =>
        {
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
            e.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Device).WithMany().HasForeignKey(x => x.DeviceId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Room).WithMany().HasForeignKey(x => x.RoomId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => new { x.DeviceId, x.StartTime, x.EndTime });
            e.HasIndex(x => new { x.RoomId, x.StartTime, x.EndTime });
            // Pontosan az egyik legyen kitöltve: eszköz VAGY terem
            e.ToTable(t => t.HasCheckConstraint("CK_Booking_DeviceXorRoom",
                "(\"DeviceId\" IS NULL) <> (\"RoomId\" IS NULL)"));
            e.ToTable(t => t.HasCheckConstraint("CK_Booking_EndAfterStart",
                "\"EndTime\" > \"StartTime\""));
        });

        b.Entity<Ticket>(e =>
        {
            e.Property(t => t.Title).HasMaxLength(150);
            e.Property(t => t.Status).HasConversion<string>().HasMaxLength(20);
            e.Property(t => t.Priority).HasConversion<string>().HasMaxLength(20);
            e.HasOne(t => t.Device).WithMany().HasForeignKey(t => t.DeviceId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(t => t.Reporter).WithMany().HasForeignKey(t => t.ReporterId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(t => t.Assignee).WithMany().HasForeignKey(t => t.AssigneeId).OnDelete(DeleteBehavior.SetNull);
        });

        b.Entity<TicketComment>(e =>
        {
            e.HasOne<Ticket>().WithMany(t => t.Comments).HasForeignKey(c => c.TicketId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(c => c.User).WithMany().HasForeignKey(c => c.UserId).OnDelete(DeleteBehavior.Restrict);
        });
    }
}
