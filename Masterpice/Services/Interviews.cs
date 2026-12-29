using System.ComponentModel.DataAnnotations;
using Masterpice.Data;

namespace Masterpice;

// Interview fields shared by project, job and training applications.
public interface IInterviewed
{
    string? Status { get; }
    DateTimeOffset? InterviewAt { get; set; }
    DateTimeOffset? ProposedInterviewAt { get; set; }
    [MaxLength(12)] string? InterviewProvider { get; set; }
    [MaxLength(2048)] string? InterviewUrl { get; set; }
}

public sealed record InterviewInput(string Provider, DateTimeOffset Date, string? Url);

public static class Interviews
{
    // An interview belongs to an application that is still being decided or was accepted.
    public static bool Closed(string? status) => status is "Rejected" or "Hired" or "Started";

    public static object View(IInterviewed row) =>
        new { row.InterviewAt, row.InterviewProvider, row.InterviewUrl, row.ProposedInterviewAt };

    // Returns an error for the user, or null when the appointment is on the record. Changed is false when nothing was new.
    public static string? Schedule(IInterviewed row, InterviewInput? input, PathString pathBase, string kind, out bool changed)
    {
        changed = false;
        if (input == null || input.Date <= DateTimeOffset.UtcNow) return "اختر موعدًا في المستقبل.";

        string url;
        if (input.Provider == "zoom")
        {
            if (input.Url is not { Length: <= 1500 } || !Uri.TryCreate(input.Url.Trim(), UriKind.Absolute, out var zoom) ||
                zoom.Scheme != Uri.UriSchemeHttps || zoom.UserInfo.Length > 0 || !zoom.IsDefaultPort ||
                !(zoom.Host.Equals("zoom.us", StringComparison.OrdinalIgnoreCase) ||
                  zoom.Host.EndsWith(".zoom.us", StringComparison.OrdinalIgnoreCase)))
                return "أدخل رابط HTTPS صالحًا من Zoom.";
            url = zoom.AbsoluteUri;
        }
        else if (input.Provider == "jitsi")
        {
            url = row.InterviewProvider == "jitsi" && row.InterviewUrl != null
                ? row.InterviewUrl
                : $"{pathBase}/saei/Meeting/meeting.html?room=OfoqInterview-{Guid.NewGuid():N}" + (kind == "project" ? "" : "&kind=" + kind);
        }
        else return "اختر منصة الاجتماع.";

        var date = input.Date.ToUniversalTime();
        if (row.InterviewAt == date && row.InterviewProvider == input.Provider && row.InterviewUrl == url &&
            row.ProposedInterviewAt == null) return null;

        row.InterviewAt = date;
        row.ProposedInterviewAt = null;
        row.InterviewProvider = input.Provider;
        row.InterviewUrl = url;
        changed = true;
        return null;
    }

    // The admin forms do not show the interview, so saving one must not clear it.
    public static void UpdateKeepingInterview<T>(this ApplicationDbContext db, T row) where T : class, IInterviewed
    {
        var entry = db.Update(row);
        foreach (var name in new[] { nameof(IInterviewed.InterviewAt), nameof(IInterviewed.ProposedInterviewAt),
            nameof(IInterviewed.InterviewProvider), nameof(IInterviewed.InterviewUrl) })
            entry.Property(name).IsModified = false;
    }
}
