namespace Masterpice.Models;

public sealed record AdminDashboardViewModel(
    int UserCount, IReadOnlyList<AdminContentCount> Content,
    IReadOnlyList<AdminActivity> RecentActivity, IReadOnlyList<AdminReviewItem> ReviewItems);

public sealed record AdminContentCount(string Section, string? Status, int Count);
public sealed record AdminActivity(string? Title, DateTime? CreatedAt);
public sealed record AdminReviewItem(int Id, string Section, string? Title);

public static class AdminNavigation
{
    public static readonly (string Title, (string Label, string Controller)[] Links)[] Groups =
    [
        ("الوظائف والمشاريع",
        [
            ("طلبات تسجيل الشركات", "CompanyRequests"), ("الشركات", "Companies"), ("العمل الحر", "Projects"), ("طلبات المشاريع", "ProjectApplications"),
            ("الوظائف", "Jobs"), ("طلبات الوظائف", "JobApplications"), ("التدريب", "Internships"),
            ("طلبات التدريب", "InternshipApplications")
        ]),
        ("الدورات والفعاليات",
        [
            ("الأكاديمية", "Courses"), ("دروس الدورات", "CourseLessons"),
            ("التسجيل في الدورات", "CourseEnrollments"), ("تقدّم الدروس", "LessonProgress"),
            ("الفعاليات", "Events"), ("التسجيل في الفعاليات", "EventRegistrations")
        ]),
        ("السلة والطلبات",
        [
            ("إدارة السلال", "AdminCartItems"), ("الطلبات", "Orders"),
            ("عناصر الطلبات", "OrderItems"), ("المدفوعات", "Payments")
        ]),
        ("المستخدمون والتواصل",
        [
            ("ملفات المستخدمين", "UserDocuments"), ("نشاط المستخدمين", "UserActivities"),
            ("المتابعات", "UserFollows"), ("المفضّلة", "Favorites"), ("المحادثات", "Chats"),
            ("الرسائل", "ChatMessages")
        ])
    ];

    public static string? TitleFor(string? controller)
    {
        foreach (var group in Groups)
        {
            foreach (var link in group.Links)
            {
                if (string.Equals(link.Controller, controller, StringComparison.OrdinalIgnoreCase))
                    return link.Label;
            }
        }
        return null;
    }
}

