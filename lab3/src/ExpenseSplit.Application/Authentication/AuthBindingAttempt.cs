namespace ExpenseSplit.Application.Authentication;

public sealed record AuthBindingAttempt(
    Guid UserId,
    string ProviderKey,
    string ExternalSubject,
    string? Credential,
    IReadOnlyDictionary<string, string>? Parameters);
