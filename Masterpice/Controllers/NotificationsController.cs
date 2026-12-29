using System.Security.Claims;
using Masterpice.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Masterpice.Controllers;

[Authorize]
[Route("notifications")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class NotificationsController(ApplicationDbContext db, SaeiNotifications notificationsService, InterviewReminders reminders) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellation)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId == null) return Unauthorized();

        try
        {
            var profile = await db.MemberProfiles.AsNoTracking().SingleOrDefaultAsync(row => row.UserId == userId, cancellation);
            await notificationsService.RefreshPreferencesAsync(userId, profile, cancellation);
            await reminders.AddDueAsync(userId, cancellation);
            var notifications = db.UserNotifications.AsNoTracking().Where(row => row.UserId == userId);
            if (profile?.ProjectUpdates == false)
                notifications = notifications.Where(row => row.Title != SaeiNotifications.ProjectApplicantTitle && row.Title != SaeiNotifications.ProjectStatusTitle);
            if (profile?.CourseUpdates == false)
                notifications = notifications.Where(row => row.Title != SaeiNotifications.CourseReminderTitle);
            if (profile?.CommunityUpdates != true)
                notifications = notifications.Where(row => row.Title != SaeiNotifications.CommunityTitle);
            var unread = await notifications.CountAsync(row => row.ReadAt == null, cancellation);
            var items = await notifications.OrderByDescending(row => row.Id).Take(30)
                .Select(row => new { row.Id, row.Title, row.Message, row.Link, row.CreatedAt, row.ReadAt, row.MeetingAt })
                .ToListAsync(cancellation);
            var open = items.Any(row => row.Title == InterviewReminders.NowTitle)
                ? await reminders.OpenAsync(userId, cancellation) : [];
            return Json(new
            {
                unread,
                items = items.Select(row => new
                {
                    row.Id, row.Title, row.Message, row.Link, row.CreatedAt, row.ReadAt, row.MeetingAt,
                    joinUrl = row.Title != InterviewReminders.NowTitle ? null
                        : open.FirstOrDefault(meeting => meeting.At == row.MeetingAt && meeting.Message == row.Message)?.Url
                })
            });
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
        {
            return new EmptyResult();
        }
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
