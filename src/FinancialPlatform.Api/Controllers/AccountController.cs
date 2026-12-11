using System.Security.Claims;
using FinancialPlatform.Api.Models.Request;
using FinancialPlatform.Api.Models.Response;
using FinancialPlatform.Application.Features.Account.Commands.CreatePortfolio;
using FinancialPlatform.Application.Features.Account.Commands.UpdatePortfolio;
using FinancialPlatform.Application.Features.Account.Commands.UpdatePortfolioStatus;
using FinancialPlatform.Application.Features.Account.DTOs;
using FinancialPlatform.Application.Features.Account.Queries.GetPortfolioDetail;
using FinancialPlatform.Application.Features.Account.Queries.GetPortfolioPerformance;
using FinancialPlatform.Application.Features.Account.Queries.ListPortfolioPositions;
using FinancialPlatform.Application.Features.Account.Queries.ListPortfolios;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FinancialPlatform.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public class AccountController : ControllerBase
{
    private readonly CreatePortfolioCommandHandler _createHandler;
    private readonly UpdatePortfolioCommandHandler _updateHandler;
    private readonly UpdatePortfolioStatusCommandHandler _statusHandler;
    private readonly ListPortfoliosQueryHandler _listHandler;
    private readonly GetPortfolioDetailQueryHandler _detailHandler;
    private readonly ListPortfolioPositionsQueryHandler _positionsHandler;
    private readonly GetPortfolioPerformanceQueryHandler _performanceHandler;

    public AccountController(
        CreatePortfolioCommandHandler createHandler,
        UpdatePortfolioCommandHandler updateHandler,
        UpdatePortfolioStatusCommandHandler statusHandler,
        ListPortfoliosQueryHandler listHandler,
        GetPortfolioDetailQueryHandler detailHandler,
        ListPortfolioPositionsQueryHandler positionsHandler,
        GetPortfolioPerformanceQueryHandler performanceHandler)
    {
        _createHandler = createHandler;
        _updateHandler = updateHandler;
        _statusHandler = statusHandler;
        _listHandler = listHandler;
        _detailHandler = detailHandler;
        _positionsHandler = positionsHandler;
        _performanceHandler = performanceHandler;
    }

    [HttpPost("create")]
    public async Task<ActionResult<ApiResponse<PortfolioSummaryResponse>>> Create(
        [FromBody] CreatePortfolioRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var result = await _createHandler.Handle(
            new CreatePortfolioCommand(userId, request.Name, request.BaseCurrency, request.Notes),
            cancellationToken);

        return Ok(ApiResponse<PortfolioSummaryResponse>.SuccessResponse(result, "Portfolio created."));
    }

    [HttpGet("list")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<PortfolioSummaryResponse>>>> List(
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var result = await _listHandler.Handle(new ListPortfoliosQuery(userId), cancellationToken);
        return Ok(ApiResponse<IReadOnlyList<PortfolioSummaryResponse>>.SuccessResponse(result));
    }

    [HttpGet("{portfolioId:guid}")]
    public async Task<ActionResult<ApiResponse<PortfolioDetailResponse>>> GetDetail(
        Guid portfolioId,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var result = await _detailHandler.Handle(new GetPortfolioDetailQuery(userId, portfolioId), cancellationToken);
        return Ok(ApiResponse<PortfolioDetailResponse>.SuccessResponse(result));
    }

    [HttpPost("{portfolioId:guid}/update")]
    public async Task<ActionResult<ApiResponse<PortfolioSummaryResponse>>> Update(
        Guid portfolioId,
        [FromBody] UpdatePortfolioRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var result = await _updateHandler.Handle(
            new UpdatePortfolioCommand(userId, portfolioId, request.Name, request.Notes),
            cancellationToken);

        return Ok(ApiResponse<PortfolioSummaryResponse>.SuccessResponse(result, "Portfolio updated."));
    }

    [HttpPost("{portfolioId:guid}/status")]
    public async Task<ActionResult<ApiResponse<PortfolioSummaryResponse>>> UpdateStatus(
        Guid portfolioId,
        [FromBody] UpdatePortfolioStatusRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var result = await _statusHandler.Handle(
            new UpdatePortfolioStatusCommand(userId, portfolioId, request.Status),
            cancellationToken);

        return Ok(ApiResponse<PortfolioSummaryResponse>.SuccessResponse(result, "Portfolio status updated."));
    }

    [HttpGet("{portfolioId:guid}/positions")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<PositionResponse>>>> GetPositions(
        Guid portfolioId,
        [FromQuery] bool includeClosed = false,
        CancellationToken cancellationToken = default)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var result = await _positionsHandler.Handle(
            new ListPortfolioPositionsQuery(userId, portfolioId, includeClosed),
            cancellationToken);

        return Ok(ApiResponse<IReadOnlyList<PositionResponse>>.SuccessResponse(result));
    }

    [HttpGet("{portfolioId:guid}/performance")]
    public async Task<ActionResult<ApiResponse<PortfolioPerformanceResponse>>> GetPerformance(
        Guid portfolioId,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var result = await _performanceHandler.Handle(
            new GetPortfolioPerformanceQuery(userId, portfolioId),
            cancellationToken);

        return Ok(ApiResponse<PortfolioPerformanceResponse>.SuccessResponse(result));
    }

    private bool TryGetUserId(out Guid userId)
    {
        var value = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        return Guid.TryParse(value, out userId) && userId != Guid.Empty;
    }
}
