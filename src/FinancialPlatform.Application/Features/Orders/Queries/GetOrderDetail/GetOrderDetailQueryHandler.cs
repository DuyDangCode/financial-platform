using FinancialPlatform.Application.Features.Orders.DTOs;
using FinancialPlatform.Domain.Exceptions;
using FinancialPlatform.Domain.Interfaces;

namespace FinancialPlatform.Application.Features.Orders.Queries.GetOrderDetail;

public class GetOrderDetailQueryHandler
{
    private readonly IOrderRepository _orderRepository;
    private readonly IPortfolioRepository _portfolioRepository;
    private readonly IAssetRepository _assetRepository;
    private readonly IExecutionRepository _executionRepository;
    private readonly ITransactionRepository _transactionRepository;

    public GetOrderDetailQueryHandler(
        IOrderRepository orderRepository,
        IPortfolioRepository portfolioRepository,
        IAssetRepository assetRepository,
        IExecutionRepository executionRepository,
        ITransactionRepository transactionRepository)
    {
        _orderRepository = orderRepository;
        _portfolioRepository = portfolioRepository;
        _assetRepository = assetRepository;
        _executionRepository = executionRepository;
        _transactionRepository = transactionRepository;
    }

    public async Task<OrderDetailResponse> Handle(
        GetOrderDetailQuery query,
        CancellationToken cancellationToken = default)
    {
        var order = await _orderRepository.GetByIdAsync(query.OrderId, cancellationToken);
        if (order is null)
        {
            throw new DomainException("Order not found.");
        }

        var portfolio = await _portfolioRepository.GetByIdAsync(order.PortfolioId, cancellationToken);
        if (portfolio is null || portfolio.UserId != query.UserId)
        {
            throw new DomainException("Order not found.");
        }

        var asset = await _assetRepository.GetByIdAsync(order.AssetId, cancellationToken);
        var execution = await _executionRepository.GetByOrderIdAsync(order.Id, cancellationToken);

        ExecutionSummaryDto? execDto = null;
        if (execution is not null)
        {
            var tx = await _transactionRepository.GetByExecutionIdAsync(execution.Id, cancellationToken);
            execDto = new ExecutionSummaryDto(
                execution.Id,
                tx?.Id ?? Guid.Empty,
                execution.ExecutedQuantity,
                execution.ExecutionPrice,
                tx?.GrossAmount ?? execution.ExecutedQuantity * execution.ExecutionPrice,
                execution.Fee,
                execution.ExecutedAt);
        }

        return OrderExecutionHelper.ToDetailResponse(order, asset?.Symbol ?? "UNKNOWN", execDto);
    }
}
