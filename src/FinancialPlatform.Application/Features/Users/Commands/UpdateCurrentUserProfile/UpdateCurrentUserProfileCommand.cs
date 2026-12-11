namespace FinancialPlatform.Application.Features.Users.Commands.UpdateCurrentUserProfile;

public record UpdateCurrentUserProfileCommand(
    Guid UserId,
    string? FirstName,
    string? LastName,
    string? DisplayName,
    string? PhoneNumber);
