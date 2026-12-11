using FinancialPlatform.Application.Features.Transactions.DTOs;
using FinancialPlatform.Domain.Enums;
using FinancialPlatform.Domain.Exceptions;
using FinancialPlatform.Domain.Interfaces;

namespace FinancialPlatform.Application.Features.Transactions.Queries.ListTransactions;

public class ListTransactionsQueryHandler
{
    private readonly IPortfolioRepository _portfolioRepository;
    private readonly ITransactionRepository _transactionRepository;
    private readonly IAssetRepository _assetRepository;

    public ListTransactionsQueryHandler(
        IPortfolioRepository portfolioRepository,
        ITransactionRepository transactionRepository,
        IAssetRepository assetRepository)
    {
        _portfolioRepository = portfolioRepository;
        _transactionRepository = transactionRepository;
        _assetRepository = assetRepository;
    }

    public async Task<IReadOnlyList<TransactionResponse>> Handle(
        ListTransactionsQuery query,
        CancellationToken cancellationToken = default)
    {
        var portfolio = await _portfolioRepository.GetByIdAsync(query.PortfolioId, cancellationToken);
        if (portfolio is null || portfolio.UserId != query.UserId)
        {
            throw new DomainException("Portfolio not found.");
        }

        OrderSide? parsedSide = null;
        if (!string.IsNullOrWhiteSpace(query.Side))
        {
            if (!Enum.TryParse<OrderSide>(query.Side.Trim(), ignoreCase: true, out var s))
            {
                throw new DomainException("Side filter must be BUY or SELL.");
            }
            parsedSide = s;
        }

        Guid? assetIdFilter = null;
        Domain.Entities.Asset? matchedAsset = null;
        if (!string.IsNullOrWhiteSpace(query.Symbol))
        {
            matchedAsset = await _assetRepository.GetBySymbolAsync(query.Symbol, cancellationToken);
            if (matchedAsset is null)
            {
                return Array.Empty<TransactionResponse>();
            }
            assetIdFilter = matchedAsset.Id;
        }

        var transactions = await _transactionRepository.ListAsync(
            portfolio.Id,
            assetIdFilter,
            parsedSide,
            query.OrderId,
            query.From,
            query.To,
            cancellationToken);

        if (transactions.Count == 0)
        {
            return Array.Empty<TransactionResponse>();
        }

        var assetsById = matchedAsset is not null
            ? new Dictionary<Guid, Domain.Entities.Asset> { [matchedAsset.Id] = matchedAsset }
            : (await _assetRepository.GetByIdsAsync(transactions.Select(t => t.AssetId), cancellationToken))
                .ToDictionary(a => a.Id);

        return transactions
            .Select(t => TransactionResponse.FromEntity(t, assetsById.GetValueOrDefault(t.AssetId)))
            .ToList();
    }
}
