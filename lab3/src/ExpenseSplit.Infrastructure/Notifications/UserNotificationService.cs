using ExpenseSplit.Application.Notifications;
using ExpenseSplit.Contracts.Notifications;
using ExpenseSplit.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ExpenseSplit.Infrastructure.Notifications;

public sealed class UserNotificationService(ExpenseSplitDbContext db) : IUserNotificationService
{
    public async Task<IReadOnlyList<UserNotificationResponse>> ListAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var notifications = await db.Notifications
            .AsNoTracking()
            .Where(x => x.RecipientUserId == userId)
            .OrderByDescending(x => x.CreatedAtUtc)
            .Take(100)
            .Select(x => new
            {
                x.Id,
                x.LedgerId,
                x.Type,
                x.Content,
                x.CreatedAtUtc,
                x.ReadAtUtc
            })
            .ToListAsync(cancellationToken);

        return notifications.Select(x => new UserNotificationResponse(
            x.Id,
            x.LedgerId,
            x.Type.ToString(),
            x.Content,
            new DateTimeOffset(DateTime.SpecifyKind(x.CreatedAtUtc, DateTimeKind.Utc)),
            x.ReadAtUtc is not null)).ToArray();
    }
}
