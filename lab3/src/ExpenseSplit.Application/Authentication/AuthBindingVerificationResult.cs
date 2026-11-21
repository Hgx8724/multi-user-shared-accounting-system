namespace ExpenseSplit.Application.Authentication;

public sealed record AuthBindingVerificationResult(
    bool Succeeded,
    string ExternalSubject,
    string? SecretHash,
    string? MetadataJson,
    string? FailureCode);
