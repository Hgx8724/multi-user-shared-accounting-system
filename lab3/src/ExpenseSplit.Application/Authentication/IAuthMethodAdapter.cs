namespace ExpenseSplit.Application.Authentication;

public interface IAuthMethodAdapter
{
    string AuthType { get; }

    Task<AuthenticationResult> AuthenticateAsync(
        AuthenticationAttempt attempt,
        CancellationToken cancellationToken = default);

    Task<AuthBindingVerificationResult> VerifyBindingAsync(
        AuthBindingAttempt attempt,
        CancellationToken cancellationToken = default);
}
