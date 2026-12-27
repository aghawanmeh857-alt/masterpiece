using System.Security.Claims;
using Masterpice.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Masterpice.Controllers;

public sealed class PublishingMediaController(PublishedCovers covers, ApplicationDbContext db) : Controller
{
    [AllowAnonymous]
    [HttpGet("media/covers/{name}")]
    [HttpHead("media/covers/{name}")]
    public IActionResult Cover(string name)
    {
        var image = covers.Locate(name);
        if (image == null) return NotFound();
        Response.Headers.XContentTypeOptions = "nosniff";
        Response.Headers.CacheControl = "public, max-age=86400, immutable";
        return PhysicalFile(image.Value.Path, image.Value.Type);
    }

    [AllowAnonymous]
    [HttpGet("media/documents/{name}")]
    [HttpHead("media/documents/{name}")]
    public async Task<IActionResult> Document(string name, CancellationToken cancellation)
    {
        var document = covers.Locate(name, pdf: true);
        if (document == null) return NotFound();

        var url = $"{Request.PathBase}/media/documents/{name}";
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var admin = User.IsInRole("Admin");
        var canDownload = await db.Projects.AnyAsync(project => project.DetailsPdfUrl == url &&
            (project.Status == "Published" || admin || (userId != null && project.OwnerUserId == userId)), cancellation)
            || await db.Jobs.AnyAsync(job => job.DetailsPdfUrl == url &&
                (job.Status == "Published" || admin || (userId != null && job.Company.OwnerUserId == userId)), cancellation)
            || await db.Internships.AnyAsync(training => training.DetailsPdfUrl == url &&
                (training.Status == "Published" || admin || (userId != null && training.Company.OwnerUserId == userId)), cancellation);
        if (!canDownload) return NotFound();

        Response.Headers.XContentTypeOptions = "nosniff";
        Response.Headers.CacheControl = "private, no-store";
        return PhysicalFile(document.Value.Path, document.Value.Type, "details.pdf");
    }
}
