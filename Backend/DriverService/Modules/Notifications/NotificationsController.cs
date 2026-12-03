using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using DriverService.Shared.Contracts;
using Shared.Auth;

namespace DriverService.Modules.Notifications;

[ApiController]
[Authorize]
[Route("api/notifications")]
public class NotificationsController(INotificationService notifications) : ControllerBase
{
    private int CurrentUserId =>
        User.GetUserId() ?? throw new UnauthorizedAccessException("User ID is missing");

    [HttpGet]
    public async Task<ActionResult<PagedResponse<NotificationResponse>>> Get(
        [FromQuery] bool unreadOnly = false,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default
    ) => Ok(await notifications.GetAsync(CurrentUserId, unreadOnly, page, pageSize, ct));

    [HttpGet("unread-count")]
    public async Task<ActionResult<object>> UnreadCount(CancellationToken ct = default) =>
        Ok(new { count = await notifications.GetUnreadCountAsync(CurrentUserId, ct) });

    [HttpPost("{id:int}/read")]
    public async Task<IActionResult> MarkRead(int id, CancellationToken ct = default)
    {
        await notifications.MarkReadAsync(CurrentUserId, id, ct);
        return NoContent();
    }

    [HttpPost("read-all")]
    public async Task<IActionResult> MarkAllRead(CancellationToken ct = default)
    {
        await notifications.MarkAllReadAsync(CurrentUserId, ct);
        return NoContent();
    }
}
