using FinancialPlatform.Domain.Entities;
using FinancialPlatform.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace FinancialPlatform.Infrastructure.Persistence.Repositories;

public class PortfolioRepository : IPortfolioRepository
{
    private readonly AppDbContext _dbContext;

    public PortfolioRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<Portfolio?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        => _dbContext.Portfolios.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Portfolio>> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default)
        => await _dbContext.Portfolios
            .AsNoTracking()
            .Where(p => p.UserId == userId)
            .OrderByDescending(p => p.CreatedAt)
            .ToListAsync(cancellationToken);

    public Task<bool> ExistsByNameForUserAsync(
        Guid userId,
        string name,
        Guid? excludePortfolioId = null,
        CancellationToken cancellationToken = default)
    {
        var normalized = name.Trim().ToUpperInvariant();
        return _dbContext.Portfolios.AnyAsync(
            p => p.UserId == userId
                 && p.Name.ToUpper() == normalized
                 && (!excludePortfolioId.HasValue || p.Id != excludePortfolioId.Value),
            cancellationToken);
    }

    public async Task AddAsync(Portfolio portfolio, CancellationToken cancellationToken = default)
    {
        await _dbContext.Portfolios.AddAsync(portfolio, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(Portfolio portfolio, CancellationToken cancellationToken = default)
    {
        _dbContext.Portfolios.Update(portfolio);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
