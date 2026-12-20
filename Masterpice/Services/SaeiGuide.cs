namespace Masterpice;

internal sealed record SaeiGuide(string Id, string[] Keywords, string Answer, string Path)
{
    public static SaeiGuide[] For(string role) => role switch
    {
        SaeiPageAccess.Admin => [
            new("payments", ["دفع","مدفوع","إيراد","ايراد"], "راجع حالة كل دفعة ورقم طلبها في سجل المدفوعات.", "Payments"),
            new("courses", ["دورة","دورات","كورس"], "افتح إدارة الدورات لإضافة دورة وتعديل بياناتها.", "Courses"),
            new("lessons", ["درس","دروس","فيديو"], "أضف درسًا، واختر الدورة وارفع ملف الفيديو ثم احفظ.", "CourseLessons"),
            new("events", ["فعالي","فعاليات"], "من إدارة الفعاليات أضف الفعالية وموعدها ورابط الانضمام.", "Events"),
            new("management", ["شرك","إحصا","احصا","لوحة"], "من لوحة الإدارة راجع طلبات الشركات وإحصاءات سعي.", "Home/Management")
        ],
        SaeiPageAccess.Company => [
            new("applicants", ["متقدم","طلبات","قبول","رفض"], "من لوحة الشركة اختر المتقدمون، ثم فلتر حسب الفرصة وحدد حالة الطلب.", "saei/company/dashboard.html"),
            new("publish", ["نشر","وظيف","وظائف","تدريب","فرصة"], "افتح الوظائف أو فرص التدريب، أضف الفرصة وحدد آخر موعد ثم انشرها. رسوم التدريب صفر للتدريب المجاني.", "saei/company/dashboard.html")
        ],
        _ => [
            new("learning", ["دورة","دورات","كورس","درس","دروس","شهاد","فيديو"], "افتح تعلّمي ثم اختر الدورة. بعد إكمال جميع الدروس يظهر زر عرض شهادة الإتمام.", "saei/Account/Dashboard/dashboard.html?tab=course"),
            new("events", ["فعالية","فعاليات","ورشة"], "من فعالياتي افتح التفاصيل لتجد رابط الانضمام بعد التسجيل.", "saei/Account/Dashboard/dashboard.html?tab=event"),
            new("messages", ["رسال","رسائل","محادث"], "ابحث باسم المستخدم في الرسائل ثم افتح المحادثة.", "saei/Account/Messages/messages.html"),
            new("projects", ["مشروع","مشاريع","متقدم","مقابل"], "من مشاريعي اختر المشروع ثم افتح المتقدمين لمراجعة الطلبات وتحديد المقابلات.", "saei/Account/Dashboard/dashboard.html"),
            new("applications", ["طلباتي","طلب التقديم","حالة طلبي"], "راجع حالة التقديم وقرارات أصحاب الفرص في طلباتي.", "saei/Account/Dashboard/dashboard.html?tab=application"),
            new("training", ["تدريب"], "اختر فرصة التدريب. إذا كانت برسوم، أكّد الدفع ثم أرسل نموذج التقديم للشركة.", "saei/Internships/internships.html"),
            new("jobs", ["وظيف","وظائف"], "افتح تفاصيل الوظيفة، ثم املأ الطلب وأرفق سيرتك الذاتية وأرسله.", "saei/Jobs/jobs.html"),
            new("payment", ["دفع","بايبال","سلة","paypal"], "راجع السلة وأكّد الطلب في PayPal التجريبي. بعد التأكيد تظهر الدورات والفعاليات في لوحة المتابعة.", "saei/Academy/Cart/cart.html")
        ]
    };
}
