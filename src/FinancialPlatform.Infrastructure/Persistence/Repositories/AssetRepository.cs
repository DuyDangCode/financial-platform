using FinancialPlatform.Domain.Entities;
using FinancialPlatform.Domain.Enums;
using FinancialPlatform.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace FinancialPlatform.Infrastructure.Persistence.Repositories;

public class AssetRepository : IAssetRepository
{
    private readonly AppDbContext _dbContext;

    public AssetRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<Asset?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        => _dbContext.Assets.FirstOrDefaultAsync(a => a.Id == id, cancellationToken);

    public Task<Asset?> GetBySymbolAsync(string symbol, CancellationToken cancellationToken = default)
    {
        var normalized = symbol.Trim().ToUpperInvariant();
        return _dbContext.Assets.FirstOrDefaultAsync(a => a.Symbol == normalized, cancellationToken);
    }

    public async Task<IReadOnlyList<Asset>> ListAsync(
        string? search = null,
        AssetType? assetType = null,
        AssetStatus? status = null,
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.Assets.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToUpperInvariant();
            query = query.Where(a => a.Symbol.Contains(term) || a.Name.ToUpper().Contains(term));
        }

        if (assetType.HasValue)
        {
            query = query.Where(a => a.AssetType == assetType.Value);
        }

        if (status.HasValue)
        {
            query = query.Where(a => a.Status == status.Value);
        }

        return await query.OrderBy(a => a.Symbol).ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Asset>> GetByIdsAsync(IEnumerable<Guid> ids, CancellationToken cancellationToken = default)
    {
        var idList = ids.Distinct().ToList();
        if (idList.Count == 0)
        {
            return Array.Empty<Asset>();
        }

        return await _dbContext.Assets
            .AsNoTracking()
            .Where(a => idList.Contains(a.Id))
            .ToListAsync(cancellationToken);
    }

    public Task<bool> ExistsBySymbolAsync(string symbol, CancellationToken cancellationToken = default)
    {
        var normalized = symbol.Trim().ToUpperInvariant();
        return _dbContext.Assets.AnyAsync(a => a.Symbol == normalized, cancellationToken);
    }

    public async Task AddAsync(Asset asset, CancellationToken cancellationToken = default)
    {
        await _dbContext.Assets.AddAsync(asset, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(Asset asset, CancellationToken cancellationToken = default)
    {
        _dbContext.Assets.Update(asset);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
