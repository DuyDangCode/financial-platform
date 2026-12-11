namespace FinancialPlatform.Application.Features.Assets.Commands.RefreshAssetPrice;

public record RefreshAssetPriceCommand(string Symbol, decimal Price);
