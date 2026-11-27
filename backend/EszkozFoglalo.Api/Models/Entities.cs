namespace EszkozFoglalo.Api.Models;

// Szerepkörök: diák, tanár, rendszergazda
public enum Role { Student, Teacher, Admin }

public enum TicketStatus { New, InProgress, Resolved, Rejected }

public enum TicketPriority { Low, Medium, High }

public class User
{
    public int Id { get; set; }
    public string Email { get; set; } = "";
    public string Name { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public Role Role { get; set; } = Role.Student;
}

// Eszköz vagy terem (Type mezővel különböztetjük meg)
public class Device
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Type { get; set; } = "";      // pl. projektor, laptop, terem
    public string Location { get; set; } = "";
    public bool IsAvailable { get; set; } = true; // false = javítás alatt
    public bool StudentsCanBook { get; set; } = false;
}

public class Booking
{
    public int Id { get; set; }
    public int DeviceId { get; set; }
    public Device? Device { get; set; }
    public int UserId { get; set; }
    public User? User { get; set; }
    public DateTime Start { get; set; }
    public DateTime End { get; set; }
    public string? Note { get; set; }
}

public class Ticket
{
    public int Id { get; set; }
    public int DeviceId { get; set; }
    public Device? Device { get; set; }
    public int ReporterId { get; set; }
    public User? Reporter { get; set; }
    public string Description { get; set; } = "";
    public TicketPriority Priority { get; set; } = TicketPriority.Medium;
    public TicketStatus Status { get; set; } = TicketStatus.New;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public List<TicketComment> Comments { get; set; } = new();
}

public class TicketComment
{
    public int Id { get; set; }
    public int TicketId { get; set; }
    public int AuthorId { get; set; }
    public User? Author { get; set; }
    public string Text { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
