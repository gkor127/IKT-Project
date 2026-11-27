using System.ComponentModel.DataAnnotations;
using EszkozFoglalo.Api.Models;

namespace EszkozFoglalo.Api.Dtos;

public record LoginRequest([Required, EmailAddress] string Email, [Required] string Password);

public record LoginResponse(string Token, string Name, string Role);

public record RegisterRequest(
    [Required, EmailAddress] string Email,
    [Required, MinLength(2)] string Name,
    [Required, MinLength(8)] string Password,
    Role Role);

public record DeviceRequest(
    [Required] string Name,
    [Required] string Type,
    string Location,
    bool IsAvailable = true,
    bool StudentsCanBook = false);

public record BookingRequest([Required] int DeviceId, [Required] DateTime Start, [Required] DateTime End, string? Note);

public record BookingDto(int Id, int DeviceId, string DeviceName, int UserId, string UserName, DateTime Start, DateTime End, string? Note);

public record TicketRequest([Required] int DeviceId, [Required, MinLength(5)] string Description, TicketPriority Priority = TicketPriority.Medium);

public record TicketStatusRequest([Required] TicketStatus Status, string? Comment);

public record TicketDto(int Id, int DeviceId, string DeviceName, string ReporterName, string Description,
    string Priority, string Status, DateTime CreatedAt);
