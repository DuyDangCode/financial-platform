using FinancialPlatform.Domain.Entities;
using FinancialPlatform.Domain.Enums;
using FinancialPlatform.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace FinancialPlatform.Infrastructure.Persistence.Repositories;

public class TransactionRepository : ITransactionRepository
{
    private readonly AppDbContext _dbContext;

    public TransactionRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<Transaction?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        => _dbContext.Transactions
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == id, cancellationToken);

    public Task<Transaction?> GetByExecutionIdAsync(Guid executionId, CancellationToken cancellationToken = default)
        => _dbContext.Transactions
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.ExecutionId == executionId, cancellationToken);

    public async Task<IReadOnlyList<Transaction>> ListAsync(
        Guid portfolioId,
        Guid? assetId = null,
        OrderSide? side = null,
        Guid? orderId = null,
        DateTime? from = null,
        DateTime? to = null,
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.Transactions
            .AsNoTracking()
            .Where(t => t.PortfolioId == portfolioId);

        if (assetId.HasValue)
        {
            query = query.Where(t => t.AssetId == assetId.Value);
        }

        if (side.HasValue)
        {
            query = query.Where(t => t.Side == side.Value);
        }

        if (orderId.HasValue)
        {
            query = query.Where(t => t.OrderId == orderId.Value);
        }

        if (from.HasValue)
        {
            query = query.Where(t => t.ExecutedAt >= from.Value);
        }

        if (to.HasValue)
        {
            query = query.Where(t => t.ExecutedAt <= to.Value);
        }

        return await query.OrderByDescending(t => t.ExecutedAt).ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Transaction>> GetRecentByPortfolioIdsAsync(
        IEnumerable<Guid> portfolioIds,
        int limit = 10,
        CancellationToken cancellationToken = default)
    {
        var idList = portfolioIds.Distinct().ToList();
        if (idList.Count == 0)
        {
            return Array.Empty<Transaction>();
        }

        return await _dbContext.Transactions
            .AsNoTracking()
            .Where(t => idList.Contains(t.PortfolioId))
            .OrderByDescending(t => t.ExecutedAt)
            .Take(limit)
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(Transaction transaction, CancellationToken cancellationToken = default)
    {
        await _dbContext.Transactions.AddAsync(transaction, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
