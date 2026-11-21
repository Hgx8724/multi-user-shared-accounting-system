using ExpenseSplit.Domain.Ledgers;

namespace ExpenseSplit.Application.Ledgers;

public static class MemberRemarkChangePolicy
{
    public static MemberRemarkChangeResult Evaluate(MemberRemarkChangeContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        if (!context.ActorIsActive || !context.TargetIsActive)
        {
            return Denied(MemberRemarkDecisionReason.InactiveMembership);
        }

        var isSelf = context.ActorMembershipId == context.TargetMembershipId;

        if (context.ActorRole is LedgerRole.Admin or LedgerRole.Owner)
        {
            if (isSelf || context.TargetRole is LedgerRole.Member or LedgerRole.Viewer)
            {
                return new MemberRemarkChangeResult(
                    MemberRemarkChangeDecision.Direct,
                    MemberRemarkDecisionReason.AllowedDirectly);
            }

            return Denied(MemberRemarkDecisionReason.ActorCannotChangeTarget);
        }

        if (context.ActorRole == LedgerRole.Member && isSelf)
        {
            return new MemberRemarkChangeResult(
                MemberRemarkChangeDecision.ApprovalRequired,
                MemberRemarkDecisionReason.RequiresApproval);
        }

        return Denied(MemberRemarkDecisionReason.ActorCannotChangeTarget);
    }

    private static MemberRemarkChangeResult Denied(MemberRemarkDecisionReason reason)
    {
        return new MemberRemarkChangeResult(MemberRemarkChangeDecision.Denied, reason);
    }
}
