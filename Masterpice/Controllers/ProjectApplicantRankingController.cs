using System.Security.Claims;
using System.Text.Json;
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
    ILogger<ProjectApplicantRankingController> logger) : Controller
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

        if (input == null || input.Count < 1 || input.Count > applicants.Count)
            return BadRequest(new { error = $"اختر عددًا من 1 إلى {applicants.Count} حسب عدد طلبات المشروع." });

        try
        {
            var result = await ranking.AnalyzeAsync(project, applicants, cancellation);
            return Json(new
            {
                total = applicants.Count,
                analyzed = result.Results.Count,
                unevaluated = result.Unevaluated,
                applicants = result.Results.Take(input.Count)
            });
        }
        catch (HttpRequestException error)
        {
            logger.LogWarning(error, "Ollama was unavailable while ranking project {ProjectId}.", projectId);
            return StatusCode(StatusCodes.Status503ServiceUnavailable, new { error = "تعذّر الاتصال بمودل Ollama. تأكّد أنه شغّال وحاول مجددًا." });
        }
        catch (OperationCanceledException) when (!cancellation.IsCancellationRequested)
        {
            return StatusCode(StatusCodes.Status504GatewayTimeout, new { error = "انتهت مهلة تحليل السير. حاول مجددًا." });
        }
        catch (Exception error) when (error is JsonException or InvalidDataException or TimeoutException)
        {
            logger.LogWarning(error, "Ollama could not produce a valid ranking for project {ProjectId}.", projectId);
            return StatusCode(StatusCodes.Status502BadGateway, new { error = "تعذّر إكمال الترتيب من نتائج المودل. حاول مجددًا." });
        }
    }

    public sealed record RankingInput(int Count);
}
