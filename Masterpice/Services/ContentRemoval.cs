using System.Data;
using Masterpice.Data;
using Masterpice.Models;
using Microsoft.EntityFrameworkCore;

namespace Masterpice;

public sealed record RemovalImpact(string Label, int Count);
public sealed record RemovalPreview(int Id, string Kind, string Title, IReadOnlyList<RemovalImpact> Details,
    int FinancialLines, int Conversations, string Stamp);
public sealed class ContentRemoval(ApplicationDbContext db)
{
    public static string Label(string? value) => value?.ToLowerInvariant() switch
    {
        "development" => "برمجة وتطوير", "design" => "تصميم", "marketing" => "تسويق رقمي",
        "career" => "مهارات مهنية", "beginner" => "مبتدئ", "intermediate" => "متوسط", "advanced" => "متقدم",
        "pending" => "قيد المراجعة",
        "accepted" => "مقبول",
        "rejected" => "مرفوض",
        "hired" => "تم التعيين",
        "started" => "بدأ التدريب",
        "completed" => "مكتمل",
        "paid" => "مدفوع",
        "failed" => "فشل",
        "active" => "نشط",
        "cancelled" => "ملغي",
        "enrolled" => "مسجّل",
        "approved" => "تمت الموافقة",
        "shortlist" => "قائمة مختصرة",
        "published" => "منشور",
        "draft" => "مسودة",
        "archived" => "مؤرشف",
        "paused" => "متوقف",
        "closed" => "مغلق",
        _ => value ?? "—"
    };

    private sealed record Step(string Label, Func<Task<int>> Count, Func<Task<int>> Delete);
    private sealed record Plan(RemovalPreview Preview, List<Step> Steps, Func<Task> Preserve, Func<Task<int>> Remove);

    public async Task<RemovalPreview?> Preview(string kind, int id, string? owner, CancellationToken ct)
        => (await Prepare(kind, id, owner, ct))?.Preview;

    public async Task<bool> Execute(string kind, int id, string? owner, string stamp, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var plan = await Prepare(kind, id, owner, ct);
        if (plan == null || plan.Preview.Stamp != stamp) return false;
        await plan.Preserve();
        foreach (var step in plan.Steps) await step.Delete();
        if (await plan.Remove() != 1) return false;
        await tx.CommitAsync(ct);
        return true;
    }

