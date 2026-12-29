using System.Collections.Concurrent;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;

namespace Masterpice.Controllers;

// Prepare reads the resumes ahead of time, so the comparison is ready when it is asked for.
public sealed record RankingInput(int Count, bool Prepare = false);

// The same comparison and answers for projects, jobs and training. Each controller checks who owns the post first.
public abstract class ApplicantRankingBase(ProjectApplicantRanking ranking, ILogger logger) : Controller
{
    private static readonly ConcurrentDictionary<(string Kind, int Id), bool> Preparing = new();

    // Continues after the answer, so it uses its own scope. A failure here is reported when the comparison is asked for.
    private void Prepare(ProjectApplicantRanking.ProjectBrief post, List<ProjectApplicantRanking.Resume> applicants)
    {
        var key = (GetType().Name + Request.Query["kind"], post.Id);
        if (applicants.All(row => row.Url == null) || !Preparing.TryAdd(key, true)) return;
        var services = HttpContext.RequestServices.GetRequiredService<IServiceScopeFactory>();
        var stopping = HttpContext.RequestServices.GetRequiredService<IHostApplicationLifetime>().ApplicationStopping;
        _ = Task.Run(async () =>
        {
            try
            {
                using var scope = services.CreateScope();
                await scope.ServiceProvider.GetRequiredService<ProjectApplicantRanking>().AnalyzeAsync(post, applicants, stopping);
            }
            catch (Exception error)
            {
                logger.LogInformation("Resumes were not prepared for post {PostId}: {ErrorType}.", post.Id, error.GetType().Name);
            }
            finally
            {
                Preparing.TryRemove(key, out _);
            }
        });
    }

    protected async Task<IActionResult> RankAsync(ProjectApplicantRanking.ProjectBrief post,
        List<ProjectApplicantRanking.Resume> applicants, RankingInput? input, string place, CancellationToken cancellation)
    {
        if (input is { Prepare: true })
        {
            Prepare(post, applicants);
            return Accepted();
        }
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
