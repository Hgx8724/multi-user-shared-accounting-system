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
public sealed class LedgerController(ILedgerService ledgerService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<LedgerSummaryResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<LedgerSummaryResponse>>> List(
        CancellationToken cancellationToken)
    {
        var result = await ledgerService.ListAsync(CurrentUserId, cancellationToken);
        return Ok(result.Value);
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

    private static int ToErrorStatusCode(string? errorCode) => errorCode switch
    {
        "validation_failed" => StatusCodes.Status400BadRequest,
        "account_unavailable" => StatusCodes.Status403Forbidden,
        _ => StatusCodes.Status500InternalServerError
    };
}
