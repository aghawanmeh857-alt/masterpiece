using System.Security.Claims;
using Masterpice.Data;
using Masterpice.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Masterpice.Controllers;

[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class CatalogController(ApplicationDbContext context, PublishedCovers covers) : Controller
{
    public sealed record DeleteInput(string Kind, int Id, string? Stamp, bool Confirmed);

    [Authorize(Policy = "SaeiCompany"), HttpPost, ValidateAntiForgeryToken]
    public Task<IActionResult> DeleteOpportunity([FromBody] DeleteInput? input, CancellationToken ct)
        => input?.Kind is "jobs" or "internships" ? DeleteOwned(input, ct) : Task.FromResult<IActionResult>(BadRequest());

    [Authorize(Policy = "SaeiMember"), HttpPost, ValidateAntiForgeryToken]
    public Task<IActionResult> DeleteProject([FromBody] DeleteInput? input, CancellationToken ct)
        => input?.Kind == "projects" ? DeleteOwned(input, ct) : Task.FromResult<IActionResult>(BadRequest());

    private async Task<IActionResult> DeleteOwned(DeleteInput input, CancellationToken ct)
    {
        var owner = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(owner)) return Forbid();
        var removal = HttpContext.RequestServices.GetRequiredService<ContentRemoval>();
        if (!input.Confirmed)
        {
            var preview = await removal.Preview(input.Kind, input.Id, owner, ct);
            return preview == null ? NotFound() : Json(preview);
        }
        if (string.IsNullOrEmpty(input.Stamp)) return BadRequest();
        try
        {
            if (!await removal.Execute(input.Kind, input.Id, owner, input.Stamp, ct))
                return Conflict(new { message = "تغيّرت البيانات. راجع الأعداد قبل التأكيد مجددًا." });
            return NoContent();
        }
        catch (Exception error) when (error is Microsoft.Data.SqlClient.SqlException or DbUpdateException or InvalidOperationException)
        {
            HttpContext.RequestServices.GetRequiredService<ILogger<CatalogController>>()
                .LogError(error, "Failed to remove {Kind} {Id}", input.Kind, input.Id);
            return Conflict(new { message = "تعذّر إتمام الحذف. لم يتم حفظ أي تغيير." });
        }
    }

    private const string Published = "Published";

    [AllowAnonymous]
    [HttpGet]
    public async Task<IActionResult> Index(string kind)
    {
        var cancellation = HttpContext.RequestAborted;
        var viewer = User.FindFirstValue(ClaimTypes.NameIdentifier);
        switch (kind)
        {
            case "jobs":
            case "internships":
                return Json(await Opportunities(kind).ToListAsync(cancellation));
            case "projects":
                return Json(await Projects(viewer, null, SaeiPageAccess.RoleFor(User) == SaeiPageAccess.Member).ToListAsync(cancellation));
            case "courses":
                return Json(await context.Courses.AsNoTracking()
                    .Where(course => course.Status == Published && course.Title != null)
                    .OrderByDescending(course => course.CreatedAt).ThenByDescending(course => course.Id)
                    .Select(course => new
                    {
                        course.Id, course.Title, course.Description, course.Category, course.Price, course.Level,
                        course.DurationMinutes, course.ImageUrl, course.CreatedAt,
                        IsFull = course.Capacity.HasValue && course.Enrollments.Count >= course.Capacity.Value,
                        DetailsPdfUrl = course.Price > 0 ? null : course.DetailsPdfUrl,
                        Instructor = course.InstructorName,
                        Company = course.Company == null ? null : course.Company.Name,
                        Syllabus = course.Lessons.Where(lesson => lesson.Title != null)
                            .OrderBy(lesson => lesson.SortOrder).ThenBy(lesson => lesson.Id)
                            .Select(lesson => lesson.Title).ToList()
                    }).ToListAsync(cancellation));
            case "events":
                return Json(await context.Events.AsNoTracking()
                    .Where(item => item.Status == Published && item.Title != null)
                    .OrderByDescending(item => item.CreatedAt).ThenByDescending(item => item.Id)
                    .Select(item => new
                    {
                        item.Id, item.Title, item.Description, item.Category, item.Price, item.StartsAt,
                        item.ImageUrl, item.CreatedAt, Venue = item.Location,
                        SeatsLeft = item.Capacity.HasValue
                            ? (int?)(item.Capacity.Value > item.Registrations.Count ? item.Capacity.Value - item.Registrations.Count : 0)
                            : null,
                        DetailsPdfUrl = item.Price > 0 ? null : item.DetailsPdfUrl,
                        Company = item.Company == null ? null : item.Company.Name
                    }).ToListAsync(cancellation));
            default:
                return NotFound();
        }
    }

    [Authorize(Policy = "SaeiCompany")]
    [HttpGet]
    public async Task<IActionResult> Mine(string kind)
    {
        if (kind is not ("jobs" or "internships")) return NotFound();
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId)) return Forbid();

        return Json(await Opportunities(kind, userId).ToListAsync(HttpContext.RequestAborted));
    }

    [Authorize(Policy = "SaeiCompany")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(PublishedCovers.RequestLimit)]
    public async Task<IActionResult> SaveOpportunity(CancellationToken cancellation)
    {
        var publication = await PublishedCovers.ReadInput<OpportunityInput>(Request, cancellation);
        var input = publication.Value;
        if (input == null || !ModelState.IsValid || input.Kind is not ("jobs" or "internships"))
            return BadRequest(new { message = "راجع بيانات الفرصة." });

        var title = input.Title?.Trim() ?? "";
        var description = input.Description?.Trim() ?? "";
        var requirements = input.Requirements?.Trim() ?? "";
        if (title.Length is < 3 or > 140 || description.Length is < 20 or > 3000 ||
            requirements.Length is < 1 or > 3000 || input.Skills?.Length > 300 || input.PublisherDetails?.Length > 10000 || input.Deadline == null ||
            (input.Id == null && input.Deadline < DateOnly.FromDateTime(OpportunityClock.Today)) ||
            input.Amount is < 0 or > 100000000 || input.ApplicationFee is < 0 or > 100000 ||
            input.Category is not ("development" or "design" or "marketing" or "career") ||
            input.WorkMode is not ("remote" or "onsite" or "hybrid"))
        {
            return BadRequest(new { message = "راجع العنوان والوصف والراتب وآخر موعد للتقديم." });
        }

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId)) return Forbid();
        var deadline = input.Deadline.Value.ToDateTime(TimeOnly.MinValue);
        int id;

        if (input.Kind == "jobs")
        {
            if (input.ItemType is not ("full-time" or "part-time" or "contract") ||
                input.Extra is not ("junior" or "mid" or "senior"))
                return BadRequest(new { message = "اختر نوع الدوام والخبرة المطلوبة." });

            Job? job;
            if (input.Id == null)
            {
                var company = await context.OwnedCompanies(userId).FirstOrDefaultAsync(cancellation);
                if (company == null) return NotFound(new { message = "الحساب غير مرتبط بشركة." });
                job = new Job { CompanyId = company.Id, Status = Published, CreatedAt = DateTime.UtcNow };
                context.Jobs.Add(job);
            }
            else
            {
                job = await context.Jobs.FirstOrDefaultAsync(item => item.Id == input.Id &&
                    item.Company.OwnerUserId == userId && item.Status != "Archived", cancellation);
                if (job == null) return NotFound();
            }

            PublishedCovers.PublicationWrite uploaded;
            try { uploaded = await covers.WritePublication(publication, Request.PathBase, cancellation); }
            catch (InvalidDataException error) { return BadRequest(new { message = error.Message }); }
            using var files = uploaded;
            if (files.CoverUrl != null || publication.RemoveCover) job.ImageUrl = files.CoverUrl;
            if (files.PdfUrl != null || publication.RemovePdf) job.DetailsPdfUrl = files.PdfUrl;
            if (input.PublisherDetails != null) job.PublisherDetails = input.PublisherDetails.Trim();
            job.Title = title;
            job.Description = description;
            job.Requirements = requirements;
            if (input.Skills != null) job.Skills = input.Skills.Trim();
            job.Category = input.Category;
            job.WorkMode = input.WorkMode;
            job.EmploymentType = input.ItemType;
            job.ExperienceLevel = input.Extra;
            job.Salary = input.Amount;
            job.Deadline = deadline;
            await context.SaveChangesAsync(cancellation);
            files.Commit();
            id = job.Id;
        }
        else
        {
            var months = input.ItemType switch { "2-months" => 2, "3-months" => 3, "6-months" => 6, _ => 0 };
            if (months == 0 || input.Extra is not ("paid" or "unpaid"))
                return BadRequest(new { message = "اختر مدة التدريب ونوع المقابل." });

            Internship? internship;
            if (input.Id == null)
            {
                var company = await context.OwnedCompanies(userId).FirstOrDefaultAsync(cancellation);
                if (company == null) return NotFound(new { message = "الحساب غير مرتبط بشركة." });
                internship = new Internship { CompanyId = company.Id, Status = Published, CreatedAt = DateTime.UtcNow };
                context.Internships.Add(internship);
            }
            else
            {
                internship = await context.Internships.FirstOrDefaultAsync(item => item.Id == input.Id &&
                    item.Company.OwnerUserId == userId && item.Status != "Archived", cancellation);
                if (internship == null) return NotFound();
            }

            PublishedCovers.PublicationWrite uploaded;
            try { uploaded = await covers.WritePublication(publication, Request.PathBase, cancellation); }
            catch (InvalidDataException error) { return BadRequest(new { message = error.Message }); }
            using var files = uploaded;
            if (files.CoverUrl != null || publication.RemoveCover) internship.ImageUrl = files.CoverUrl;
            if (files.PdfUrl != null || publication.RemovePdf) internship.DetailsPdfUrl = files.PdfUrl;
            if (input.PublisherDetails != null) internship.PublisherDetails = input.PublisherDetails.Trim();
            internship.Title = title;
            internship.Description = description;
            internship.Requirements = requirements;
            if (input.Skills != null) internship.Skills = input.Skills.Trim();
            internship.Category = input.Category;
            internship.WorkMode = input.WorkMode;
            internship.DurationMonths = months;
            internship.MonthlyStipend = input.Extra == "paid" ? input.Amount : null;
            internship.Price = input.ApplicationFee ?? 0;
            internship.Deadline = deadline;
            await context.SaveChangesAsync(cancellation);
            files.Commit();
            id = internship.Id;
        }

        return Json(await Opportunities(input.Kind, userId, id).SingleAsync(cancellation));
    }

    [Authorize(Policy = "SaeiCompany")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangeOpportunityStatus([FromBody] OpportunityStatusInput? input)
    {
        if (input == null || !ModelState.IsValid || input.Kind is not ("jobs" or "internships") ||
            input.Status is not ("Published" or "Paused" or "Archived")) return BadRequest();

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId)) return Forbid();
        var cancellation = HttpContext.RequestAborted;
        if (input.Kind == "jobs")
        {
            var job = await context.Jobs.FirstOrDefaultAsync(item => item.Id == input.Id &&
                item.Company.OwnerUserId == userId && item.Status != "Archived", cancellation);
            if (job == null) return NotFound();
            job.Status = input.Status;
        }
        else
        {
            var internship = await context.Internships.FirstOrDefaultAsync(item => item.Id == input.Id &&
                item.Company.OwnerUserId == userId && item.Status != "Archived", cancellation);
            if (internship == null) return NotFound();
            internship.Status = input.Status;
        }

        await context.SaveChangesAsync(cancellation);
        return NoContent();
    }

    [Authorize(Policy = "SaeiMember")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(PublishedCovers.RequestLimit)]
    public async Task<IActionResult> SaveProject(CancellationToken cancellation)
    {
        var publication = await PublishedCovers.ReadInput<ProjectInput>(Request, cancellation);
        var input = publication.Value;
        if (input == null || !ModelState.IsValid) return BadRequest();
        var title = input.Title?.Trim() ?? "";
        var description = input.Description?.Trim() ?? "";
        var skills = input.Skills?.Trim() ?? "";
        if (title.Length is < 5 or > 120 || description.Length is < 20 or > 2000 ||
            skills.Length > 150 || input.PublisherDetails?.Length > 10000 || input.Weeks is < 1 or > 104 || input.Budget is < 1 or > 1000000 ||
            input.Category is not ("التطوير" or "التصميم" or "التسويق" or "أخرى"))
        {
            return BadRequest(new { message = "راجع عنوان المشروع ووصفه والميزانية والمدة." });
        }

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId)) return Forbid();
        Project? project;
        if (input.Id == null)
        {
            project = new Project { OwnerUserId = userId, Status = Published, CreatedAt = DateTime.UtcNow };
            context.Projects.Add(project);
        }
        else
        {
            project = await context.Projects.FirstOrDefaultAsync(item => item.Id == input.Id &&
                item.OwnerUserId == userId && item.Status == Published, cancellation);
            if (project == null) return NotFound();
        }

        PublishedCovers.PublicationWrite uploaded;
        try { uploaded = await covers.WritePublication(publication, Request.PathBase, cancellation); }
        catch (InvalidDataException error) { return BadRequest(new { message = error.Message }); }
        using var files = uploaded;
        if (files.CoverUrl != null || publication.RemoveCover) project.ImageUrl = files.CoverUrl;
        if (files.PdfUrl != null || publication.RemovePdf) project.DetailsPdfUrl = files.PdfUrl;
        if (input.PublisherDetails != null) project.PublisherDetails = input.PublisherDetails.Trim();
        project.Title = title;
        project.Description = description;
        project.Category = input.Category;
        project.Skills = skills;
        project.ProjectType = "fixed";
        project.Budget = input.Budget;
        project.DurationDays = input.Weeks * 7;
        await context.SaveChangesAsync(cancellation);
        files.Commit();
        return Json(await Projects(userId, project.Id).SingleAsync(cancellation));
    }

    [Authorize(Policy = "SaeiMember")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ArchiveProject([FromBody] ProjectArchiveInput? input)
    {
        if (input == null || !ModelState.IsValid) return BadRequest();
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId)) return Forbid();
        var cancellation = HttpContext.RequestAborted;
        var project = await context.Projects.FirstOrDefaultAsync(item => item.Id == input.Id &&
            item.OwnerUserId == userId && item.Status == Published, cancellation);
        if (project == null) return NotFound();
        project.Status = "Archived";
        await context.SaveChangesAsync(cancellation);
        return NoContent();
    }

    private IQueryable<OpportunityRow> Opportunities(string kind, string? owner = null, int? id = null)
    {
        if (kind == "jobs")
        {
            var jobs = context.Jobs.AsNoTracking();
            jobs = owner == null
                ? jobs.Where(item => (item.Deadline == null || item.Deadline >= OpportunityClock.Today) && item.Status == Published && item.Title != null)
                : jobs.Where(item => item.Company.OwnerUserId == owner && item.Status != "Archived");
            if (id.HasValue) jobs = jobs.Where(item => item.Id == id.Value);
            return jobs.OrderByDescending(item => item.CreatedAt).ThenByDescending(item => item.Id)
                .Select(item => new OpportunityRow(item.Id, item.Title, item.Description, item.Requirements,
                    item.Company.Name, item.Category, item.Skills, item.WorkMode, item.EmploymentType,
                    item.ExperienceLevel, null, item.Salary, null, item.Deadline, item.Status, item.CreatedAt,
                    item.ImageUrl, item.DetailsPdfUrl, item.PublisherDetails, item.Company.LogoUrl));
        }

        var internships = context.Internships.AsNoTracking();
        internships = owner == null
            ? internships.Where(item => (item.Deadline == null || item.Deadline >= OpportunityClock.Today) && item.Status == Published && item.Title != null)
            : internships.Where(item => item.Company.OwnerUserId == owner && item.Status != "Archived");
        if (id.HasValue) internships = internships.Where(item => item.Id == id.Value);
        return internships.OrderByDescending(item => item.CreatedAt).ThenByDescending(item => item.Id)
            .Select(item => new OpportunityRow(item.Id, item.Title, item.Description, item.Requirements,
                item.Company.Name, item.Category, item.Skills, item.WorkMode, null, null, item.DurationMonths,
                item.MonthlyStipend, item.Price, item.Deadline, item.Status, item.CreatedAt,
                item.ImageUrl, item.DetailsPdfUrl, item.PublisherDetails, item.Company.LogoUrl));
    }

    private IQueryable<ProjectRow> Projects(string? viewer, int? id = null, bool member = true)
    {
        return context.Projects.AsNoTracking().Where(item => (item.Deadline == null || item.Deadline >= OpportunityClock.Today) && item.Status == Published && item.Title != null && (!id.HasValue || item.Id == id.Value))
            .OrderByDescending(item => item.CreatedAt).ThenByDescending(item => item.Id)
            .Select(item => new ProjectRow(item.Id, item.Title, item.Description, item.Requirements, item.Category,
                item.Skills, item.ProjectType, item.Budget, item.DurationDays, item.Deadline, item.CreatedAt,
                item.ImageUrl, item.DetailsPdfUrl, item.PublisherDetails, item.OwnerUserId == viewer,
                viewer != null && context.UserFollows.Any(follow => follow.FollowerUserId == viewer &&
                    follow.FollowedUserId == item.OwnerUserId),
                context.UserClaims.Where(claim => claim.UserId == item.OwnerUserId &&
                    claim.ClaimType == SaeiPageAccess.DisplayNameClaim).OrderBy(claim => claim.Id)
                    .Select(claim => claim.ClaimValue).FirstOrDefault(),
                context.UserClaims.Where(claim => claim.UserId == item.OwnerUserId &&
                    claim.ClaimType == MemberProfileController.AvatarClaim).OrderByDescending(claim => claim.Id)
                    .Select(claim => claim.ClaimValue).FirstOrDefault(),
                // Only members can open and follow other members, so only they receive the id.
                member && viewer != null && context.Users.Any(user => user.Id == item.OwnerUserId && user.EmailConfirmed) &&
                    !context.UserRoles.Any(link => link.UserId == item.OwnerUserId && context.Roles.Any(role =>
                        role.Id == link.RoleId && (role.NormalizedName == "ADMIN" || role.NormalizedName == "COMPANY")))
                    ? item.OwnerUserId : null));
    }

    private sealed record OpportunityRow(int Id, string? Title, string? Description, string? Requirements,
        string? Company, string? Category, string? Skills, string? WorkMode, string? ItemType, string? Extra,
        int? DurationMonths, decimal? Amount, decimal? ApplicationFee, DateTime? Deadline, string? Status,
        DateTime? CreatedAt, string? ImageUrl, string? DetailsPdfUrl, string? PublisherDetails, string? LogoUrl);

    private sealed record ProjectRow(int Id, string? Title, string? Description, string? Requirements,
        string? Category, string? Skills, string? ProjectType, decimal? Budget, int? DurationDays, DateTime? Deadline,
        DateTime? CreatedAt, string? ImageUrl, string? DetailsPdfUrl, string? PublisherDetails, bool IsOwner, bool IsFollowed, string? OwnerName, string? OwnerAvatar, string? OwnerId);

    public sealed record OpportunityInput(string Kind, int? Id, string? Title, string? Description,
        string? Requirements, string? Category, string? WorkMode, string? ItemType, string? Extra,
        decimal? Amount, decimal? ApplicationFee, DateOnly? Deadline, string? PublisherDetails, string? Skills);
    public sealed record OpportunityStatusInput(string Kind, int Id, string Status);
    public sealed record ProjectInput(int? Id, string? Title, string? Description, string? Category,
        string? Skills, int Weeks, decimal Budget, string? PublisherDetails);
    public sealed record ProjectArchiveInput(int Id);
}
