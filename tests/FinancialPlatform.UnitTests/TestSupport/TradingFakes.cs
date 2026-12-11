using FinancialPlatform.Application.Abstractions.Persistence;
using FinancialPlatform.Domain.Entities;
using FinancialPlatform.Domain.Enums;
using FinancialPlatform.Domain.Interfaces;

namespace FinancialPlatform.UnitTests.TestSupport;

public sealed class FakeUnitOfWork : IUnitOfWork
{
    public async Task ExecuteInTransactionAsync(Func<CancellationToken, Task> action, CancellationToken cancellationToken = default)
        => await action(cancellationToken);

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        => Task.FromResult(1);
}

public sealed class FakePortfolioRepository : IPortfolioRepository
{
    public List<Portfolio> Items { get; } = new();

    public Task<Portfolio?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        => Task.FromResult(Items.FirstOrDefault(p => p.Id == id));

    public Task<IReadOnlyList<Portfolio>> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<Portfolio>>(
            Items.Where(p => p.UserId == userId).OrderByDescending(p => p.CreatedAt).ToList());

    public Task<bool> ExistsByNameForUserAsync(
        Guid userId,
        string name,
        Guid? excludePortfolioId = null,
        CancellationToken cancellationToken = default)
    {
        var normalized = name.Trim().ToUpperInvariant();
        var exists = Items.Any(p =>
            p.UserId == userId
            && p.Name.ToUpperInvariant() == normalized
            && (!excludePortfolioId.HasValue || p.Id != excludePortfolioId.Value));
        return Task.FromResult(exists);
    }

    public Task AddAsync(Portfolio portfolio, CancellationToken cancellationToken = default)
    {
        Items.Add(portfolio);
        return Task.CompletedTask;
    }

    public Task UpdateAsync(Portfolio portfolio, CancellationToken cancellationToken = default)
        => Task.CompletedTask;
}

public sealed class FakeAssetRepository : IAssetRepository
{
    public List<Asset> Items { get; } = new();

    public Task<Asset?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        => Task.FromResult(Items.FirstOrDefault(a => a.Id == id));

    public Task<Asset?> GetBySymbolAsync(string symbol, CancellationToken cancellationToken = default)
    {
        var normalized = symbol.Trim().ToUpperInvariant();
        return Task.FromResult(Items.FirstOrDefault(a => a.Symbol == normalized));
    }

    public Task<IReadOnlyList<Asset>> ListAsync(
        string? search = null,
        AssetType? assetType = null,
        AssetStatus? status = null,
        CancellationToken cancellationToken = default)
    {
        IEnumerable<Asset> q = Items;
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToUpperInvariant();
            q = q.Where(a => a.Symbol.Contains(term) || a.Name.ToUpperInvariant().Contains(term));
        }
        if (assetType.HasValue) q = q.Where(a => a.AssetType == assetType.Value);
        if (status.HasValue) q = q.Where(a => a.Status == status.Value);
        return Task.FromResult<IReadOnlyList<Asset>>(q.OrderBy(a => a.Symbol).ToList());
    }

    public Task<IReadOnlyList<Asset>> GetByIdsAsync(IEnumerable<Guid> ids, CancellationToken cancellationToken = default)
    {
        var set = ids.ToHashSet();
        return Task.FromResult<IReadOnlyList<Asset>>(Items.Where(a => set.Contains(a.Id)).ToList());
    }

    public Task<bool> ExistsBySymbolAsync(string symbol, CancellationToken cancellationToken = default)
    {
        var normalized = symbol.Trim().ToUpperInvariant();
        return Task.FromResult(Items.Any(a => a.Symbol == normalized));
    }

    public Task AddAsync(Asset asset, CancellationToken cancellationToken = default)
    {
        Items.Add(asset);
        return Task.CompletedTask;
    }

    public Task UpdateAsync(Asset asset, CancellationToken cancellationToken = default)
        => Task.CompletedTask;
}

public sealed class FakePositionRepository : IPositionRepository
{
    public List<Position> Items { get; } = new();

    public Task<Position?> GetByPortfolioAndAssetAsync(Guid portfolioId, Guid assetId, CancellationToken cancellationToken = default)
        => Task.FromResult(Items.FirstOrDefault(p => p.PortfolioId == portfolioId && p.AssetId == assetId));

    public Task<IReadOnlyList<Position>> GetByPortfolioIdAsync(Guid portfolioId, bool includeClosed = false, CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<Position>>(
            Items.Where(p => p.PortfolioId == portfolioId && (includeClosed || p.Quantity > 0)).ToList());

    public Task<IReadOnlyList<Position>> GetByPortfolioIdsAsync(IEnumerable<Guid> portfolioIds, bool includeClosed = false, CancellationToken cancellationToken = default)
    {
        var set = portfolioIds.ToHashSet();
        return Task.FromResult<IReadOnlyList<Position>>(
            Items.Where(p => set.Contains(p.PortfolioId) && (includeClosed || p.Quantity > 0)).ToList());
    }

    public Task AddAsync(Position position, CancellationToken cancellationToken = default)
    {
        Items.Add(position);
        return Task.CompletedTask;
    }

    public Task UpdateAsync(Position position, CancellationToken cancellationToken = default)
        => Task.CompletedTask;
}

public sealed class FakeOrderRepository : IOrderRepository
{
    public List<Order> Items { get; } = new();

