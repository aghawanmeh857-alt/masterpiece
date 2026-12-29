using Masterpice.Data;
using Microsoft.EntityFrameworkCore;

namespace Masterpice;

// Tells the people a removal concerns: whoever applied or registered, and the publisher when the administration removes it.
public sealed class RemovalNotices(ApplicationDbContext db, SaeiNotifications notifications)
{
    public const string ApplicantTitle = "تم حذف فرصة قدّمت عليها";
    public const string LearnerTitle = "تم حذف محتوى مسجّل فيه";
    public const string PublisherTitle = "تم حذف منشور من حسابك";
    private const string DashboardLink = "saei/Account/Dashboard/dashboard.html";

    // Called inside the removal transaction, before the applications are gone. A null owner means the administration.
    public async Task AddAsync(string kind, int id, string? owner, CancellationToken cancellation)
    {
        switch (kind)
        {
            case "jobs":
                await JobsAsync(db.Jobs.Where(row => row.Id == id), owner == null, owner == null, cancellation);
                break;
            case "internships":
                await InternshipsAsync(db.Internships.Where(row => row.Id == id), owner == null, owner == null, cancellation);
                break;
            case "projects":
                var project = await db.Projects.Where(row => row.Id == id)
                    .Select(row => new { row.Title, row.OwnerUserId }).SingleAsync(cancellation);
                Applicants("مشروع", project.Title, owner == null ? null : "صاحب المشروع", await db.ProjectApplications
                    .Where(row => row.ProjectId == id && row.Status != "Rejected").Select(row => row.UserId).ToListAsync(cancellation));
                if (owner == null) Publisher(project.OwnerUserId, "مشروع", project.Title, "saei/Account/Profile/profile.html");
                break;
            case "courses":
                var course = await db.Courses.Where(row => row.Id == id).Select(row => row.Title).SingleAsync(cancellation);
                Learners("دورة", course, await db.CourseEnrollments.Where(row => row.CourseId == id && row.Status != "Cancelled")
                    .Select(row => row.UserId).ToListAsync(cancellation));
                break;
            case "events":
                var title = await db.Events.Where(row => row.Id == id).Select(row => row.Title).SingleAsync(cancellation);
                Learners("فعالية", title, await db.EventRegistrations.Where(row => row.EventId == id && row.Status != "Cancelled")
                    .Select(row => row.UserId).ToListAsync(cancellation));
                break;
            case "companies":
                await JobsAsync(db.Jobs.Where(row => row.CompanyId == id), byAdmin: true, tellPublisher: false, cancellation);
                await InternshipsAsync(db.Internships.Where(row => row.CompanyId == id), byAdmin: true, tellPublisher: false, cancellation);
                var company = await db.Companies.Where(row => row.Id == id)
                    .Select(row => new { row.Name, row.OwnerUserId }).SingleAsync(cancellation);
                notifications.Add(company.OwnerUserId, PublisherTitle,
                    $"تم حذف شركة «{Short(company.Name)}» مع وظائفها وتدريباتها من قبل إدارة سعي.", "saei/company/dashboard.html");
                break;
        }
        await db.SaveChangesAsync(cancellation);
    }

    private async Task JobsAsync(IQueryable<Models.Job> posts, bool byAdmin, bool tellPublisher,
        CancellationToken cancellation)
    {
        foreach (var post in await posts.Select(row => new { row.Title, Owner = row.Company.OwnerUserId,
                     People = row.Applications.Where(item => item.Status != "Rejected").Select(item => item.UserId).ToList() }).ToListAsync(cancellation))
        {
            Applicants("وظيفة", post.Title, byAdmin ? null : "الشركة", post.People);
            if (tellPublisher) Publisher(post.Owner, "وظيفة", post.Title, "saei/company/dashboard.html#jobs");
        }
    }

    private async Task InternshipsAsync(IQueryable<Models.Internship> posts, bool byAdmin, bool tellPublisher,
        CancellationToken cancellation)
    {
        foreach (var post in await posts.Select(row => new { row.Title, Owner = row.Company.OwnerUserId,
                     People = row.Applications.Where(item => item.Status != "Rejected").Select(item => item.UserId).ToList() }).ToListAsync(cancellation))
        {
            Applicants("تدريب", post.Title, byAdmin ? null : "الشركة", post.People);
            if (tellPublisher) Publisher(post.Owner, "تدريب", post.Title, "saei/company/dashboard.html#internships");
        }
    }

    private void Applicants(string noun, string? title, string? by, List<string> people)
    {
        foreach (var person in people)
            notifications.Add(person, ApplicantTitle,
                $"تم حذف {noun} «{Short(title)}» من قبل {by ?? "إدارة سعي"}، وانتهى طلبك.", SaeiNotifications.MyApplicationsLink);
    }

    private void Learners(string noun, string? title, List<string> people)
    {
        foreach (var person in people)
            notifications.Add(person, LearnerTitle, $"تم حذف {noun} «{Short(title)}» من قبل إدارة سعي، وانتهى تسجيلك.", DashboardLink);
    }

    private void Publisher(string? owner, string noun, string? title, string link) =>
        notifications.Add(owner, PublisherTitle, $"تم حذف {noun} «{Short(title)}» من حسابك من قبل إدارة سعي.", link);

    private static string Short(string? title) => title is { Length: > 150 } ? title[..150] + "…" : title ?? "";
}
