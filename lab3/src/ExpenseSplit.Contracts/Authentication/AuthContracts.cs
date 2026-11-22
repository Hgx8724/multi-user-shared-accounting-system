namespace ExpenseSplit.Contracts.Authentication;

public sealed record LoginRequest(string Username, string Password);

public sealed record RegisterRequest(string Username, string Password);

public sealed record AuthSessionResponse(
    Guid UserId,
    string Username,
    string SessionToken,
    DateTime ExpiresAtUtc);

public sealed record ApiErrorResponse(
    string Code,
    string Message,
    IReadOnlyDictionary<string, string>? FieldErrors = null);
