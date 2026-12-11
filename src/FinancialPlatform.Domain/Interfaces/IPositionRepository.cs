using FinancialPlatform.Domain.Entities;

namespace FinancialPlatform.Domain.Interfaces;

public interface IPositionRepository
{
    Task<Position?> GetByPortfolioAndAssetAsync(Guid portfolioId, Guid assetId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Position>> GetByPortfolioIdAsync(Guid portfolioId, bool includeClosed = false, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Position>> GetByPortfolioIdsAsync(IEnumerable<Guid> portfolioIds, bool includeClosed = false, CancellationToken cancellationToken = default);
    Task AddAsync(Position position, CancellationToken cancellationToken = default);
    Task UpdateAsync(Position position, CancellationToken cancellationToken = default);
}
