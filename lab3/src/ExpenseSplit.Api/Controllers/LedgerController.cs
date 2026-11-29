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
[Route("api/ledgers")]
public sealed class LedgerController(
    ILedgerService ledgerService,
    ILedgerMemberService ledgerMemberService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<LedgerSummaryResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<LedgerSummaryResponse>>> List(
        CancellationToken cancellationToken)
    {
        var result = await ledgerService.ListAsync(CurrentUserId, cancellationToken);
        return Ok(result.Value);
    }

    [HttpGet("{ledgerId:guid}/members")]
    [ProducesResponseType(typeof(IReadOnlyList<LedgerMemberResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<LedgerMemberResponse>>> ListMembers(
        Guid ledgerId,
        CancellationToken cancellationToken)
    {
        var result = await ledgerMemberService.ListMembersAsync(ledgerId, CurrentUserId, cancellationToken);
        return result.Succeeded && result.Value is not null
            ? Ok(result.Value)
            : ToErrorResult(result.ErrorCode, result.ErrorMessage);
    }

    [HttpGet("{ledgerId:guid}/member-candidates")]
    [ProducesResponseType(typeof(IAsyncEnumerable<LedgerMemberCandidateResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<IAsyncEnumerable<LedgerMemberCandidateResponse>>> SearchMemberCandidates(
        Guid ledgerId,
        [FromQuery] string query,
        CancellationToken cancellationToken)
    {
        var result = await ledgerMemberService.SearchCandidatesAsync(
            ledgerId, CurrentUserId, query, cancellationToken);
        return result.Succeeded && result.Value is not null
            ? Ok(result.Value)
            : ToErrorResult(result.ErrorCode, result.ErrorMessage);
    }

    [HttpPost("{ledgerId:guid}/members")]
    [ProducesResponseType(typeof(LedgerMemberResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<LedgerMemberResponse>> InviteMember(
        Guid ledgerId,
        InviteLedgerMemberRequest request,
        CancellationToken cancellationToken)
    {
        var result = await ledgerMemberService.InviteAsync(
            ledgerId, CurrentUserId, request.Username, request.Role, CreateMetadata(), cancellationToken);
        if (!result.Succeeded || result.Value is null)
        {
            return ToErrorResult(result.ErrorCode, result.ErrorMessage);
        }

        return CreatedAtAction(nameof(ListMembers), new { ledgerId }, result.Value);
    }

    [HttpPost("{ledgerId:guid}/deletion")]
    [EndpointSummary("申请删除账本")]
    [EndpointDescription("所有者可在账本符合删除条件时申请逻辑删除，账本进入 7 天冷静期。必须提供 Idempotency-Key。")]
    [ProducesResponseType(typeof(LedgerSummaryResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<LedgerSummaryResponse>> RequestDeletion(
        Guid ledgerId,
        RequestLedgerDeletionRequest request,
        CancellationToken cancellationToken)
    {
        var result = await ledgerService.RequestDeletionAsync(
            ledgerId,
            CurrentUserId,
            request.ExpectedVersion,
            Request.Headers["Idempotency-Key"].FirstOrDefault() ?? string.Empty,
            request.Reason,
            CreateMetadata(),
            cancellationToken);
        return result.Succeeded && result.Value is not null
            ? Ok(result.Value)
            : ToErrorResult(result.ErrorCode, result.ErrorMessage);
    }

    [HttpPost("{ledgerId:guid}/deletion/cancel")]
    [EndpointSummary("取消删除账本")]
    [EndpointDescription("账本所有者可在 7 天冷静期结束前取消逻辑删除。必须提供 Idempotency-Key。")]
    [ProducesResponseType(typeof(LedgerSummaryResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<LedgerSummaryResponse>> CancelDeletion(
        Guid ledgerId,
        CancellationToken cancellationToken)
    {
        var result = await ledgerService.CancelDeletionAsync(
            ledgerId,
            CurrentUserId,
            Request.Headers["Idempotency-Key"].FirstOrDefault() ?? string.Empty,
            CreateMetadata(),
            cancellationToken);
        return result.Succeeded && result.Value is not null
            ? Ok(result.Value)
            : ToErrorResult(result.ErrorCode, result.ErrorMessage);
    }

    [HttpPatch("{ledgerId:guid}/members/{membershipId:guid}/role")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ChangeMemberRole(
        Guid ledgerId,
        Guid membershipId,
        ChangeLedgerMemberRoleRequest request,
        CancellationToken cancellationToken)
    {
        var result = await ledgerMemberService.ChangeRoleAsync(
            ledgerId, membershipId, CurrentUserId, request.Role, CreateMetadata(), cancellationToken);
        return result.Succeeded ? Ok(true) : ToErrorResult(result.ErrorCode, result.ErrorMessage);
    }

    [HttpDelete("{ledgerId:guid}/members/{membershipId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RemoveMember(
        Guid ledgerId,
        Guid membershipId,
        CancellationToken cancellationToken)
    {
        var result = await ledgerMemberService.RemoveAsync(
            ledgerId, membershipId, CurrentUserId, CreateMetadata(), cancellationToken);
        return result.Succeeded ? NoContent() : ToErrorResult(result.ErrorCode, result.ErrorMessage);
    }

    [HttpPost("{ledgerId:guid}/members/{membershipId:guid}/transfer-ownership")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> TransferOwnership(
        Guid ledgerId,
        Guid membershipId,
        CancellationToken cancellationToken)
    {
        var result = await ledgerMemberService.TransferOwnershipAsync(
            ledgerId, membershipId, CurrentUserId, CreateMetadata(), cancellationToken);
        return result.Succeeded ? Ok(true) : ToErrorResult(result.ErrorCode, result.ErrorMessage);
    }

    [HttpPost]
    [ProducesResponseType(typeof(LedgerSummaryResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<LedgerSummaryResponse>> Create(
        CreateLedgerRequest request,
        CancellationToken cancellationToken)
    {
        var result = await ledgerService.CreateAsync(
            CurrentUserId,
            request.Name,
            CreateMetadata(),
            cancellationToken);

        if (!result.Succeeded || result.Value is null)
        {
            return StatusCode(
                ToErrorStatusCode(result.ErrorCode),
                new ApiErrorResponse(
                    result.ErrorCode ?? "ledger_creation_failed",
                    result.ErrorMessage ?? "创建账本失败",
                    result.FieldErrors));
        }

        return StatusCode(StatusCodes.Status201Created, result.Value);
    }

    private Guid CurrentUserId =>
        Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    private AuthRequestMetadata CreateMetadata()
    {
        var requestId = Request.Headers["X-Request-Id"].FirstOrDefault();
        if (string.IsNullOrWhiteSpace(requestId))
        {
            requestId = HttpContext.TraceIdentifier;
        }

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
            "forbidden" or "account_unavailable" => StatusCodes.Status403Forbidden,
            "already_member" or "ledger_version_conflict" or "ledger_deletion_blocked"
                or "deletion_not_pending" or "deletion_grace_period_expired" => StatusCodes.Status409Conflict,
            "ledger_not_found" or "member_not_found" or "user_not_found" => StatusCodes.Status404NotFound,
            _ => StatusCodes.Status500InternalServerError
        };

        return StatusCode(statusCode, new ApiErrorResponse(
            errorCode ?? "ledger_operation_failed",
            errorMessage ?? "账本操作失败"));
    }

    private static int ToErrorStatusCode(string? errorCode) => errorCode switch
    {
        "validation_failed" => StatusCodes.Status400BadRequest,
        "account_unavailable" => StatusCodes.Status403Forbidden,
        _ => StatusCodes.Status500InternalServerError
    };
}
