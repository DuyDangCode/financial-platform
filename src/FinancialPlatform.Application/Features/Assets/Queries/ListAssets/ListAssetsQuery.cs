namespace FinancialPlatform.Application.Features.Assets.Queries.ListAssets;

public record ListAssetsQuery(string? Search = null, string? AssetType = null, string? Status = null);
