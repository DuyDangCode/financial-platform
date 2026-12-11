namespace FinancialPlatform.Application.Features.Users.Queries.ListUsers;

public record ListUsersQuery(bool? IsActive = null, string? Search = null);
