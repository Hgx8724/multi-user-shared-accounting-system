using ExpenseSplit.Domain.Common;

namespace ExpenseSplit.Tests.Common;

public sealed class LedgerActionTypeTests
{
    [Fact]
    public void LedgerActionType_ContainsOnlyLedgerScopedOperations()
    {
        var names = Enum.GetNames<LedgerActionType>();

        Assert.Contains(nameof(LedgerActionType.DeleteLedger), names);
        Assert.Contains(nameof(LedgerActionType.CancelLedgerDeletion), names);
        Assert.DoesNotContain("Login", names);
        Assert.DoesNotContain("CloseAccount", names);
        Assert.DoesNotContain("PurgeLedger", names);
    }
}
