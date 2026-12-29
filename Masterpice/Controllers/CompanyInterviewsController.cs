using System.Security.Claims;
using Masterpice.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Masterpice.Controllers;

// Interviews for job and training applications: the company sets the appointment and the applicant may suggest one.
public sealed class CompanyInterviewsController(ApplicationDbContext db, SaeiNotifications notifications, MemberChats chats) : Controller
{
    [Authorize(Policy = "SaeiCompany")]
    [HttpPost("CompanyData/Interview")]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(4096)]
    public async Task<IActionResult> Save(string kind, int id, [FromBody] InterviewInput? input, CancellationToken cancellation)
    {
        var user = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (user == null) return Forbid();

        IInterviewed? application;
        string recipient;
        string? title;
        if (kind == "job")
        {
            var row = await db.JobApplications.Include(x => x.Job)
                .SingleOrDefaultAsync(x => x.Id == id && x.Job.Company.OwnerUserId == user, cancellation);
            (application, recipient, title) = (row, row?.UserId ?? "", row?.Job.Title);
        }
        else if (kind == "internship")
        {
            var row = await db.InternshipApplications.Include(x => x.Internship)
                .SingleOrDefaultAsync(x => x.Id == id && x.Internship.Company.OwnerUserId == user, cancellation);
            (application, recipient, title) = (row, row?.UserId ?? "", row?.Internship.Title);
        }
        else return NotFound();

        if (application == null) return NotFound();
        if (Interviews.Closed(application.Status))
            return Conflict(new { error = "لا يمكن تحديد مقابلة لهذا الطلب بحالته الحالية." });

        var first = application.InterviewAt == null;
        var error = Interviews.Schedule(application, input, Request.PathBase, kind, out var changed);
        if (error != null) return BadRequest(new { error });
        if (changed && !await chats.SaveInterviewAsync(notifications, application, user, recipient, kind, title, first, cancellation))
            return StatusCode(503, new { error = "تعذّر حفظ موعد المقابلة." });
        return Json(Interviews.View(application));
    }

    [Authorize(Policy = "SaeiMember")]
    [HttpPost("checkout/{kind:regex(^(job|internship)$)}/{postId:int}/interview-request")]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(2048)]
    public async Task<IActionResult> Propose(string kind, int postId,
        [FromBody] ProjectInterviewsController.InterviewRequest? input, CancellationToken cancellation)
    {
        var user = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (user == null) return Unauthorized();
        if (input == null || input.Date <= DateTimeOffset.UtcNow)
            return BadRequest(new { error = "اختر موعدًا في المستقبل." });

        var date = input.Date.ToUniversalTime();
        var target = kind == "job"
            ? await db.JobApplications.AsNoTracking().Where(x => x.JobId == postId && x.UserId == user)
                .Select(x => new { x.Id, x.FullName, x.Status, x.ProposedInterviewAt, x.Job.Company.OwnerUserId, x.Job.Title })
                .SingleOrDefaultAsync(cancellation)
            : await db.InternshipApplications.AsNoTracking().Where(x => x.InternshipId == postId && x.UserId == user)
                .Select(x => new { x.Id, x.FullName, x.Status, x.ProposedInterviewAt, x.Internship.Company.OwnerUserId, x.Internship.Title })
                .SingleOrDefaultAsync(cancellation);
        if (target == null) return NotFound();
        if (Interviews.Closed(target.Status))
            return Conflict(new { error = "لا يمكن طلب مقابلة لهذا الطلب." });
        if (target.ProposedInterviewAt == date) return Json(new { proposedInterviewAt = date });

        await using var transaction = await db.Database.BeginTransactionAsync(cancellation);
        // The status and the previous suggestion are checked again, so a decision made meanwhile is respected.
        var updated = kind == "job"
            ? await db.JobApplications.Where(x => x.Id == target.Id && x.Status == target.Status && x.ProposedInterviewAt == target.ProposedInterviewAt)
                .ExecuteUpdateAsync(set => set.SetProperty(x => x.ProposedInterviewAt, date), cancellation)
            : await db.InternshipApplications.Where(x => x.Id == target.Id && x.Status == target.Status && x.ProposedInterviewAt == target.ProposedInterviewAt)
                .ExecuteUpdateAsync(set => set.SetProperty(x => x.ProposedInterviewAt, date), cancellation);
        if (updated != 1) return Conflict(new { error = "تغيّر طلب المقابلة. حدّث الصفحة وحاول مجددًا." });

        notifications.Add(target.OwnerUserId, "اقتراح موعد مقابلة",
            $"اقترح {target.FullName ?? "متقدّم"} موعدًا {(kind == "job" ? "لوظيفة" : "لتدريب")} «{target.Title}».",
            SaeiNotifications.CompanyApplicantsLink, date);
        await db.SaveChangesAsync(cancellation);
        await transaction.CommitAsync(cancellation);
        return Json(new { proposedInterviewAt = date });
    }
}
