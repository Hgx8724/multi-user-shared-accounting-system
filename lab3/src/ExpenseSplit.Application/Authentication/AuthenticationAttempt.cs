namespace ExpenseSplit.Application.Authentication;

public sealed record AuthenticationAttempt(
    string Principal,
    string Credential,
    string? ProviderKey,
    IReadOnlyDictionary<string, string>? Parameters);
