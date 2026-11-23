namespace ExpenseSplit.Contracts.Accounts;

public sealed record UserProfileResponse(
    Guid UserId,
    string Username,
    string Status,
    DateTime CreatedAtUtc,
    string AuthType,
    DateTime? LastLoginAtUtc,
    DateTime SessionExpiresAtUtc);

public sealed record ChangePasswordRequest(string CurrentPassword, string NewPassword);

public sealed record CloseAccountRequest(string CurrentPassword, string Confirmation);

public sealed record AccountClosureBlockerResponse(
    string Type,
    string Message,
    Guid? LedgerId = null,
    string? LedgerName = null);

public sealed record AccountClosurePreflightResponse(
    bool CanClose,
    IReadOnlyList<AccountClosureBlockerResponse> Blockers);
