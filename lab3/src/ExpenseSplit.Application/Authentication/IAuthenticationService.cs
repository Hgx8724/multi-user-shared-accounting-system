using ExpenseSplit.Contracts.Authentication;

namespace ExpenseSplit.Application.Authentication;

public interface IAuthenticationService
{
    Task<AuthServiceResult> RegisterAsync(
        string username,
        string password,
        AuthRequestMetadata metadata,
        CancellationToken cancellationToken = default);

    Task<AuthServiceResult> LoginAsync(
        string username,
        string password,
        AuthRequestMetadata metadata,
        CancellationToken cancellationToken = default);
}

public sealed record AuthRequestMetadata(
    string? IpAddress,
    string? UserAgent,
    string RequestId);

public sealed record AuthServiceResult(
    bool Succeeded,
    string? ErrorCode,
    string? ErrorMessage,
    AuthSessionResponse? Session,
    IReadOnlyDictionary<string, string>? FieldErrors = null)
{
    public static AuthServiceResult Success(AuthSessionResponse session) =>
        new(true, null, null, session);

    public static AuthServiceResult Failure(
        string errorCode,
        string errorMessage,
        IReadOnlyDictionary<string, string>? fieldErrors = null) =>
        new(false, errorCode, errorMessage, null, fieldErrors);
}
