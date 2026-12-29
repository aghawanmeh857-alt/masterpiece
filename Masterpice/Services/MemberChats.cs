using System.Security.Cryptography;
using System.Text;
using Masterpice.Data;
using Masterpice.Models;
using Microsoft.EntityFrameworkCore;

namespace Masterpice;

public sealed class MemberChats(ApplicationDbContext db, SaeiNotifications notifications)
{
    public const string Interview = "Interview";

    public sealed record Line(int Id, string? Text, bool Mine, DateTime? SentAt, bool Interview, string? Link);

    public static async Task<bool> LockAsync(ApplicationDbContext db, string name, CancellationToken cancellation)
    {
        // Inside the transaction that is already open; it is released with it.
        var result = await db.Database.SqlQuery<int>($"""
            DECLARE @result int;
            EXEC @result = sys.sp_getapplock @Resource = {name},
                @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 3000;
            SELECT @result AS Value;
            """).ToListAsync(cancellation);
        return result[0] >= 0;
    }

    public async Task<bool> AppliedAsync(string member, string company, CancellationToken cancellation) =>
        await db.JobApplications.AnyAsync(row => row.UserId == member && row.Job.Company.OwnerUserId == company, cancellation) ||
        await db.InternshipApplications.AnyAsync(row => row.UserId == member && row.Internship.Company.OwnerUserId == company, cancellation);

    public async Task<List<Line>> ReadAsync(string me, string peer, CancellationToken cancellation)
    {
        var messages = await db.ChatMessages.AsNoTracking()
            .Where(row => (row.Chat.FirstUserId == me && row.Chat.SecondUserId == peer)
                || (row.Chat.SecondUserId == me && row.Chat.FirstUserId == peer))
            .Where(row => (row.SenderUserId == me || row.SenderUserId == peer) && (row.MessageType == "Text" || row.MessageType == Interview))
            .OrderByDescending(row => row.Id).Take(100)
            .Select(row => new Line(row.Id, row.MessageContent, row.SenderUserId == me, row.SentAt,
                row.MessageType == Interview, row.MessageType == Interview ? row.CallRoomUrl : null)).ToListAsync(cancellation);
        messages.Reverse();
        return messages;
    }

    public sealed record Meeting(string Kind, int PostId, int ApplicationId, bool Owner, string? Title,
        DateTimeOffset? InterviewAt, string? InterviewProvider, string? InterviewUrl, DateTimeOffset? ProposedInterviewAt);

    // Open applications between two people. Owner is true when "me" decides the appointment.
    public async Task<List<Meeting>> InterviewsAsync(string me, string peer, CancellationToken cancellation)
    {
        var rows = await db.ProjectApplications.AsNoTracking().Where(x => x.Status != "Rejected" &&
                ((x.UserId == peer && x.Project.OwnerUserId == me) || (x.UserId == me && x.Project.OwnerUserId == peer)))
            .OrderByDescending(x => x.Id).Take(30)
            .Select(x => new Meeting("project", x.ProjectId, x.Id, x.UserId == peer, x.Project.Title,
                x.InterviewAt, x.InterviewProvider, x.InterviewUrl, x.ProposedInterviewAt)).ToListAsync(cancellation);
        rows.AddRange(await db.JobApplications.AsNoTracking()
            .Where(x => x.UserId == me && x.Job.Company.OwnerUserId == peer && x.Status != "Rejected" && x.Status != "Hired")
            .Select(x => new Meeting("job", x.JobId, x.Id, false, x.Job.Title,
                x.InterviewAt, x.InterviewProvider, x.InterviewUrl, x.ProposedInterviewAt)).ToListAsync(cancellation));
        rows.AddRange(await db.InternshipApplications.AsNoTracking()
            .Where(x => x.UserId == me && x.Internship.Company.OwnerUserId == peer && x.Status != "Rejected" && x.Status != "Started")
            .Select(x => new Meeting("internship", x.InternshipId, x.Id, false, x.Internship.Title,
                x.InterviewAt, x.InterviewProvider, x.InterviewUrl, x.ProposedInterviewAt)).ToListAsync(cancellation));
        return rows;
    }

    // The caller decides who may write to whom. False means the chat was busy and nothing was saved.
    public async Task<bool> SendAsync(string sender, string recipient, string text, string notice, string link, CancellationToken cancellation)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellation);
        var chat = await OpenAsync(sender, recipient, cancellation);
        if (chat == null) return false;
        db.ChatMessages.Add(new ChatMessage { Chat = chat, SenderUserId = sender, MessageContent = text,
            MessageType = "Text", SentAt = DateTime.UtcNow });
        db.UserActivities.Add(new UserActivity { UserId = sender, ActivityType = "message",
            Chat = chat, Title = "إرسال رسالة", CreatedAt = DateTime.UtcNow });
        notifications.Add(recipient, "رسالة جديدة", notice, link);
        await db.SaveChangesAsync(cancellation);
        await transaction.CommitAsync(cancellation);
        return true;
    }

    // Returns the one chat between two accounts, or null when it is busy. Call it inside a transaction.
    public async Task<Chat?> OpenAsync(string sender, string peer, CancellationToken cancellation)
    {
        var ordered = string.CompareOrdinal(sender, peer) < 0;
        var first = ordered ? sender : peer;
        var second = ordered ? peer : sender;
        var lockName = "SaeiChat:" + Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(first + "\n" + second)));
        if (!await LockAsync(db, lockName, cancellation)) return null;
        var chat = await db.Chats.Where(row => (row.FirstUserId == first && row.SecondUserId == second)
            || (row.FirstUserId == second && row.SecondUserId == first)).OrderBy(row => row.Id).FirstOrDefaultAsync(cancellation);
        if (chat == null)
        {
            chat = new Chat { FirstUserId = first, SecondUserId = second, CreatedAt = DateTime.UtcNow };
            db.Chats.Add(chat);
        }
        return chat;
    }

    // Saves the appointment, its notification and its message together, so the applicant never gets one without the others.
    public async Task<bool> SaveInterviewAsync(IInterviewed row, string sender, string recipient,
        string kind, string? title, bool first, CancellationToken cancellation)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellation);
        var chat = await OpenAsync(sender, recipient, cancellation);
        if (chat == null) return false;

        var name = (title ?? "").ReplaceLineEndings(" ").Trim();
        var place = kind switch { "job" => "وظيفة", "internship" => "تدريب", _ => "مشروع" };
        var heading = first ? "تم تحديد مقابلة" : "تم تعديل موعد المقابلة";
        // Jordan stays on UTC+3 all year. The page reads these lines and shows them in the member's language.
        var time = row.InterviewAt!.Value.ToOffset(TimeSpan.FromHours(3));
        var text = string.Join('\n', heading, $"{place}: {name}",
            FormattableString.Invariant($"الموعد: {time:yyyy-MM-dd HH:mm} بتوقيت عمّان"),
            "المنصة: " + (row.InterviewProvider == "zoom" ? "Zoom" : "غرفة سعي"));
        db.ChatMessages.Add(new ChatMessage { Chat = chat, SenderUserId = sender, MessageContent = text,
            MessageType = Interview, CallRoomUrl = row.InterviewUrl, SentAt = DateTime.UtcNow });
        notifications.Add(recipient, heading, $"موعد مقابلتك ل{place} «{name}». التفاصيل ورابط الانضمام في رسائلك.",
            SaeiNotifications.MemberChatLink(sender), row.InterviewAt);
        await db.SaveChangesAsync(cancellation);
        await transaction.CommitAsync(cancellation);
        return true;
    }
}
