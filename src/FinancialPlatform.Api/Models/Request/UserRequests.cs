namespace FinancialPlatform.Api.Models.Request;

public record UpdateProfileRequest(
    string? FirstName,
    string? LastName,
    string? DisplayName,
    string? PhoneNumber);

public record UpdateUserStatusRequest(bool IsActive);
