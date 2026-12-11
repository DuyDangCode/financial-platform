using FinancialPlatform.Application.Features.Orders.DTOs;
using FinancialPlatform.Domain.Entities;
using FinancialPlatform.Domain.Enums;
using FinancialPlatform.Domain.Exceptions;
using FinancialPlatform.Domain.Interfaces;

namespace FinancialPlatform.Application.Features.Orders;

internal static class OrderExecutionHelper
{
    public static bool IsPriceEligible(Order order, Asset asset)
    {
        if (asset.CurrentPrice <= 0m)
        {
            return false;
        }

        if (order.OrderType == OrderType.MARKET)
        {
            return true;
        }

        if (order.OrderType == OrderType.LIMIT && order.LimitPrice.HasValue)
        {
            return order.Side == OrderSide.BUY
                ? asset.CurrentPrice <= order.LimitPrice.Value
                : asset.CurrentPrice >= order.LimitPrice.Value;
        }

        return false;
    }

    public static async Task<ExecutionSummaryDto> ExecuteOrderCoreAsync(
        Guid userId,
        Order order,
        Asset asset,
        IPositionRepository positionRepository,
        IOrderRepository orderRepository,
        IExecutionRepository executionRepository,
        ITransactionRepository transactionRepository,
        IAuditLogRepository auditLogRepository,
        CancellationToken cancellationToken)
    {
        if (asset.CurrentPrice <= 0m)
        {
            throw new DomainException("Asset price must be greater than zero to execute.");
        }

        var fillPrice = asset.CurrentPrice;
        var fillQty = order.RemainingQuantity;

        order.StartProcessing();
        order.Fill(fillQty);

        var execution = Execution.Create(order.Id, fillQty, fillPrice, fee: 0m);
        var transaction = Transaction.Create(
            order.Id,
            execution.Id,
            order.PortfolioId,
            order.AssetId,
            order.Side,
            fillQty,
            fillPrice,
            fee: 0m,
            executedAt: execution.ExecutedAt);

        var position = await positionRepository.GetByPortfolioAndAssetAsync(
            order.PortfolioId,
            order.AssetId,
            cancellationToken);

        var isNewPosition = position is null;
        position ??= Position.Create(order.PortfolioId, order.AssetId);

        if (order.Side == OrderSide.BUY)
        {
            position.ApplyBuy(fillQty, fillPrice);
        }
        else
        {
            position.ApplySell(fillQty, fillPrice);
        }

        await orderRepository.UpdateAsync(order, cancellationToken);
        await executionRepository.AddAsync(execution, cancellationToken);
        await transactionRepository.AddAsync(transaction, cancellationToken);

        if (isNewPosition)
        {
            await positionRepository.AddAsync(position, cancellationToken);
        }
        else
        {
            await positionRepository.UpdateAsync(position, cancellationToken);
        }

        await auditLogRepository.AddAsync(
            AuditLog.Create(userId, "ORDER_FILLED", nameof(Order), order.Id.ToString()),
            cancellationToken);
        await auditLogRepository.AddAsync(
            AuditLog.Create(userId, "TRANSACTION_CREATED", nameof(Transaction), transaction.Id.ToString()),
            cancellationToken);

        return new ExecutionSummaryDto(
            execution.Id,
            transaction.Id,
            execution.ExecutedQuantity,
            execution.ExecutionPrice,
            transaction.GrossAmount,
            execution.Fee,
            execution.ExecutedAt);
    }

    public static OrderDetailResponse ToDetailResponse(
        Order order,
        string symbol,
        ExecutionSummaryDto? execution = null)
        => new(
            order.Id,
            order.PortfolioId,
            order.AssetId,
            symbol,
            order.Side.ToString(),
            order.OrderType.ToString(),
            order.Quantity,
            order.LimitPrice,
            order.FilledQuantity,
            order.RemainingQuantity,
            order.Status.ToString(),
            order.RejectionReason,
            order.CreatedAt,
            order.CompletedAt,
            execution);
}
