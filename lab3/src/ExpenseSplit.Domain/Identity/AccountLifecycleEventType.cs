namespace ExpenseSplit.Domain.Identity;

public enum AccountLifecycleEventType
{
    Registered,
    Disabled,
    Reenabled,
    ClosureRequested,
    ClosureCompleted
}
