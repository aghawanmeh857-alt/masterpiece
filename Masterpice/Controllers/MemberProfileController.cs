using System.Security.Claims;
using Masterpice.Data;
using Masterpice.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Masterpice.Controllers;

[Authorize(Policy = "SaeiMember")]
[Route("member-profile")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class MemberProfileController(ApplicationDbContext db, PublishedCovers files) : Controller
{
    internal const string AvatarClaim = "saei:avatar";

    [HttpPost("avatar")]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(2_200_000)]
    public async Task<IActionResult> SaveAvatar(IFormFile? image, CancellationToken cancellation)
    {
        if (image == null || image.Length > 2_097_152) return BadRequest(new { error = "اختر صورة حجمها أقل من ٢ ميغابايت." });
        try
        {
            using var photo = await files.Write(image, Request.PathBase, cancellation);
            if (photo == null) return BadRequest();
            await using var transaction = await db.Database.BeginTransactionAsync(cancellation);
            if (!await LockProfile(cancellation)) return StatusCode(503);
            await UpdateClaim(AvatarClaim, photo.Url, cancellation);
            await db.SaveChangesAsync(cancellation);
            await transaction.CommitAsync(cancellation);
            photo.Commit();
            return Json(new { avatar = photo.Url });
        }
        catch (InvalidDataException) { return BadRequest(new { error = "اختر صورة JPG أو PNG أو WebP." }); }
    }

    private const string Resume = "PrivateResume";
    private const string Education = "PrivateEducation";
    private string MemberId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellation)
    {
        var profile = await db.MemberProfiles.AsNoTracking().SingleOrDefaultAsync(row => row.UserId == MemberId, cancellation);
        var name = await db.UserClaims.AsNoTracking()
            .Where(row => row.UserId == MemberId && row.ClaimType == SaeiPageAccess.DisplayNameClaim)
            .OrderBy(row => row.Id).Select(row => row.ClaimValue).FirstOrDefaultAsync(cancellation);

        var documents = await Documents().AsNoTracking().OrderBy(row => row.Id)
            .Select(row => new { row.DocumentType, name = row.FileName, url = row.FileUrl, size = row.FileSizeBytes,
                kind = row.FileType == "application/pdf" ? "pdf" : "image" })
            .ToListAsync(cancellation);

        return Json(new
        {
            profile = new
            {
                avatar = await db.UserClaims.Where(c => c.UserId == MemberId && c.ClaimType == AvatarClaim)
                    .Select(c => c.ClaimValue).FirstOrDefaultAsync(cancellation),
                name, role = profile?.Profession ?? "", location = profile?.Location ?? "",
                bio = profile?.Bio ?? "", skills = profile?.Skills ?? "", portfolioUrl = profile?.PortfolioUrl ?? ""
            },
            settings = new
            {
                availability = profile?.Availability ?? "متاح للعمل الحر",
                projectUpdates = profile?.ProjectUpdates ?? true, courseUpdates = profile?.CourseUpdates ?? true,
                communityUpdates = profile?.CommunityUpdates ?? false
            },
            experience = profile?.Experience ?? "",
            resume = documents.LastOrDefault(row => row.DocumentType == Resume),
            certificates = documents.Where(row => row.DocumentType == Education)
        });
    }

    [HttpPost("identity")]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(16_384)]
    public async Task<IActionResult> SaveIdentity([FromBody] ProfileInput? input, CancellationToken cancellation)
    {
        if (input == null || !ValidName(input.Name) || input.Role?.Length > 100 ||
            input.Location?.Length > 150 || input.Bio?.Length > 2000 || input.Skills?.Length > 500 ||
            input.PortfolioUrl?.Length > 500 || (!string.IsNullOrWhiteSpace(input.PortfolioUrl) &&
             (!Uri.TryCreate(input.PortfolioUrl, UriKind.Absolute, out var link) || link.Scheme is not ("http" or "https"))))
            return BadRequest(new { error = "راجع الاسم والنبذة والمعلومات المهنية ورابط الأعمال." });

        await using var transaction = await db.Database.BeginTransactionAsync(cancellation);
        if (!await LockProfile(cancellation)) return StatusCode(503);
        var profile = await LoadProfile(cancellation);
        profile.Profession = input.Role?.Trim();
        profile.Location = input.Location?.Trim();
        profile.Bio = input.Bio?.Trim();
        profile.Skills = input.Skills?.Trim();
        profile.PortfolioUrl = input.PortfolioUrl?.Trim();
        await UpdateName(input.Name!, cancellation);
        await db.SaveChangesAsync(cancellation);
        await transaction.CommitAsync(cancellation);
        return NoContent();
    }

    [HttpPost("settings")]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(4096)]
    public async Task<IActionResult> SaveSettings([FromBody] SettingsInput? input, CancellationToken cancellation)
    {
        if (input == null || !ValidName(input.Name) || input.Availability is not
            ("متاح للعمل الحر" or "أبحث عن وظيفة" or "غير متاح حاليًا"))
            return BadRequest(new { error = "راجع الاسم وحالة التفرّغ." });

        await using var transaction = await db.Database.BeginTransactionAsync(cancellation);
        if (!await LockProfile(cancellation)) return StatusCode(503);
        var profile = await LoadProfile(cancellation);
        profile.Availability = input.Availability;
        profile.ProjectUpdates = input.ProjectUpdates;
        profile.CourseUpdates = input.CourseUpdates;
        profile.CommunityUpdates = input.CommunityUpdates;
        await UpdateName(input.Name!, cancellation);
        await db.SaveChangesAsync(cancellation);
        await transaction.CommitAsync(cancellation);
        return NoContent();
    }

    [HttpPost("experience")]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(24_576)]
    public async Task<IActionResult> SaveExperience([FromBody] ExperienceInput? input, CancellationToken cancellation)
    {
        if (input?.Experience == null || input.Experience.Length > 4000) return BadRequest();
        await using var transaction = await db.Database.BeginTransactionAsync(cancellation);
        if (!await LockProfile(cancellation)) return StatusCode(503);
        var profile = await LoadProfile(cancellation);
        profile.Experience = input.Experience.Trim();
        await db.SaveChangesAsync(cancellation);
        await transaction.CommitAsync(cancellation);
        return NoContent();
    }

    [HttpPost("files/{type}")]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(5 * PublishedCovers.SizeLimit + 262_144)]
    public async Task<IActionResult> SaveFiles(string type, [FromForm] List<IFormFile> uploads, CancellationToken cancellation)
    {
        var documentType = type == "resume" ? Resume : type == "education" ? Education : null;
        if (documentType == null || uploads.Count < 1 || uploads.Count > (type == "resume" ? 1 : 5))
            return BadRequest(new { error = "اختر عددًا صحيحًا من المرفقات." });

        var prepared = new List<(PublishedCovers.CoverWrite File, UserDocument Record)>();
        try
        {
            foreach (var upload in uploads)
            {
                var pdf = type == "resume" || Path.GetExtension(upload.FileName).Equals(".pdf", StringComparison.OrdinalIgnoreCase);
                var file = await files.WriteMemberFile(upload, Request.PathBase, pdf, cancellation);
                var name = Path.GetFileName(upload.FileName.Replace('\\', '/'));
                prepared.Add((file, new UserDocument
                {
                    UserId = MemberId, DocumentType = documentType, FileUrl = file.Url, FileName = name[..Math.Min(name.Length, 180)],
                    FileType = pdf ? "application/pdf" : "image", FileSizeBytes = (int)upload.Length, UploadedAt = DateTime.UtcNow
                }));
            }

            await using var transaction = await db.Database.BeginTransactionAsync(cancellation);
            if (!await LockProfile(cancellation)) return StatusCode(503);
            var prior = await Documents().Where(row => row.DocumentType == documentType).ToListAsync(cancellation);
            db.UserDocuments.RemoveRange(prior);
            db.UserDocuments.AddRange(prepared.Select(item => item.Record));
            db.UserActivities.Add(new UserActivity { UserId = MemberId, ActivityType = "document",
                Title = type == "resume" ? "رفع السيرة الذاتية" : "رفع المرفقات التعليمية", CreatedAt = DateTime.UtcNow });
            await db.SaveChangesAsync(cancellation);
            await transaction.CommitAsync(cancellation);
            foreach (var item in prepared) item.File.Commit();
            return Json(prepared.Select(item => new
            {
                name = item.Record.FileName, url = item.File.Url, size = item.Record.FileSizeBytes,
                kind = item.Record.FileType == "application/pdf" ? "pdf" : "image"
            }));
        }
        catch (InvalidDataException error)
        {
            return BadRequest(new { error = error.Message });
        }
        finally
        {
            foreach (var item in prepared) item.File.Dispose();
        }
    }

    [HttpGet("files/{name}")]
    public async Task<IActionResult> ViewFile(string name, bool download, CancellationToken cancellation)
    {
        var url = $"{Request.PathBase}/member-profile/files/{name}";
        var record = await Documents().AsNoTracking().SingleOrDefaultAsync(row => row.FileUrl == url, cancellation);
        if (record == null) return NotFound();
        var file = files.LocateMemberFile(name);
        if (file == null) return NotFound();
        Response.Headers.XContentTypeOptions = "nosniff";
        return PhysicalFile(file.Value.Path, file.Value.Type, download ? record.FileName : null, enableRangeProcessing: true);
    }

    private IQueryable<UserDocument> Documents() => db.UserDocuments.Where(row =>
        row.UserId == MemberId && (row.DocumentType == Resume || row.DocumentType == Education));

    private async Task<MemberProfile> LoadProfile(CancellationToken cancellation)
    {
        var profile = await db.MemberProfiles.SingleOrDefaultAsync(row => row.UserId == MemberId, cancellation);
        if (profile != null) return profile;
        profile = new MemberProfile { UserId = MemberId };
        db.MemberProfiles.Add(profile);
        return profile;
    }

    private Task UpdateName(string name, CancellationToken cancellation) =>
        UpdateClaim(SaeiPageAccess.DisplayNameClaim, name, cancellation);

    private async Task UpdateClaim(string type, string name, CancellationToken cancellation)
    {
        var claim = await db.UserClaims.Where(row => row.UserId == MemberId && row.ClaimType == type)
            .OrderBy(row => row.Id).FirstOrDefaultAsync(cancellation);
        if (claim == null)
        {
            db.UserClaims.Add(new IdentityUserClaim<string>
            {
                UserId = MemberId, ClaimType = type, ClaimValue = name.Trim()
            });
        }
        else claim.ClaimValue = name.Trim();
    }

    private async Task<bool> LockProfile(CancellationToken cancellation)
    {
        var result = await db.Database.SqlQuery<int>($"""
            DECLARE @result int;
            EXEC @result = sys.sp_getapplock @Resource = {"SaeiMemberProfile:" + MemberId},
                @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 3000;
            SELECT @result AS Value;
            """).ToListAsync(cancellation);
        return result[0] >= 0;
    }

    private static bool ValidName(string? value) => value?.Trim().Length is >= 2 and <= 80;
    public sealed record ProfileInput(string? Name, string? Role, string? Location, string? Bio, string? Skills, string? PortfolioUrl);
    public sealed record SettingsInput(string? Name, string? Availability, bool ProjectUpdates, bool CourseUpdates, bool CommunityUpdates);
    public sealed record ExperienceInput(string? Experience);
}
