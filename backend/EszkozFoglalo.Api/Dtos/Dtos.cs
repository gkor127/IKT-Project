using System.ComponentModel.DataAnnotations;
using EszkozFoglalo.Api.Models;

namespace EszkozFoglalo.Api.Dtos;

// --- Bejelentkezés ---
public record LoginRequest([Required, EmailAddress] string Email, [Required] string Password);
public record LoginResponse(string Token, string FullName, string Role);

// --- Termek ---
public record RoomRequest(
    [Required, MaxLength(100)] string Name,
    [MaxLength(100)] string Building,
    int Floor,
    [Range(0, 1000)] int Capacity,
    bool IsBookable = true);

public record RoomDto(int Id, string Name, string Building, int Floor, int Capacity, bool IsBookable);

// --- Eszközök ---
public record DeviceRequest(
    [Required, MaxLength(100)] string Name,
    [Required, MaxLength(50)] string Type,
    [Required, MaxLength(100)] string SerialNumber,
    int? RoomId,
    DeviceStatus Status = DeviceStatus.Available,
    bool StudentBookable = false);

public record DeviceDto(int Id, string Name, string Type, string SerialNumber, int? RoomId, string? RoomName,
    string Status, bool StudentBookable, string? QrCode);

// --- Foglalások ---
public record BookingRequest(int? DeviceId, int? RoomId, [Required] DateTime StartTime, [Required] DateTime EndTime,
    [MaxLength(500)] string? Note);

public record BookingDto(int Id, int? DeviceId, int? RoomId, string TargetName, int UserId, string UserName,
    DateTime StartTime, DateTime EndTime, string Status, string? Note);

// --- Hibajegyek ---
public record TicketRequest(
    [Required] int DeviceId,
    [Required, MinLength(3), MaxLength(150)] string Title,
    [Required, MinLength(5)] string Description,
    TicketPriority Priority = TicketPriority.Medium);

public record TicketStatusRequest([Required] TicketStatus Status, string? Comment);
public record TicketAssignRequest(int? AssigneeId);
public record CommentRequest([Required, MinLength(1), MaxLength(2000)] string Content);

public record TicketDto(int Id, int DeviceId, string DeviceName, string Title, string ReporterName,
    string? AssigneeName, string Priority, string Status, DateTime CreatedAt, DateTime? ResolvedAt);

public record CommentDto(int Id, string UserName, string Content, DateTime CreatedAt);

public record TicketDetailDto(int Id, int DeviceId, string DeviceName, string Title, string Description,
    int ReporterId, string ReporterName, int? AssigneeId, string? AssigneeName, string Priority, string Status,
    DateTime CreatedAt, DateTime? ResolvedAt, bool HasPhoto, List<CommentDto> Comments);

// --- Felhasználók (admin) ---
public record UserCreateRequest(
    [Required, EmailAddress] string Email,
    [Required, MinLength(2), MaxLength(100)] string FullName,
    [Required, MinLength(8)] string Password,
    [Required] string Role);

public record UserUpdateRequest(
    [Required, MinLength(2), MaxLength(100)] string FullName,
    [Required] string Role,
    bool IsActive,
    [MinLength(8)] string? NewPassword);

public record UserDto(int Id, string Email, string FullName, string Role, bool IsActive, DateTime CreatedAt);

public record ChangePasswordRequest([Required] string OldPassword, [Required, MinLength(8)] string NewPassword);
