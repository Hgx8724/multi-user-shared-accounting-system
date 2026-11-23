using ExpenseSplit.Application.Authentication;
using ExpenseSplit.Contracts.Accounts;

namespace ExpenseSplit.Application.Accounts;

public interface IAccountService
{
    Task<AccountProfileResult> GetProfileAsync(
        Guid userId,
        Guid sessionId,
        CancellationToken cancellationToken = default);

    Task<AccountOperationResult> ChangePasswordAsync(
        Guid userId,
        string currentPassword,
        string newPassword,
        AuthRequestMetadata metadata,
        CancellationToken cancellationToken = default);

    Task<AccountOperationResult> LogoutAsync(
        Guid userId,
        Guid sessionId,
        AuthRequestMetadata metadata,
        CancellationToken cancellationToken = default);

    Task<AccountClosurePreflightResponse> GetClosurePreflightAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<AccountOperationResult> CloseAccountAsync(
        Guid userId,
        string currentPassword,
        string confirmation,
        AuthRequestMetadata metadata,
        CancellationToken cancellationToken = default);
}

public sealed record AccountProfileResult(
    bool Succeeded,
    string? ErrorCode,
    string? ErrorMessage,
    UserProfileResponse? Profile);

public sealed record AccountOperationResult(
    bool Succeeded,
    string? ErrorCode,
    string? ErrorMessage,
    IReadOnlyDictionary<string, string>? FieldErrors = null)
{
    public static AccountOperationResult Success() => new(true, null, null);

    public static AccountOperationResult Failure(
        string errorCode,
        string errorMessage,
        IReadOnlyDictionary<string, string>? fieldErrors = null) =>
        new(false, errorCode, errorMessage, fieldErrors);
}
