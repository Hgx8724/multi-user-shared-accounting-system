namespace ExpenseSplit.Application.Authentication;

public sealed record AuthenticationResult(
    bool Succeeded,
    Guid? UserId,
    Guid? AuthBindingId,
    string? FailureCode);
