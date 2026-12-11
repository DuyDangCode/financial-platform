using FinancialPlatform.Domain.Entities;
using FinancialPlatform.Domain.Enums;
using FinancialPlatform.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace FinancialPlatform.Infrastructure.Persistence.Repositories;

public class OrderRepository : IOrderRepository
{
    private readonly AppDbContext _dbContext;

    public OrderRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<Order?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        => _dbContext.Orders.FirstOrDefaultAsync(o => o.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Order>> ListAsync(
        Guid portfolioId,
        OrderStatus? status = null,
        Guid? assetId = null,
        OrderSide? side = null,
        DateTime? from = null,
        DateTime? to = null,
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.Orders
            .AsNoTracking()
            .Where(o => o.PortfolioId == portfolioId);

        if (status.HasValue)
        {
            query = query.Where(o => o.Status == status.Value);
        }

        if (assetId.HasValue)
        {
            query = query.Where(o => o.AssetId == assetId.Value);
        }

        if (side.HasValue)
        {
            query = query.Where(o => o.Side == side.Value);
        }

        if (from.HasValue)
        {
            query = query.Where(o => o.CreatedAt >= from.Value);
        }

        if (to.HasValue)
        {
            query = query.Where(o => o.CreatedAt <= to.Value);
        }

        return await query.OrderByDescending(o => o.CreatedAt).ToListAsync(cancellationToken);
    }

    public async Task<int> CountPendingByPortfolioIdsAsync(
        IEnumerable<Guid> portfolioIds,
        CancellationToken cancellationToken = default)
    {
        var idList = portfolioIds.Distinct().ToList();
        if (idList.Count == 0)
        {
            return 0;
        }

        return await _dbContext.Orders.CountAsync(
            o => idList.Contains(o.PortfolioId) && o.Status == OrderStatus.PENDING,
            cancellationToken);
    }

    public async Task AddAsync(Order order, CancellationToken cancellationToken = default)
    {
        await _dbContext.Orders.AddAsync(order, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(Order order, CancellationToken cancellationToken = default)
    {
        _dbContext.Orders.Update(order);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
