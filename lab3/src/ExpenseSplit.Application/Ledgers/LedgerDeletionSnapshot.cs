using ExpenseSplit.Domain.Ledgers;

namespace ExpenseSplit.Application.Ledgers;

public sealed record LedgerDeletionSnapshot(
    Guid ActorUserId,
    Guid OwnerUserId,
    LedgerStatus Status,
    bool HasPendingApprovals,
    bool HasUnsettledEntries,
    bool HasOwnershipTransferInProgress,
    bool HasActiveLifecycleHold);
