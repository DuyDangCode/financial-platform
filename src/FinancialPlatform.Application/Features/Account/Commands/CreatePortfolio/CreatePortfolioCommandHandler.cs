using FinancialPlatform.Application.Abstractions.Caching;
using FinancialPlatform.Application.Features.Account.DTOs;
using FinancialPlatform.Domain.Entities;
using FinancialPlatform.Domain.Exceptions;
using FinancialPlatform.Domain.Interfaces;

namespace FinancialPlatform.Application.Features.Account.Commands.CreatePortfolio;

public class CreatePortfolioCommandHandler
{
    private readonly IPortfolioRepository _portfolioRepository;
    private readonly IAuditLogRepository _auditLogRepository;
    private readonly IPortfolioSummaryCache _portfolioSummaryCache;

    public CreatePortfolioCommandHandler(
        IPortfolioRepository portfolioRepository,
        IAuditLogRepository auditLogRepository,
        IPortfolioSummaryCache? portfolioSummaryCache = null)
    {
        _portfolioRepository = portfolioRepository;
        _auditLogRepository = auditLogRepository;
        _portfolioSummaryCache = portfolioSummaryCache ?? NullPortfolioSummaryCache.Instance;
    }

    public async Task<PortfolioSummaryResponse> Handle(
        CreatePortfolioCommand command,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(command.Name))
        {
            throw new DomainException("Portfolio name is required.");
        }

        var trimmedName = command.Name.Trim();
        var exists = await _portfolioRepository.ExistsByNameForUserAsync(
            command.UserId,
            trimmedName,
            cancellationToken: cancellationToken);

        if (exists)
        {
            throw new ConflictException("Portfolio name already exists.");
        }

        var portfolio = Portfolio.Create(
            command.UserId,
            trimmedName,
            command.BaseCurrency,
            command.Notes);

        await _portfolioRepository.AddAsync(portfolio, cancellationToken);
        await _auditLogRepository.AddAsync(
            AuditLog.Create(
                command.UserId,
                "PORTFOLIO_CREATED",
                nameof(Portfolio),
                portfolio.Id.ToString()),
            cancellationToken);
        await SafeCache.RunAsync(() => _portfolioSummaryCache.InvalidateUserAsync(command.UserId, portfolio.Id, cancellationToken));

        return new PortfolioSummaryResponse(
            portfolio.Id,
            portfolio.UserId,
            portfolio.Name,
            portfolio.BaseCurrency,
            portfolio.Status.ToString(),
            portfolio.Notes,
            0m,
            0m,
            0m,
            0m,
            portfolio.CreatedAt);
    }
}
