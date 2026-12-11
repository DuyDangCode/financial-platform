using FinancialPlatform.Api.Models.Request;
using FinancialPlatform.Api.Models.Response;
using FinancialPlatform.Application.Features.Assets.Commands.CreateAsset;
using FinancialPlatform.Application.Features.Assets.Commands.RefreshAssetPrice;
using FinancialPlatform.Application.Features.Assets.Commands.UpdateAssetStatus;
using FinancialPlatform.Application.Features.Assets.DTOs;
using FinancialPlatform.Application.Features.Assets.Queries.GetAssetBySymbol;
using FinancialPlatform.Application.Features.Assets.Queries.ListAssets;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FinancialPlatform.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public class AssetController : ControllerBase
{
    private readonly ListAssetsQueryHandler _listHandler;
    private readonly GetAssetBySymbolQueryHandler _getBySymbolHandler;
    private readonly CreateAssetCommandHandler _createHandler;
    private readonly RefreshAssetPriceCommandHandler _refreshPriceHandler;
    private readonly UpdateAssetStatusCommandHandler _updateStatusHandler;

    public AssetController(
        ListAssetsQueryHandler listHandler,
        GetAssetBySymbolQueryHandler getBySymbolHandler,
        CreateAssetCommandHandler createHandler,
        RefreshAssetPriceCommandHandler refreshPriceHandler,
        UpdateAssetStatusCommandHandler updateStatusHandler)
    {
        _listHandler = listHandler;
        _getBySymbolHandler = getBySymbolHandler;
        _createHandler = createHandler;
        _refreshPriceHandler = refreshPriceHandler;
        _updateStatusHandler = updateStatusHandler;
    }

    [HttpGet("list")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<AssetResponse>>>> List(
        [FromQuery] string? search = null,
        [FromQuery] string? assetType = null,
        [FromQuery] string? status = null,
        CancellationToken cancellationToken = default)
    {
        var result = await _listHandler.Handle(new ListAssetsQuery(search, assetType, status), cancellationToken);
        return Ok(ApiResponse<IReadOnlyList<AssetResponse>>.SuccessResponse(result));
    }

    [HttpGet("{symbol}")]
    public async Task<ActionResult<ApiResponse<AssetResponse>>> GetBySymbol(
        string symbol,
        CancellationToken cancellationToken)
    {
        var result = await _getBySymbolHandler.Handle(new GetAssetBySymbolQuery(symbol), cancellationToken);
        return Ok(ApiResponse<AssetResponse>.SuccessResponse(result));
    }

    [Authorize(Roles = "Administrator")]
    [HttpPost("create")]
    public async Task<ActionResult<ApiResponse<AssetResponse>>> Create(
        [FromBody] CreateAssetRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _createHandler.Handle(
            new CreateAssetCommand(request.Symbol, request.Name, request.AssetType, request.CurrentPrice, request.Currency),
            cancellationToken);

        return Ok(ApiResponse<AssetResponse>.SuccessResponse(result, "Asset created."));
    }

    [Authorize(Roles = "Administrator")]
    [HttpPost("{symbol}/price")]
    public async Task<ActionResult<ApiResponse<AssetResponse>>> RefreshPrice(
        string symbol,
        [FromBody] RefreshAssetPriceRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _refreshPriceHandler.Handle(
            new RefreshAssetPriceCommand(symbol, request.Price),
            cancellationToken);

        return Ok(ApiResponse<AssetResponse>.SuccessResponse(result, "Asset price updated."));
    }

    [Authorize(Roles = "Administrator")]
    [HttpPost("{symbol}/status")]
    public async Task<ActionResult<ApiResponse<AssetResponse>>> UpdateStatus(
        string symbol,
        [FromBody] UpdateAssetStatusRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _updateStatusHandler.Handle(
            new UpdateAssetStatusCommand(symbol, request.Status),
            cancellationToken);

        return Ok(ApiResponse<AssetResponse>.SuccessResponse(result, "Asset status updated."));
    }
}