    // A null owner is reserved for the role-protected administration controllers.
    private async Task<Plan?> Prepare(string kind, int id, string? owner, CancellationToken ct)
    {
        var steps = new List<Step>();
        void Include<T>(string label, IQueryable<T> query) where T : class =>
            steps.Add(new(label, () => query.CountAsync(ct), () => query.ExecuteDeleteAsync(ct)));
        var activity = db.UserActivities.AsQueryable();
        var financial = db.OrderItems.Where(x => false);
        var conversations = db.Chats.Where(x => false);
        Func<Task<int>> remove;
        Func<Task> preserve;
        string? title;
        switch (kind)
        {
            case "lessons" when owner == null:
            {
                var root = db.CourseLessons.Where(c => c.Id == id);
                var record = await root.AsNoTracking().SingleOrDefaultAsync(ct);
                if (record == null) return null;
                title = record.Title;
                var linked = activity.Where(a => a.LessonId == id);
                Include("سجل النشاط", linked.Where(a => a.OrderId == null && a.ChatId == null));
                Include("تقدّم الدروس", db.LessonProgress.Where(p => p.LessonId == id));
                preserve = async () => {
                    await linked.Where(a => a.OrderId != null || a.ChatId != null)
                        .ExecuteUpdateAsync(set => set.SetProperty(a => a.LessonId, (int?)null), ct);
                };
                remove = () => root.ExecuteDeleteAsync(ct);
                break;
            }
            case "courses" when owner == null:
            {
                var root = db.Courses.Where(c => c.Id == id);
                var record = await root.AsNoTracking().SingleOrDefaultAsync(ct);
                if (record == null) return null;
                title = record.Title;
                var lessons = db.CourseLessons.Where(l => l.CourseId == id);
                var enrollments = db.CourseEnrollments.Where(e => e.CourseId == id);
                var linked = activity.Where(a => a.CourseId == id || lessons.Any(l => l.Id == a.LessonId) ||
                    enrollments.Any(e => e.Id == a.EnrollmentId));
                Include("سجل النشاط", linked.Where(a => a.OrderId == null && a.ChatId == null));
                Include("تقدّم الدروس", db.LessonProgress.Where(p => lessons.Any(l => l.Id == p.LessonId) ||
                    enrollments.Any(e => e.Id == p.EnrollmentId)));
                Include("التسجيلات", enrollments);
                Include("الدروس", lessons);
                Include("المفضلة", db.Favorites.Where(f => f.CourseId == id));
                Include("عناصر السلة", db.CartItems.Where(c => c.CourseId == id));
                financial = db.OrderItems.Where(o => o.CourseId == id);
                preserve = async () => {
                    await linked.Where(a => a.OrderId != null || a.ChatId != null).ExecuteUpdateAsync(set => set
                        .SetProperty(a => a.CourseId, (int?)null).SetProperty(a => a.EnrollmentId, (int?)null)
                        .SetProperty(a => a.LessonId, (int?)null), ct);
                    await financial.ExecuteUpdateAsync(set => set.SetProperty(o => o.Title, o => o.Title ?? title ?? "Course #" + id)
                        .SetProperty(o => o.CourseId, (int?)null), ct);
                };
                remove = () => root.ExecuteDeleteAsync(ct);
                break;
            }
            case "events" when owner == null:
            {
                var root = db.Events.Where(c => c.Id == id);
                var record = await root.AsNoTracking().SingleOrDefaultAsync(ct);
                if (record == null) return null;
                title = record.Title;
                var children = db.EventRegistrations.Where(e => e.EventId == id);
                var linked = activity.Where(a => a.EventId == id || children.Any(e => e.Id == a.EventRegistrationId));
                Include("سجل النشاط", linked.Where(a => a.OrderId == null && a.ChatId == null));
                Include("التسجيلات", children);
                Include("المفضلة", db.Favorites.Where(f => f.EventId == id));
                Include("عناصر السلة", db.CartItems.Where(c => c.EventId == id));
                financial = db.OrderItems.Where(o => o.EventId == id);
                preserve = async () => {
                    await linked.Where(a => a.OrderId != null || a.ChatId != null).ExecuteUpdateAsync(set => set
                        .SetProperty(a => a.EventId, (int?)null).SetProperty(a => a.EventRegistrationId, (int?)null), ct);
                    await financial.ExecuteUpdateAsync(set => set.SetProperty(o => o.Title, o => o.Title ?? title ?? "Event #" + id)
                        .SetProperty(o => o.EventId, (int?)null), ct);
                };
                remove = () => root.ExecuteDeleteAsync(ct);
                break;
            }
            case "projects":
            {
                var root = db.Projects.Where(c => c.Id == id && (owner == null || c.OwnerUserId == owner));
                var record = await root.AsNoTracking().SingleOrDefaultAsync(ct);
                if (record == null) return null;
                title = record.Title;
                var children = db.ProjectApplications.Where(e => e.ProjectId == id);
                var linked = activity.Where(a => a.ProjectId == id || children.Any(e => e.Id == a.ProjectApplicationId));
                Include("سجل النشاط", linked.Where(a => a.OrderId == null && a.ChatId == null));
                Include("طلبات المشاريع", children);
                Include("المفضلة", db.Favorites.Where(f => f.ProjectId == id));
                conversations = db.Chats.Where(c => c.ProjectId == id);
                preserve = async () => {
                    await linked.Where(a => a.OrderId != null || a.ChatId != null).ExecuteUpdateAsync(set => set
                        .SetProperty(a => a.ProjectId, (int?)null).SetProperty(a => a.ProjectApplicationId, (int?)null), ct);
                    await conversations.ExecuteUpdateAsync(set => set.SetProperty(c => c.ProjectId, (int?)null), ct);
                };
                remove = () => root.ExecuteDeleteAsync(ct);
                break;
            }
            case "jobs":
            {
                var root = db.Jobs.Where(c => c.Id == id && (owner == null || c.Company.OwnerUserId == owner));
                var record = await root.AsNoTracking().SingleOrDefaultAsync(ct);
                if (record == null) return null;
                title = record.Title;
                var children = db.JobApplications.Where(e => e.JobId == id);
                var linked = activity.Where(a => a.JobId == id || children.Any(e => e.Id == a.JobApplicationId));
                Include("سجل النشاط", linked.Where(a => a.OrderId == null && a.ChatId == null));
                Include("طلبات الوظائف", children);
                Include("المفضلة", db.Favorites.Where(f => f.JobId == id));
                
                preserve = async () => {
                    await linked.Where(a => a.OrderId != null || a.ChatId != null).ExecuteUpdateAsync(set => set
                        .SetProperty(a => a.JobId, (int?)null).SetProperty(a => a.JobApplicationId, (int?)null), ct);
                    
                };
                remove = () => root.ExecuteDeleteAsync(ct);
                break;
            }
            case "internships":
            {
                var root = db.Internships.Where(c => c.Id == id && (owner == null || c.Company.OwnerUserId == owner));
                var record = await root.AsNoTracking().SingleOrDefaultAsync(ct);
                if (record == null) return null;
                title = record.Title;
                var children = db.InternshipApplications.Where(e => e.InternshipId == id);
                var linked = activity.Where(a => a.InternshipId == id || children.Any(e => e.Id == a.InternshipApplicationId));
                Include("سجل النشاط", linked.Where(a => a.OrderId == null && a.ChatId == null));
                Include("طلبات التدريب", children);
                Include("المفضلة", db.Favorites.Where(f => f.InternshipId == id));
                Include("عناصر السلة", db.CartItems.Where(c => c.InternshipId == id));
                financial = db.OrderItems.Where(o => o.InternshipId == id);
                preserve = async () => {
                    await linked.Where(a => a.OrderId != null || a.ChatId != null).ExecuteUpdateAsync(set => set
                        .SetProperty(a => a.InternshipId, (int?)null).SetProperty(a => a.InternshipApplicationId, (int?)null), ct);
                    await financial.ExecuteUpdateAsync(set => set.SetProperty(o => o.Title, o => o.Title ?? title ?? "Internship #" + id)
                        .SetProperty(o => o.InternshipId, (int?)null), ct);
                };
                remove = () => root.ExecuteDeleteAsync(ct);
                break;
            }
            default: return null;
        }
        Include("التعليقات", db.PublicationComments.Where(c => c.Kind == kind && c.PublicationId == id));
        var counts = new List<RemovalImpact>();
        foreach (var step in steps) counts.Add(new(step.Label, await step.Count()));
        var lines = await financial.CountAsync(ct);
        var chats = await conversations.CountAsync(ct);
        var state = System.Text.Json.JsonSerializer.Serialize(new { kind, id, title, counts, lines, chats });
        var stamp = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(state)));
        return new(new(id, kind, title ?? "", counts, lines, chats, stamp), steps, preserve, remove);
    }
}
