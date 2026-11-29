using System.Security.Claims;
using ExpenseSplit.Application.Authentication;
using ExpenseSplit.Application.Ledgers;
using ExpenseSplit.Contracts.Authentication;
using ExpenseSplit.Contracts.Ledgers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ExpenseSplit.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/ledgers/{ledgerId:guid}")]
public sealed class ExpenseEntriesController(IExpenseEntryService expenseEntryService) : ControllerBase
{
    [HttpGet("entries")]
    [EndpointSummary("查询账本账目")]
    [EndpointDescription("按状态、类别、垫付人和发生时间筛选当前成员可访问的账目。")]
    [ProducesResponseType(typeof(IReadOnlyList<ExpenseEntryResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<IReadOnlyList<ExpenseEntryResponse>>> List(
        Guid ledgerId,
        [FromQuery] string? status,
        [FromQuery] string? category,
        [FromQuery] Guid? payerMembershipId,
        [FromQuery] DateTimeOffset? from,
        [FromQuery] DateTimeOffset? to,
        CancellationToken cancellationToken)
    {
        var result = await expenseEntryService.ListAsync(
            ledgerId, CurrentUserId, status, category, payerMembershipId, from, to, cancellationToken);
        return result.Succeeded && result.Value is not null
            ? Ok(result.Value)
            : ToErrorResult(result.ErrorCode, result.ErrorMessage);
    }

    [HttpGet("entries/{entryId:guid}")]
    [EndpointSummary("获取账目详情")]
    [EndpointDescription("返回账目、付款、分摊、审批和修改历史信息。")]
    [ProducesResponseType(typeof(ExpenseEntryResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ExpenseEntryResponse>> Get(
        Guid ledgerId,
        Guid entryId,
        CancellationToken cancellationToken)
    {
        var result = await expenseEntryService.GetAsync(ledgerId, entryId, CurrentUserId, cancellationToken);
        return result.Succeeded && result.Value is not null
            ? Ok(result.Value)
            : ToErrorResult(result.ErrorCode, result.ErrorMessage);
    }

    [HttpPost("entries")]
    [EndpointSummary("创建账目")]
    [EndpointDescription("管理员和所有者的账目直接生效；普通成员的账目进入待审核状态。")]
    [ProducesResponseType(typeof(ExpenseEntryResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<ExpenseEntryResponse>> Create(
        Guid ledgerId,
        SaveExpenseEntryRequest request,
        CancellationToken cancellationToken)
    {
        var result = await expenseEntryService.SaveAsync(
            ledgerId, null, CurrentUserId, request, CreateMetadata(), cancellationToken);
        if (!result.Succeeded || result.Value is null)
        {
            return ToErrorResult(result.ErrorCode, result.ErrorMessage);
        }

        return CreatedAtAction(nameof(Get), new { ledgerId, entryId = result.Value.Id }, result.Value);
    }

    [HttpPut("entries/{entryId:guid}")]
    [EndpointSummary("修改账目")]
    [EndpointDescription("管理员和所有者直接修改；普通成员提交修改申请，原账目在审批前保持不变。")]
    [ProducesResponseType(typeof(ExpenseEntryResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ExpenseEntryResponse>> Update(
        Guid ledgerId,
        Guid entryId,
        SaveExpenseEntryRequest request,
        CancellationToken cancellationToken)
    {
        var result = await expenseEntryService.SaveAsync(
            ledgerId, entryId, CurrentUserId, request, CreateMetadata(), cancellationToken);
        return result.Succeeded && result.Value is not null
            ? Ok(result.Value)
            : ToErrorResult(result.ErrorCode, result.ErrorMessage);
    }

    [HttpPost("entries/{entryId:guid}/withdraw")]
    [EndpointSummary("撤回待审核申请")]
    [EndpointDescription("仅申请提交者可撤回自己的待审核新增或修改申请。")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Withdraw(
        Guid ledgerId,
        Guid entryId,
        CancellationToken cancellationToken)
    {
        var result = await expenseEntryService.WithdrawAsync(
            ledgerId, entryId, CurrentUserId, CreateMetadata(), cancellationToken);
        return result.Succeeded ? NoContent() : ToErrorResult(result.ErrorCode, result.ErrorMessage);
    }

    [HttpGet("approvals")]
    [EndpointSummary("查询待审批账目")]
    [EndpointDescription("仅账本管理员和所有者可查看待审核的新增或修改申请。")]
    [ProducesResponseType(typeof(IReadOnlyList<ExpenseApprovalResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<IReadOnlyList<ExpenseApprovalResponse>>> ListApprovals(
        Guid ledgerId,
        CancellationToken cancellationToken)
    {
        var result = await expenseEntryService.ListApprovalsAsync(ledgerId, CurrentUserId, cancellationToken);
        return result.Succeeded && result.Value is not null
            ? Ok(result.Value)
            : ToErrorResult(result.ErrorCode, result.ErrorMessage);
    }

    [HttpPost("approvals/{approvalId:guid}/review")]
    [EndpointSummary("审核账目申请")]
    [EndpointDescription("账本管理员和所有者可批准或驳回成员申请，不能审批自己提交的申请。")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Review(
        Guid ledgerId,
        Guid approvalId,
        ReviewExpenseApprovalRequest request,
        CancellationToken cancellationToken)
    {
        if (!string.Equals(request.Decision, "approve", StringComparison.OrdinalIgnoreCase)
            && !string.Equals(request.Decision, "reject", StringComparison.OrdinalIgnoreCase))
        {
            return ToErrorResult("validation_failed", "审核决定必须为 approve 或 reject");
        }

        var result = await expenseEntryService.ReviewAsync(
            ledgerId,
            approvalId,
            CurrentUserId,
            string.Equals(request.Decision, "approve", StringComparison.OrdinalIgnoreCase),
            request.Remark,
            CreateMetadata(),
            cancellationToken);
        return result.Succeeded ? NoContent() : ToErrorResult(result.ErrorCode, result.ErrorMessage);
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
            "ledger_not_found" or "entry_not_found" or "approval_not_found" => StatusCodes.Status404NotFound,
            "invalid_state" or "approval_pending" => StatusCodes.Status409Conflict,
            _ => StatusCodes.Status500InternalServerError
        };
        return StatusCode(statusCode, new ApiErrorResponse(
            errorCode ?? "expense_operation_failed",
            errorMessage ?? "账目操作失败"));
    }
}
