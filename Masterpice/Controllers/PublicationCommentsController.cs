using System.Security.Claims;
using Masterpice.Data;
using Masterpice.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Masterpice.Controllers;

[Route("publication-comments/{kind}/{id:int}")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class PublicationCommentsController(ApplicationDbContext context) : Controller
{
    [AllowAnonymous]
    [HttpGet]
    public async Task<IActionResult> Index(string kind, int id, CancellationToken cancellation)
    {
        if (!await IsPublished(kind, id, cancellation)) return NotFound();

        // Only members can open member accounts, so only they receive the id.
        var member = SaeiPageAccess.RoleFor(User) == SaeiPageAccess.Member && User.Identity?.IsAuthenticated == true;
        var comments = await context.PublicationComments.AsNoTracking()
            .Where(comment => comment.Kind == kind && comment.PublicationId == id)
            .OrderByDescending(comment => comment.Id).Take(50)
            .Select(comment => new { comment.Id, name = comment.AuthorName, comment.Text, comment.CreatedAt,
                userId = member ? comment.UserId : null })
            .ToListAsync(cancellation);
        return Json(comments);
    }

    [Authorize(Policy = "SaeiMember")]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(8192)]
    [HttpPost]
    public async Task<IActionResult> Create(string kind, int id, [FromBody] CommentInput? input,
        CancellationToken cancellation)
    {
        var text = input?.Text?.Trim() ?? "";
        if (text.Length is < 1 or > 1000)
            return BadRequest(new { error = "اكتب تعليقًا من 1 إلى 1000 حرف." });
        if (!await IsPublished(kind, id, cancellation)) return NotFound();

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var name = await context.UserClaims.AsNoTracking()
            .Where(row => row.UserId == userId && row.ClaimType == SaeiPageAccess.DisplayNameClaim)
            .OrderBy(row => row.Id).Select(row => row.ClaimValue).FirstOrDefaultAsync(cancellation);
        if (string.IsNullOrWhiteSpace(name))
        {
            var handle = await context.UserClaims.AsNoTracking()
                .Where(claim => claim.UserId == userId && claim.ClaimType == MemberHandles.ClaimType)
                .Select(claim => claim.ClaimValue).FirstOrDefaultAsync(cancellation);
            name = string.IsNullOrWhiteSpace(handle) ? "عضو في سعي" : "@" + handle;
        }

        var comment = new PublicationComment
        {
            Kind = kind, PublicationId = id, UserId = userId, Text = text,
            AuthorName = name.Length <= 100 ? name : name[..100], CreatedAt = DateTime.UtcNow
        };
        context.PublicationComments.Add(comment);
        await context.SaveChangesAsync(cancellation);

        return Json(new { comment.Id, name = comment.AuthorName, comment.Text, comment.CreatedAt, userId = comment.UserId });
    }

    private Task<bool> IsPublished(string kind, int id, CancellationToken cancellation) => kind switch
    {
        "projects" => context.Projects.AnyAsync(row => row.Id == id && row.Status == "Published" && row.Title != null, cancellation),
        "jobs" => context.Jobs.AnyAsync(row => row.Id == id && row.Status == "Published" && row.Title != null, cancellation),
        "internships" => context.Internships.AnyAsync(row => row.Id == id && row.Status == "Published" && row.Title != null, cancellation),
        "events" => context.Events.AnyAsync(row => row.Id == id && row.Status == "Published" && row.Title != null, cancellation),
        "courses" => context.Courses.AnyAsync(row => row.Id == id && row.Status == "Published" && row.Title != null, cancellation),
        _ => Task.FromResult(false)
    };

    public sealed record CommentInput(string? Text);
}
