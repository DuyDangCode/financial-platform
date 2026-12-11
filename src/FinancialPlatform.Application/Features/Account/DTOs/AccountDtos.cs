namespace FinancialPlatform.Application.Features.Account.DTOs;

public record PortfolioSummaryResponse(
    Guid Id,
    Guid UserId,
    string Name,
    string BaseCurrency,
    string Status,
    string? Notes,
    decimal MarketValue,
    decimal UnrealizedPnL,
    decimal RealizedPnL,
    decimal TotalPnL,
    DateTime CreatedAt);

public record PositionResponse(
    Guid Id,
    Guid PortfolioId,
    Guid AssetId,
    string Symbol,
    string AssetName,
    decimal Quantity,
    decimal? AverageEntryPrice,
    decimal CurrentPrice,
    decimal MarketValue,
    decimal CostBasis,
    decimal UnrealizedPnL,
    decimal UnrealizedPnLPercent,
    decimal RealizedPnL,
    bool IsClosed);

public record PortfolioDetailResponse(
    Guid Id,
    string Name,
    string BaseCurrency,
    string Status,
    string? Notes,
    decimal MarketValue,
    decimal CostBasis,
    decimal UnrealizedPnL,
    decimal RealizedPnL,
    decimal TotalPnL,
    IReadOnlyList<PositionResponse> Positions,
    DateTime CreatedAt,
    DateTime? UpdatedAt);

public record AllocationItemDto(
    string Symbol,
    decimal MarketValue,
    decimal WeightPercent,
    decimal UnrealizedPnL);

public record PortfolioPerformanceResponse(
    Guid PortfolioId,
    string BaseCurrency,
    decimal TotalMarketValue,
    decimal TotalCostBasis,
    decimal UnrealizedPnL,
    decimal UnrealizedPnLPercent,
    decimal RealizedPnL,
    decimal TotalPnL,
    int OpenPositionsCount,
    DateTime CalculatedAt,
    IReadOnlyList<AllocationItemDto> Allocations);
