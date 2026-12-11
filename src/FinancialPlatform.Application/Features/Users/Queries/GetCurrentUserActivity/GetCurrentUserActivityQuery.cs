namespace FinancialPlatform.Application.Features.Users.Queries.GetCurrentUserActivity;

public record GetCurrentUserActivityQuery(Guid UserId, int Limit = 50);
