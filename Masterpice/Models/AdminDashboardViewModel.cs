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
            ("الدورات", "Courses"),
            ("التسجيل في الدورات", "CourseEnrollments"), ("تقدّم الدروس", "LessonProgress")
        ]),
        ("الفعاليات", [("الفعاليات", "Events"), ("التسجيل في الفعاليات", "EventRegistrations")]),
        ("المعاملات", [("الطلبات", "Orders"), ("المدفوعات", "Payments")]),
        ("المستخدمون", [("المستخدمون", "Users")])
    ];

    // Pages reached from inside a section keep that section highlighted in the menu.
    public static string? SectionFor(string? controller) => controller switch
    {
        "CourseLessons" => "Courses",
        "OrderItems" => "Orders",
        "UserDocuments" or "UserActivities" or "UserFollows" or "Favorites" => "Users",
        _ => controller
    };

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
            "CourseLessons" => "دروس الدورات",
            "OrderItems" => "عناصر الطلبات",
            "UserDocuments" => "ملفات المستخدمين",
            "UserActivities" => "نشاط المستخدمين",
            "UserFollows" => "المتابعات",
            "Favorites" => "المفضّلة",
            "AdminCartItems" => "إدارة السلال",
            "Chats" => "المحادثات",
            "ChatMessages" => "الرسائل",
            _ => null
        };
    }
}

