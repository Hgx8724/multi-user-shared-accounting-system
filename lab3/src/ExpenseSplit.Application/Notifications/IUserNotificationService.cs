using ExpenseSplit.Contracts.Notifications;

namespace ExpenseSplit.Application.Notifications;

public interface IUserNotificationService
{
    Task<IReadOnlyList<UserNotificationResponse>> ListAsync(
        Guid userId,
        CancellationToken cancellationToken = default);
}
