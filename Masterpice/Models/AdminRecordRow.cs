namespace Masterpice.Models;

public sealed record AdminRecordRow(int Id, string? Title, string? Owner, string? Category,
    DateTime? Date = null, string? Status = null)
{
    public static AdminRecordRow From(object record, AdminRecordNames names)
    {
        string? Item(int? course, int? activity, int? internship) =>
            names.Title("CourseId", course) ?? names.Title("EventId", activity) ?? names.Title("InternshipId", internship);

        return record switch
        {
            Company row => new(row.Id, row.Name, row.Email, row.Address),
            Project row => new(row.Id, row.Title, names.User(row.OwnerUserId), row.Category, row.CreatedAt, row.Status),
            ProjectApplication row => new(row.Id, row.FullName, names.User(row.UserId), names.Title("ProjectId", row.ProjectId), row.AppliedAt, row.Status),
            Job row => new(row.Id, row.Title, names.Title("CompanyId", row.CompanyId), row.Category, row.CreatedAt, row.Status),
            JobApplication row => new(row.Id, row.FullName, names.User(row.UserId), names.Title("JobId", row.JobId), row.AppliedAt, row.Status),
            Internship row => new(row.Id, row.Title, names.Title("CompanyId", row.CompanyId), row.Category, row.CreatedAt, row.Status),
            InternshipApplication row => new(row.Id, row.FullName, names.User(row.UserId), names.Title("InternshipId", row.InternshipId), row.AppliedAt, row.Status),
            Course row => new(row.Id, row.Title, row.InstructorName, row.Category, row.CreatedAt, row.Status),
            CourseLesson row => new(row.Id, row.Title, names.Title("CourseId", row.CourseId), null),
            CourseEnrollment row => new(row.Id, Reference("تسجيل", row.Id), names.User(row.UserId), names.Title("CourseId", row.CourseId), row.EnrolledAt, row.Status),
            LessonProgress row => new(row.Id, names.Title("LessonId", row.LessonId), names.Student(row.EnrollmentId), names.Title("EnrollmentId", row.EnrollmentId), row.UpdatedAt,
                row.IsCompleted == true ? "Completed" : "InProgress"),
            Event row => new(row.Id, row.Title, names.Title("CompanyId", row.CompanyId), row.Category, row.StartsAt, row.Status),
            EventRegistration row => new(row.Id, Reference("تسجيل", row.Id), names.User(row.UserId), names.Title("EventId", row.EventId), row.RegisteredAt, row.Status),
            CartItem row => new(row.Id, Reference("عنصر سلة", row.Id), names.User(row.UserId),
                Item(row.CourseId, row.EventId, row.InternshipId), row.AddedAt),
            Order row => new(row.Id, Reference("طلب", row.Id), names.User(row.UserId), row.TotalAmount?.ToString("0.##"), row.CreatedAt, row.Status),
            OrderItem row => new(row.Id, row.Title ?? Item(row.CourseId, row.EventId, row.InternshipId), names.Buyer(row.OrderId), Reference("طلب", row.OrderId)),
            Payment row => new(row.Id, Reference("دفعة", row.Id), names.Buyer(row.OrderId), $"طلب #{row.OrderId} · {row.PaymentMethod} · {row.Amount:0.00}", row.PaidAt, row.Status),
            UserDocument row => new(row.Id, row.FileName, names.User(row.UserId), row.DocumentType, row.UploadedAt),
            UserActivity row => new(row.Id, row.Title, names.User(row.UserId), row.ActivityType, row.CreatedAt, row.NewStatus),
            UserFollow row => new(row.Id, Reference("متابعة", row.Id), names.User(row.FollowerUserId), names.User(row.FollowedUserId), row.CreatedAt),
            FavoriteItem row => new(row.Id, Reference("مفضّلة", row.Id), names.User(row.UserId),
                Item(row.CourseId, row.EventId, row.InternshipId) ?? names.Title("ProjectId", row.ProjectId) ?? names.Title("JobId", row.JobId), row.AddedAt),
            Chat row => new(row.Id, Reference("محادثة", row.Id), names.User(row.FirstUserId), names.User(row.SecondUserId), row.CreatedAt),
            ChatMessage row => new(row.Id, string.IsNullOrWhiteSpace(row.MessageContent) ? Reference("رسالة", row.Id) : row.MessageContent,
                names.User(row.SenderUserId), names.Recipient(row.ChatId, row.SenderUserId), row.SentAt, row.CallStatus),
            _ => throw new ArgumentException("Unsupported administration record.", nameof(record))
        };
    }

    public string StatusLabel => Status?.Trim().ToLowerInvariant() switch
    {
        "published" => "منشور",
        "open" => "مفتوح",
        "closed" => "مغلق",
        "active" => "نشط",
        "pending" => "بانتظار المراجعة",
        "archived" => "مؤرشف",
        "draft" => "مسودة",
        "inactive" or "disabled" => "معطّل",
        "approved" or "accepted" => "مقبول",
        "rejected" => "مرفوض",
        "cancelled" or "canceled" => "ملغى",
        "completed" => "مكتمل",
        "inprogress" => "قيد التقدّم",
        "enrolled" or "registered" => "مسجّل",
        "paypalpaid" or "stripepaid" or "paid" => "مدفوع",
        "failed" => "فشل",
        _ => Status ?? ""
    };

    public string StatusClass => Status?.Trim().ToLowerInvariant() switch
    {
        "published" or "open" or "active" or "approved" or "accepted" or "paypalpaid" or "stripepaid" or "enrolled" or "registered" or "paid" or "completed" => "published",
        "pending" or "inprogress" => "pending",
        _ => "archived"
    };

    private static string? Reference(string label, int? id) => id.HasValue ? $"{label} #{id}" : null;
}