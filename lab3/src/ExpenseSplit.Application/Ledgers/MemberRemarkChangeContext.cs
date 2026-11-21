using ExpenseSplit.Domain.Ledgers;

namespace ExpenseSplit.Application.Ledgers;

public sealed record MemberRemarkChangeContext(
    Guid ActorMembershipId,
    LedgerRole ActorRole,
    bool ActorIsActive,
    Guid TargetMembershipId,
    LedgerRole TargetRole,
    bool TargetIsActive);
