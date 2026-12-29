using System.Security.Claims;
using Masterpice.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Masterpice.Controllers;

// An interview room admits only its applicant and its owner, from the interview time.
// A room made for a video call from a chat admits the first two signed-in people who hold its link.
[Authorize]
[Route("meeting-room/{room:regex(^OfoqInterview-[[a-fA-F0-9]]{{32}}$)}")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class MeetingRoomController(ApplicationDbContext db, MeetingRooms rooms, IConfiguration configuration) : Controller
{
    private sealed record Interview(string UserId, string? OwnerId, string? Applicant, string? Host, string? Title, string? Status, DateTimeOffset? At);

    [HttpGet]
    public async Task<IActionResult> Details(string room, CancellationToken cancellation)
    {
        var me = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var interview = await FindAsync(room, cancellation);
        if (!Belongs(interview, me)) return NotFound();
        var wait = interview?.At - DateTimeOffset.UtcNow;
        // A direct connection is enough on most networks. A TURN relay for the others is added in the settings.
        var servers = configuration.GetSection("Meeting:IceServers").GetChildren()
            .Select(row => new { urls = row["Urls"], username = row["Username"], credential = row["Credential"] })
            .Where(row => !string.IsNullOrWhiteSpace(row.urls)).ToList();
        return Json(new
        {
            title = interview?.Title, at = interview?.At,
            peer = interview == null ? null : interview.UserId == me ? interview.Host : interview.Applicant,
            company = SaeiPageAccess.RoleFor(User) == SaeiPageAccess.Company,
            waitMs = wait > TimeSpan.Zero ? (long)wait.Value.TotalMilliseconds : 0,
            iceServers = servers
        });
    }

    [HttpGet("live")]
    public async Task Live(string room)
    {
        // Browsers do not protect sockets from other sites, so the page's origin is checked here.
        if (!HttpContext.WebSockets.IsWebSocketRequest ||
            !Uri.TryCreate(Request.Headers.Origin, UriKind.Absolute, out var origin) ||
            !string.Equals(origin.Authority, Request.Host.Value, StringComparison.OrdinalIgnoreCase))
        {
            Response.StatusCode = StatusCodes.Status400BadRequest;
            return;
        }
        var me = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var interview = await FindAsync(room, HttpContext.RequestAborted);
        if (!Belongs(interview, me) || interview?.At > DateTimeOffset.UtcNow)
        {
            Response.StatusCode = StatusCodes.Status403Forbidden;
            return;
        }
        using var socket = await HttpContext.WebSockets.AcceptWebSocketAsync();
        await rooms.RunAsync(room.ToLowerInvariant(), me, socket, HttpContext.RequestAborted);
    }

    private static bool Belongs(Interview? row, string me) =>
        row == null || ((row.UserId == me || row.OwnerId == me) && !Interviews.Closed(row.Status));

    private async Task<Interview?> FindAsync(string room, CancellationToken cancellation) =>
        await db.JobApplications.AsNoTracking().Where(x => x.InterviewUrl != null && x.InterviewUrl.Contains(room))
            .Select(x => new Interview(x.UserId, x.Job.Company.OwnerUserId, x.FullName, x.Job.Company.Name, x.Job.Title, x.Status, x.InterviewAt))
            .FirstOrDefaultAsync(cancellation) ??
        await db.InternshipApplications.AsNoTracking().Where(x => x.InterviewUrl != null && x.InterviewUrl.Contains(room))
            .Select(x => new Interview(x.UserId, x.Internship.Company.OwnerUserId, x.FullName, x.Internship.Company.Name, x.Internship.Title, x.Status, x.InterviewAt))
            .FirstOrDefaultAsync(cancellation) ??
        await db.ProjectApplications.AsNoTracking().Where(x => x.InterviewUrl != null && x.InterviewUrl.Contains(room))
            .Select(x => new Interview(x.UserId, x.Project.OwnerUserId, x.FullName,
                db.UserClaims.Where(c => c.UserId == x.Project.OwnerUserId && c.ClaimType == SaeiPageAccess.DisplayNameClaim)
                    .OrderBy(c => c.Id).Select(c => c.ClaimValue).FirstOrDefault(),
                x.Project.Title, x.Status, x.InterviewAt))
            .FirstOrDefaultAsync(cancellation);
}
