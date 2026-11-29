using ExpenseSplit.Application.Authentication;
using ExpenseSplit.Contracts.Ledgers;

namespace ExpenseSplit.Application.Ledgers;

public interface IExpenseEntryService
{
    Task<LedgerServiceResult<IReadOnlyList<ExpenseEntryResponse>>> ListAsync(
        Guid ledgerId,
        Guid actorUserId,
        string? status,
        string? category,
        Guid? payerMembershipId,
        DateTimeOffset? from,
        DateTimeOffset? to,
        CancellationToken cancellationToken = default);

    Task<LedgerServiceResult<ExpenseEntryResponse>> GetAsync(
        Guid ledgerId,
        Guid entryId,
        Guid actorUserId,
        CancellationToken cancellationToken = default);

    Task<LedgerServiceResult<ExpenseEntryResponse>> SaveAsync(
        Guid ledgerId,
        Guid? entryId,
        Guid actorUserId,
        SaveExpenseEntryRequest request,
        AuthRequestMetadata metadata,
        CancellationToken cancellationToken = default);

    Task<LedgerServiceResult<bool>> WithdrawAsync(
        Guid ledgerId,
        Guid entryId,
        Guid actorUserId,
        AuthRequestMetadata metadata,
        CancellationToken cancellationToken = default);

    Task<LedgerServiceResult<IReadOnlyList<ExpenseApprovalResponse>>> ListApprovalsAsync(
        Guid ledgerId,
        Guid actorUserId,
        CancellationToken cancellationToken = default);

    Task<LedgerServiceResult<bool>> ReviewAsync(
        Guid ledgerId,
        Guid approvalId,
        Guid actorUserId,
        bool approve,
        string? remark,
        AuthRequestMetadata metadata,
        CancellationToken cancellationToken = default);
}
