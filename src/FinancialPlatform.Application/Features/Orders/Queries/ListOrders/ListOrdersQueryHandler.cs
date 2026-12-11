using FinancialPlatform.Application.Features.Orders.DTOs;
using FinancialPlatform.Domain.Enums;
using FinancialPlatform.Domain.Exceptions;
using FinancialPlatform.Domain.Interfaces;

namespace FinancialPlatform.Application.Features.Orders.Queries.ListOrders;

public class ListOrdersQueryHandler
{
    private readonly IPortfolioRepository _portfolioRepository;
    private readonly IOrderRepository _orderRepository;
    private readonly IAssetRepository _assetRepository;
    private readonly IExecutionRepository _executionRepository;

    public ListOrdersQueryHandler(
        IPortfolioRepository portfolioRepository,
        IOrderRepository orderRepository,
        IAssetRepository assetRepository,
        IExecutionRepository executionRepository)
    {
        _portfolioRepository = portfolioRepository;
        _orderRepository = orderRepository;
        _assetRepository = assetRepository;
        _executionRepository = executionRepository;
    }

    public async Task<IReadOnlyList<OrderDetailResponse>> Handle(
        ListOrdersQuery query,
        CancellationToken cancellationToken = default)
    {
        var portfolio = await _portfolioRepository.GetByIdAsync(query.PortfolioId, cancellationToken);
        if (portfolio is null || portfolio.UserId != query.UserId)
        {
            throw new DomainException("Portfolio not found.");
        }

        OrderStatus? parsedStatus = null;
        if (!string.IsNullOrWhiteSpace(query.Status))
        {
            if (!Enum.TryParse<OrderStatus>(query.Status.Trim(), ignoreCase: true, out var s))
            {
                throw new DomainException("Invalid order status filter.");
            }
            parsedStatus = s;
        }

        OrderSide? parsedSide = null;
        if (!string.IsNullOrWhiteSpace(query.Side))
        {
            if (!Enum.TryParse<OrderSide>(query.Side.Trim(), ignoreCase: true, out var sd))
            {
                throw new DomainException("Invalid order side filter.");
            }
            parsedSide = sd;
        }

        Guid? assetIdFilter = null;
        Domain.Entities.Asset? matchedAsset = null;
        if (!string.IsNullOrWhiteSpace(query.Symbol))
        {
            matchedAsset = await _assetRepository.GetBySymbolAsync(query.Symbol, cancellationToken);
            if (matchedAsset is null)
            {
                return Array.Empty<OrderDetailResponse>();
            }
            assetIdFilter = matchedAsset.Id;
        }

        var orders = await _orderRepository.ListAsync(
            portfolio.Id,
            parsedStatus,
            assetIdFilter,
            parsedSide,
            query.From,
            query.To,
            cancellationToken);

        if (orders.Count == 0)
        {
            return Array.Empty<OrderDetailResponse>();
        }

        var assetsById = matchedAsset is not null
            ? new Dictionary<Guid, Domain.Entities.Asset> { [matchedAsset.Id] = matchedAsset }
            : (await _assetRepository.GetByIdsAsync(orders.Select(o => o.AssetId), cancellationToken))
                .ToDictionary(a => a.Id);

        var executions = await _executionRepository.GetByOrderIdsAsync(orders.Select(o => o.Id), cancellationToken);
        var execByOrderId = executions.ToDictionary(e => e.OrderId);

        return orders.Select(o =>
        {
            var symbol = assetsById.TryGetValue(o.AssetId, out var a) ? a.Symbol : "UNKNOWN";
            ExecutionSummaryDto? execDto = null;
            if (execByOrderId.TryGetValue(o.Id, out var e))
            {
                execDto = new ExecutionSummaryDto(
                    e.Id,
                    Guid.Empty,
                    e.ExecutedQuantity,
                    e.ExecutionPrice,
                    e.ExecutedQuantity * e.ExecutionPrice,
                    e.Fee,
                    e.ExecutedAt);
            }

            return OrderExecutionHelper.ToDetailResponse(o, symbol, execDto);
        }).ToList();
    }
}
