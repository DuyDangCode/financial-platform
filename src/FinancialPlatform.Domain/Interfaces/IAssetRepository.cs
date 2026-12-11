using FinancialPlatform.Domain.Entities;
using FinancialPlatform.Domain.Enums;

namespace FinancialPlatform.Domain.Interfaces;

public interface IAssetRepository
{
    Task<Asset?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Asset?> GetBySymbolAsync(string symbol, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Asset>> ListAsync(string? search = null, AssetType? assetType = null, AssetStatus? status = null, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Asset>> GetByIdsAsync(IEnumerable<Guid> ids, CancellationToken cancellationToken = default);
    Task<bool> ExistsBySymbolAsync(string symbol, CancellationToken cancellationToken = default);
    Task AddAsync(Asset asset, CancellationToken cancellationToken = default);
    Task UpdateAsync(Asset asset, CancellationToken cancellationToken = default);
}
