using FinancialPlatform.Application.Features.Transactions.DTOs;
using FinancialPlatform.Domain.Exceptions;
using FinancialPlatform.Domain.Interfaces;

namespace FinancialPlatform.Application.Features.Transactions.Queries.GetTransactionDetail;

public class GetTransactionDetailQueryHandler
{
    private readonly ITransactionRepository _transactionRepository;
    private readonly IPortfolioRepository _portfolioRepository;
    private readonly IAssetRepository _assetRepository;

    public GetTransactionDetailQueryHandler(
        ITransactionRepository transactionRepository,
        IPortfolioRepository portfolioRepository,
        IAssetRepository assetRepository)
    {
        _transactionRepository = transactionRepository;
        _portfolioRepository = portfolioRepository;
        _assetRepository = assetRepository;
    }

    public async Task<TransactionResponse> Handle(
        GetTransactionDetailQuery query,
        CancellationToken cancellationToken = default)
    {
        var tx = await _transactionRepository.GetByIdAsync(query.TransactionId, cancellationToken);
        if (tx is null)
        {
            throw new DomainException("Transaction not found.");
        }

        var portfolio = await _portfolioRepository.GetByIdAsync(tx.PortfolioId, cancellationToken);
        if (portfolio is null || portfolio.UserId != query.UserId)
        {
            throw new DomainException("Transaction not found.");
        }

        var asset = await _assetRepository.GetByIdAsync(tx.AssetId, cancellationToken);
        return TransactionResponse.FromEntity(tx, asset);
    }
}
