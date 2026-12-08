using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Masterpice.Data;
using Masterpice.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Masterpice.Controllers;

[Authorize(Policy = "SaeiMember")]
[Route("checkout")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class CheckoutController(ApplicationDbContext context) : Controller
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
            .Select(row => new { row.Title, row.Content, row.VideoUrl, row.AttachmentUrl })
            .ToListAsync(cancellation);
        return Json(new { lessons, course.DetailsPdfUrl });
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
                row.Internship!.Status == "Published")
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
    public async Task<IActionResult> Participate([FromBody] Participation input, CancellationToken cancellation)
    {
        var user = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var now = DateTime.UtcNow;
        var id = input.Id;
        var name = input.Name?.Trim();
        var email = input.Email?.Trim();
        if (id <= 0 || name?.Length > 200 || email?.Length > 256 || input.Message?.Length > 5000)
            return BadRequest();

        switch (input.Kind)
        {
            case "job":
                if (!await context.Jobs.AnyAsync(x => x.Id == id && x.Status == "Published", cancellation)) return NotFound();
                if (await context.JobApplications.AnyAsync(x => x.JobId == id && x.UserId == user, cancellation)) return NoContent();
                context.JobApplications.Add(new JobApplication { JobId = id, UserId = user, FullName = name, Email = email,
                    Phone = input.Phone, Location = input.Location, ExperienceYears = decimal.TryParse(input.Experience, out var years) ? years : null,
                    CoverLetter = input.Message, PortfolioUrl = input.PortfolioUrl, Status = "Pending", AppliedAt = now });
                break;
            case "project":
                if (!await context.Projects.AnyAsync(x => x.Id == id && x.Status == "Published" && x.OwnerUserId != user, cancellation)) return NotFound();
                if (await context.ProjectApplications.AnyAsync(x => x.ProjectId == id && x.UserId == user, cancellation)) return NoContent();
                context.ProjectApplications.Add(new ProjectApplication { ProjectId = id, UserId = user, FullName = name, Email = email,
                    Experience = input.Experience, CoverLetter = input.Message, PortfolioUrl = input.PortfolioUrl, Status = "Pending", AppliedAt = now });
                break;
            case "internship":
            {
                var item = await context.Internships.Where(x => x.Id == id && x.Status == "Published").Select(x => new { x.Price }).SingleOrDefaultAsync(cancellation);
                if (item == null) return NotFound();
                int? orderItem = null;
                if (item.Price > 0)
                {
                    orderItem = await ConfirmedItems().Where(x => x.InternshipId == id).Select(x => (int?)x.Id).FirstOrDefaultAsync(cancellation);
                    if (!orderItem.HasValue) return Forbid();
                }
                if (await context.InternshipApplications.AnyAsync(x => x.InternshipId == id && x.UserId == user, cancellation)) return NoContent();
                context.InternshipApplications.Add(new InternshipApplication { InternshipId = id, UserId = user, OrderItemId = orderItem, FullName = name, Email = email, CoverLetter = input.Message,
                    Status = "Pending", AppliedAt = now });
                break;
            }
            case "event":
            {
                var item = await context.Events.Where(x => x.Id == id && x.Status == "Published").Select(x => new { x.Price }).SingleOrDefaultAsync(cancellation);
                if (item == null) return NotFound();
                int? orderItem = null;
                if (item.Price > 0)
                {
                    orderItem = await ConfirmedItems().Where(x => x.EventId == id).Select(x => (int?)x.Id).FirstOrDefaultAsync(cancellation);
                    if (!orderItem.HasValue) return Forbid();
                }
                if (await context.EventRegistrations.AnyAsync(x => x.EventId == id && x.UserId == user, cancellation)) return NoContent();
                context.EventRegistrations.Add(new EventRegistration { EventId = id, UserId = user, OrderItemId = orderItem,
                    Status = "Registered", RegisteredAt = now });
                break;
            }
            case "course":
            {
                var item = await context.Courses.Where(x => x.Id == id && x.Status == "Published").Select(x => new { x.Price }).SingleOrDefaultAsync(cancellation);
                if (item == null) return NotFound();
                int? orderItem = null;
                if (item.Price > 0)
                {
                    orderItem = await ConfirmedItems().Where(x => x.CourseId == id).Select(x => (int?)x.Id).FirstOrDefaultAsync(cancellation);
                    if (!orderItem.HasValue) return Forbid();
                }
                if (await context.CourseEnrollments.AnyAsync(x => x.CourseId == id && x.UserId == user, cancellation)) return NoContent();
                context.CourseEnrollments.Add(new CourseEnrollment { CourseId = id, UserId = user, OrderItemId = orderItem,
                    Status = "Enrolled", EnrolledAt = now });
                break;
            }
            default: return BadRequest();
        }
        try { await context.SaveChangesAsync(cancellation); }
        catch (DbUpdateException e) when (e.InnerException is Microsoft.Data.SqlClient.SqlException { Number: 2601 or 2627 })
        {
            // A concurrent submission already created the unique user/item pair.
        }
        return NoContent();
    }
    [HttpGet("mine")]
    public async Task<IActionResult> Mine(CancellationToken cancellation)
    {
        var user = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var job = await context.JobApplications.AsNoTracking().Where(x => x.UserId == user)
            .Select(x => new { kind = "job", id = x.JobId, x.Job.Title, x.Status, date = x.AppliedAt }).ToListAsync(cancellation);
        var internship = await context.InternshipApplications.AsNoTracking().Where(x => x.UserId == user)
            .Select(x => new { kind = "internship", id = x.InternshipId, x.Internship.Title, x.Status, date = x.AppliedAt }).ToListAsync(cancellation);
        var project = await context.ProjectApplications.AsNoTracking().Where(x => x.UserId == user)
            .Select(x => new { kind = "project", id = x.ProjectId, x.Project.Title, x.Status, date = x.AppliedAt }).ToListAsync(cancellation);
        var course = await context.CourseEnrollments.AsNoTracking().Where(x => x.UserId == user)
            .Select(x => new { kind = "course", id = x.CourseId, x.Course.Title, x.Status, date = x.EnrolledAt }).ToListAsync(cancellation);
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
                (payment.PaymentMethod == StripeSandbox.Method && payment.Status == StripeSandbox.Paid)));
    }
}
