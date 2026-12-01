using Claims.Api.Auth;
using Claims.Api.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Claims.Api.Controllers;

public record NotificationResponse(Guid Id, Guid ClaimId, string Message, DateTimeOffset CreatedAt, bool IsRead);

[ApiController]
[Route("api/notifications")]
[Authorize]
public class NotificationsController(ClaimsDbContext db) : ControllerBase
{
    private const int MaxNotifications = 50;

    [HttpGet("mine")]
    public async Task<ActionResult<IReadOnlyList<NotificationResponse>>> GetMine()
    {
        var userId = User.GetUserId();
        return await db.Notifications.AsNoTracking()
            .Where(n => n.UserId == userId)
            .OrderByDescending(n => n.CreatedAt)
            .Take(MaxNotifications)
            .Select(n => new NotificationResponse(n.Id, n.ClaimId, n.Message, n.CreatedAt, n.IsRead))
            .ToListAsync();
    }

    [HttpPost("mine/read")]
    public async Task<IActionResult> MarkAllRead()
    {
        var userId = User.GetUserId();
        await db.Notifications
            .Where(n => n.UserId == userId && !n.IsRead)
            .ExecuteUpdateAsync(setters => setters.SetProperty(n => n.IsRead, true));
        return NoContent();
    }
}
