namespace Masterpice.Models;

public sealed record AdminRecordRow(int Id, string? Title, string? Owner, string? Category,
    DateTime? Date = null, string? Status = null)
{
    public static AdminRecordRow From(object record)
    {
        return record switch
        {
            Company row => new(row.Id, row.Name, row.Email, row.Address),
            Project row => new(row.Id, row.Title, row.OwnerUserId, row.Category, row.CreatedAt, row.Status),
            ProjectApplication row => new(row.Id, row.FullName, row.UserId, Reference("مشروع", row.ProjectId), row.AppliedAt, row.Status),
            Job row => new(row.Id, row.Title, Reference("شركة", row.CompanyId), row.Category, row.CreatedAt, row.Status),
            JobApplication row => new(row.Id, row.FullName, row.UserId, Reference("وظيفة", row.JobId), row.AppliedAt, row.Status),
            Internship row => new(row.Id, row.Title, Reference("شركة", row.CompanyId), row.Category, row.CreatedAt, row.Status),
            InternshipApplication row => new(row.Id, row.FullName, row.UserId, Reference("تدريب", row.InternshipId), row.AppliedAt, row.Status),
            Course row => new(row.Id, row.Title, row.InstructorName, row.Category, row.CreatedAt, row.Status),
            CourseLesson row => new(row.Id, row.Title, null, Reference("دورة", row.CourseId)),
            CourseEnrollment row => new(row.Id, Reference("تسجيل", row.Id), row.UserId, Reference("دورة", row.CourseId), row.EnrolledAt, row.Status),
            LessonProgress row => new(row.Id, Reference("درس", row.LessonId), null, Reference("تسجيل", row.EnrollmentId), row.UpdatedAt,
                row.IsCompleted == true ? "Completed" : "InProgress"),
            Event row => new(row.Id, row.Title, Reference("شركة", row.CompanyId), row.Category, row.StartsAt, row.Status),
            EventRegistration row => new(row.Id, Reference("تسجيل", row.Id), row.UserId, Reference("فعالية", row.EventId), row.RegisteredAt, row.Status),
            CartItem row => new(row.Id, Reference("عنصر سلة", row.Id), row.User?.Email ?? row.UserId,
                ItemReference(row.CourseId, row.EventId, row.InternshipId), row.AddedAt),
            Order row => new(row.Id, Reference("طلب", row.Id), row.UserId, row.TotalAmount?.ToString("0.##"), row.CreatedAt, row.Status),
            OrderItem row => new(row.Id, row.Title, Reference("طلب", row.OrderId), ItemReference(row.CourseId, row.EventId, row.InternshipId)),
            Payment row => new(row.Id, Reference("دفعة", row.Id), Reference("طلب", row.OrderId), row.PaymentMethod, row.PaidAt, row.Status),
            UserDocument row => new(row.Id, row.FileName, row.UserId, row.DocumentType, row.UploadedAt),
            UserActivity row => new(row.Id, row.Title, row.UserId, row.ActivityType, row.CreatedAt, row.NewStatus),
            UserFollow row => new(row.Id, Reference("متابعة", row.Id), row.FollowerUserId, row.FollowedUserId, row.CreatedAt),
            FavoriteItem row => new(row.Id, Reference("مفضّلة", row.Id), row.UserId,
                ItemReference(row.CourseId, row.EventId, row.InternshipId) ?? Reference("مشروع", row.ProjectId) ?? Reference("وظيفة", row.JobId), row.AddedAt),
            Chat row => new(row.Id, Reference("محادثة", row.Id), row.FirstUserId, row.SecondUserId, row.CreatedAt),
            ChatMessage row => new(row.Id, string.IsNullOrWhiteSpace(row.MessageContent) ? Reference("رسالة", row.Id) : row.MessageContent,
                row.SenderUserId, Reference("محادثة", row.ChatId), row.SentAt, row.CallStatus),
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
        "paid" => "مدفوع",
        "failed" => "فشل",
        _ => Status ?? ""
    };

    public string StatusClass => Status?.Trim().ToLowerInvariant() switch
    {
        "published" or "open" or "active" or "approved" or "accepted" or "paid" or "completed" => "published",
        "pending" or "inprogress" => "pending",
        _ => "archived"
    };

    private static string? Reference(string label, int? id) => id.HasValue ? $"{label} #{id}" : null;

    private static string? ItemReference(int? courseId, int? eventId, int? internshipId) =>
        Reference("دورة", courseId) ?? Reference("فعالية", eventId) ?? Reference("تدريب", internshipId);
}
