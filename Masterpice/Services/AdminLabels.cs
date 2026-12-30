using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Metadata;

namespace Masterpice;

// Arabic labels, dates and validation messages for the management record pages.
// English comes from the shared interface translation catalog.
internal sealed class AdminLabels : IDisplayMetadataProvider, IValidationMetadataProvider
{
    private static readonly Dictionary<string, string> Labels = new()
    {
        ["Id"] = "رقم السجل", ["Title"] = "العنوان", ["Name"] = "الاسم", ["Description"] = "الوصف",
        ["Requirements"] = "المتطلبات", ["PublisherDetails"] = "التفاصيل الكاملة", ["ImageUrl"] = "رابط صورة الغلاف",
        ["DetailsPdfUrl"] = "رابط ملف التفاصيل", ["LogoUrl"] = "رابط الشعار", ["Category"] = "المجال",
        ["ProjectType"] = "نوع المشروع", ["Skills"] = "المهارات", ["Budget"] = "الميزانية بالدولار",
        ["DurationDays"] = "المدة بالأيام", ["DurationMonths"] = "المدة بالأشهر", ["DurationMinutes"] = "المدة بالدقائق",
        ["Deadline"] = "آخر موعد", ["Status"] = "الحالة", ["CreatedAt"] = "تاريخ الإنشاء", ["AddedAt"] = "تاريخ الإضافة",
        ["WorkMode"] = "نمط العمل", ["EmploymentType"] = "نوع الدوام", ["ExperienceLevel"] = "مستوى الخبرة",
        ["ExperienceYears"] = "سنوات الخبرة", ["Experience"] = "الخبرة", ["Location"] = "الموقع", ["Salary"] = "الراتب بالدولار",
        ["MonthlyStipend"] = "المكافأة الشهرية بالدولار", ["Price"] = "السعر بالدولار", ["Capacity"] = "عدد المقاعد",
        ["InstructorName"] = "المدرّب", ["Level"] = "المستوى", ["StartsAt"] = "البداية", ["EndsAt"] = "النهاية",
        ["MeetingUrl"] = "رابط الاجتماع", ["Email"] = "البريد الإلكتروني", ["Phone"] = "الهاتف", ["Address"] = "العنوان التفصيلي",
        ["WebsiteUrl"] = "الموقع الإلكتروني", ["ContactPerson"] = "مسؤول التواصل", ["Industry"] = "مجال الشركة",
        ["FullName"] = "الاسم الكامل", ["CoverLetter"] = "رسالة التقديم", ["PortfolioUrl"] = "رابط معرض الأعمال",
        ["ResumeUrl"] = "رابط السيرة الذاتية", ["ReviewedAt"] = "تاريخ المراجعة", ["AppliedAt"] = "تاريخ التقديم",
        ["ProposedAmount"] = "المبلغ المقترح", ["InterviewAt"] = "موعد المقابلة", ["InterviewProvider"] = "منصة المقابلة",
        ["InterviewUrl"] = "رابط المقابلة", ["ProposedInterviewAt"] = "الموعد المقترح للمقابلة",
        ["TotalAmount"] = "الإجمالي", ["Amount"] = "المبلغ", ["PaymentMethod"] = "طريقة الدفع",
        ["TransactionReference"] = "مرجع العملية", ["PaidAt"] = "تاريخ الدفع", ["EnrolledAt"] = "تاريخ التسجيل",
        ["RegisteredAt"] = "تاريخ التسجيل", ["CompletedAt"] = "تاريخ الإكمال", ["IsCompleted"] = "مكتمل",
        ["PlaybackSeconds"] = "ثواني المشاهدة", ["WatchHistory"] = "سجل المشاهدة", ["Notes"] = "الملاحظات", ["UpdatedAt"] = "آخر تحديث",
        ["Content"] = "المحتوى", ["VideoUrl"] = "رابط الفيديو", ["AttachmentUrl"] = "رابط المرفق", ["SortOrder"] = "الترتيب",
        ["MessageContent"] = "نص الرسالة", ["MessageType"] = "نوع الرسالة", ["AttachedFileUrl"] = "رابط المرفق",
        ["CallStatus"] = "حالة المكالمة", ["CallRoomUrl"] = "رابط غرفة المكالمة", ["CallTimeSeconds"] = "مدة المكالمة بالثواني",
        ["SentAt"] = "تاريخ الإرسال", ["ReadAt"] = "تاريخ القراءة", ["ActivityType"] = "نوع النشاط",
        ["PreviousStatus"] = "الحالة السابقة", ["NewStatus"] = "الحالة الجديدة", ["DocumentType"] = "نوع المستند",
        ["FileName"] = "اسم الملف", ["FileUrl"] = "رابط الملف", ["FileType"] = "نوع الملف", ["FileSizeBytes"] = "الحجم بالبايت",
        ["UploadedAt"] = "تاريخ الرفع", ["OwnerUserId"] = "معرّف صاحب الحساب", ["AdminUserId"] = "معرّف المسؤول",
        ["UserId"] = "معرّف المستخدم", ["ActorUserId"] = "معرّف منفّذ النشاط", ["ReviewedByUserId"] = "معرّف المراجع",
        ["FirstUserId"] = "معرّف الطرف الأول", ["SecondUserId"] = "معرّف الطرف الثاني", ["SenderUserId"] = "معرّف المرسل",
        ["FollowerUserId"] = "معرّف المتابِع", ["FollowedUserId"] = "معرّف الحساب المتابَع", ["CompanyId"] = "رقم الشركة",
        ["ProjectId"] = "رقم المشروع", ["JobId"] = "رقم الوظيفة", ["InternshipId"] = "رقم فرصة التدريب", ["CourseId"] = "رقم الدورة",
        ["EventId"] = "رقم الفعالية", ["LessonId"] = "رقم الدرس", ["ChatId"] = "رقم المحادثة", ["OrderId"] = "رقم الطلب",
        ["OrderItemId"] = "رقم عنصر الطلب", ["EnrollmentId"] = "رقم التسجيل", ["EventRegistrationId"] = "رقم تسجيل الفعالية",
        ["ProjectApplicationId"] = "رقم طلب المشروع", ["JobApplicationId"] = "رقم طلب الوظيفة",
        ["InternshipApplicationId"] = "رقم طلب التدريب"
    };

