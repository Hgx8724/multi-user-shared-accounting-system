namespace ExpenseSplit.Domain.Common;

public enum NotificationType
{
    ApprovalApproved,
    ApprovalRejected,
    EntryModified,
    SettlementGenerated,
    LedgerDeletionRequested,
    LedgerDeleted,
    MemberRemarkChanged
}
