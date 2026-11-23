using ExpenseSplit.Contracts.Ledgers;
using ExpenseSplit.Application.Authentication;

namespace ExpenseSplit.Application.Ledgers;

public interface ILedgerService
{
    Task<LedgerServiceResult<IReadOnlyList<LedgerSummaryResponse>>> ListAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<LedgerServiceResult<LedgerSummaryResponse>> CreateAsync(
        Guid userId,
        string name,
        AuthRequestMetadata metadata,
        CancellationToken cancellationToken = default);
}

public sealed record LedgerServiceResult<T>(
    bool Succeeded,
    T? Value,
    string? ErrorCode,
    string? ErrorMessage,
    IReadOnlyDictionary<string, string>? FieldErrors = null)
{
    public static LedgerServiceResult<T> Success(T value) =>
        new(true, value, null, null);

    public static LedgerServiceResult<T> Failure(
        string errorCode,
        string errorMessage,
        IReadOnlyDictionary<string, string>? fieldErrors = null) =>
        new(false, default, errorCode, errorMessage, fieldErrors);
}
