using System.Security.Claims;
using FinancialPlatform.Api.Models.Request;
using FinancialPlatform.Api.Models.Response;
using FinancialPlatform.Application.Features.Orders.Commands.CancelOrder;
using FinancialPlatform.Application.Features.Orders.Commands.ExecuteOrder;
using FinancialPlatform.Application.Features.Orders.Commands.PlaceOrder;
using FinancialPlatform.Application.Features.Orders.DTOs;
using FinancialPlatform.Application.Features.Orders.Queries.GetOrderDetail;
using FinancialPlatform.Application.Features.Orders.Queries.ListOrders;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FinancialPlatform.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public class OrderController : ControllerBase
{
    private readonly PlaceOrderCommandHandler _placeHandler;
    private readonly ExecuteOrderCommandHandler _executeHandler;
    private readonly CancelOrderCommandHandler _cancelHandler;
    private readonly GetOrderDetailQueryHandler _detailHandler;
    private readonly ListOrdersQueryHandler _listHandler;

    public OrderController(
        PlaceOrderCommandHandler placeHandler,
        ExecuteOrderCommandHandler executeHandler,
        CancelOrderCommandHandler cancelHandler,
        GetOrderDetailQueryHandler detailHandler,
        ListOrdersQueryHandler listHandler)
    {
        _placeHandler = placeHandler;
        _executeHandler = executeHandler;
        _cancelHandler = cancelHandler;
        _detailHandler = detailHandler;
        _listHandler = listHandler;
    }

    [HttpPost("place")]
    public async Task<ActionResult<ApiResponse<OrderDetailResponse>>> Place(
        [FromBody] PlaceOrderRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var result = await _placeHandler.Handle(
            new PlaceOrderCommand(
                userId,
                request.PortfolioId,
                request.Symbol,
                request.Side,
                request.OrderType,
                request.Quantity,
                request.LimitPrice,
                request.AutoExecute),
            cancellationToken);

        return Ok(ApiResponse<OrderDetailResponse>.SuccessResponse(result, "Order processed."));
    }

    [HttpPost("{orderId:guid}/execute")]
    public async Task<ActionResult<ApiResponse<OrderDetailResponse>>> Execute(
        Guid orderId,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var result = await _executeHandler.Handle(new ExecuteOrderCommand(userId, orderId), cancellationToken);
        return Ok(ApiResponse<OrderDetailResponse>.SuccessResponse(result));
    }

    [HttpPost("{orderId:guid}/cancel")]
    public async Task<ActionResult<ApiResponse<OrderDetailResponse>>> Cancel(
        Guid orderId,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var result = await _cancelHandler.Handle(new CancelOrderCommand(userId, orderId), cancellationToken);
        return Ok(ApiResponse<OrderDetailResponse>.SuccessResponse(result, "Order cancelled."));
    }

    [HttpGet("{orderId:guid}")]
    public async Task<ActionResult<ApiResponse<OrderDetailResponse>>> GetDetail(
        Guid orderId,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var result = await _detailHandler.Handle(new GetOrderDetailQuery(userId, orderId), cancellationToken);
        return Ok(ApiResponse<OrderDetailResponse>.SuccessResponse(result));
    }

    [HttpGet("list")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<OrderDetailResponse>>>> List(
        [FromQuery] Guid portfolioId,
        [FromQuery] string? status = null,
        [FromQuery] string? symbol = null,
        [FromQuery] string? side = null,
        [FromQuery] DateTime? from = null,
        [FromQuery] DateTime? to = null,
        CancellationToken cancellationToken = default)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var result = await _listHandler.Handle(
            new ListOrdersQuery(userId, portfolioId, status, symbol, side, from, to),
            cancellationToken);

        return Ok(ApiResponse<IReadOnlyList<OrderDetailResponse>>.SuccessResponse(result));
    }

    private bool TryGetUserId(out Guid userId)
    {
        var value = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        return Guid.TryParse(value, out userId) && userId != Guid.Empty;
    }
}
