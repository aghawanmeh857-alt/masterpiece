using System.Security.Claims;
using Masterpice.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Masterpice.Controllers;

[Authorize]
[Route("notifications")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class NotificationsController(ApplicationDbContext db) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellation)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId == null) return Unauthorized();

        var notifications = db.UserNotifications.AsNoTracking().Where(row => row.UserId == userId);
        var unread = await notifications.CountAsync(row => row.ReadAt == null, cancellation);
        var items = await notifications.OrderByDescending(row => row.Id).Take(30)
            .Select(row => new { row.Id, row.Title, row.Message, row.Link, row.CreatedAt, row.ReadAt, row.MeetingAt })
            .ToListAsync(cancellation);
        return Json(new { unread, items });
    }

    [HttpPost("{id:int}/read")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Read(int id, CancellationToken cancellation)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId == null) return Unauthorized();

        var item = db.UserNotifications.Where(row => row.Id == id && row.UserId == userId);
        var now = DateTimeOffset.UtcNow;
        var changed = await item.Where(row => row.ReadAt == null)
            .ExecuteUpdateAsync(setters => setters.SetProperty(row => row.ReadAt, now), cancellation);
        return changed > 0 || await item.AnyAsync(cancellation) ? NoContent() : NotFound();
    }

    [HttpPost("read-all")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ReadAll(CancellationToken cancellation)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId == null) return Unauthorized();

        var now = DateTimeOffset.UtcNow;
        await db.UserNotifications.Where(row => row.UserId == userId && row.ReadAt == null)
            .ExecuteUpdateAsync(setters => setters.SetProperty(row => row.ReadAt, now), cancellation);
        return NoContent();
    }
}
