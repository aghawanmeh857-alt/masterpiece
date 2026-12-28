using Masterpice.Controllers;
using Masterpice.Data;
using Microsoft.EntityFrameworkCore;

namespace Masterpice;

/// <summary>Finds the uploaded files that belong only to the content being removed.</summary>
public sealed class ContentFiles(ApplicationDbContext db, PublishedCovers covers, ApplicationDocuments resumes,
    LessonVideos videos, ILogger<ContentFiles> logger)
{
    /// <param name="urls">Every reference held by the rows being removed, repeated when a file is referenced twice.</param>
    /// <returns>Paths referenced by nothing else, and the number of files other records still use.</returns>
    public async Task<(IReadOnlyList<string> Own, int Shared)> Classify(IEnumerable<string?> urls, CancellationToken ct)
    {
        var held = urls.Where(url => Locate(url) != null).GroupBy(url => url!).ToDictionary(group => group.Key, group => group.Count());
        if (held.Count == 0) return ([], 0);

        var names = held.Keys.ToList();
        var total = names.ToDictionary(name => name, _ => 0);
        foreach (var source in References())
            foreach (var url in await source.Where(url => names.Contains(url!)).ToListAsync(ct))
                if (total.ContainsKey(url!)) total[url!]++;

        var own = held.Where(row => total[row.Key] <= row.Value).Select(row => Locate(row.Key)!).Order().ToList();
        return (own, held.Count - own.Count);
    }

    /// <summary>Checks one file after its own row has been removed inside the open transaction.</summary>
    public async Task<IReadOnlyList<string>> Unreferenced(string? url, CancellationToken ct)
    {
        var path = Locate(url);
        if (path == null) return [];
        foreach (var source in References())
            if (await source.AnyAsync(other => other == url, ct)) return [];
        return [path];
    }

    /// <summary>Runs after the database commit, so a failure here never affects the saved records.</summary>
    public void Delete(IEnumerable<string> paths)
    {
        foreach (var path in paths)
        {
            try { File.Delete(path); }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException)
            {
                logger.LogWarning(error, "Removed content left the file {File} on disk", Path.GetFileName(path));
            }
        }
    }

    private IEnumerable<IQueryable<string?>> References() =>
    [
        db.Projects.Select(x => x.ImageUrl), db.Projects.Select(x => x.DetailsPdfUrl),
        db.Jobs.Select(x => x.ImageUrl), db.Jobs.Select(x => x.DetailsPdfUrl),
        db.Internships.Select(x => x.ImageUrl), db.Internships.Select(x => x.DetailsPdfUrl),
        db.Courses.Select(x => x.ImageUrl), db.Courses.Select(x => x.DetailsPdfUrl),
        db.Events.Select(x => x.ImageUrl), db.Events.Select(x => x.DetailsPdfUrl),
        db.CourseLessons.Select(x => x.VideoUrl), db.CourseLessons.Select(x => x.AttachmentUrl),
        db.Companies.Select(x => x.LogoUrl),
        db.ProjectApplications.Select(x => x.ResumeUrl), db.JobApplications.Select(x => x.ResumeUrl),
        db.InternshipApplications.Select(x => x.ResumeUrl),
        db.UserDocuments.Select(x => x.FileUrl), db.ChatMessages.Select(x => x.AttachedFileUrl),
        db.UserClaims.Where(x => x.ClaimType == MemberProfileController.AvatarClaim).Select(x => x.ClaimValue)
    ];

    // External links and bundled site images are never candidates for deletion.
    private string? Locate(string? url)
    {
        if (string.IsNullOrWhiteSpace(url) || !url.StartsWith('/')) return null;
        var split = url.LastIndexOf('/');
        var name = url[(split + 1)..];
        var folder = url[..split];
        if (folder.EndsWith("/media/covers", StringComparison.Ordinal)) return covers.Locate(name)?.Path;
        if (folder.EndsWith("/media/documents", StringComparison.Ordinal)) return covers.Locate(name, pdf: true)?.Path;
        if (folder.EndsWith("/application-documents", StringComparison.Ordinal)) return resumes.Locate(name);
        if (folder.EndsWith("/member-profile/files", StringComparison.Ordinal)) return covers.LocateMemberFile(name)?.Path;
        if (folder.EndsWith("/checkout/lesson-video", StringComparison.Ordinal)) return videos.Locate(name)?.Path;
        return null;
    }
}
