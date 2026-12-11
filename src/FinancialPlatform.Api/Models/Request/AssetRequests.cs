namespace FinancialPlatform.Api.Models.Request;

public record CreateAssetRequest(
    string Symbol,
    string Name,
    string AssetType,
    decimal CurrentPrice,
    string Currency = "USD");

public record RefreshAssetPriceRequest(
    decimal Price);

public record UpdateAssetStatusRequest(
    string Status);
