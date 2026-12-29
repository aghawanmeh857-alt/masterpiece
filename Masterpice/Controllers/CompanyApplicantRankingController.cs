using System.Security.Claims;
using Masterpice.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Masterpice.Controllers;

// A company compares the applicants of one of its own jobs or training posts.
[Authorize(Policy = "SaeiCompany")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class CompanyApplicantRankingController(ApplicationDbContext db, ProjectApplicantRanking ranking,
    ILogger<CompanyApplicantRankingController> logger) : ApplicantRankingBase(ranking, logger)
{
    [HttpPost("CompanyData/Rank")]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(2048)]
    public async Task<IActionResult> Rank(string kind, int id, [FromBody] RankingInput? input, CancellationToken cancellation)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId == null) return Forbid();

        if (kind == "job")
        {
            var job = await db.Jobs.AsNoTracking().Where(row => row.Id == id && row.Company.OwnerUserId == userId)
                .Select(row => new ProjectApplicantRanking.ProjectBrief(
                    row.Id, row.Title, row.Description, row.Requirements, row.Skills, row.PublisherDetails))
                .SingleOrDefaultAsync(cancellation);
            if (job == null) return NotFound();
            var applicants = await db.JobApplications.AsNoTracking().Where(row => row.JobId == id).OrderBy(row => row.Id)
                .Select(row => new ProjectApplicantRanking.Resume(row.Id, row.FullName, row.ResumeUrl,
                    ApplicationCompleteness.Job(row.FullName, row.Email, row.Phone, row.Location, row.ExperienceYears,
                        row.CoverLetter, row.PortfolioUrl, row.ResumeUrl)))
                .ToListAsync(cancellation);
            return await RankAsync(job, applicants, input, "الوظيفة", cancellation);
        }
        if (kind == "internship")
        {
            var training = await db.Internships.AsNoTracking().Where(row => row.Id == id && row.Company.OwnerUserId == userId)
                .Select(row => new ProjectApplicantRanking.ProjectBrief(
                    row.Id, row.Title, row.Description, row.Requirements, row.Skills, row.PublisherDetails))
                .SingleOrDefaultAsync(cancellation);
            if (training == null) return NotFound();
            var applicants = await db.InternshipApplications.AsNoTracking().Where(row => row.InternshipId == id).OrderBy(row => row.Id)
                .Select(row => new ProjectApplicantRanking.Resume(row.Id, row.FullName, row.ResumeUrl,
                    ApplicationCompleteness.Internship(row.FullName, row.Email, row.Experience, row.CoverLetter, row.ResumeUrl)))
                .ToListAsync(cancellation);
            return await RankAsync(training, applicants, input, "التدريب", cancellation);
        }
        return NotFound();
    }
}
