namespace FinancialPlatform.Application.Features.Users.DTOs;

public record UserProfileResponse(
    Guid Id,
    string UserName,
    string Email,
    string? FirstName,
    string? LastName,
    string? DisplayName,
    string? PhoneNumber,
    bool IsActive,
    IReadOnlyList<string> Roles,
    DateTime CreatedAt);

public record AuditLogDto(
    long Id,
    Guid? ActorUserId,
    string Action,
    string? EntityType,
    string? EntityId,
    DateTime OccurredAt,
    string? IpAddress,
    string? Details);
