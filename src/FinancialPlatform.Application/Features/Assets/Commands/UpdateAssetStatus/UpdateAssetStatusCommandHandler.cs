using FinancialPlatform.Application.Abstractions.Caching;
using FinancialPlatform.Application.Features.Assets.DTOs;
using FinancialPlatform.Domain.Enums;
using FinancialPlatform.Domain.Exceptions;
using FinancialPlatform.Domain.Interfaces;

namespace FinancialPlatform.Application.Features.Assets.Commands.UpdateAssetStatus;

public class UpdateAssetStatusCommandHandler
{
    private readonly IAssetRepository _assetRepository;
    private readonly IMarketDataCache _marketDataCache;
    private readonly IPortfolioSummaryCache _portfolioSummaryCache;

    public UpdateAssetStatusCommandHandler(
        IAssetRepository assetRepository,
        IMarketDataCache? marketDataCache = null,
        IPortfolioSummaryCache? portfolioSummaryCache = null)
    {
        _assetRepository = assetRepository;
        _marketDataCache = marketDataCache ?? NullMarketDataCache.Instance;
        _portfolioSummaryCache = portfolioSummaryCache ?? NullPortfolioSummaryCache.Instance;
    }

    public async Task<AssetResponse> Handle(
        UpdateAssetStatusCommand command,
        CancellationToken cancellationToken = default)
    {
        var asset = await _assetRepository.GetBySymbolAsync(command.Symbol, cancellationToken);
        if (asset is null)
        {
            throw new DomainException($"Asset '{command.Symbol.Trim().ToUpperInvariant()}' not found.");
        }

        if (!Enum.TryParse<AssetStatus>(command.Status?.Trim(), ignoreCase: true, out var status))
        {
            throw new DomainException("Status must be ACTIVE or INACTIVE.");
        }

        if (status == AssetStatus.ACTIVE)
        {
            asset.Activate();
        }
        else
        {
            asset.Deactivate();
        }

        await _assetRepository.UpdateAsync(asset, cancellationToken);
        await SafeCache.RunAsync(() => _marketDataCache.InvalidateAssetAsync(asset.Id, asset.Symbol, cancellationToken));
        await SafeCache.RunAsync(() => _portfolioSummaryCache.InvalidateAllOnMarketPriceChangeAsync(cancellationToken));

        return new AssetResponse(
            asset.Id,
            asset.Symbol,
            asset.Name,
            asset.AssetType.ToString(),
            asset.CurrentPrice,
            asset.Currency,
            asset.PriceUpdatedAt,
            asset.Status.ToString());
    }
}
