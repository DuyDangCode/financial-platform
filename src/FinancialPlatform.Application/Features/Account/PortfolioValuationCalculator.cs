using FinancialPlatform.Application.Features.Account.DTOs;
using FinancialPlatform.Domain.Entities;

namespace FinancialPlatform.Application.Features.Account;

internal static class PortfolioValuationCalculator
{
    public static PositionResponse ToPositionResponse(Position position, Asset? asset)
    {
        var currentPrice = asset?.CurrentPrice ?? 0m;
        var symbol = asset?.Symbol ?? "UNKNOWN";
        var assetName = asset?.Name ?? "Unknown Asset";

        var marketValue = position.Quantity * currentPrice;
        var avg = position.AverageEntryPrice ?? 0m;
        var costBasis = position.Quantity * avg;
        var unrealizedPnL = position.IsClosed ? 0m : (currentPrice - avg) * position.Quantity;
        var unrealizedPnLPercent = !position.IsClosed && costBasis > 0m
            ? Math.Round((unrealizedPnL / costBasis) * 100m, 2)
            : 0m;

        return new PositionResponse(
            position.Id,
            position.PortfolioId,
            position.AssetId,
            symbol,
            assetName,
            position.Quantity,
            position.AverageEntryPrice,
            currentPrice,
            marketValue,
            costBasis,
            unrealizedPnL,
            unrealizedPnLPercent,
            position.RealizedPnL,
            position.IsClosed);
    }

    public static PortfolioSummaryResponse ToSummaryResponse(
        Portfolio portfolio,
        IReadOnlyList<Position> allPositions,
        IReadOnlyDictionary<Guid, Asset> assetsById)
    {
        var openPositions = allPositions.Where(p => !p.IsClosed).ToList();
        decimal marketValue = 0m;
        decimal unrealizedPnL = 0m;

        foreach (var pos in openPositions)
        {
            var price = assetsById.TryGetValue(pos.AssetId, out var asset) ? asset.CurrentPrice : 0m;
            marketValue += pos.Quantity * price;
            unrealizedPnL += (price - (pos.AverageEntryPrice ?? 0m)) * pos.Quantity;
        }

        var realizedPnL = allPositions.Sum(p => p.RealizedPnL);
        var totalPnL = unrealizedPnL + realizedPnL;

        return new PortfolioSummaryResponse(
            portfolio.Id,
            portfolio.UserId,
            portfolio.Name,
            portfolio.BaseCurrency,
            portfolio.Status.ToString(),
            portfolio.Notes,
            marketValue,
            unrealizedPnL,
            realizedPnL,
            totalPnL,
            portfolio.CreatedAt);
    }
}
