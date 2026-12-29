using System.Text.Json;
using Microsoft.AspNetCore.Mvc;

namespace Masterpice.Controllers;

public sealed record RankingInput(int Count);

// The same comparison and answers for projects, jobs and training. Each controller checks who owns the post first.
public abstract class ApplicantRankingBase(ProjectApplicantRanking ranking, ILogger logger) : Controller
{
    protected async Task<IActionResult> RankAsync(ProjectApplicantRanking.ProjectBrief post,
        List<ProjectApplicantRanking.Resume> applicants, RankingInput? input, string place, CancellationToken cancellation)
    {
        if (input == null || input.Count < 1 || input.Count > applicants.Count)
            return BadRequest(new { error = $"اختر عددًا من 1 إلى {applicants.Count} حسب عدد طلبات {place}." });

        try
        {
            var result = await ranking.AnalyzeAsync(post, applicants, cancellation);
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
            logger.LogWarning(error, "Ollama was unavailable while ranking {Place} {PostId}.", place, post.Id);
            return StatusCode(StatusCodes.Status503ServiceUnavailable, new { error = "تعذّر الاتصال بمودل Ollama. تأكّد أنه شغّال وحاول مجددًا." });
        }
        catch (OperationCanceledException) when (!cancellation.IsCancellationRequested)
        {
            return StatusCode(StatusCodes.Status504GatewayTimeout, new { error = "انتهت مهلة تحليل السير. حاول مجددًا." });
        }
        catch (Exception error) when (error is JsonException or InvalidDataException or TimeoutException)
        {
            logger.LogWarning(error, "Ollama could not produce a valid ranking for {Place} {PostId}.", place, post.Id);
            return StatusCode(StatusCodes.Status502BadGateway, new { error = "تعذّر إكمال الترتيب من نتائج المودل. حاول مجددًا." });
        }
    }
}
