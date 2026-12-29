using Masterpice.Data;
using Microsoft.EntityFrameworkCore;

namespace Masterpice;

// Adds interview reminders when an account checks its notifications, which an open page does every 35 seconds.
public sealed class InterviewReminders(ApplicationDbContext db, SaeiNotifications notifications)
{
    public const string HourTitle = "تذكير: عندك مقابلة خلال ساعة";
    public const string SoonTitle = "مقابلتك بتبدأ خلال دقائق";

    private sealed record Meeting(DateTimeOffset At, string Message, string Link);

    public async Task AddDueAsync(string user, CancellationToken cancellation)
    {
        if ((await MissingAsync(user, cancellation)).Count == 0) return;
        // Checked again under a lock, so two open pages do not add the same reminder twice.
        await using var transaction = await db.Database.BeginTransactionAsync(cancellation);
        if (!await MemberChats.LockAsync(db, "SaeiReminders:" + user, cancellation)) return;
        foreach (var (title, meeting) in await MissingAsync(user, cancellation))
            notifications.Add(user, title, meeting.Message, meeting.Link, meeting.At);
        await db.SaveChangesAsync(cancellation);
        await transaction.CommitAsync(cancellation);
    }

    private async Task<List<(string Title, Meeting Meeting)>> MissingAsync(string user, CancellationToken cancellation)
    {
        var now = DateTimeOffset.UtcNow;
        var due = (await DueAsync(user, now, cancellation))
            .Select(row => (Title: row.At - now <= TimeSpan.FromMinutes(10) ? SoonTitle : HourTitle, Meeting: row)).ToList();
        if (due.Count == 0) return due;
        var sent = await db.UserNotifications.AsNoTracking()
            .Where(row => row.UserId == user && row.MeetingAt > now && (row.Title == HourTitle || row.Title == SoonTitle))
            .Select(row => new { row.Title, row.Message, row.MeetingAt }).ToListAsync(cancellation);
        return due.Where(row => !sent.Any(old => old.Title == row.Title && old.MeetingAt == row.Meeting.At &&
            old.Message == row.Meeting.Message)).ToList();
    }

    private async Task<List<Meeting>> DueAsync(string user, DateTimeOffset now, CancellationToken cancellation)
    {
        var end = now.AddHours(1);
        var rows = await db.JobApplications.AsNoTracking()
            .Where(x => x.InterviewAt > now && x.InterviewAt <= end && x.Status != "Rejected" && x.Status != "Hired" &&
                (x.UserId == user || x.Job.Company.OwnerUserId == user))
            .Select(x => new { x.UserId, Owner = x.Job.Company.OwnerUserId, x.FullName, x.Job.Title, At = x.InterviewAt!.Value, Kind = "وظيفة", Company = true })
            .ToListAsync(cancellation);
        rows.AddRange(await db.InternshipApplications.AsNoTracking()
            .Where(x => x.InterviewAt > now && x.InterviewAt <= end && x.Status != "Rejected" && x.Status != "Started" &&
                (x.UserId == user || x.Internship.Company.OwnerUserId == user))
            .Select(x => new { x.UserId, Owner = x.Internship.Company.OwnerUserId, x.FullName, x.Internship.Title, At = x.InterviewAt!.Value, Kind = "تدريب", Company = true })
            .ToListAsync(cancellation));
        rows.AddRange(await db.ProjectApplications.AsNoTracking()
            .Where(x => x.InterviewAt > now && x.InterviewAt <= end && x.Status != "Rejected" &&
                (x.UserId == user || x.Project.OwnerUserId == user))
            .Select(x => new { x.UserId, Owner = x.Project.OwnerUserId!, x.FullName, x.Project.Title, At = x.InterviewAt!.Value, Kind = "مشروع", Company = false })
            .ToListAsync(cancellation));
        return rows.Select(row => row.UserId == user
            ? new Meeting(row.At, Cut($"مقابلتك ل{row.Kind} «{row.Title}»."), SaeiNotifications.MemberChatLink(row.Owner))
            : new Meeting(row.At, Cut($"مقابلتك مع {row.FullName ?? "متقدّم"} ل{row.Kind} «{row.Title}»."),
                row.Company ? SaeiNotifications.CompanyChatLink(row.UserId) : SaeiNotifications.MemberChatLink(row.UserId))).ToList();
    }

    private static string Cut(string text) => text.Length > 300 ? text[..300] : text;
}