    private static readonly HashSet<string> CodeFields =
    [
        "Status", "PreviousStatus", "NewStatus", "WorkMode", "EmploymentType", "ExperienceLevel", "Category", "ProjectType", "Level"
    ];

    private static readonly Dictionary<string, string> Values = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Published"] = "منشور", ["Draft"] = "مسودة", ["Pending"] = "قيد المراجعة", ["Paused"] = "متوقف", ["Archived"] = "مؤرشف",
        ["Accepted"] = "مقبول", ["Rejected"] = "مرفوض", ["Shortlist"] = "قيد المراجعة", ["Hired"] = "تم التعيين",
        ["Started"] = "بدأ التدريب", ["Enrolled"] = "مسجّل", ["Registered"] = "مسجّل", ["Completed"] = "مكتمل",
        ["remote"] = "عن بُعد", ["onsite"] = "من مقر العمل", ["hybrid"] = "هجين", ["full-time"] = "دوام كامل",
        ["part-time"] = "دوام جزئي", ["contract"] = "عقد مؤقت", ["junior"] = "مبتدئ", ["mid"] = "متوسط الخبرة", ["senior"] = "خبير",
        ["development"] = "برمجة وتطوير", ["Web"] = "برمجة وتطوير", ["design"] = "تصميم", ["marketing"] = "تسويق رقمي", ["career"] = "مهارات مهنية",
        ["fixed"] = "بسعر ثابت", ["ongoing"] = "مشروع مستمر", ["beginner"] = "مبتدئ", ["intermediate"] = "متوسط", ["advanced"] = "متقدم"
    };

    public static string? Display(string? property, string? value) =>
        property != null && value != null && CodeFields.Contains(property) && Values.TryGetValue(value, out var label) ? label : value;

    private static bool IsRecord(ModelMetadataIdentity key) =>
        key.MetadataKind == ModelMetadataKind.Property && key.ContainerType?.Namespace == "Masterpice.Models";

    public void CreateDisplayMetadata(DisplayMetadataProviderContext context)
    {
        if (!IsRecord(context.Key)) return;
        if (context.DisplayMetadata.DisplayName == null && Labels.TryGetValue(context.Key.Name!, out var label))
            context.DisplayMetadata.DisplayName = () => label;
        context.DisplayMetadata.NullDisplayTextProvider = () => "—";
        var type = Nullable.GetUnderlyingType(context.Key.ModelType) ?? context.Key.ModelType;
        if (type == typeof(DateTime)) context.DisplayMetadata.DisplayFormatStringProvider = () => "{0:yyyy-MM-dd HH:mm}";
        else if (type == typeof(DateOnly)) context.DisplayMetadata.DisplayFormatStringProvider = () => "{0:yyyy-MM-dd}";
    }

    public void CreateValidationMetadata(ValidationMetadataProviderContext context)
    {
        if (!IsRecord(context.Key)) return;
        foreach (var rule in context.ValidationMetadata.ValidatorMetadata.OfType<ValidationAttribute>())
        {
            if (rule.ErrorMessage != null || rule.ErrorMessageResourceName != null) continue;
            if (rule is RequiredAttribute) rule.ErrorMessage = "هذا الحقل مطلوب.";
            else if (rule is StringLengthAttribute or MaxLengthAttribute) rule.ErrorMessage = "الحد الأقصى {1} حرفًا.";
        }
    }
}
