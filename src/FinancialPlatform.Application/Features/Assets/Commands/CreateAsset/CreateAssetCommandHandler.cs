using FinancialPlatform.Application.Abstractions.Caching;
using FinancialPlatform.Application.Features.Assets.DTOs;
using FinancialPlatform.Domain.Entities;
using FinancialPlatform.Domain.Enums;
using FinancialPlatform.Domain.Exceptions;
using FinancialPlatform.Domain.Interfaces;

namespace FinancialPlatform.Application.Features.Assets.Commands.CreateAsset;

public class CreateAssetCommandHandler
{
    private readonly IAssetRepository _assetRepository;
    private readonly IMarketDataCache _marketDataCache;

    public CreateAssetCommandHandler(
        IAssetRepository assetRepository,
        IMarketDataCache? marketDataCache = null)
    {
        _assetRepository = assetRepository;
        _marketDataCache = marketDataCache ?? NullMarketDataCache.Instance;
    }

    public async Task<AssetResponse> Handle(
        CreateAssetCommand command,
        CancellationToken cancellationToken = default)
    {
        if (!Enum.TryParse<AssetType>(command.AssetType?.Trim(), ignoreCase: true, out var parsedType))
        {
            throw new DomainException("AssetType must be STOCK or ETF.");
        }

        var exists = await _assetRepository.ExistsBySymbolAsync(command.Symbol, cancellationToken);
        if (exists)
        {
            throw new ConflictException($"Asset '{command.Symbol.Trim().ToUpperInvariant()}' already exists.");
        }

        var asset = Asset.Create(command.Symbol, command.Name, parsedType, command.CurrentPrice, command.Currency);
        await _assetRepository.AddAsync(asset, cancellationToken);
        await SafeCache.RunAsync(() => _marketDataCache.InvalidateAssetAsync(asset.Id, asset.Symbol, cancellationToken));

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
