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

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateName([FromForm] string? companyName)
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

        company.Name = companyName;
        await _context.SaveChangesAsync(HttpContext.RequestAborted);
        return Json(new { companyName });
    }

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
            .Select(application => new { postId = application.JobId, applicationId = application.Id, application.Email, application.FullName, Title = application.Job.Title, application.Status, application.AppliedAt }).ToListAsync();
        var internshipApplications = await _context.InternshipApplications.AsNoTracking()
            .Where(application => companyIds.Contains(application.Internship.CompanyId))
            .OrderByDescending(application => application.AppliedAt)
            .Select(application => new { postId = application.InternshipId, applicationId = application.Id, application.Email, application.FullName, Title = application.Internship.Title, application.Status, application.AppliedAt }).ToListAsync();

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
