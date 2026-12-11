using FinancialPlatform.Domain.Entities;
using FinancialPlatform.Domain.Enums;

namespace FinancialPlatform.Domain.Interfaces;

public interface IOrderRepository
{
    Task<Order?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Order>> ListAsync(
        Guid portfolioId,
        OrderStatus? status = null,
        Guid? assetId = null,
        OrderSide? side = null,
        DateTime? from = null,
        DateTime? to = null,
        CancellationToken cancellationToken = default);
    Task<int> CountPendingByPortfolioIdsAsync(IEnumerable<Guid> portfolioIds, CancellationToken cancellationToken = default);
    Task AddAsync(Order order, CancellationToken cancellationToken = default);
    Task UpdateAsync(Order order, CancellationToken cancellationToken = default);
}
