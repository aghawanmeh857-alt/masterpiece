using System.Security.Claims;
using Masterpice.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Masterpice.Controllers;

[Authorize(Policy = "SaeiMember")]
[Route("checkout/project/{projectId:int}/applicants/rank")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class ProjectApplicantRankingController(
    ApplicationDbContext context,
    ProjectApplicantRanking ranking,
    ILogger<ProjectApplicantRankingController> logger) : ApplicantRankingBase(ranking, logger)
{
    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(2048)]
    public async Task<IActionResult> Rank(int projectId, [FromBody] RankingInput? input, CancellationToken cancellation)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId == null) return NotFound();

        var project = await context.Projects.AsNoTracking()
            .Where(row => row.Id == projectId && row.OwnerUserId == userId)
            .Select(row => new ProjectApplicantRanking.ProjectBrief(
                row.Id, row.Title, row.Description, row.Requirements, row.Skills, row.PublisherDetails))
            .SingleOrDefaultAsync(cancellation);
        if (project == null) return NotFound();

        var applicants = await context.ProjectApplications.AsNoTracking()
            .Where(row => row.ProjectId == projectId)
            .OrderBy(row => row.Id)
            .Select(row => new ProjectApplicantRanking.Resume(row.Id, row.FullName, row.ResumeUrl,
                ApplicationCompleteness.Project(row.FullName, row.Email, row.Experience, row.CoverLetter, row.PortfolioUrl, row.ResumeUrl)))
            .ToListAsync(cancellation);

        return await RankAsync(project, applicants, input, "المشروع", cancellation);
    }
}
