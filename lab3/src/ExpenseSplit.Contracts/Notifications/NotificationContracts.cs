namespace ExpenseSplit.Contracts.Notifications;

/// <summary>A notification addressed to the current user.</summary>
public sealed record UserNotificationResponse(
    Guid Id,
    Guid LedgerId,
    string Type,
    string Content,
    DateTimeOffset CreatedAtUtc,
    bool IsRead);
