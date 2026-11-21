namespace ExpenseSplit.Application.Ledgers;

public sealed record MemberRemarkChangeResult(
    MemberRemarkChangeDecision Decision,
    MemberRemarkDecisionReason Reason);
