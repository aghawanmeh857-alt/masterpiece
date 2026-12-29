using Masterpice.Data;
using Masterpice.Models;
using Microsoft.EntityFrameworkCore;

namespace Masterpice;

public sealed class SaeiNotifications(ApplicationDbContext db)
{
    public void Add(string? recipient, string title, string message, string link, DateTimeOffset? meetingAt = null)
    {
        if (string.IsNullOrWhiteSpace(recipient)) return;
        db.UserNotifications.Add(new UserNotification
        {
            UserId = recipient,
            Title = title,
            Message = message.Length > 300 ? message[..300] : message,
            Link = link,
            CreatedAt = DateTimeOffset.UtcNow,
            MeetingAt = meetingAt
        });
    }

    public const string ProjectApplicantTitle = "متقدّم جديد على مشروعك";
    public const string ProjectStatusTitle = "تحديث حالة طلب المشروع";
    public const string CourseReminderTitle = "تذكير بمتابعة التعلّم";
    public const string CommunityTitle = "جديد المجتمع";

    public async Task RefreshPreferencesAsync(string userId, MemberProfile? profile, CancellationToken cancellation)
    {
        if (profile is { CourseUpdates: false, CommunityUpdates: false }) return;

        var now = DateTimeOffset.UtcNow;
        var recent = now.AddDays(-7);
        var idle = now.UtcDateTime.AddDays(-3);
        var newsCutoff = recent.UtcDateTime;
        var sent = db.UserNotifications.Where(row => row.UserId == userId);

        await using var transaction = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, cancellation);

        if (profile?.CourseUpdates != false)
        {
            var courses = await db.CourseEnrollments.AsNoTracking()
                .Where(row => row.UserId == userId && row.Status == "Enrolled" &&
                    row.Course.Status == "Published" && row.EnrolledAt <= idle &&
                    !row.ProgressEntries.Any(progress => progress.UpdatedAt > idle) &&
                    !sent.Any(item => item.Title == CourseReminderTitle && item.CreatedAt >= recent &&
                        item.Link == "saei/Academy/Course/course.html?id=" + row.CourseId))
                .OrderBy(row => row.Id).Take(3)
                .Select(row => new { row.CourseId, row.Course.Title }).ToListAsync(cancellation);

            foreach (var course in courses)
            {
                Add(userId, CourseReminderTitle, $"يمكنك متابعة دروس دورة «{course.Title}» من حسابك.",
                    $"saei/Academy/Course/course.html?id={course.CourseId}");
            }
        }

        if (profile?.CommunityUpdates == true)
        {
            var events = db.Events.AsNoTracking()
                .Where(row => row.Status == "Published" && row.CreatedAt >= newsCutoff && row.StartsAt > now.UtcDateTime)
                .Select(row => new { row.Title, row.CreatedAt, Link = "saei/Events/Event/event.html?id=" + row.Id });
            var jobs = db.Jobs.AsNoTracking()
                .Where(row => row.Status == "Published" && row.CreatedAt >= newsCutoff && (row.Deadline == null || row.Deadline > now.UtcDateTime))
                .Select(row => new { row.Title, row.CreatedAt, Link = "saei/Jobs/Job/job.html?id=" + row.Id });
            var internships = db.Internships.AsNoTracking()
                .Where(row => row.Status == "Published" && row.CreatedAt >= newsCutoff)
                .Select(row => new { row.Title, row.CreatedAt, Link = "saei/Internships/Internship/internship.html?id=" + row.Id });

            var news = await events.Concat(jobs).Concat(internships)
                .Where(row => !sent.Any(item => item.Title == CommunityTitle && item.Link == row.Link))
                .OrderByDescending(row => row.CreatedAt).ThenBy(row => row.Link).Take(5)
                .ToListAsync(cancellation);
            foreach (var item in news)
            {
                Add(userId, CommunityTitle, $"أُضيف «{item.Title}» إلى سعي.", item.Link);
            }
        }

        await db.SaveChangesAsync(cancellation);
        await transaction.CommitAsync(cancellation);
    }

    public static string ProjectOwnerLink(int projectId) => $"saei/Freelance/Owner/owner.html?id={projectId}";
    public const string MyApplicationsLink = "saei/Account/Dashboard/dashboard.html?tab=application";
    public static string MemberChatLink(string peer) => $"saei/Account/Messages/messages.html?recipient={Uri.EscapeDataString(peer)}";
    public static string CompanyChatLink(string peer) => $"saei/company/dashboard.html?recipient={Uri.EscapeDataString(peer)}#messages";
    public const string CompanyApplicantsLink = "saei/company/dashboard.html#applicants";
    public const string CompanyDashboardLink = "saei/company/dashboard.html#companyData";
}
