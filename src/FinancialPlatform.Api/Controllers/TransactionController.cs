using System.Security.Claims;
using FinancialPlatform.Api.Models.Response;
using FinancialPlatform.Application.Features.Transactions.DTOs;
using FinancialPlatform.Application.Features.Transactions.Queries.GetTransactionDetail;
using FinancialPlatform.Application.Features.Transactions.Queries.ListTransactions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FinancialPlatform.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public class TransactionController : ControllerBase
{
    private readonly ListTransactionsQueryHandler _listHandler;
    private readonly GetTransactionDetailQueryHandler _detailHandler;

    public TransactionController(
        ListTransactionsQueryHandler listHandler,
        GetTransactionDetailQueryHandler detailHandler)
    {
        _listHandler = listHandler;
        _detailHandler = detailHandler;
    }

    [HttpGet("list")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<TransactionResponse>>>> List(
        [FromQuery] Guid portfolioId,
        [FromQuery] string? symbol = null,
        [FromQuery] string? side = null,
        [FromQuery] Guid? orderId = null,
        [FromQuery] DateTime? from = null,
        [FromQuery] DateTime? to = null,
        CancellationToken cancellationToken = default)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var result = await _listHandler.Handle(
            new ListTransactionsQuery(userId, portfolioId, symbol, side, orderId, from, to),
            cancellationToken);

        return Ok(ApiResponse<IReadOnlyList<TransactionResponse>>.SuccessResponse(result));
    }

    [HttpGet("{transactionId:guid}")]
    public async Task<ActionResult<ApiResponse<TransactionResponse>>> GetDetail(
        Guid transactionId,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var result = await _detailHandler.Handle(new GetTransactionDetailQuery(userId, transactionId), cancellationToken);
        return Ok(ApiResponse<TransactionResponse>.SuccessResponse(result));
    }

    private bool TryGetUserId(out Guid userId)
    {
        var value = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        return Guid.TryParse(value, out userId) && userId != Guid.Empty;
    }
}
