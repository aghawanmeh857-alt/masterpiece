using System.Security.Claims;
using Masterpice.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Masterpice.Controllers;

[Authorize]
[Route("application-documents")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class ApplicationDocumentsController(ApplicationDbContext context, ApplicationDocuments documents) : Controller
{
    [HttpGet("{name}")]
    public async Task<IActionResult> Download(string name, CancellationToken cancellation)
    {
        var user = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var path = documents.Locate(name);
        if (user == null || path == null) return NotFound();
        var url = $"{Request.PathBase}/application-documents/{name}";
        var role = SaeiPageAccess.RoleFor(User);
        var authorized = await context.ProjectApplications.AnyAsync(row => row.ResumeUrl == url &&
            (row.UserId == user || (role == SaeiPageAccess.Member && row.Project.OwnerUserId == user)), cancellation) ||
            await context.JobApplications.AnyAsync(row => row.ResumeUrl == url &&
                (row.UserId == user || (role == SaeiPageAccess.Company && row.Job.Company.OwnerUserId == user)), cancellation) ||
            await context.InternshipApplications.AnyAsync(row => row.ResumeUrl == url &&
                (role == SaeiPageAccess.Company && row.Internship.Company.OwnerUserId == user), cancellation);
        if (!authorized) return NotFound();

        Response.Headers.XContentTypeOptions = "nosniff";
        return PhysicalFile(path, "application/octet-stream", "CV" + Path.GetExtension(path), enableRangeProcessing: true);
    }
}
