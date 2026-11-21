using ExpenseSplit.Application.Ledgers;
using ExpenseSplit.Domain.Ledgers;

namespace ExpenseSplit.Tests.Application;

public sealed class MemberRemarkChangePolicyTests
{
    [Fact]
    public void MemberChangingOwnRemark_RequiresApproval()
    {
        var membershipId = Guid.NewGuid();
        var result = MemberRemarkChangePolicy.Evaluate(
            CreateContext(membershipId, LedgerRole.Member, membershipId, LedgerRole.Member));

        Assert.Equal(MemberRemarkChangeDecision.ApprovalRequired, result.Decision);
        Assert.Equal(MemberRemarkDecisionReason.RequiresApproval, result.Reason);
    }

    [Theory]
    [InlineData(LedgerRole.Admin)]
    [InlineData(LedgerRole.Owner)]
    public void AdminOrOwner_CanDirectlyChangeMemberAndViewerRemarks(LedgerRole actorRole)
    {
        var actorId = Guid.NewGuid();

        var memberResult = MemberRemarkChangePolicy.Evaluate(
            CreateContext(actorId, actorRole, Guid.NewGuid(), LedgerRole.Member));
        var viewerResult = MemberRemarkChangePolicy.Evaluate(
            CreateContext(actorId, actorRole, Guid.NewGuid(), LedgerRole.Viewer));

        Assert.Equal(MemberRemarkChangeDecision.Direct, memberResult.Decision);
        Assert.Equal(MemberRemarkChangeDecision.Direct, viewerResult.Decision);
    }

    [Fact]
    public void AdminOrOwner_CanDirectlyChangeOwnRemark()
    {
        var ownerId = Guid.NewGuid();

        var result = MemberRemarkChangePolicy.Evaluate(
            CreateContext(ownerId, LedgerRole.Owner, ownerId, LedgerRole.Owner));

        Assert.Equal(MemberRemarkChangeDecision.Direct, result.Decision);
    }

    [Fact]
    public void AdminCannotChangeAnotherAdminRemark()
    {
        var result = MemberRemarkChangePolicy.Evaluate(
            CreateContext(Guid.NewGuid(), LedgerRole.Admin, Guid.NewGuid(), LedgerRole.Admin));

        Assert.Equal(MemberRemarkChangeDecision.Denied, result.Decision);
        Assert.Equal(MemberRemarkDecisionReason.ActorCannotChangeTarget, result.Reason);
    }

    [Fact]
    public void ViewerCannotChangeOwnRemark()
    {
        var membershipId = Guid.NewGuid();
        var result = MemberRemarkChangePolicy.Evaluate(
            CreateContext(membershipId, LedgerRole.Viewer, membershipId, LedgerRole.Viewer));

        Assert.Equal(MemberRemarkChangeDecision.Denied, result.Decision);
    }

    private static MemberRemarkChangeContext CreateContext(
        Guid actorId,
        LedgerRole actorRole,
        Guid targetId,
        LedgerRole targetRole)
    {
        return new MemberRemarkChangeContext(
            actorId,
            actorRole,
            true,
            targetId,
            targetRole,
            true);
    }
}
