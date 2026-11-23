using System.Security.Claims;
using ExpenseSplit.Application.Accounts;
using ExpenseSplit.Application.Authentication;
using ExpenseSplit.Contracts.Accounts;
using ExpenseSplit.Contracts.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ExpenseSplit.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/account")]
public sealed class AccountController(IAccountService accountService) : ControllerBase
{
    [HttpGet("profile")]
    [ProducesResponseType(typeof(UserProfileResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<UserProfileResponse>> GetProfile(CancellationToken cancellationToken)
    {
        var result = await accountService.GetProfileAsync(
            CurrentUserId,
            CurrentSessionId,
            cancellationToken);

        if (!result.Succeeded || result.Profile is null)
        {
            return StatusCode(
                StatusCodes.Status401Unauthorized,
                new ApiErrorResponse(
                    result.ErrorCode ?? "account_unavailable",
                    result.ErrorMessage ?? "账号信息不可用"));
        }

        return Ok(result.Profile);
    }

    [HttpPost("change-password")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ChangePassword(
        ChangePasswordRequest request,
        CancellationToken cancellationToken)
    {
        var result = await accountService.ChangePasswordAsync(
            CurrentUserId,
            request.CurrentPassword,
            request.NewPassword,
            CreateMetadata(),
            cancellationToken);

        return ToActionResult(result);
    }

    [HttpPost("logout")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Logout(CancellationToken cancellationToken)
    {
        var result = await accountService.LogoutAsync(
            CurrentUserId,
            CurrentSessionId,
            CreateMetadata(),
            cancellationToken);

        return ToActionResult(result);
    }

    [HttpGet("closure-preflight")]
    [ProducesResponseType(typeof(AccountClosurePreflightResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<AccountClosurePreflightResponse>> GetClosurePreflight(
        CancellationToken cancellationToken)
    {
        var response = await accountService.GetClosurePreflightAsync(
            CurrentUserId,
            cancellationToken);

        return Ok(response);
    }

    [HttpPost("close")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CloseAccount(
        CloseAccountRequest request,
        CancellationToken cancellationToken)
    {
        var result = await accountService.CloseAccountAsync(
            CurrentUserId,
            request.CurrentPassword,
            request.Confirmation,
            CreateMetadata(),
            cancellationToken);

        return ToActionResult(result);
    }

    private IActionResult ToActionResult(AccountOperationResult result)
    {
        if (result.Succeeded)
        {
            return NoContent();
        }

        var error = new ApiErrorResponse(
            result.ErrorCode ?? "account_operation_failed",
            result.ErrorMessage ?? "账号操作失败",
            result.FieldErrors);

        return StatusCode(ToErrorStatusCode(result.ErrorCode), error);
    }

    private Guid CurrentUserId =>
        Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    private Guid CurrentSessionId =>
        Guid.Parse(User.FindFirstValue("session_id")!);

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
        "invalid_current_password" => StatusCodes.Status400BadRequest,
        "confirmation_mismatch" => StatusCodes.Status400BadRequest,
        "account_unavailable" => StatusCodes.Status403Forbidden,
        "account_closure_blocked" => StatusCodes.Status409Conflict,
        _ => StatusCodes.Status500InternalServerError
    };
}
