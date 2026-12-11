using FinancialPlatform.Domain.Entities;

namespace FinancialPlatform.Domain.Interfaces;

public interface IExecutionRepository
{
    Task<Execution?> GetByOrderIdAsync(Guid orderId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Execution>> GetByOrderIdsAsync(IEnumerable<Guid> orderIds, CancellationToken cancellationToken = default);
    Task AddAsync(Execution execution, CancellationToken cancellationToken = default);
}
