using System.Data;
using Masterpice.Controllers;
using Masterpice.Data;
using Masterpice.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Masterpice;

/// <summary>
/// Removes one member account and its own records. Orders, payments, conversations and records that other people
/// depend on stay; when any of them exist the account row stays too, locked and stripped of personal data.
/// </summary>
public sealed class UserRemoval(ApplicationDbContext db, ContentFiles files)
{
    public const string RemovedName = "مستخدم محذوف";
    public const string RemovedPrefix = "deleted-";

    private sealed record Step(string Label, Func<Task<int>> Count, Func<Task<int>> Delete);
    private sealed record Plan(RemovalPreview Preview, List<Step> Steps, IReadOnlyList<string> OwnFiles, IdentityUser Account, bool Keep);

    /// <summary>Explains why this account cannot be removed here, or null when it can.</summary>
    public async Task<string?> Blocker(string id, string? adminId, CancellationToken ct)
    {
        if (id == adminId) return "لا يمكنك حذف الحساب الذي سجّلت الدخول به.";
        if (await db.UserRoles.AnyAsync(row => row.UserId == id && db.Roles.Any(r => r.Id == row.RoleId && r.NormalizedName == "ADMIN"), ct))
            return "حسابات الإدارة لا تُحذف من هذه الصفحة.";
        if (await db.Companies.AnyAsync(row => row.OwnerUserId == id, ct))
            return "هذا الحساب يملك شركة. احذف الشركة من قسم الشركات أولًا، ثم احذف الحساب.";
        if (await db.Users.AnyAsync(row => row.Id == id && row.UserName!.StartsWith(RemovedPrefix) && row.PasswordHash == null, ct))
            return "حُذفت بيانات هذا الحساب مسبقًا.";
        // A payment that is still being confirmed would register the purchase on the removed account.
        var recent = DateTime.UtcNow.AddDays(-3);
        if (await db.Payments.AnyAsync(row => row.Order.UserId == id && row.PaymentMethod == PayPalSandbox.Method &&
                row.Status == PayPalSandbox.Pending && row.Order.CreatedAt >= recent, ct))
            return "لدى المستخدم عملية دفع قيد التأكيد. حاول بعد اكتمالها أو انتهاء مهلتها خلال 3 أيام.";
        return null;
    }

    public async Task<RemovalPreview?> Preview(string id, CancellationToken ct) => (await Prepare(id, ct))?.Preview;

    public async Task<bool> Execute(string id, string? adminId, string stamp, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        if (await Blocker(id, adminId, ct) != null) return false;
        var plan = await Prepare(id, ct);
        if (plan == null || plan.Preview.Stamp != stamp) return false;

        // Activity tied to an order or a conversation stays without pointing at the removed records.
        await db.UserActivities.Where(a => a.ProjectApplicationId != null && a.ProjectApplication!.UserId == id)
            .ExecuteUpdateAsync(set => set.SetProperty(a => a.ProjectApplicationId, (int?)null), ct);
        await db.UserActivities.Where(a => a.JobApplicationId != null && a.JobApplication!.UserId == id)
            .ExecuteUpdateAsync(set => set.SetProperty(a => a.JobApplicationId, (int?)null), ct);
        await db.UserActivities.Where(a => a.InternshipApplicationId != null && a.InternshipApplication!.UserId == id)
            .ExecuteUpdateAsync(set => set.SetProperty(a => a.InternshipApplicationId, (int?)null), ct);
        await db.UserActivities.Where(a => a.EnrollmentId != null && a.Enrollment!.UserId == id)
            .ExecuteUpdateAsync(set => set.SetProperty(a => a.EnrollmentId, (int?)null), ct);
        await db.UserActivities.Where(a => a.EventRegistrationId != null && a.EventRegistration!.UserId == id)
            .ExecuteUpdateAsync(set => set.SetProperty(a => a.EventRegistrationId, (int?)null), ct);
        foreach (var step in plan.Steps) await step.Delete();

        await db.UserClaims.Where(row => row.UserId == id).ExecuteDeleteAsync(ct);
        await db.UserLogins.Where(row => row.UserId == id).ExecuteDeleteAsync(ct);
        await db.UserTokens.Where(row => row.UserId == id).ExecuteDeleteAsync(ct);
        await db.UserRoles.Where(row => row.UserId == id).ExecuteDeleteAsync(ct);
        if (plan.Keep)
        {
            // The projects leave the catalog but keep the applications other members sent to them.
            await db.Projects.Where(row => row.OwnerUserId == id)
                .ExecuteUpdateAsync(set => set.SetProperty(row => row.Status, "Archived"), ct);
            var name = RemovedPrefix + Guid.NewGuid().ToString("N");
            var changed = await db.Users.Where(row => row.Id == id).ExecuteUpdateAsync(set => set
                .SetProperty(row => row.UserName, name).SetProperty(row => row.NormalizedUserName, name.ToUpperInvariant())
                .SetProperty(row => row.Email, (string?)null).SetProperty(row => row.NormalizedEmail, (string?)null)
                .SetProperty(row => row.PhoneNumber, (string?)null).SetProperty(row => row.PasswordHash, (string?)null)
                .SetProperty(row => row.EmailConfirmed, false).SetProperty(row => row.PhoneNumberConfirmed, false)
                .SetProperty(row => row.TwoFactorEnabled, false).SetProperty(row => row.LockoutEnabled, true)
                .SetProperty(row => row.LockoutEnd, DateTimeOffset.MaxValue)
                .SetProperty(row => row.SecurityStamp, Guid.NewGuid().ToString("N"))
                .SetProperty(row => row.ConcurrencyStamp, Guid.NewGuid().ToString()), ct);
            if (changed != 1) return false;
            db.UserClaims.Add(new IdentityUserClaim<string>
                { UserId = id, ClaimType = SaeiPageAccess.DisplayNameClaim, ClaimValue = RemovedName });
            await db.SaveChangesAsync(ct);
        }
        else if (await db.Users.Where(row => row.Id == id).ExecuteDeleteAsync(ct) != 1) return false;

        // A disconnected browser must not leave the outcome of the commit unknown.
        await tx.CommitAsync(CancellationToken.None);
        files.Delete(plan.OwnFiles);
        return true;
    }

