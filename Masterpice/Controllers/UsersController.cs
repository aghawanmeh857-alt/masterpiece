using System.Security.Claims;
using Masterpice.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Masterpice.Controllers;

/// <summary>One place for member accounts: profile, activity, follows and safe removal.</summary>
[Authorize(Roles = "Admin")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class UsersController(ApplicationDbContext db, UserRemoval removal, ILogger<UsersController> logger) : Controller
{
    private const int Recent = 20;
    private string? AdminId => User.FindFirstValue(ClaimTypes.NameIdentifier);

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellation) =>
        View(await Accounts().OrderBy(row => row.Removed).ThenBy(row => row.Name ?? row.Email).ToListAsync(cancellation));

    [HttpGet]
    public async Task<IActionResult> Details(string? id, CancellationToken cancellation)
    {
        var account = id == null ? null : await Accounts().SingleOrDefaultAsync(row => row.Id == id, cancellation);
        if (account == null) return NotFound();

        var names = Accounts();
        return View(new UserDetails(account,
            await db.MemberProfiles.AsNoTracking().Where(row => row.UserId == id)
                .Select(row => new UserProfileRow(row.Profession, row.Location, row.Bio, row.Skills, row.PortfolioUrl, row.Experience, row.Availability))
                .SingleOrDefaultAsync(cancellation),
            await db.Companies.Where(row => row.OwnerUserId == id).Select(row => new UserLink("Companies", row.Id, row.Name, null, null)).ToListAsync(cancellation),
            await db.Projects.Where(row => row.OwnerUserId == id).OrderByDescending(row => row.Id)
                .Select(row => new UserLink("Projects", row.Id, row.Title, row.Status, row.CreatedAt)).ToListAsync(cancellation),
            await Applications(id!, cancellation),
            await Registrations(id!, cancellation),
            await db.Orders.Where(row => row.UserId == id).OrderByDescending(row => row.Id)
                .Select(row => new UserOrder(row.Id, row.TotalAmount, row.Status, row.CreatedAt, row.Items.Count)).ToListAsync(cancellation),
            await db.UserDocuments.Where(row => row.UserId == id).OrderByDescending(row => row.Id)
                .Select(row => new UserLink("UserDocuments", row.Id, row.FileName, null, row.UploadedAt)).ToListAsync(cancellation),
            await db.UserActivities.Where(row => row.UserId == id).OrderByDescending(row => row.CreatedAt).ThenByDescending(row => row.Id).Take(Recent)
                .Select(row => new UserLink("UserActivities", row.Id, row.Title ?? row.ActivityType, row.NewStatus, row.CreatedAt)).ToListAsync(cancellation),
            await db.UserActivities.CountAsync(row => row.UserId == id, cancellation),
            await db.UserFollows.Where(row => row.FollowerUserId == id)
                .Join(names, row => row.FollowedUserId, person => person.Id, (_, person) => person).ToListAsync(cancellation),
            await db.UserFollows.Where(row => row.FollowedUserId == id)
                .Join(names, row => row.FollowerUserId, person => person.Id, (_, person) => person).ToListAsync(cancellation),
            await db.Favorites.CountAsync(row => row.UserId == id, cancellation),
            await removal.Blocker(id!, AdminId, cancellation)));
    }

    [HttpGet]
    public async Task<IActionResult> Delete(string? id, CancellationToken cancellation)
    {
        var account = id == null ? null : await Accounts().SingleOrDefaultAsync(row => row.Id == id, cancellation);
        if (account == null) return NotFound();
        ViewData["Blocker"] = await removal.Blocker(id!, AdminId, cancellation);
        ViewData["Removal"] = await removal.Preview(id!, cancellation);
        return View("Delete", account);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed([FromRoute] string? id, [FromForm] string? stamp, [FromForm] bool confirmRemoval,
        CancellationToken cancellation)
    {
        if (id == null) return NotFound();
        if (!confirmRemoval || string.IsNullOrWhiteSpace(stamp))
        {
            ModelState.AddModelError("", "يرجى تأكيد الحذف النهائي.");
            return await Delete(id, cancellation);
        }
        try
        {
            if (await removal.Execute(id, AdminId, stamp, cancellation))
            {
                TempData["RemovalNotice"] = "تم حذف بيانات المستخدم مع حفظ السجلات المالية والمحادثات وبيانات الآخرين.";
                return RedirectToAction(nameof(Index), new { theme = Request.Query["theme"].ToString() });
            }
            ModelState.AddModelError("", "تغيّرت البيانات. راجع الأعداد قبل التأكيد مجددًا.");
        }
        catch (Exception error) when (error is DbUpdateException or Microsoft.Data.SqlClient.SqlException or InvalidOperationException)
        {
            logger.LogError(error, "Account removal failed");
            ModelState.AddModelError("", "تعذّر إتمام الحذف. لم يتم حفظ أي تغيير.");
        }
        return await Delete(id, cancellation);
    }

    private async Task<List<UserLink>> Applications(string id, CancellationToken cancellation)
    {
        var rows = await db.ProjectApplications.Where(row => row.UserId == id)
            .Select(row => new UserLink("ProjectApplications", row.Id, row.Project.Title, row.Status, row.AppliedAt)).ToListAsync(cancellation);
        rows.AddRange(await db.JobApplications.Where(row => row.UserId == id)
            .Select(row => new UserLink("JobApplications", row.Id, row.Job.Title, row.Status, row.AppliedAt)).ToListAsync(cancellation));
        rows.AddRange(await db.InternshipApplications.Where(row => row.UserId == id)
            .Select(row => new UserLink("InternshipApplications", row.Id, row.Internship.Title, row.Status, row.AppliedAt)).ToListAsync(cancellation));
        return rows.OrderByDescending(row => row.Date).ToList();
    }

    private async Task<List<UserLink>> Registrations(string id, CancellationToken cancellation)
    {
        var rows = await db.CourseEnrollments.Where(row => row.UserId == id)
            .Select(row => new UserLink("CourseEnrollments", row.Id, row.Course.Title, row.Status, row.EnrolledAt)).ToListAsync(cancellation);
        rows.AddRange(await db.EventRegistrations.Where(row => row.UserId == id)
            .Select(row => new UserLink("EventRegistrations", row.Id, row.Event.Title, row.Status, row.RegisteredAt)).ToListAsync(cancellation));
        return rows.OrderByDescending(row => row.Date).ToList();
    }

    // Password hashes and security stamps never leave the database here.
    private IQueryable<UserRow> Accounts() => db.Users.AsNoTracking().Select(row => new UserRow
    {
        Id = row.Id,
        Name = db.UserClaims.Where(c => c.UserId == row.Id && c.ClaimType == SaeiPageAccess.DisplayNameClaim)
            .OrderBy(c => c.Id).Select(c => c.ClaimValue).FirstOrDefault(),
        Handle = db.UserClaims.Where(c => c.UserId == row.Id && c.ClaimType == MemberHandles.ClaimType)
            .OrderBy(c => c.Id).Select(c => c.ClaimValue).FirstOrDefault(),
        Email = row.Email,
        Role = db.UserRoles.Where(r => r.UserId == row.Id)
            .Join(db.Roles, r => r.RoleId, role => role.Id, (_, role) => role.Name).OrderBy(name => name).FirstOrDefault(),
        Confirmed = row.EmailConfirmed,
        Removed = row.PasswordHash == null && row.UserName!.StartsWith(UserRemoval.RemovedPrefix)
    });
}

public sealed class UserRow
{
    public string Id { get; init; } = "";
    public string? Name { get; init; }
    public string? Handle { get; init; }
    public string? Email { get; init; }
    public string? Role { get; init; }
    public bool Confirmed { get; init; }
    public bool Removed { get; init; }
    public string Label => string.IsNullOrWhiteSpace(Name) ? Email ?? "مستخدم" : Name;
    public string RoleLabel => Role switch { "Admin" => "أدمن", "Company" => "شركة", _ => "فرد" };
    public string StatusKey => Removed ? "removed" : Confirmed ? "active" : "unconfirmed";
    public string StatusLabel => Removed ? "محذوف" : Confirmed ? "مفعّل" : "بانتظار تأكيد البريد";
    public string StatusClass => Removed ? "archived" : Confirmed ? "published" : "pending";
}

public sealed record UserProfileRow(string? Profession, string? Location, string? Bio, string? Skills, string? PortfolioUrl, string? Experience, string? Availability);
public sealed record UserLink(string Controller, int Id, string? Title, string? Status, DateTime? Date);
public sealed record UserOrder(int Id, decimal? Total, string? Status, DateTime? CreatedAt, int Items);
public sealed record UserDetails(UserRow Account, UserProfileRow? Profile, IReadOnlyList<UserLink> Companies, IReadOnlyList<UserLink> Projects,
    IReadOnlyList<UserLink> Applications, IReadOnlyList<UserLink> Registrations, IReadOnlyList<UserOrder> Orders,
    IReadOnlyList<UserLink> Documents, IReadOnlyList<UserLink> Activity, int ActivityCount,
    IReadOnlyList<UserRow> Following, IReadOnlyList<UserRow> Followers, int Favorites, string? Blocker);
