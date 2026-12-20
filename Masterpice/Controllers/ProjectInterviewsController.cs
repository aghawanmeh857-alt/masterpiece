using System.Security.Claims;
using Masterpice.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Masterpice.Controllers;

[Authorize(Policy = "SaeiMember")]
[Route("checkout/project/{projectId:int}/interview-request")]
public sealed class ProjectInterviewsController(ApplicationDbContext db, SaeiNotifications notifications) : Controller
{
    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(2048)]
    public async Task<IActionResult> Propose(int projectId, [FromBody] InterviewRequest? input, CancellationToken cancellation)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId == null) return Unauthorized();

        var utcNow = DateTimeOffset.UtcNow;
        if (input == null || input.Date <= utcNow)
            return BadRequest(new { error = "اختر موعدًا في المستقبل." });

        var date = input.Date.ToUniversalTime();
        var application = await db.ProjectApplications.AsNoTracking()
            .Where(row => row.ProjectId == projectId && row.UserId == userId && row.Project.OwnerUserId != userId)
            .Select(row => new { row.Id, row.FullName, row.Status, row.ProposedInterviewAt, row.Project.OwnerUserId, row.Project.Title })
            .SingleOrDefaultAsync(cancellation);
        if (application == null) return NotFound();
        if (application.Status == "Rejected")
            return Conflict(new { error = "لا يمكن طلب مقابلة لهذا الطلب." });
        if (application.ProposedInterviewAt == date)
            return Json(new { proposedInterviewAt = date });

        await using var transaction = await db.Database.BeginTransactionAsync(cancellation);
        var updated = await db.ProjectApplications
            .Where(row => row.Id == application.Id && row.UserId == userId &&
                row.Status != "Rejected" && row.ProposedInterviewAt == application.ProposedInterviewAt)
            .ExecuteUpdateAsync(setters => setters.SetProperty(row => row.ProposedInterviewAt, date), cancellation);
        if (updated != 1)
            return Conflict(new { error = "تغيّر طلب المقابلة. حدّث الصفحة وحاول مجددًا." });

        notifications.Add(application.OwnerUserId, "اقتراح موعد مقابلة",
            $"اقترح {application.FullName ?? "متقدّم"} موعدًا لمشروع «{application.Title}».",
            SaeiNotifications.ProjectOwnerLink(projectId), date);
        await db.SaveChangesAsync(cancellation);
        await transaction.CommitAsync(cancellation);

        return Json(new { proposedInterviewAt = date });
    }

    public sealed record InterviewRequest(DateTimeOffset Date);
}
