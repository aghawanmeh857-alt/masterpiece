using Masterpice.Data;
using Masterpice.Models;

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

    public static string ProjectOwnerLink(int projectId) => $"saei/Freelance/Owner/owner.html?id={projectId}";
    public const string MyApplicationsLink = "saei/Account/Dashboard/dashboard.html?tab=application";
    public const string CompanyDashboardLink = "saei/company/dashboard.html#companyData";
}