    private async Task<Plan?> Prepare(string id, CancellationToken ct)
    {
        var account = await db.Users.AsNoTracking().SingleOrDefaultAsync(row => row.Id == id, ct);
        if (account == null) return null;

        var steps = new List<Step>();
        void Include<T>(string label, IQueryable<T> query) where T : class =>
            steps.Add(new(label, () => query.CountAsync(ct), () => query.ExecuteDeleteAsync(ct)));
        var projectApplications = db.ProjectApplications.Where(row => row.UserId == id);
        var jobApplications = db.JobApplications.Where(row => row.UserId == id);
        var internshipApplications = db.InternshipApplications.Where(row => row.UserId == id);
        var enrollments = db.CourseEnrollments.Where(row => row.UserId == id);
        var documents = db.UserDocuments.Where(row => row.UserId == id);
        var activity = db.UserActivities.Where(row => row.UserId == id);

        Include("سجل النشاط", activity.Where(row => row.OrderId == null && row.ChatId == null));
        Include("طلبات المشاريع", projectApplications);
        Include("طلبات الوظائف", jobApplications);
        Include("طلبات التدريب", internshipApplications);
        Include("تقدّم الدروس", db.LessonProgress.Where(row => enrollments.Any(e => e.Id == row.EnrollmentId)));
        Include("تسجيلات الدورات", enrollments);
        Include("تسجيلات الفعاليات", db.EventRegistrations.Where(row => row.UserId == id));
        Include("المتابعات", db.UserFollows.Where(row => row.FollowerUserId == id || row.FollowedUserId == id));
        Include("المفضلة", db.Favorites.Where(row => row.UserId == id));
        Include("عناصر السلة", db.CartItems.Where(row => row.UserId == id));
        Include("التعليقات", db.PublicationComments.Where(row => row.UserId == id));
        Include("الإشعارات", db.UserNotifications.Where(row => row.UserId == id));
        Include("المستندات", documents);
        Include("الملف الشخصي", db.MemberProfiles.Where(row => row.UserId == id));

        var counts = new List<RemovalImpact>();
        foreach (var step in steps) counts.Add(new(step.Label, await step.Count()));

        var urls = new List<string?>();
        urls.AddRange(await documents.Select(row => row.FileUrl).ToListAsync(ct));
        urls.AddRange(await projectApplications.Select(row => row.ResumeUrl).ToListAsync(ct));
        urls.AddRange(await jobApplications.Select(row => row.ResumeUrl).ToListAsync(ct));
        urls.AddRange(await internshipApplications.Select(row => row.ResumeUrl).ToListAsync(ct));
        urls.AddRange(await db.UserClaims.Where(row => row.UserId == id && row.ClaimType == MemberProfileController.AvatarClaim)
            .Select(row => row.ClaimValue).ToListAsync(ct));
        var (own, shared) = await files.Classify(urls, ct);
        counts.Add(new("الملفات الخاصة", own.Count));

        var kept = new List<RemovalImpact>
        {
            new("الطلبات المالية", await db.Orders.CountAsync(row => row.UserId == id, ct)),
            new("المدفوعات", await db.Payments.CountAsync(row => row.Order.UserId == id, ct)),
            new("المحادثات المحفوظة", await db.Chats.CountAsync(row => row.FirstUserId == id || row.SecondUserId == id, ct)),
            new("مشاريع المستخدم (تُؤرشف)", await db.Projects.CountAsync(row => row.OwnerUserId == id, ct)),
            new("طلبات الآخرين على مشاريعه", await db.ProjectApplications.CountAsync(row => row.Project.OwnerUserId == id && row.UserId != id, ct))
        };
        // Any other row that still names this account keeps the anonymous account in place.
        var linked = kept.Any(row => row.Count > 0)
            || await db.ChatMessages.AnyAsync(row => row.SenderUserId == id, ct)
            || await db.UserActivities.AnyAsync(row => (row.UserId == id && (row.OrderId != null || row.ChatId != null)) || (row.ActorUserId == id && row.UserId != id), ct)
            || await db.ProjectApplications.AnyAsync(row => row.ReviewedByUserId == id && row.UserId != id, ct)
            || await db.JobApplications.AnyAsync(row => row.ReviewedByUserId == id && row.UserId != id, ct)
            || await db.InternshipApplications.AnyAsync(row => row.ReviewedByUserId == id && row.UserId != id, ct)
            || await db.Courses.AnyAsync(row => row.AdminUserId == id, ct)
            || await db.Events.AnyAsync(row => row.AdminUserId == id, ct);
        if (shared > 0) kept.Add(new("الملفات المشتركة", shared));

        var title = await db.UserClaims.Where(row => row.UserId == id && row.ClaimType == SaeiPageAccess.DisplayNameClaim)
            .OrderBy(row => row.Id).Select(row => row.ClaimValue).FirstOrDefaultAsync(ct) ?? account.Email ?? account.UserName ?? "";
        var state = System.Text.Json.JsonSerializer.Serialize(new { id, title, counts, kept, own, linked });
        var stamp = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(state)));
        return new(new(0, linked ? "users-kept" : "users", title, counts, kept, stamp) { Key = id }, steps, own, account, linked);
    }
}
