using FinancialPlatform.Application.Abstractions.Caching;
using FinancialPlatform.Application.Features.Orders.DTOs;
using FinancialPlatform.Domain.Entities;
using FinancialPlatform.Domain.Exceptions;
using FinancialPlatform.Domain.Interfaces;

namespace FinancialPlatform.Application.Features.Orders.Commands.CancelOrder;

public class CancelOrderCommandHandler
{
    private readonly IOrderRepository _orderRepository;
    private readonly IPortfolioRepository _portfolioRepository;
    private readonly IAssetRepository _assetRepository;
    private readonly IAuditLogRepository _auditLogRepository;
    private readonly IPortfolioSummaryCache _portfolioSummaryCache;

    public CancelOrderCommandHandler(
        IOrderRepository orderRepository,
        IPortfolioRepository portfolioRepository,
        IAssetRepository assetRepository,
        IAuditLogRepository auditLogRepository,
        IPortfolioSummaryCache? portfolioSummaryCache = null)
    {
        _orderRepository = orderRepository;
        _portfolioRepository = portfolioRepository;
        _assetRepository = assetRepository;
        _auditLogRepository = auditLogRepository;
        _portfolioSummaryCache = portfolioSummaryCache ?? NullPortfolioSummaryCache.Instance;
    }

    public async Task<OrderDetailResponse> Handle(
        CancelOrderCommand command,
        CancellationToken cancellationToken = default)
    {
        var order = await _orderRepository.GetByIdAsync(command.OrderId, cancellationToken);
        if (order is null)
        {
            throw new DomainException("Order not found.");
        }

        var portfolio = await _portfolioRepository.GetByIdAsync(order.PortfolioId, cancellationToken);
        if (portfolio is null || portfolio.UserId != command.UserId)
        {
            throw new DomainException("Order not found.");
        }

        order.Cancel();

        await _orderRepository.UpdateAsync(order, cancellationToken);
        await _auditLogRepository.AddAsync(
            AuditLog.Create(command.UserId, "ORDER_CANCELLED", nameof(Order), order.Id.ToString()),
            cancellationToken);
        await SafeCache.RunAsync(() => _portfolioSummaryCache.InvalidateUserAsync(command.UserId, order.PortfolioId, cancellationToken));

        var asset = await _assetRepository.GetByIdAsync(order.AssetId, cancellationToken);
        return OrderExecutionHelper.ToDetailResponse(order, asset?.Symbol ?? "UNKNOWN");
    }
}
