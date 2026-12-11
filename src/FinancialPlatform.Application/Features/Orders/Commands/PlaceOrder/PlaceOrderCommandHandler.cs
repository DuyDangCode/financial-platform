using FinancialPlatform.Application.Abstractions.Caching;
using FinancialPlatform.Application.Abstractions.Persistence;
using FinancialPlatform.Application.Features.Orders.DTOs;
using FinancialPlatform.Domain.Entities;
using FinancialPlatform.Domain.Enums;
using FinancialPlatform.Domain.Exceptions;
using FinancialPlatform.Domain.Interfaces;

namespace FinancialPlatform.Application.Features.Orders.Commands.PlaceOrder;

public class PlaceOrderCommandHandler
{
    private readonly IPortfolioRepository _portfolioRepository;
    private readonly IAssetRepository _assetRepository;
    private readonly IPositionRepository _positionRepository;
    private readonly IOrderRepository _orderRepository;
    private readonly IExecutionRepository _executionRepository;
    private readonly ITransactionRepository _transactionRepository;
    private readonly IAuditLogRepository _auditLogRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IPortfolioSummaryCache _portfolioSummaryCache;

    public PlaceOrderCommandHandler(
        IPortfolioRepository portfolioRepository,
        IAssetRepository assetRepository,
        IPositionRepository positionRepository,
        IOrderRepository orderRepository,
        IExecutionRepository executionRepository,
        ITransactionRepository transactionRepository,
        IAuditLogRepository auditLogRepository,
        IUnitOfWork unitOfWork,
        IPortfolioSummaryCache? portfolioSummaryCache = null)
    {
        _portfolioRepository = portfolioRepository;
        _assetRepository = assetRepository;
        _positionRepository = positionRepository;
        _orderRepository = orderRepository;
        _executionRepository = executionRepository;
        _transactionRepository = transactionRepository;
        _auditLogRepository = auditLogRepository;
        _unitOfWork = unitOfWork;
        _portfolioSummaryCache = portfolioSummaryCache ?? NullPortfolioSummaryCache.Instance;
    }

    public async Task<OrderDetailResponse> Handle(
        PlaceOrderCommand command,
        CancellationToken cancellationToken = default)
    {
        var portfolio = await _portfolioRepository.GetByIdAsync(command.PortfolioId, cancellationToken);
        if (portfolio is null || portfolio.UserId != command.UserId)
        {
            throw new DomainException("Portfolio not found.");
        }

        if (portfolio.Status != PortfolioStatus.ACTIVE)
        {
            throw new DomainException("Disabled portfolios cannot accept new orders.");
        }

        if (string.IsNullOrWhiteSpace(command.Symbol))
        {
            throw new DomainException("Asset symbol is required.");
        }

        var asset = await _assetRepository.GetBySymbolAsync(command.Symbol, cancellationToken);
        if (asset is null)
        {
            throw new DomainException($"Asset '{command.Symbol.Trim().ToUpperInvariant()}' not found.");
        }

        if (asset.Status != AssetStatus.ACTIVE)
        {
            throw new DomainException($"Asset '{asset.Symbol}' is inactive and cannot be traded.");
        }

        if (!Enum.TryParse<OrderSide>(command.Side?.Trim(), ignoreCase: true, out var side))
        {
            throw new DomainException("Order side must be BUY or SELL.");
        }

        if (!Enum.TryParse<OrderType>(command.OrderType?.Trim(), ignoreCase: true, out var orderType))
        {
            throw new DomainException("Order type must be MARKET or LIMIT.");
        }

        if (orderType == OrderType.MARKET && command.LimitPrice.HasValue)
        {
            throw new DomainException("Market orders must not specify a limit price.");
        }

        if (side == OrderSide.SELL)
        {
            var position = await _positionRepository.GetByPortfolioAndAssetAsync(
                portfolio.Id,
                asset.Id,
                cancellationToken);

            if (position is null || position.Quantity < command.Quantity)
            {
                throw new DomainException("Cannot sell more than the current position quantity.");
            }
        }

        var order = Order.Create(
            portfolio.Id,
            asset.Id,
            side,
            orderType,
            command.Quantity,
            command.LimitPrice);

        ExecutionSummaryDto? executionSummary = null;

        await _unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            await _orderRepository.AddAsync(order, ct);
            await _auditLogRepository.AddAsync(
                AuditLog.Create(command.UserId, "ORDER_CREATED", nameof(Order), order.Id.ToString()),
                ct);

            if (command.AutoExecute && OrderExecutionHelper.IsPriceEligible(order, asset))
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
            }
        }, cancellationToken);

        await SafeCache.RunAsync(() => _portfolioSummaryCache.InvalidateUserAsync(command.UserId, portfolio.Id, cancellationToken));

        return OrderExecutionHelper.ToDetailResponse(order, asset.Symbol, executionSummary);
    }
}
