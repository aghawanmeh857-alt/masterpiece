using System.Security.Cryptography;
using System.Text;
using Masterpice.Data;
using Masterpice.Models;
using Microsoft.EntityFrameworkCore;

namespace Masterpice;

public sealed class MemberChats(ApplicationDbContext db)
{
    public const string Interview = "Interview";

    // Returns the one chat between two accounts, or null when it is busy. Call it inside a transaction.
    public async Task<Chat?> OpenAsync(string sender, string peer, CancellationToken cancellation)
    {
        var ordered = string.CompareOrdinal(sender, peer) < 0;
        var first = ordered ? sender : peer;
        var second = ordered ? peer : sender;
        var lockName = "SaeiChat:" + Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(first + "\n" + second)));
        var result = await db.Database.SqlQuery<int>($"""
            DECLARE @result int;
            EXEC @result = sys.sp_getapplock @Resource = {lockName},
                @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 3000;
            SELECT @result AS Value;
            """).ToListAsync(cancellation);
        if (result[0] < 0) return null;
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
    public async Task<bool> SaveInterviewAsync(SaeiNotifications notifications, IInterviewed row, string sender, string recipient,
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
            "المنصة: " + (row.InterviewProvider == "zoom" ? "Zoom" : "Jitsi"));
        db.ChatMessages.Add(new ChatMessage { Chat = chat, SenderUserId = sender, MessageContent = text,
            MessageType = Interview, CallRoomUrl = row.InterviewUrl, SentAt = DateTime.UtcNow });
        notifications.Add(recipient, heading, $"موعد مقابلتك ل{place} «{name}». التفاصيل ورابط الانضمام في رسائلك.",
            $"saei/Account/Messages/messages.html?recipient={Uri.EscapeDataString(sender)}", row.InterviewAt);
        await db.SaveChangesAsync(cancellation);
        await transaction.CommitAsync(cancellation);
        return true;
    }
}
