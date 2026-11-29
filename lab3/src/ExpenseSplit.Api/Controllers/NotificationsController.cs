using System.Security.Claims;
using ExpenseSplit.Application.Notifications;
using ExpenseSplit.Contracts.Notifications;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ExpenseSplit.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/notifications")]
public sealed class NotificationsController(IUserNotificationService notificationService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<UserNotificationResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<UserNotificationResponse>>> List(
        CancellationToken cancellationToken)
    {
        var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var notifications = await notificationService.ListAsync(userId, cancellationToken);
        return Ok(notifications);
    }
}
