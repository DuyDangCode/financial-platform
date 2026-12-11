namespace FinancialPlatform.Application.Features.Assets.Commands.CreateAsset;

public record CreateAssetCommand(
    string Symbol,
    string Name,
    string AssetType,
    decimal CurrentPrice,
    string Currency = "USD");
