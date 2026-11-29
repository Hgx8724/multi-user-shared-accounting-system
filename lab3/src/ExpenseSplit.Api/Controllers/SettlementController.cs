using System.Security.Claims;
using ExpenseSplit.Application.Authentication;
using ExpenseSplit.Application.Settlements;
using ExpenseSplit.Contracts.Authentication;
using ExpenseSplit.Contracts.Settlements;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ExpenseSplit.Api.Controllers;

[ApiController]
[Authorize]
public sealed class SettlementController(ISettlementService settlementService) : ControllerBase
{
    [HttpGet("api/settlements/dashboard")]
    [EndpointSummary("获取结算首页摘要")]
    [EndpointDescription("汇总当前用户可访问的各账本待结算条目数和金额。")]
    [ProducesResponseType(typeof(SettlementDashboardResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<SettlementDashboardResponse>> Dashboard(CancellationToken cancellationToken)
    {
        var result = await settlementService.GetDashboardAsync(CurrentUserId, cancellationToken);
        return result.Succeeded && result.Value is not null
            ? Ok(result.Value)
            : ToErrorResult(result.ErrorCode, result.ErrorMessage);
    }

    [HttpGet("api/ledgers/{ledgerId:guid}/settlement-preview")]
    [EndpointSummary("预览账本结算")]
    [EndpointDescription("根据当前未结算账目的付款和分摊快照计算成员净额及线下付款建议，不会修改账目。")]
    [ProducesResponseType(typeof(SettlementPreviewResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<SettlementPreviewResponse>> Preview(
        Guid ledgerId,
        CancellationToken cancellationToken)
    {
        var result = await settlementService.GetPreviewAsync(ledgerId, CurrentUserId, cancellationToken);
        return result.Succeeded && result.Value is not null
            ? Ok(result.Value)
            : ToErrorResult(result.ErrorCode, result.ErrorMessage);
    }

    [HttpGet("api/ledgers/{ledgerId:guid}/settlements")]
    [EndpointSummary("查询结算报告历史")]
    [EndpointDescription("按时间倒序列出当前成员可访问账本的已生成结算报告。")]
    [ProducesResponseType(typeof(IReadOnlyList<SettlementReportSummaryResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<SettlementReportSummaryResponse>>> ListReports(
        Guid ledgerId,
        CancellationToken cancellationToken)
    {
        var result = await settlementService.ListReportsAsync(ledgerId, CurrentUserId, cancellationToken);
        return result.Succeeded && result.Value is not null
            ? Ok(result.Value)
            : ToErrorResult(result.ErrorCode, result.ErrorMessage);
    }

    [HttpGet("api/ledgers/{ledgerId:guid}/settlements/{reportId:guid}")]
    [EndpointSummary("查看结算报告")]
    [EndpointDescription("返回结算批次的账目快照、成员净额和建议线下付款路径。")]
    [ProducesResponseType(typeof(SettlementReportResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<SettlementReportResponse>> GetReport(
        Guid ledgerId,
        Guid reportId,
        CancellationToken cancellationToken)
    {
        var result = await settlementService.GetReportAsync(
            ledgerId, reportId, CurrentUserId, cancellationToken);
        return result.Succeeded && result.Value is not null
            ? Ok(result.Value)
            : ToErrorResult(result.ErrorCode, result.ErrorMessage);
    }

    [HttpPost("api/ledgers/{ledgerId:guid}/settlements")]
    [EndpointSummary("生成结算报告")]
    [EndpointDescription("管理员及所有者可将账本内全部当前生效账目原子结算；必须提供 Idempotency-Key。")]
    [ProducesResponseType(typeof(SettlementReportResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(SettlementReportResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<SettlementReportResponse>> Create(
        Guid ledgerId,
        [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
        CancellationToken cancellationToken)
    {
        var result = await settlementService.CreateAsync(
            ledgerId,
            CurrentUserId,
            idempotencyKey ?? string.Empty,
            CreateMetadata(),
            cancellationToken);
        if (!result.Succeeded || result.Value is null)
        {
            return ToErrorResult(result.ErrorCode, result.ErrorMessage);
        }

        if (result.Value.AlreadyExisted)
        {
            return Ok(result.Value.Report);
        }

        return CreatedAtAction(
            nameof(GetReport),
            new { ledgerId, reportId = result.Value.Report.Id },
            result.Value.Report);
    }

    private Guid CurrentUserId => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    private AuthRequestMetadata CreateMetadata()
    {
        var requestId = Request.Headers["X-Request-Id"].FirstOrDefault();
        if (string.IsNullOrWhiteSpace(requestId)) requestId = HttpContext.TraceIdentifier;
        return new AuthRequestMetadata(
            HttpContext.Connection.RemoteIpAddress?.ToString(),
            Request.Headers.UserAgent.ToString(),
            requestId);
    }

    private ObjectResult ToErrorResult(string? errorCode, string? errorMessage)
    {
        var statusCode = errorCode switch
        {
            "validation_failed" => StatusCodes.Status400BadRequest,
            "forbidden" => StatusCodes.Status403Forbidden,
            "ledger_not_found" or "report_not_found" => StatusCodes.Status404NotFound,
            "no_unsettled_entries" or "invalid_settlement_data" or "ledger_not_writable" => StatusCodes.Status409Conflict,
            _ => StatusCodes.Status500InternalServerError
        };
        return StatusCode(statusCode, new ApiErrorResponse(
            errorCode ?? "settlement_operation_failed",
            errorMessage ?? "结算操作失败"));
    }
}
