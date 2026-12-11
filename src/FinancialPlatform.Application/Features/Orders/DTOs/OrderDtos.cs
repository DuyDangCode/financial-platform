namespace FinancialPlatform.Application.Features.Orders.DTOs;

public record ExecutionSummaryDto(
    Guid ExecutionId,
    Guid TransactionId,
    decimal ExecutedQuantity,
    decimal ExecutionPrice,
    decimal GrossAmount,
    decimal Fee,
    DateTime ExecutedAt);

public record OrderDetailResponse(
    Guid Id,
    Guid PortfolioId,
    Guid AssetId,
    string Symbol,
    string Side,
    string OrderType,
    decimal Quantity,
    decimal? LimitPrice,
    decimal FilledQuantity,
    decimal RemainingQuantity,
    string Status,
    string? RejectionReason,
    DateTime CreatedAt,
    DateTime? CompletedAt,
    ExecutionSummaryDto? Execution);
