namespace FinancialPlatform.Infrastructure.Caching;

public sealed class CacheOptions
{
    public const string SectionName = "Caching";

    public bool Enabled { get; set; } = true;
    public int AssetPriceTtlSeconds { get; set; } = 60;
    public int PortfolioSummaryTtlSeconds { get; set; } = 30;
    public int VersionKeyTtlSeconds { get; set; } = 3600;
    public int RedisConnectTimeoutMs { get; set; } = 500;
    public int RedisOperationTimeoutMs { get; set; } = 500;
    public int RedisCircuitBreakerSeconds { get; set; } = 15;
    public string KeyPrefix { get; set; } = "fp:";
}