    public Task<Order?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        => Task.FromResult(Items.FirstOrDefault(o => o.Id == id));

    public Task<IReadOnlyList<Order>> ListAsync(
        Guid portfolioId,
        OrderStatus? status = null,
        Guid? assetId = null,
        OrderSide? side = null,
        DateTime? from = null,
        DateTime? to = null,
        CancellationToken cancellationToken = default)
    {
        IEnumerable<Order> q = Items.Where(o => o.PortfolioId == portfolioId);
        if (status.HasValue) q = q.Where(o => o.Status == status.Value);
        if (assetId.HasValue) q = q.Where(o => o.AssetId == assetId.Value);
        if (side.HasValue) q = q.Where(o => o.Side == side.Value);
        if (from.HasValue) q = q.Where(o => o.CreatedAt >= from.Value);
        if (to.HasValue) q = q.Where(o => o.CreatedAt <= to.Value);
        return Task.FromResult<IReadOnlyList<Order>>(q.OrderByDescending(o => o.CreatedAt).ToList());
    }

    public Task<int> CountPendingByPortfolioIdsAsync(IEnumerable<Guid> portfolioIds, CancellationToken cancellationToken = default)
    {
        var set = portfolioIds.ToHashSet();
        return Task.FromResult(Items.Count(o => set.Contains(o.PortfolioId) && o.Status == OrderStatus.PENDING));
    }

    public Task AddAsync(Order order, CancellationToken cancellationToken = default)
    {
        Items.Add(order);
        return Task.CompletedTask;
    }

    public Task UpdateAsync(Order order, CancellationToken cancellationToken = default)
        => Task.CompletedTask;
}

public sealed class FakeExecutionRepository : IExecutionRepository
{
    public List<Execution> Items { get; } = new();

    public Task<Execution?> GetByOrderIdAsync(Guid orderId, CancellationToken cancellationToken = default)
        => Task.FromResult(Items.FirstOrDefault(e => e.OrderId == orderId));

    public Task<IReadOnlyList<Execution>> GetByOrderIdsAsync(IEnumerable<Guid> orderIds, CancellationToken cancellationToken = default)
    {
        var set = orderIds.ToHashSet();
        return Task.FromResult<IReadOnlyList<Execution>>(Items.Where(e => set.Contains(e.OrderId)).ToList());
    }

    public Task AddAsync(Execution execution, CancellationToken cancellationToken = default)
    {
        Items.Add(execution);
        return Task.CompletedTask;
    }
}

public sealed class FakeTransactionRepository : ITransactionRepository
{
    public List<Transaction> Items { get; } = new();

    public Task<Transaction?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        => Task.FromResult(Items.FirstOrDefault(t => t.Id == id));

    public Task<Transaction?> GetByExecutionIdAsync(Guid executionId, CancellationToken cancellationToken = default)
        => Task.FromResult(Items.FirstOrDefault(t => t.ExecutionId == executionId));

    public Task<IReadOnlyList<Transaction>> ListAsync(
        Guid portfolioId,
        Guid? assetId = null,
        OrderSide? side = null,
        Guid? orderId = null,
        DateTime? from = null,
        DateTime? to = null,
        CancellationToken cancellationToken = default)
    {
        IEnumerable<Transaction> q = Items.Where(t => t.PortfolioId == portfolioId);
        if (assetId.HasValue) q = q.Where(t => t.AssetId == assetId.Value);
        if (side.HasValue) q = q.Where(t => t.Side == side.Value);
        if (orderId.HasValue) q = q.Where(t => t.OrderId == orderId.Value);
        if (from.HasValue) q = q.Where(t => t.ExecutedAt >= from.Value);
        if (to.HasValue) q = q.Where(t => t.ExecutedAt <= to.Value);
        return Task.FromResult<IReadOnlyList<Transaction>>(q.OrderByDescending(t => t.ExecutedAt).ToList());
    }

    public Task<IReadOnlyList<Transaction>> GetRecentByPortfolioIdsAsync(
        IEnumerable<Guid> portfolioIds,
        int limit = 10,
        CancellationToken cancellationToken = default)
    {
        var set = portfolioIds.ToHashSet();
        return Task.FromResult<IReadOnlyList<Transaction>>(
            Items.Where(t => set.Contains(t.PortfolioId)).OrderByDescending(t => t.ExecutedAt).Take(limit).ToList());
    }

    public Task AddAsync(Transaction transaction, CancellationToken cancellationToken = default)
    {
        Items.Add(transaction);
        return Task.CompletedTask;
    }
}

public sealed class FakeAuditLogRepository : IAuditLogRepository
{
    public List<AuditLog> Items { get; } = new();

    public Task AddAsync(AuditLog auditLog, CancellationToken cancellationToken = default)
    {
        Items.Add(auditLog);
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<AuditLog>> GetRecentAsync(
        int limit = 50,
        string? action = null,
        Guid? actorUserId = null,
        CancellationToken cancellationToken = default)
    {
        IEnumerable<AuditLog> q = Items;
        if (!string.IsNullOrWhiteSpace(action)) q = q.Where(a => a.Action == action);
        if (actorUserId.HasValue) q = q.Where(a => a.ActorUserId == actorUserId.Value);
        return Task.FromResult<IReadOnlyList<AuditLog>>(q.OrderByDescending(a => a.OccurredAt).Take(limit).ToList());
    }
}
