using FinancialPlatform.Domain.Entities;
using FinancialPlatform.Domain.Enums;

namespace FinancialPlatform.Domain.Interfaces;

public interface ITransactionRepository
{
    Task<Transaction?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Transaction?> GetByExecutionIdAsync(Guid executionId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Transaction>> ListAsync(
        Guid portfolioId,
        Guid? assetId = null,
        OrderSide? side = null,
        Guid? orderId = null,
        DateTime? from = null,
        DateTime? to = null,
        CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Transaction>> GetRecentByPortfolioIdsAsync(IEnumerable<Guid> portfolioIds, int limit = 10, CancellationToken cancellationToken = default);
    Task AddAsync(Transaction transaction, CancellationToken cancellationToken = default);
}
