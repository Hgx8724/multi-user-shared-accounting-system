namespace ExpenseSplit.Domain.Common;

public enum LedgerActionType
{
    Create,
    Update,
    Delete,
    Submit,
    Approve,
    Reject,
    Withdraw,
    Revoke,
    Settle,
    Export,
    ManageMembers,
    ChangeMemberRemark,
    ManageExemptions,
    DeleteLedger,
    CancelLedgerDeletion
}
