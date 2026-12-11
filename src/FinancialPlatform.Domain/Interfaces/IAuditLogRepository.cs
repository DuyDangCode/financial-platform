using FinancialPlatform.Domain.Entities;

namespace FinancialPlatform.Domain.Interfaces;

public interface IAuditLogRepository
{
    Task AddAsync(AuditLog auditLog, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AuditLog>> GetRecentAsync(int limit = 50, string? action = null, Guid? actorUserId = null, CancellationToken cancellationToken = default);
}
