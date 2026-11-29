namespace ExpenseSplit.Domain.Common;

public enum NotificationType
{
    ApprovalApproved,
    ApprovalRejected,
    EntryModified,
    SettlementGenerated,
    LedgerDeletionRequested,
    LedgerDeletionCancelled,
    LedgerDeleted,
    MemberRemarkChanged,
    LedgerMemberInvited,
    LedgerMemberRemoved,
    LedgerMemberRoleChanged,
    LedgerOwnershipTransferred
}
