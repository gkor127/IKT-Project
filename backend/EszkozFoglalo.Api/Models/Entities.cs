namespace EszkozFoglalo.Api.Models;

// Az adatmodell a docs/db-diagram.drawio diagramot követi.

public static class RoleNames
{
    public const string Student = "Diák";
    public const string Teacher = "Tanár";
    public const string Admin = "Admin";
    public static readonly string[] All = { Student, Teacher, Admin };
}

public enum DeviceStatus { Available, UnderRepair, Retired }

public enum BookingStatus { Active, Cancelled }

public enum TicketStatus { New, InProgress, Resolved, Rejected }

public enum TicketPriority { Low, Medium, High }

public class Role
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
}

public class User
{
    public int Id { get; set; }
    public string FullName { get; set; } = "";
    public string Email { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public int RoleId { get; set; }
    public Role? Role { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class Room
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Building { get; set; } = "";
    public int Floor { get; set; }
    public int Capacity { get; set; }
    public bool IsBookable { get; set; } = true;
}

public class Device
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Type { get; set; } = "";          // pl. projektor, laptop
    public string SerialNumber { get; set; } = "";
    public int? RoomId { get; set; }                // hol található (lehet NULL)
    public Room? Room { get; set; }
    public DeviceStatus Status { get; set; } = DeviceStatus.Available;
    public bool StudentBookable { get; set; }
    public string? QrCode { get; set; }
}

// Egy foglalás vagy eszközre, vagy teremre szól (pontosan az egyik van kitöltve)
public class Booking
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public User? User { get; set; }
    public int? DeviceId { get; set; }
    public Device? Device { get; set; }
    public int? RoomId { get; set; }
    public Room? Room { get; set; }
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
    public BookingStatus Status { get; set; } = BookingStatus.Active;
    public string? Note { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class Ticket
{
    public int Id { get; set; }
    public int DeviceId { get; set; }
    public Device? Device { get; set; }
    public int ReporterId { get; set; }
    public User? Reporter { get; set; }
    public int? AssigneeId { get; set; }            // a jegyet intéző admin
    public User? Assignee { get; set; }
    public string Title { get; set; } = "";
    public string Description { get; set; } = "";
    public TicketPriority Priority { get; set; } = TicketPriority.Medium;
    public TicketStatus Status { get; set; } = TicketStatus.New;
    public string? PhotoPath { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ResolvedAt { get; set; }
    public List<TicketComment> Comments { get; set; } = new();
}

public class TicketComment
{
    public int Id { get; set; }
    public int TicketId { get; set; }
    public int UserId { get; set; }
    public User? User { get; set; }
    public string Content { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
