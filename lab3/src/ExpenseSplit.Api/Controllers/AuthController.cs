using ExpenseSplit.Application.Authentication;
using ExpenseSplit.Contracts.Authentication;
using Microsoft.AspNetCore.Mvc;

namespace ExpenseSplit.Api.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController(IAuthenticationService authenticationService) : ControllerBase
{
    [HttpPost("register")]
    [ProducesResponseType(typeof(AuthSessionResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<AuthSessionResponse>> Register(
        RegisterRequest request,
        CancellationToken cancellationToken)
    {
        var result = await authenticationService.RegisterAsync(
            request.Username,
            request.Password,
            CreateMetadata(),
            cancellationToken);

        return ToActionResult(result, StatusCodes.Status201Created);
    }

    [HttpPost("login")]
    [ProducesResponseType(typeof(AuthSessionResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status423Locked)]
    public async Task<ActionResult<AuthSessionResponse>> Login(
        LoginRequest request,
        CancellationToken cancellationToken)
    {
        var result = await authenticationService.LoginAsync(
            request.Username,
            request.Password,
            CreateMetadata(),
            cancellationToken);

        return ToActionResult(result, StatusCodes.Status200OK);
    }

    private ActionResult<AuthSessionResponse> ToActionResult(
        AuthServiceResult result,
        int successStatusCode)
    {
        if (result.Succeeded && result.Session is not null)
        {
            return StatusCode(successStatusCode, result.Session);
        }

        var error = new ApiErrorResponse(
            result.ErrorCode ?? "authentication_failed",
            result.ErrorMessage ?? "认证失败",
            result.FieldErrors);

        return StatusCode(ToErrorStatusCode(result.ErrorCode), error);
    }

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
        "invalid_credentials" => StatusCodes.Status401Unauthorized,
        "account_unavailable" => StatusCodes.Status403Forbidden,
        "username_taken" => StatusCodes.Status409Conflict,
        "account_locked" => StatusCodes.Status423Locked,
        _ => StatusCodes.Status500InternalServerError
    };
}
