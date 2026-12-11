using FinancialPlatform.Application.Features.Users.DTOs;
using FinancialPlatform.Domain.Interfaces;

namespace FinancialPlatform.Application.Features.Users.Queries.GetCurrentUserActivity;

public sealed class GetCurrentUserActivityQueryHandler
{
    private readonly IAuditLogRepository _auditLogRepository;

    public GetCurrentUserActivityQueryHandler(IAuditLogRepository auditLogRepository)
    {
        _auditLogRepository = auditLogRepository;
    }

    public async Task<IReadOnlyList<AuditLogDto>> Handle(
        GetCurrentUserActivityQuery query,
        CancellationToken cancellationToken = default)
    {
        var limit = Math.Clamp(query.Limit, 1, 100);
        var logs = await _auditLogRepository.GetRecentAsync(
            limit: limit,
            actorUserId: query.UserId,
            cancellationToken: cancellationToken);

        return logs
            .Select(l => new AuditLogDto(
                l.Id,
                l.ActorUserId,
                l.Action,
                l.EntityType,
                l.EntityId,
                l.OccurredAt,
                l.IpAddress,
                l.Details))
            .ToList();
    }
}
