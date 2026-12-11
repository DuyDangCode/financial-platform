using FinancialPlatform.Application.Abstractions.Caching;
using FinancialPlatform.Application.Abstractions.Persistence;
using FinancialPlatform.Application.Features.Orders.DTOs;
using FinancialPlatform.Domain.Entities;
using FinancialPlatform.Domain.Enums;
using FinancialPlatform.Domain.Exceptions;
using FinancialPlatform.Domain.Interfaces;

namespace FinancialPlatform.Application.Features.Orders.Commands.ExecuteOrder;

public class ExecuteOrderCommandHandler
{
    private readonly IOrderRepository _orderRepository;
    private readonly IPortfolioRepository _portfolioRepository;
    private readonly IAssetRepository _assetRepository;
    private readonly IPositionRepository _positionRepository;
    private readonly IExecutionRepository _executionRepository;
    private readonly ITransactionRepository _transactionRepository;
    private readonly IAuditLogRepository _auditLogRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IPortfolioSummaryCache _portfolioSummaryCache;

    public ExecuteOrderCommandHandler(
        IOrderRepository orderRepository,
        IPortfolioRepository portfolioRepository,
        IAssetRepository assetRepository,
        IPositionRepository positionRepository,
        IExecutionRepository executionRepository,
        ITransactionRepository transactionRepository,
        IAuditLogRepository auditLogRepository,
        IUnitOfWork unitOfWork,
        IPortfolioSummaryCache? portfolioSummaryCache = null)
    {
        _orderRepository = orderRepository;
        _portfolioRepository = portfolioRepository;
        _assetRepository = assetRepository;
        _positionRepository = positionRepository;
        _executionRepository = executionRepository;
        _transactionRepository = transactionRepository;
        _auditLogRepository = auditLogRepository;
        _unitOfWork = unitOfWork;
        _portfolioSummaryCache = portfolioSummaryCache ?? NullPortfolioSummaryCache.Instance;
    }

    public async Task<OrderDetailResponse> Handle(
        ExecuteOrderCommand command,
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

        var asset = await _assetRepository.GetByIdAsync(order.AssetId, cancellationToken);
        var symbol = asset?.Symbol ?? "UNKNOWN";

        // Idempotency: return existing execution if already filled.
        if (order.Status == OrderStatus.FILLED)
        {
            var existingExec = await _executionRepository.GetByOrderIdAsync(order.Id, cancellationToken);
            ExecutionSummaryDto? existingDto = null;
            if (existingExec is not null)
            {
                var existingTx = await _transactionRepository.GetByExecutionIdAsync(existingExec.Id, cancellationToken);
                existingDto = new ExecutionSummaryDto(
                    existingExec.Id,
                    existingTx?.Id ?? Guid.Empty,
                    existingExec.ExecutedQuantity,
                    existingExec.ExecutionPrice,
                    existingTx?.GrossAmount ?? existingExec.ExecutedQuantity * existingExec.ExecutionPrice,
                    existingExec.Fee,
                    existingExec.ExecutedAt);
            }

            return OrderExecutionHelper.ToDetailResponse(order, symbol, existingDto);
        }

        if (order.Status != OrderStatus.PENDING)
        {
            throw new DomainException($"Order in status '{order.Status}' cannot be executed.");
        }

        if (portfolio.Status != PortfolioStatus.ACTIVE)
        {
            return await RejectOrderAsync(command.UserId, order, symbol, "Portfolio is disabled.", cancellationToken);
        }

        if (asset is null || asset.Status != AssetStatus.ACTIVE)
        {
            return await RejectOrderAsync(command.UserId, order, symbol, "Asset is inactive.", cancellationToken);
        }

        if (order.Side == OrderSide.SELL)
        {
            var position = await _positionRepository.GetByPortfolioAndAssetAsync(
                portfolio.Id,
                asset.Id,
                cancellationToken);

            if (position is null || position.Quantity < order.RemainingQuantity)
            {
                return await RejectOrderAsync(
                    command.UserId,
                    order,
                    symbol,
                    "Insufficient position quantity for SELL order.",
                    cancellationToken);
            }
        }

        if (!OrderExecutionHelper.IsPriceEligible(order, asset))
        {
            return OrderExecutionHelper.ToDetailResponse(order, symbol);
        }

        ExecutionSummaryDto? executionSummary = null;
        await _unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            executionSummary = await OrderExecutionHelper.ExecuteOrderCoreAsync(
                command.UserId,
                order,
                asset,
                _positionRepository,
                _orderRepository,
                _executionRepository,
                _transactionRepository,
                _auditLogRepository,
                ct);
        }, cancellationToken);

        await SafeCache.RunAsync(() => _portfolioSummaryCache.InvalidateUserAsync(command.UserId, order.PortfolioId, cancellationToken));

        return OrderExecutionHelper.ToDetailResponse(order, symbol, executionSummary);
    }

    private async Task<OrderDetailResponse> RejectOrderAsync(
        Guid userId,
        Order order,
        string symbol,
        string reason,
        CancellationToken cancellationToken)
    {
        order.Reject(reason);
        await _orderRepository.UpdateAsync(order, cancellationToken);
        await _auditLogRepository.AddAsync(
            AuditLog.Create(userId, "ORDER_REJECTED", nameof(Order), order.Id.ToString()),
            cancellationToken);
        await SafeCache.RunAsync(() => _portfolioSummaryCache.InvalidateUserAsync(userId, order.PortfolioId, cancellationToken));

        return OrderExecutionHelper.ToDetailResponse(order, symbol);
    }
}
