using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using System.Text.Json;
using Masterpice.Data;
using Masterpice.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Masterpice.Controllers;

[Authorize(Policy = "SaeiMember")]
[Route("checkout")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class CheckoutController(ApplicationDbContext context, ApplicationDocuments documents, LessonVideos videos, SaeiNotifications notifications) : Controller
{
    // Keep access for orders already confirmed before switching payment providers.
    private const string LegacyTestMethod = "CliQ Sandbox";
    private const string LegacyTestConfirmed = "SandboxConfirmed";

    [AllowAnonymous]
    [HttpGet("course/{id:int}")]
    public async Task<IActionResult> CourseContent(int id, CancellationToken cancellation)
    {
        var course = await context.Courses.AsNoTracking().Where(row => row.Id == id && row.Status == "Published")
            .Select(row => new { row.Price, row.DetailsPdfUrl }).SingleOrDefaultAsync(cancellation);
        if (course == null) return NotFound();
        if (course.Price > 0 && !await ConfirmedItems().AnyAsync(row => row.CourseId == id, cancellation))
            return StatusCode(403, new { error = "دروس هذه الدورة متاحة بعد تأكيد الدفع." });

        var lessons = await context.CourseLessons.AsNoTracking()
            .Where(row => row.CourseId == id && row.Title != null)
            .OrderBy(row => row.SortOrder).ThenBy(row => row.Id)
            .Select(row => new { row.Id, row.Title, row.Content, row.VideoUrl, row.AttachmentUrl })
            .ToListAsync(cancellation);
        return Json(new { lessons, course.DetailsPdfUrl });
    }

    [AllowAnonymous]
    [HttpGet("lesson-video/{name}")]
    public async Task<IActionResult> LessonVideo(string name, CancellationToken cancellation)
    {
        var video = videos.Locate(name);
        if (video == null) return NotFound();
        var url = $"{Request.PathBase}/checkout/lesson-video/{name}";
        var lesson = await context.CourseLessons.AsNoTracking().Where(row => row.VideoUrl == url)
            .Select(row => new { row.CourseId, row.Course.Price, row.Course.Status })
            .FirstOrDefaultAsync(cancellation);
        if (lesson == null) return NotFound();
        if (!User.IsInRole("Admin"))
        {
            if (lesson.Status != "Published") return NotFound();
            if (lesson.Price > 0 && !await ConfirmedItems().AnyAsync(row => row.CourseId == lesson.CourseId, cancellation))
                return StatusCode(403);
        }

        Response.Headers.XContentTypeOptions = "nosniff";
        return PhysicalFile(video.Value.Path, video.Value.ContentType, enableRangeProcessing: true);
    }


    [HttpGet("course/{id:int}/progress")]
    public async Task<IActionResult> CourseProgress(int id, CancellationToken cancellation)
    {
        var enrollment = await ProgressEnrollment(id, cancellation);
        if (enrollment == null) return Forbid();
        var progress = await context.LessonProgress.AsNoTracking()
            .Where(row => row.EnrollmentId == enrollment.Id && row.Lesson.CourseId == id && row.Lesson.Title != null)
            .Select(row => new { row.LessonId, row.IsCompleted, row.Notes, row.PlaybackSeconds, row.UpdatedAt, row.WatchHistory }).ToListAsync(cancellation);
        return Json(progress);
    }

    [HttpPost("course/{id:int}/progress/{lessonId:int}")]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(24_576)]
    public async Task<IActionResult> SaveCourseProgress(int id, int lessonId, [FromBody] ProgressInput? input,
        CancellationToken cancellation)
    {
        if (input == null || input.Notes?.Length > 3000 || input.PlaybackSeconds is < 0 or > 604800 ||
            (input.Notes == null && input.IsCompleted == null && input.PlaybackSeconds == null))
            return BadRequest();

        var enrollment = await ProgressEnrollment(id, cancellation);
        if (enrollment == null) return Forbid();
        var lesson = await context.CourseLessons.AsNoTracking()
            .Where(row => row.Id == lessonId && row.CourseId == id && row.Title != null)
            .Select(row => new { row.VideoUrl }).SingleOrDefaultAsync(cancellation);
        if (lesson == null) return NotFound();
        var video = lesson.VideoUrl?.Contains("/checkout/lesson-video/") == true ? lesson.VideoUrl : null;

        var entries = context.LessonProgress.Where(row => row.EnrollmentId == enrollment.Id && row.LessonId == lessonId);
        var entry = await entries.SingleOrDefaultAsync(cancellation);
        if (entry == null)
        {
            entry = new LessonProgress { EnrollmentId = enrollment.Id, LessonId = lessonId };
            context.LessonProgress.Add(entry);
        }

        if (!ApplyProgress(entry, input, video)) return BadRequest();
        try
        {
            await context.SaveChangesAsync(cancellation);
        }
        catch (DbUpdateException error) when (error.InnerException is Microsoft.Data.SqlClient.SqlException { Number: 2601 or 2627 })
        {
            context.Entry(entry).State = EntityState.Detached;
            var existing = await entries.SingleOrDefaultAsync(cancellation);
            if (existing == null) throw;
            if (!ApplyProgress(existing, input, video)) return BadRequest();
            await context.SaveChangesAsync(cancellation);
        }
        if (input.IsCompleted.HasValue)
        {
            var done = await AllLessonsDone(id, enrollment.Id, cancellation);
            await context.CourseEnrollments.Where(x => x.Id == enrollment.Id)
                .ExecuteUpdateAsync(set => set.SetProperty(x => x.CompletedAt,
                    x => done ? (x.CompletedAt ?? DateTime.UtcNow) : (DateTime?)null), cancellation);
        }
        return NoContent();
    }

    private async Task<CourseEnrollment?> ProgressEnrollment(int id, CancellationToken cancellation)
    {
        var user = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var enrollment = await context.CourseEnrollments.AsNoTracking().Include(row => row.Course)
            .SingleOrDefaultAsync(row => row.UserId == user && row.CourseId == id &&
                row.Course.Status == "Published" && (row.Status == "Enrolled" || row.Status == "Completed"), cancellation);

        if (enrollment?.Course.Price > 0 && !await ConfirmedItems().AnyAsync(row => row.CourseId == id, cancellation))
            return null;
        return enrollment;
    }

    private static bool ApplyProgress(LessonProgress entry, ProgressInput input, string? video)
    {
        if (video != null && input.IsCompleted == false) entry.WatchHistory = null;
        else if (video != null && (input.Played != null || input.IsCompleted == true))
        {
            if (input.DurationMs is not > 0 or > 604800000 || input.Played == null) return false;
            var history = entry.WatchHistory == null ? null :
                JsonSerializer.Deserialize<VideoWatchHistory>(entry.WatchHistory);
            if (history == null || history.Source != video)
                history = new VideoWatchHistory { Source = video, Duration = input.DurationMs.Value };
            if (Math.Abs(history.Duration - input.DurationMs.Value) > 50 ||
                !history.Record(input.Played) || (input.IsCompleted == true && !history.Complete()))
                return false;
            entry.WatchHistory = JsonSerializer.Serialize(history);
        }
        if (input.PlaybackSeconds.HasValue) entry.PlaybackSeconds = input.PlaybackSeconds;
        if (input.Notes != null) entry.Notes = input.Notes;
        if (input.IsCompleted.HasValue) entry.IsCompleted = input.IsCompleted;
        entry.UpdatedAt = DateTime.UtcNow;
        return true;
    }

    public sealed record ProgressInput(string? Notes, bool? IsCompleted, int? PlaybackSeconds,
        int? DurationMs = null, PlayedRange[]? Played = null);

    private async Task<bool> AllLessonsDone(int courseId, int enrollmentId, CancellationToken ct)
    {
        var lessons = context.CourseLessons.Where(x => x.CourseId == courseId && x.Title != null);
        return await lessons.AnyAsync(ct) && !await lessons.AnyAsync(lesson =>
            !context.LessonProgress.Any(p => p.EnrollmentId == enrollmentId &&
                p.LessonId == lesson.Id && p.IsCompleted == true), ct);
    }

    [HttpGet("certificates")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Certificates(CancellationToken cancellation)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId == null) return Unauthorized();

        var paidItems = ConfirmedItems();
        var certificates = await context.CourseEnrollments.AsNoTracking()
            .Where(row => row.UserId == userId &&
                row.Course.Status == "Published" &&
                (row.Status == "Enrolled" || row.Status == "Completed") &&
                (row.Course.Price == null || row.Course.Price <= 0 ||
                    paidItems.Any(item => item.CourseId == row.CourseId)) &&
                row.Course.Lessons.Any(lesson => lesson.Title != null) &&
                !row.Course.Lessons.Any(lesson => lesson.Title != null &&
                    !row.ProgressEntries.Any(entry => entry.LessonId == lesson.Id && entry.IsCompleted == true)))
            .OrderByDescending(row => row.CompletedAt).ThenByDescending(row => row.Id)
            .Select(row => new { row.CourseId, row.Course.Title, row.CompletedAt })
            .ToListAsync(cancellation);

        return Json(certificates);
    }

    [HttpGet("course/{id:int}/certificate")]
    public async Task<IActionResult> Certificate(int id, CancellationToken cancellation)
    {
        var enrollment = await ProgressEnrollment(id, cancellation);
        if (enrollment == null || !await AllLessonsDone(id, enrollment.Id, cancellation))
            return Forbid();

        ViewBag.Student = User.FindFirstValue(SaeiPageAccess.DisplayNameClaim) ?? User.Identity?.Name;
        return View("Certificate", enrollment);
    }


    [HttpGet("access/{kind}/{id:int}")]
    public async Task<IActionResult> Access(string kind, int id, CancellationToken cancellation)
    {
        if (kind == "events")
        {
            var item = await context.Events.AsNoTracking().Where(row => row.Id == id && row.Status == "Published")
                .Select(row => new { row.Price, row.MeetingUrl, row.DetailsPdfUrl }).SingleOrDefaultAsync(cancellation);
            if (item == null) return NotFound();
            var granted = item.Price <= 0 || item.Price == null ||
                await ConfirmedItems().AnyAsync(row => row.EventId == id, cancellation);
            return Json(new
            {
                granted,
                meetingUrl = granted ? item.MeetingUrl : null,
                detailsPdfUrl = granted ? item.DetailsPdfUrl : null
            });
        }

        if (kind == "internships")
        {
            var granted = await ConfirmedItems().AnyAsync(row => row.InternshipId == id, cancellation);
            return Json(new { granted });
        }

        return NotFound();
    }

    [HttpPost("training/{id:int}/apply")]
    [RequestSizeLimit(16_384)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ApplyForTraining(int id, [FromBody] TrainingApplication? application,
        CancellationToken cancellation)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var orderItemId = await ConfirmedItems().Where(row => row.InternshipId == id &&
                row.Internship!.Status == "Published" && (row.Internship.Deadline == null || row.Internship.Deadline >= OpportunityClock.Today))
            .Select(row => (int?)row.Id).FirstOrDefaultAsync(cancellation);
        if (orderItemId == null)
            return StatusCode(403, new { error = "التقديم لهذا التدريب متاح بعد تأكيد الدفع." });
        if (application == null || !ModelState.IsValid)
            return BadRequest(new { error = "أدخل اسمك وبريدك الإلكتروني وسبب اهتمامك بالفرصة." });

        var existing = await context.InternshipApplications.SingleOrDefaultAsync(
            row => row.InternshipId == id && row.UserId == userId, cancellation);
        if (existing != null) return Json(new { submitted = true });

        context.InternshipApplications.Add(new InternshipApplication
        {
            InternshipId = id,
            UserId = userId,
            OrderItemId = orderItemId,
            FullName = application.FullName.Trim(),
            Email = application.Email.Trim(),
            CoverLetter = application.CoverLetter?.Trim(),
            Status = "Pending",
            AppliedAt = DateTime.UtcNow
        });
        var training = await context.Internships.Where(x => x.Id == id)
            .Select(x => new { x.Company.OwnerUserId, x.Title }).SingleAsync(cancellation);
        notifications.Add(training.OwnerUserId, "طلب تدريب جديد", $"وصل طلب على «{training.Title}».", SaeiNotifications.CompanyDashboardLink);
        try
        {
            await context.SaveChangesAsync(cancellation);
        }
        catch (DbUpdateException)
        {
            if (!await context.InternshipApplications.AnyAsync(row => row.InternshipId == id && row.UserId == userId, cancellation))
                throw;
        }
        return Json(new { submitted = true });
    }

    public sealed record TrainingApplication(
        [Required, StringLength(80, MinimumLength = 2)] string FullName,
        [Required, EmailAddress, StringLength(200)] string Email,
        [Required, StringLength(1000)] string CoverLetter);

    public sealed record Participation(string Kind, int Id, string? Name, string? Email, string? Phone, string? Location, string? Experience, string? Message, string? PortfolioUrl);

    [HttpPost("participation")]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(ApplicationDocuments.MaxRequestSize)]
    public async Task<IActionResult> Participate(CancellationToken cancellation)
    {
        Participation? input;
        IFormFile? attachment = null;
        try
        {
            if (Request.HasFormContentType)
            {
                var form = await Request.ReadFormAsync(cancellation);
                input = JsonSerializer.Deserialize<Participation>(form["payload"].ToString(), JsonSerializerOptions.Web);
                attachment = form.Files.GetFile("resume");
            }
            else input = await Request.ReadFromJsonAsync<Participation>(cancellation);
        }
        catch (Exception error) when (error is JsonException or InvalidDataException or InvalidOperationException)
        {
            return BadRequest(new { error = "راجع بيانات الطلب." });
        }
        if (input == null || (attachment != null && input.Kind is not ("job" or "project" or "internship"))) return BadRequest();
        var user = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var now = DateTime.UtcNow;
        var id = input.Id;
        var name = input.Name?.Trim();
        var email = input.Email?.Trim();
        if (id <= 0 || name?.Length > 200 || email?.Length > 256 || input.Message?.Length > 5000)
            return BadRequest();
        // Name and email are the only required fields. The CV and the rest strengthen the application.
        if (input.Kind is "job" or "project" or "internship")
        {
            if (name is not { Length: >= 2 })
                return BadRequest(new { error = "اكتب اسمك من حرفين على الأقل." });
            if (email == null || email.Contains(' ') || !new EmailAddressAttribute().IsValid(email))
                return BadRequest(new { error = "أدخل بريدًا إلكترونيًا صحيحًا، مثل name@example.com." });
        }

        var project = input.Kind == "project"
            ? await context.Projects.AsNoTracking().Where(row => row.Id == id)
                .Select(row => new { row.Title, row.OwnerUserId, row.Deadline, row.Status })
                .SingleOrDefaultAsync(cancellation)
            : null;
        if (input.Kind == "project")
        {
            if (project?.OwnerUserId == user)
                return Conflict(new { code = "ownProjectApplication", error = "لا يمكنك التقديم على هذا المشروع لأنك صاحبه." });
            if (project is null || project.Status != "Published" || project.Deadline < OpportunityClock.Today)
                return NotFound();
        }


        PublishedCovers.CoverWrite? uploaded;
        try { uploaded = await documents.Write(attachment, Request.PathBase, cancellation); }
        catch (InvalidDataException)
        {
            return BadRequest(new { error = "اختر ملف سيرة PDF أو Word صحيحًا بحجم لا يتجاوز 5 ميغابايت." });
        }
        using var resume = uploaded;
        switch (input.Kind)
        {
            case "job":
                var job = await context.Jobs.AsNoTracking().Where(x => x.Id == id && (x.Deadline == null || x.Deadline >= OpportunityClock.Today) && x.Status == "Published")
                    .Select(x => new { x.Title, x.Company.OwnerUserId }).SingleOrDefaultAsync(cancellation);
                if (job == null) return NotFound();
                var previousJob = context.JobApplications.Where(row => row.JobId == id && row.UserId == user);
                if (await previousJob.AnyAsync(cancellation))
                {
                    if (resume != null && await previousJob.Where(row => row.ResumeUrl == null || row.ResumeUrl == "")
                        .ExecuteUpdateAsync(update => update.SetProperty(row => row.ResumeUrl, resume.Url), cancellation) == 1)
                        resume.Commit();
                    return NoContent();
                }
                context.JobApplications.Add(new JobApplication { JobId = id, UserId = user, FullName = name, Email = email,
                    Phone = input.Phone, Location = input.Location, ExperienceYears = decimal.TryParse(input.Experience, out var years) ? years : null,
                    CoverLetter = input.Message, PortfolioUrl = input.PortfolioUrl, ResumeUrl = resume?.Url, Status = "Pending", AppliedAt = now });
                notifications.Add(job.OwnerUserId, "طلب وظيفة جديد", $"وصل طلب على «{job.Title}».", SaeiNotifications.CompanyDashboardLink);
                break;
            case "project":

                var previousProject = context.ProjectApplications.Where(row => row.ProjectId == id && row.UserId == user);
                if (await previousProject.AnyAsync(cancellation))
                {
                    if (resume != null && await previousProject.Where(row => row.ResumeUrl == null || row.ResumeUrl == "")
                        .ExecuteUpdateAsync(update => update.SetProperty(row => row.ResumeUrl, resume.Url), cancellation) == 1)
                        resume.Commit();
                    return NoContent();
                }
                context.ProjectApplications.Add(new ProjectApplication { ProjectId = id, UserId = user, FullName = name, Email = email,
                    Experience = input.Experience, CoverLetter = input.Message, PortfolioUrl = input.PortfolioUrl, ResumeUrl = resume?.Url, Status = "Pending", AppliedAt = now });
                notifications.Add(project!.OwnerUserId, "متقدّم جديد على مشروعك", $"وصل طلب على «{project.Title}».", SaeiNotifications.ProjectOwnerLink(id));
                break;
            case "internship":
            {
                var item = await context.Internships.Where(x => x.Id == id && x.Status == "Published" &&
                    (x.Deadline == null || x.Deadline >= OpportunityClock.Today))
                    .Select(x => new { x.Price, x.Title, x.Company.OwnerUserId }).SingleOrDefaultAsync(cancellation);
                if (item == null) return NotFound();
                int? orderItem = null;
                if (item.Price > 0)
                {
                    orderItem = await ConfirmedItems().Where(x => x.InternshipId == id).Select(x => (int?)x.Id).FirstOrDefaultAsync(cancellation);
                    if (!orderItem.HasValue) return Forbid();
                }
                var previous = context.InternshipApplications.Where(x => x.InternshipId == id && x.UserId == user);
                if (await previous.AnyAsync(cancellation))
                {
                    if (resume != null && await previous.Where(row => row.ResumeUrl == null || row.ResumeUrl == "")
                        .ExecuteUpdateAsync(update => update.SetProperty(row => row.ResumeUrl, resume.Url)
                            .SetProperty(row => row.Experience, input.Experience), cancellation) == 1)
                        resume.Commit();
                    return NoContent();
                }
                context.InternshipApplications.Add(new InternshipApplication { InternshipId = id, UserId = user, OrderItemId = orderItem, FullName = name, Email = email, CoverLetter = input.Message, Experience = input.Experience, ResumeUrl = resume?.Url,
                    Status = "Pending", AppliedAt = now });
                notifications.Add(item.OwnerUserId, "طلب تدريب جديد", $"وصل طلب على «{item.Title}».", SaeiNotifications.CompanyDashboardLink);
                break;
            }
            case "event":
            {
                await using var seats = await context.Database.BeginTransactionAsync(cancellation);
                if (!await EventSeats.Lock(context, id, cancellation)) return StatusCode(503);
                var item = await context.Events.Where(x => x.Id == id && x.Status == "Published").Select(x => new { x.Price }).SingleOrDefaultAsync(cancellation);
                if (item == null) return NotFound();
                int? orderItem = null;
                if (item.Price > 0)
                {
                    orderItem = await ConfirmedItems().Where(x => x.EventId == id).Select(x => (int?)x.Id).FirstOrDefaultAsync(cancellation);
                    if (!orderItem.HasValue) return Forbid();
                }
                if (await context.EventRegistrations.AnyAsync(x => x.EventId == id && x.UserId == user, cancellation)) return NoContent();
                if (!orderItem.HasValue && await EventSeats.IsFull(context, id, user, cancellation))
                    return Conflict(new { error = EventSeats.Full });
                context.EventRegistrations.Add(new EventRegistration { EventId = id, UserId = user, OrderItemId = orderItem,
                    Status = "Registered", RegisteredAt = now });
                await context.SaveChangesAsync(cancellation);
                await seats.CommitAsync(cancellation);
                return NoContent();
            }
            case "course":
            {
                await using var seats = await context.Database.BeginTransactionAsync(cancellation);
                if (!await CourseSeats.Lock(context, id, cancellation)) return StatusCode(503);
                var item = await context.Courses.Where(x => x.Id == id && x.Status == "Published").Select(x => new { x.Price }).SingleOrDefaultAsync(cancellation);
                if (item == null) return NotFound();
                int? orderItem = null;
                if (item.Price > 0)
                {
                    orderItem = await ConfirmedItems().Where(x => x.CourseId == id).Select(x => (int?)x.Id).FirstOrDefaultAsync(cancellation);
                    if (!orderItem.HasValue) return Forbid();
                }
                if (await context.CourseEnrollments.AnyAsync(x => x.CourseId == id && x.UserId == user, cancellation)) return NoContent();
                if (!orderItem.HasValue && await CourseSeats.IsFull(context, id, user, cancellation))
                    return Conflict(new { error = CourseSeats.Full });
                context.CourseEnrollments.Add(new CourseEnrollment { CourseId = id, UserId = user, OrderItemId = orderItem,
                    Status = "Enrolled", EnrolledAt = now });
                await context.SaveChangesAsync(cancellation);
                await seats.CommitAsync(cancellation);
                return NoContent();
            }
            default: return BadRequest();
        }
        try
        {
            await context.SaveChangesAsync(cancellation);
            resume?.Commit();
        }
        catch (DbUpdateException e) when (e.InnerException is Microsoft.Data.SqlClient.SqlException { Number: 2601 or 2627 })
        {
            if (resume != null) return Conflict(new { error = "وصل طلب آخر بنفس الوقت. حاول إرفاق الملف مرة أخرى." });
        }
        return NoContent();
    }

    /// <summary>Withdraws the member's own application while no final decision has been made on it.</summary>
    [HttpPost("withdraw/{kind}/{id:int}")]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(2048)]
    public async Task<IActionResult> Withdraw(string kind, int id, [FromServices] ContentFiles files, CancellationToken cancellation)
    {
        var user = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var target = kind switch
        {
            "project" => await context.ProjectApplications.Where(row => row.ProjectId == id && row.UserId == user)
                .Select(row => new { row.Id, row.ResumeUrl, row.Project.Title, Owner = row.Project.OwnerUserId }).SingleOrDefaultAsync(cancellation),
            "job" => await context.JobApplications.Where(row => row.JobId == id && row.UserId == user)
                .Select(row => new { row.Id, row.ResumeUrl, row.Job.Title, Owner = row.Job.Company.OwnerUserId }).SingleOrDefaultAsync(cancellation),
            "internship" => await context.InternshipApplications.Where(row => row.InternshipId == id && row.UserId == user)
                .Select(row => new { row.Id, row.ResumeUrl, row.Internship.Title, Owner = row.Internship.Company.OwnerUserId }).SingleOrDefaultAsync(cancellation),
            _ => null
        };
        if (target == null) return NotFound();

        await using var transaction = await context.Database.BeginTransactionAsync(cancellation);
        // The order item of a paid training stays, so the member can apply again without paying twice.
        int removed;
        if (kind == "project")
        {
            await context.UserActivities.Where(row => row.ProjectApplicationId == target.Id)
                .ExecuteUpdateAsync(set => set.SetProperty(row => row.ProjectApplicationId, (int?)null), cancellation);
            removed = await context.ProjectApplications.Where(row => row.Id == target.Id && row.UserId == user &&
                (row.Status == "Pending" || row.Status == "Shortlist")).ExecuteDeleteAsync(cancellation);
        }
        else if (kind == "job")
        {
            await context.UserActivities.Where(row => row.JobApplicationId == target.Id)
                .ExecuteUpdateAsync(set => set.SetProperty(row => row.JobApplicationId, (int?)null), cancellation);
            removed = await context.JobApplications.Where(row => row.Id == target.Id && row.UserId == user &&
                (row.Status == "Pending" || row.Status == "Shortlist")).ExecuteDeleteAsync(cancellation);
        }
        else
        {
            await context.UserActivities.Where(row => row.InternshipApplicationId == target.Id)
                .ExecuteUpdateAsync(set => set.SetProperty(row => row.InternshipApplicationId, (int?)null), cancellation);
            removed = await context.InternshipApplications.Where(row => row.Id == target.Id && row.UserId == user &&
                (row.Status == "Pending" || row.Status == "Shortlist")).ExecuteDeleteAsync(cancellation);
        }
        if (removed != 1)
        {
            await transaction.RollbackAsync(cancellation);
            return Conflict(new { error = "صدر قرار على هذا الطلب، لذلك لا يمكن سحبه." });
        }
        notifications.Add(target.Owner, "سحب طلب تقديم", $"سحب متقدّم طلبه على «{target.Title}».",
            kind == "project" ? SaeiNotifications.ProjectOwnerLink(id) : SaeiNotifications.CompanyDashboardLink);
        await context.SaveChangesAsync(cancellation);
        // The row is already gone here, so any remaining reference means the file is still in use.
        var own = await files.Unreferenced(target.ResumeUrl, cancellation);
        await transaction.CommitAsync(CancellationToken.None);
        files.Delete(own);
        return NoContent();
    }

    [HttpGet("project/{projectId:int}/applicants")]
    public async Task<IActionResult> ProjectApplicants(int projectId, CancellationToken cancellation)
    {
        var user = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!await context.Projects.AnyAsync(row => row.Id == projectId && row.OwnerUserId == user, cancellation))
            return NotFound();

        var applicants = await context.ProjectApplications.AsNoTracking()
            .Where(row => row.ProjectId == projectId)
            .OrderByDescending(row => row.AppliedAt).ThenByDescending(row => row.Id)
            .Select(row => new
            {
                applicationId = row.Id, recipientId = row.UserId, name = row.FullName, row.Email, row.Experience,
                message = row.CoverLetter, row.ProposedAmount, row.Status, row.PortfolioUrl, row.ResumeUrl,
                row.InterviewAt, row.InterviewProvider, row.InterviewUrl, row.ProposedInterviewAt,
                completeness = ApplicationCompleteness.Project(row.FullName, row.Email, row.Experience, row.CoverLetter,
                    row.PortfolioUrl, row.ResumeUrl)
            }).ToListAsync(cancellation);
        return Json(applicants);
    }

    [HttpPost("project/{projectId:int}/applicants/{applicationId:int}")]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(2048)]
    public async Task<IActionResult> ReviewProjectApplicant(int projectId, int applicationId, [FromBody] ReviewInput? input,
        CancellationToken cancellation)
    {
        var user = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (input?.Status is not ("Pending" or "Shortlist" or "Accepted" or "Rejected")) return BadRequest();
        var application = await context.ProjectApplications.SingleOrDefaultAsync(row =>
            row.Id == applicationId && row.ProjectId == projectId && row.Project.OwnerUserId == user, cancellation);
        if (application == null) return NotFound();

        if (application.Status == input.Status) return NoContent();
        application.Status = input.Status;
        application.ReviewedByUserId = user;
        application.ReviewedAt = DateTime.UtcNow;
        var statusMessage = input.Status switch
        {
            "Accepted" => "تم قبول طلبك على المشروع.",
            "Shortlist" => "أضاف صاحب المشروع طلبك إلى القائمة المختصرة.",
            "Rejected" => "حدّث صاحب المشروع حالة طلبك إلى مرفوض.",
            _ => "أعاد صاحب المشروع طلبك إلى المراجعة."
        };
        notifications.Add(application.UserId, "تحديث حالة طلب المشروع", statusMessage, SaeiNotifications.MyApplicationsLink);
        try
        {
            await context.SaveChangesAsync(cancellation);
        }
        catch (DbUpdateException error) when (input.Status == "Accepted" &&
            error.InnerException is Microsoft.Data.SqlClient.SqlException { Number: 2601 or 2627 } sql &&
            sql.Message.Contains("IX_ProjectApplications_SingleAccepted", StringComparison.Ordinal))
        {
            return Conflict(new { error = "تم قبول متقدّم لهذا المشروع. ألغِ القبول السابق قبل قبول متقدّم آخر." });
        }
        return NoContent();
    }

    [HttpPost("project/{projectId:int}/applicants/{applicationId:int}/interview")]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(4096)]
    public async Task<IActionResult> SaveProjectInterview(int projectId, int applicationId,
        [FromBody] InterviewInput? input, CancellationToken cancellation)
    {
        var user = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var application = await context.ProjectApplications.SingleOrDefaultAsync(row =>
            row.Id == applicationId && row.ProjectId == projectId && row.Project.OwnerUserId == user, cancellation);
        if (application == null) return NotFound();
        if (application.Status == "Rejected") return Conflict(new { error = "أعد الطلب إلى المراجعة قبل تحديد مقابلة." });
        if (input == null || input.Date <= DateTimeOffset.UtcNow)
            return BadRequest(new { error = "اختر موعدًا في المستقبل." });

        string interviewUrl;
        if (input.Provider == "zoom")
        {
            if (input.Url is not { Length: <= 1500 } || !Uri.TryCreate(input.Url.Trim(), UriKind.Absolute, out var zoom) ||
                zoom.Scheme != Uri.UriSchemeHttps || zoom.UserInfo.Length > 0 || !zoom.IsDefaultPort ||
                !(zoom.Host.Equals("zoom.us", StringComparison.OrdinalIgnoreCase) ||
                  zoom.Host.EndsWith(".zoom.us", StringComparison.OrdinalIgnoreCase)))
                return BadRequest(new { error = "أدخل رابط HTTPS صالحًا من Zoom." });
            interviewUrl = zoom.AbsoluteUri;
        }
        else if (input.Provider == "jitsi")
        {
            interviewUrl = application.InterviewProvider == "jitsi" && application.InterviewUrl != null
                ? application.InterviewUrl
                : $"{Request.PathBase}/saei/Meeting/meeting.html?room=OfoqInterview-{Guid.NewGuid():N}";
        }
        else return BadRequest();

        var previousDate = application.InterviewAt;
        var scheduledAt = input.Date.ToUniversalTime();
        if (previousDate == scheduledAt && application.InterviewProvider == input.Provider &&
            application.InterviewUrl == interviewUrl && application.ProposedInterviewAt == null)
            return Json(new { application.InterviewAt, application.InterviewProvider, application.InterviewUrl, application.ProposedInterviewAt });

        application.InterviewAt = scheduledAt;
        application.ProposedInterviewAt = null;
        application.InterviewProvider = input.Provider;
        application.InterviewUrl = interviewUrl;
        var title = await context.Projects.Where(row => row.Id == projectId).Select(row => row.Title).SingleAsync(cancellation);
        notifications.Add(application.UserId, previousDate == null ? "تم تحديد مقابلة" : "تم تعديل موعد المقابلة",
            $"موعد مقابلتك لمشروع «{title}».", SaeiNotifications.MyApplicationsLink, scheduledAt);
        await context.SaveChangesAsync(cancellation);

        return Json(new { application.InterviewAt, application.InterviewProvider, application.InterviewUrl, application.ProposedInterviewAt });
    }

    public sealed record InterviewInput(string Provider, DateTimeOffset Date, string? Url);


    public sealed record ReviewInput(string Status);


    [HttpGet("purchases")]
    public async Task<IActionResult> Purchases(CancellationToken cancellation)
    {
        var items = await ConfirmedItems()
            .OrderByDescending(item => item.OrderId).ThenBy(item => item.Id)
            .Select(item => new
            {
                item.OrderId, item.Title, item.Price,
                item.CourseId, item.EventId, item.InternshipId,
                item.Order.CreatedAt,
                Available = item.CourseId != null ? item.Course!.Status == "Published"
                    : item.EventId != null ? item.Event!.Status == "Published"
                    : item.InternshipId != null && item.Internship!.Status == "Published"
            }).ToListAsync(cancellation);
        return Json(items);
    }

    [HttpGet("mine")]
    public async Task<IActionResult> Mine(CancellationToken cancellation)
    {
        var user = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var job = await context.JobApplications.AsNoTracking().Where(x => x.UserId == user)
            .Select(x => new { kind = "job", id = x.JobId, x.Job.Title, x.Status, date = x.AppliedAt, x.ResumeUrl }).ToListAsync(cancellation);
        var internship = await context.InternshipApplications.AsNoTracking().Where(x => x.UserId == user)
            .Select(x => new { kind = "internship", id = x.InternshipId, x.Internship.Title, x.Status, date = x.AppliedAt, x.ResumeUrl }).ToListAsync(cancellation);
        var project = await context.ProjectApplications.AsNoTracking().Where(x => x.UserId == user)
            .Select(x => new { kind = "project", id = x.ProjectId, x.Project.Title, x.Status, date = x.AppliedAt, x.ResumeUrl,
                interviewAt = x.Status == "Rejected" ? null : x.InterviewAt,
                interviewProvider = x.Status == "Rejected" ? null : x.InterviewProvider,
                interviewUrl = x.Status == "Rejected" ? null : x.InterviewUrl,
                proposedInterviewAt = x.Status == "Rejected" ? null : x.ProposedInterviewAt }).ToListAsync(cancellation);
        var course = await context.CourseEnrollments.AsNoTracking().Where(x => x.UserId == user)
            .Select(x => new { kind = "course", id = x.CourseId, x.Course.Title, x.Course.ImageUrl, x.Status, date = x.EnrolledAt,
                totalLessons = x.Course.Lessons.Count(lesson => lesson.Title != null),
                completedLessons = x.ProgressEntries.Count(entry => entry.IsCompleted == true &&
                    entry.Lesson.CourseId == x.CourseId && entry.Lesson.Title != null) }).ToListAsync(cancellation);
        var @event = await context.EventRegistrations.AsNoTracking().Where(x => x.UserId == user)
            .Select(x => new { kind = "event", id = x.EventId, x.Event.Title, x.Status, date = x.RegisteredAt }).ToListAsync(cancellation);
        return Json(new { job, internship, project, course, @event });
    }

    private IQueryable<OrderItem> ConfirmedItems()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId == null || SaeiPageAccess.RoleFor(User) != SaeiPageAccess.Member)
            return context.OrderItems.Where(_ => false);

        return context.OrderItems.AsNoTracking().Where(row => row.Order.UserId == userId && row.Price > 0 &&
            row.Order.Payments.Any(payment =>
                (payment.PaymentMethod == LegacyTestMethod && payment.Status == LegacyTestConfirmed) ||
                (payment.PaymentMethod == PreviousGateway.Name && payment.Status == PreviousGateway.Confirmed) ||
                (payment.PaymentMethod == PayPalSandbox.Method && payment.Status == PayPalSandbox.Paid)));
    }
}
