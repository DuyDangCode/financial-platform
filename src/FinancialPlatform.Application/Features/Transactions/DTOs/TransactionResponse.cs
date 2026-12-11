using FinancialPlatform.Domain.Entities;
using FinancialPlatform.Domain.Enums;

namespace FinancialPlatform.Application.Features.Transactions.DTOs;

public record TransactionResponse(
    Guid Id,
    Guid OrderId,
    Guid ExecutionId,
    Guid PortfolioId,
    Guid AssetId,
    string Symbol,
    string AssetName,
    string Side,
    decimal Quantity,
    decimal Price,
    decimal GrossAmount,
    decimal Fee,
    decimal NetAmount,
    DateTime ExecutedAt)
{
    public static TransactionResponse FromEntity(Transaction tx, Asset? asset)
    {
        var netAmount = tx.Side == OrderSide.BUY
            ? tx.GrossAmount + tx.Fee
            : tx.GrossAmount - tx.Fee;

        return new TransactionResponse(
            tx.Id,
            tx.OrderId,
            tx.ExecutionId,
            tx.PortfolioId,
            tx.AssetId,
            asset?.Symbol ?? "UNKNOWN",
            asset?.Name ?? "Unknown Asset",
            tx.Side.ToString(),
            tx.Quantity,
            tx.Price,
            tx.GrossAmount,
            tx.Fee,
            netAmount,
            tx.ExecutedAt);
    }
}
