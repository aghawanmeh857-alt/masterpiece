using System.Security.Claims;
using Masterpice.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Masterpice.Controllers;

[Authorize(Policy = "SaeiCompany")]
public class CompanyDataController : Controller
{
    private readonly ApplicationDbContext _context;

    public CompanyDataController(ApplicationDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> InternshipPaymentSummary(int id, CancellationToken cancellation)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId is null) return Forbid();

        var owned = _context.Internships.AsNoTracking()
            .Where(row => row.Id == id && row.Company.OwnerUserId == userId);
        var training = await owned.Select(row => new { row.Price }).SingleOrDefaultAsync(cancellation);
        if (training is null) return NotFound();

        var summary = await SandboxPaymentSummary.ReadAsync(
            _context.OrderItems.Where(item => owned.Any(row => row.Id == item.InternshipId)), cancellation);
        return Json(new { isFree = training.Price.GetValueOrDefault() <= 0, summary.PaidItems, summary.Total });
    }

    [HttpPost, ValidateAntiForgeryToken, RequestSizeLimit(2_200_000)]
    public async Task<IActionResult> Logo([FromServices] PublishedCovers files, IFormFile? image, CancellationToken cancellation)
    {
        var user = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (user == null) return Forbid();
        if (image == null || image.Length > 2_097_152) return BadRequest();
        var company = await _context.OwnedCompanies(user).FirstOrDefaultAsync(cancellation);
        if (company == null) return NotFound();
        try
        {
            using var photo = await files.Write(image, Request.PathBase, cancellation);
            if (photo == null) return BadRequest();
            company.LogoUrl = photo.Url;
            await _context.SaveChangesAsync(cancellation);
            photo.Commit();
            return Json(new { logoUrl = photo.Url });
        }
        catch (InvalidDataException) { return BadRequest(); }
    }

    [HttpGet, ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Profile(CancellationToken cancellation)
    {
        var user = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (user == null) return Forbid();
        var c = await _context.OwnedCompanies(user).AsNoTracking().FirstOrDefaultAsync(cancellation);
        return c == null ? NotFound() : Json(new { companyName = c.Name, c.Email, c.Industry, location = c.Address,
            c.Phone, c.WebsiteUrl, c.ContactPerson, bio = c.Description, c.LogoUrl });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateName([FromForm] string? companyName,
        [FromForm] string? industry, [FromForm] string? location, [FromForm] string? phone,
        [FromForm] string? websiteUrl, [FromForm] string? contactPerson, [FromForm] string? bio)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId)) return Forbid();

        companyName = companyName?.Trim();
        if (string.IsNullOrEmpty(companyName) || companyName.Length > 200)
        {
            return BadRequest(new { message = "أدخل اسم شركة لا يتجاوز 200 حرف." });
        }

        var company = await _context.OwnedCompanies(userId).FirstOrDefaultAsync(HttpContext.RequestAborted);
        if (company == null)
        {
            return NotFound(new { message = "الحساب غير مرتبط بشركة." });
        }

        if (industry?.Length > 80 || location?.Length > 100 || contactPerson?.Length > 120 ||
            bio?.Length > 1200 || phone?.Length > 30 || websiteUrl?.Length > 240 ||
            (phone != null && !System.Text.RegularExpressions.Regex.IsMatch(phone, @"^[+0-9 ()-]{7,30}$")) ||
            (websiteUrl != null && (!Uri.TryCreate(websiteUrl, UriKind.Absolute, out var url) ||
                url.Scheme is not ("http" or "https"))))
            return BadRequest(new { message = "تحقق من بيانات الشركة." });
        if (Request.Form.ContainsKey("bio"))
        {
            company.Industry = industry?.Trim();
            company.Address = location?.Trim();
            company.Phone = phone?.Trim();
            company.WebsiteUrl = websiteUrl?.Trim();
            company.ContactPerson = contactPerson?.Trim();
            company.Description = bio?.Trim();
        }
        company.Name = companyName;
        await _context.SaveChangesAsync(HttpContext.RequestAborted);
        return Json(new { companyName });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(2048)]
    public async Task<IActionResult> Review([FromServices] SaeiNotifications notifications, string kind, int id, [FromBody] ApplicationReview? input,
        CancellationToken cancellation)
    {
        var user = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (input?.Status is not ("Pending" or "Shortlist" or "Accepted" or "Rejected" or "Hired" or "Started")) return BadRequest();
        var target = kind switch
        {
            "job" => await _context.JobApplications.Where(x => x.Id == id && x.Job.Company.OwnerUserId == user)
                .Select(x => new { x.UserId, x.Status, x.Job.Title }).SingleOrDefaultAsync(cancellation),
            "internship" => await _context.InternshipApplications.Where(x => x.Id == id && x.Internship.Company.OwnerUserId == user)
                .Select(x => new { x.UserId, x.Status, x.Internship.Title }).SingleOrDefaultAsync(cancellation),
            _ => null
        };
        if (target == null) return NotFound();
        if (target.Status == input.Status) return NoContent();
        if (target.Status is "Hired" or "Started") return Conflict();
        if (input.Status is "Hired" or "Started")
        {
            if (target.Status != "Accepted" || input.Status != (kind == "job" ? "Hired" : "Started"))
                return Conflict();
        }
        await using var transaction = await _context.Database.BeginTransactionAsync(cancellation);
        var reviewedAt = DateTime.UtcNow;
        var updated = kind switch
        {
            "job" => await _context.JobApplications
                .Where(row => row.Id == id && row.Status == target.Status && row.Job.Company.OwnerUserId == user)
                .ExecuteUpdateAsync(update => update.SetProperty(row => row.Status, input.Status)
                    .SetProperty(row => row.ReviewedByUserId, user).SetProperty(row => row.ReviewedAt, reviewedAt), cancellation),
            "internship" => await _context.InternshipApplications
                .Where(row => row.Id == id && row.Status == target.Status && row.Internship.Company.OwnerUserId == user)
                .ExecuteUpdateAsync(update => update.SetProperty(row => row.Status, input.Status)
                    .SetProperty(row => row.ReviewedByUserId, user).SetProperty(row => row.ReviewedAt, reviewedAt), cancellation),
            _ => 0
        };
        if (updated != 1) return Conflict();
        var state = input.Status switch
        {
            "Hired" => "تم التعيين", "Started" => "بدأ التدريب",
            "Accepted" => "مقبول", "Rejected" => "مرفوض",
            "Shortlist" => "ضمن القائمة القصيرة", _ => "قيد المراجعة"
        };
        notifications.Add(target.UserId, "تحديث حالة الطلب", $"طلبك على «{target.Title}» {state}.", SaeiNotifications.MyApplicationsLink);
        await _context.SaveChangesAsync(cancellation);
        await transaction.CommitAsync(cancellation);
        return NoContent();
    }

    public sealed record ApplicationReview(string Status);


    [HttpGet]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Index()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId)) return Forbid();

        var companies = _context.Companies.AsNoTracking().Where(company => company.OwnerUserId == userId);
        var companyIds = companies.Select(company => company.Id);

        var jobs = await _context.Jobs.AsNoTracking().Where(job => companyIds.Contains(job.CompanyId))
            .OrderBy(job => job.Id).Select(job => new { job.Title, job.Status }).ToListAsync();
        var internships = await _context.Internships.AsNoTracking().Where(internship => companyIds.Contains(internship.CompanyId))
            .OrderBy(internship => internship.Id).Select(internship => new { internship.Title, internship.Status }).ToListAsync();
        var courses = await _context.Courses.AsNoTracking().Where(course => course.CompanyId.HasValue && companyIds.Contains(course.CompanyId.Value))
            .OrderBy(course => course.Id).Select(course => new { course.Title, course.Status }).ToListAsync();
        var events = await _context.Events.AsNoTracking().Where(item => item.CompanyId.HasValue && companyIds.Contains(item.CompanyId.Value))
            .OrderBy(item => item.Id).Select(item => new { item.Title, item.Status }).ToListAsync();

        var jobApplications = await _context.JobApplications.AsNoTracking()
            .Where(application => companyIds.Contains(application.Job.CompanyId))
            .OrderByDescending(application => application.AppliedAt)
            .Select(application => new { postId = application.JobId, applicationId = application.Id, recipientId = application.UserId, application.Email, application.FullName,
                avatar = _context.UserClaims.Where(c => c.UserId == application.UserId && c.ClaimType == MemberProfileController.AvatarClaim)
                    .OrderByDescending(c => c.Id).Select(c => c.ClaimValue).FirstOrDefault(), Title = application.Job.Title, application.Status, application.ReviewedAt, application.AppliedAt, application.ResumeUrl,
                application.Phone, application.Location, application.ExperienceYears, application.CoverLetter, application.PortfolioUrl,
                application.InterviewAt, application.InterviewProvider, application.InterviewUrl, application.ProposedInterviewAt,
                completeness = ApplicationCompleteness.Job(application.FullName, application.Email, application.Phone, application.Location,
                    application.ExperienceYears, application.CoverLetter, application.PortfolioUrl, application.ResumeUrl) }).ToListAsync();
        var internshipApplications = await _context.InternshipApplications.AsNoTracking()
            .Where(application => companyIds.Contains(application.Internship.CompanyId))
            .OrderByDescending(application => application.AppliedAt)
            .Select(application => new { postId = application.InternshipId, applicationId = application.Id, recipientId = application.UserId, application.Email, application.FullName,
                avatar = _context.UserClaims.Where(c => c.UserId == application.UserId && c.ClaimType == MemberProfileController.AvatarClaim)
                    .OrderByDescending(c => c.Id).Select(c => c.ClaimValue).FirstOrDefault(), Title = application.Internship.Title, application.Status, application.ReviewedAt, application.AppliedAt, application.ResumeUrl, application.Experience,
                application.CoverLetter,
                application.InterviewAt, application.InterviewProvider, application.InterviewUrl, application.ProposedInterviewAt,
                completeness = ApplicationCompleteness.Internship(application.FullName, application.Email, application.Experience,
                    application.CoverLetter, application.ResumeUrl) }).ToListAsync();

        return Json(new
        {
            companies = await companies.Select(company => company.Name).ToListAsync(),
            jobs,
            internships,
            courses,
            events,
            jobApplications,
            internshipApplications
        });
    }
}
