using FinancialPlatform.Domain.Entities;
using FinancialPlatform.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace FinancialPlatform.Infrastructure.Persistence.Repositories;

public class PositionRepository : IPositionRepository
{
    private readonly AppDbContext _dbContext;

    public PositionRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<Position?> GetByPortfolioAndAssetAsync(Guid portfolioId, Guid assetId, CancellationToken cancellationToken = default)
        => _dbContext.Positions.FirstOrDefaultAsync(p => p.PortfolioId == portfolioId && p.AssetId == assetId, cancellationToken);

    public async Task<IReadOnlyList<Position>> GetByPortfolioIdAsync(
        Guid portfolioId,
        bool includeClosed = false,
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.Positions
            .AsNoTracking()
            .Where(p => p.PortfolioId == portfolioId);
        if (!includeClosed)
        {
            query = query.Where(p => p.Quantity > 0);
        }

        return await query.ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Position>> GetByPortfolioIdsAsync(
        IEnumerable<Guid> portfolioIds,
        bool includeClosed = false,
        CancellationToken cancellationToken = default)
    {
        var idList = portfolioIds.Distinct().ToList();
        if (idList.Count == 0)
        {
            return Array.Empty<Position>();
        }

        var query = _dbContext.Positions
            .AsNoTracking()
            .Where(p => idList.Contains(p.PortfolioId));
        if (!includeClosed)
        {
            query = query.Where(p => p.Quantity > 0);
        }

        return await query.ToListAsync(cancellationToken);
    }

    public async Task AddAsync(Position position, CancellationToken cancellationToken = default)
    {
        await _dbContext.Positions.AddAsync(position, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(Position position, CancellationToken cancellationToken = default)
    {
        _dbContext.Positions.Update(position);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
