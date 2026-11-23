namespace ExpenseSplit.Domain.Identity;

public enum AuthSecurityEventType
{
    BindingRequested,
    BindingVerified,
    BindingRejected,
    UnbindingRequested,
    Unbound,
    BindingRevokedByAdmin,
    LoginSucceeded,
    LoginFailed,
    SessionRefreshed,
    SessionRevoked,
    PasswordChanged,
    AccountClosed
}
