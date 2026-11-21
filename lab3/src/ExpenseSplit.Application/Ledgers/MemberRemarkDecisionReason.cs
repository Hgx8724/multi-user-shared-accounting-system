namespace ExpenseSplit.Application.Ledgers;

public enum MemberRemarkDecisionReason
{
    AllowedDirectly,
    RequiresApproval,
    ActorCannotChangeTarget,
    InactiveMembership
}
