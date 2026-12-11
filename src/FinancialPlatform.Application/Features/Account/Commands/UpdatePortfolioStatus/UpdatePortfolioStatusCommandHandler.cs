using FinancialPlatform.Application.Abstractions.Caching;
using FinancialPlatform.Application.Features.Account.DTOs;
using FinancialPlatform.Domain.Entities;
using FinancialPlatform.Domain.Enums;
using FinancialPlatform.Domain.Exceptions;
using FinancialPlatform.Domain.Interfaces;

namespace FinancialPlatform.Application.Features.Account.Commands.UpdatePortfolioStatus;

public class UpdatePortfolioStatusCommandHandler
{
    private readonly IPortfolioRepository _portfolioRepository;
    private readonly IPositionRepository _positionRepository;
    private readonly IAssetRepository _assetRepository;
    private readonly IAuditLogRepository _auditLogRepository;
    private readonly IPortfolioSummaryCache _portfolioSummaryCache;

    public UpdatePortfolioStatusCommandHandler(
        IPortfolioRepository portfolioRepository,
        IPositionRepository positionRepository,
        IAssetRepository assetRepository,
        IAuditLogRepository auditLogRepository,
        IPortfolioSummaryCache? portfolioSummaryCache = null)
    {
        _portfolioRepository = portfolioRepository;
        _positionRepository = positionRepository;
        _assetRepository = assetRepository;
        _auditLogRepository = auditLogRepository;
        _portfolioSummaryCache = portfolioSummaryCache ?? NullPortfolioSummaryCache.Instance;
    }

    public async Task<PortfolioSummaryResponse> Handle(
        UpdatePortfolioStatusCommand command,
        CancellationToken cancellationToken = default)
    {
        var portfolio = await _portfolioRepository.GetByIdAsync(command.PortfolioId, cancellationToken);
        if (portfolio is null || portfolio.UserId != command.UserId)
        {
            throw new DomainException("Portfolio not found.");
        }

        if (!Enum.TryParse<PortfolioStatus>(command.Status?.Trim(), ignoreCase: true, out var targetStatus))
        {
            throw new DomainException("Portfolio status must be ACTIVE or DISABLED.");
        }

        if (targetStatus == PortfolioStatus.ACTIVE)
        {
            portfolio.Activate();
        }
        else
        {
            portfolio.Disable();
        }

        await _portfolioRepository.UpdateAsync(portfolio, cancellationToken);
        await _auditLogRepository.AddAsync(
            AuditLog.Create(command.UserId, "PORTFOLIO_STATUS_CHANGED", nameof(Portfolio), portfolio.Id.ToString()),
            cancellationToken);
        await SafeCache.RunAsync(() => _portfolioSummaryCache.InvalidateUserAsync(command.UserId, portfolio.Id, cancellationToken));

        var positions = await _positionRepository.GetByPortfolioIdAsync(portfolio.Id, includeClosed: true, cancellationToken);
        var assets = await _assetRepository.GetByIdsAsync(positions.Select(p => p.AssetId), cancellationToken);
        var assetsById = assets.ToDictionary(a => a.Id);

        return PortfolioValuationCalculator.ToSummaryResponse(portfolio, positions, assetsById);
    }
}
