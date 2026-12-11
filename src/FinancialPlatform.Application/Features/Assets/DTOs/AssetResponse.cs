namespace FinancialPlatform.Application.Features.Assets.DTOs;

public record AssetResponse(
    Guid Id,
    string Symbol,
    string Name,
    string AssetType,
    decimal CurrentPrice,
    string Currency,
    DateTime PriceUpdatedAt,
    string Status);
