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
        ("الشركات", [("طلبات تسجيل الشركات", "CompanyRequests"), ("الشركات", "Companies")]),
        ("الفرص", [
            ("العمل الحر", "Projects"), ("طلبات المشاريع", "ProjectApplications"),
            ("الوظائف", "Jobs"), ("طلبات الوظائف", "JobApplications"),
            ("التدريب", "Internships"), ("طلبات التدريب", "InternshipApplications")
        ]),
        ("الأكاديمية", [
            ("الدورات", "Courses"), ("دروس الدورات", "CourseLessons"),
            ("التسجيل في الدورات", "CourseEnrollments"), ("تقدّم الدروس", "LessonProgress")
        ]),
        ("الفعاليات", [("الفعاليات", "Events"), ("التسجيل في الفعاليات", "EventRegistrations")]),
        ("المعاملات", [("الطلبات", "Orders"), ("عناصر الطلبات", "OrderItems"), ("المدفوعات", "Payments")]),
        ("المستخدمون", [
            ("ملفات المستخدمين", "UserDocuments"), ("نشاط المستخدمين", "UserActivities"),
            ("المتابعات", "UserFollows"), ("المفضّلة", "Favorites")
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
        return controller switch
        {
            "AdminCartItems" => "إدارة السلال",
            "Chats" => "المحادثات",
            "ChatMessages" => "الرسائل",
            _ => null
        };
    }
}

