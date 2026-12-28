namespace Masterpice;

internal sealed record SaeiGuide(string Id, string Hint, string[] Keywords, string Answer, string Path)
{
    // Common wordings that need no language model. Each one names something of the site, so other questions never match.
    private static readonly (string Id, System.Text.RegularExpressions.Regex Words)[] Phrases =
    [
        ("about", Words(@"^\W*(?:ممكن\s+|بدي\s+)?(?:تشرح\S*|[اإأ]شرح\S*|شرح|[اإ]حكي\S*|عرّ?فني|خبرني|شو\s+(?:هو\s+|هي\s+|هاد\s+|هذا\s+)?|ما\s+(?:هو|هي)|ايش|what\s+is|tell\s+me|explain)\s*(?:لي\s+|to\s+me\s+)?(?:عن\s+|about\s+)?(?:this\s+|the\s+)?(?:هذا\s+|هاد\s+)?(?:ال|هال)?(?:موقع|منصة|سعي|موقع سعي|منصة سعي|site|website|platform|saei)\W*$")),
        ("about", Words(@"^\W*(?:شو|ايش|ماذا)\s+(?:بقدر|فيني|ممكن|أستطيع)\s+(?:[أا]عمل|[أا]سوي|[أا]فعل)\s+(?:ب|في\s+)(?:ال|هال)?(?:موقع|منصة|سعي)\W*$")),
        ("about", Words(@"^\W*(?:ب?شو|كيف|بماذا)\s+(?:بتقدر|ممكن|فيك)\s+تساعدني\W*$")),
        ("freelance", Words(@"(?:[أا]قد[ّ]?م|التقديم|[أا]تقدم)\s+(?:على\s+|ع|ل)(?:ال)?(?:مشروع|مشاريع)")),
        ("events", Words(@"رابط\s+(?:ال)?(?:انضمام|فعالي|ورش)")),
        ("applications", Words(@"(?:انقبلت|قبلوني|رفضوني|انرفضت)\s+(?:ب|في|على)\s*\S*(?:وظيف|تدريب|مشروع)|حالة\s+(?:طلبي|التقديم|تقديمي)"))
    ];
    private static System.Text.RegularExpressions.Regex Words(string pattern) => new(pattern,
        System.Text.RegularExpressions.RegexOptions.IgnoreCase | System.Text.RegularExpressions.RegexOptions.CultureInvariant);
    public static SaeiGuide? ForPhrase(string question, SaeiGuide[] topics)
        => Phrases.Where(phrase => phrase.Words.IsMatch(question)).Select(phrase => topics.FirstOrDefault(topic => topic.Id == phrase.Id)).FirstOrDefault(topic => topic != null);


    // Every visitor can ask what Saei is, and how to change the way it looks.
    public static SaeiGuide[] For(string role) => [About, Cost, Display, .. Topics(role)];

    private static readonly SaeiGuide About = new("about", "what Saei is, explaining the site, its sections, its benefits, who it is for, what the guide can do", ["الموقع","المنصة"],
        "سعي منصة بتجمعلك طريقك المهني بمكان واحد. في الأكاديمية بتتعلم دورات وبتاخد شهادة إتمام، وفي الوظائف وفرص التدريب بتقدّم مباشرة للشركات، وفي العمل الحر بتقدّم على مشاريع أو بتنشر مشروعك، وفي الفعاليات بتسجّل بالورش. وكل طلباتك بتتابعها من لوحة المتابعة.", "saei/index.html");
    private static readonly SaeiGuide Cost = new("cost", "whether the site itself is free, fees for using the site (الموقع مجاني)", ["مجاني","رسوم"],
        "إنشاء الحساب والتقديم على الوظائف والمشاريع مجاني. بعض الدورات والفعاليات وفرص التدريب إلها رسوم، والسعر بيظهر على البطاقة قبل ما تسجّل.", "saei/index.html");
    private static readonly SaeiGuide Display = new("display", "changing the site language (اللغة) between Arabic and English, dark or light mode", ["لغة","الوضع الليلي"],
        "من الشريط العلوي، زر EN بيغيّر اللغة، وزر الوضع الليلي بيبدّل بين الليلي والنهاري.", "saei/index.html");

    private static SaeiGuide[] Topics(string role) => role switch
    {
        SaeiPageAccess.Admin => [
            new("payments", "site payments log", ["دفع","مدفوع","إيراد","ايراد"], "راجع حالة كل دفعة ورقم طلبها في سجل المدفوعات.", "Payments"),
            new("courses", "managing courses", ["دورة","دورات","كورس"], "افتح إدارة الدورات لإضافة دورة وتعديل بياناتها.", "Courses"),
            new("lessons", "managing course lessons and videos", ["درس","دروس","فيديو"], "افتح الدورات، ثم إدارة الدروس للدورة المطلوبة، وأضف الدرس وارفع ملف الفيديو.", "Courses"),
            new("events", "managing events", ["فعالي","فعاليات"], "من إدارة الفعاليات أضف الفعالية وموعدها ورابط الانضمام.", "Events"),
            new("management", "admin dashboard, company requests, statistics", ["شرك","إحصا","احصا","لوحة"], "من لوحة الإدارة راجع طلبات الشركات وإحصاءات سعي.", "Home/Management")
        ],
        SaeiPageAccess.Company => [
            new("applicants", "reviewing applicants, accepting or rejecting them", ["متقدم","طلبات","قبول","رفض"], "من لوحة الشركة اختر المتقدمون، ثم فلتر حسب الفرصة وحدد حالة الطلب.", "saei/company/dashboard.html"),
            new("publish", "publishing or editing jobs and training opportunities", ["نشر","وظيف","وظائف","تدريب","فرصة"], "افتح الوظائف أو فرص التدريب، أضف الفرصة وحدد آخر موعد ثم انشرها. رسوم التدريب صفر للتدريب المجاني.", "saei/company/dashboard.html"),
            new("account", "company profile details, password, sign in, sign out", ["كلمة المرور","كلمة السر","حساب"], "عدّل بيانات الشركة من الملف الشخصي في لوحة الشركة. لتغيير كلمة المرور استخدم «نسيت كلمة المرور» في صفحة الدخول.", "saei/company/dashboard.html")
        ],
        _ => [
            new("enroll", "only courses (دورة): what the academy section is, how to find, buy or enroll in a new course", ["التسجيل بدورة"], "افتح الأكاديمية واختر الدورة. إذا كانت مجانية سجّل فيها مباشرة، وإذا كانت مدفوعة أضفها للسلة وأكمل الدفع، وبعدها بتلاقيها في تعلّمي.", "saei/Academy/academy.html"),
            new("learning", "courses the user already has (دورتي): continuing or finishing lessons, videos, progress, completion certificate (شهادة)", ["دورة","دورات","كورس","درس","دروس","شهاد","فيديو"], "افتح تعلّمي ثم اختر الدورة. بعد إكمال جميع الدروس يظهر زر عرض شهادة الإتمام.", "saei/Account/Dashboard/dashboard.html?tab=course"),
            new("join-event", "only events (فعالية, ورشة): what the events section is, how to register for an event or workshop", ["التسجيل بفعالية"], "افتح الفعاليات واختر الفعالية، ثم املأ نموذج التسجيل. بعد التسجيل بتظهر في فعالياتي مع رابط الانضمام.", "saei/Events/events.html"),
            new("events", "events the user already registered for, event join link", ["فعالية","فعاليات","ورشة"], "من فعالياتي افتح التفاصيل لتجد رابط الانضمام بعد التسجيل.", "saei/Account/Dashboard/dashboard.html?tab=event"),
            new("messages", "chatting with members", ["رسال","رسائل","محادث"], "ابحث باسم المستخدم في الرسائل ثم افتح المحادثة.", "saei/Account/Messages/messages.html"),
            new("freelance", "what the freelance section (العمل الحر) is, how to apply to a project of someone else (أقدم على مشروع)", ["العمل الحر"], "افتح العمل الحر واختر المشروع المناسب لمهاراتك، ثم افتح التفاصيل وأرسل نموذج التقديم. بتتابع الرد من طلباتي.", "saei/Freelance/freelance.html"),
            new("publish-project", "how to publish or post an own new project (أنشر مشروع)", ["نشر مشروع"], "افتح العمل الحر واضغط «انشر مشروعك»، ثم اكتب التفاصيل والميزانية والمهارات المطلوبة.", "saei/Freelance/freelance.html"),
            new("projects", "managing own published projects, their applicants and interviews", ["مشروع","مشاريع","متقدم","مقابل"], "من مشاريعي اختر المشروع ثم افتح المتقدمين لمراجعة الطلبات وتحديد المقابلات.", "saei/Account/Dashboard/dashboard.html"),
            new("applications", "status of own applications, own interview appointment, withdrawing an application", ["طلباتي","طلب التقديم","حالة طلبي"], "راجع حالة التقديم ومواعيد المقابلات في طلباتي، ويمكنك سحب الطلب قبل صدور القرار.", "saei/Account/Dashboard/dashboard.html?tab=application"),
            new("favorites", "saved or favourite items", ["المفضلة"], "اضغط القلب على أي بطاقة لحفظها، وبتلاقي كل المحفوظات في المفضلة.", "saei/Account/Favorites/favorites.html"),
            new("notifications", "site notifications and alerts", ["إشعار","اشعار"], "اضغط الجرس في الشريط العلوي لتشوف إشعاراتك، مثل قبول طلبك أو موعد مقابلة.", "saei/Account/Dashboard/dashboard.html"),
            new("company-account", "how a company or employer joins the site and publishes jobs", ["حساب شركة"], "الشركة بتنشئ حسابها من صفحة التسجيل باختيار حساب شركة، وبعد موافقة الإدارة بتقدر تنشر وظائف وفرص تدريب.", "Identity/Account/RegisterCompany"),
            new("training", "only training (تدريب): what training opportunities are, how to apply or register for training", ["تدريب"], "اختر فرصة التدريب. إذا كانت برسوم، أكّد الدفع ثم أرسل نموذج التقديم للشركة.", "saei/Internships/internships.html"),
            new("jobs", "only jobs (وظيفة): what the jobs section is, how to apply for a job", ["وظيف","وظائف"], "افتح تفاصيل الوظيفة، واملأ الاسم والبريد. إضافة سيرتك وخبراتك تساعد الشركة على تقييم طلبك.", "saei/Jobs/jobs.html"),
            new("payment", "cart, checkout, PayPal, payment", ["دفع","بايبال","سلة","paypal"], "راجع السلة وأكّد الطلب في PayPal التجريبي. بعد التأكيد تظهر الدورات والفعاليات في لوحة المتابعة.", "saei/Academy/Cart/cart.html"),
            new("account", "own profile, account settings, password, sign in, sign out", ["كلمة المرور","كلمة السر","ملفي","حسابي"], "عدّل بياناتك من الملف الشخصي. لتغيير كلمة المرور استخدم «نسيت كلمة المرور» في صفحة الدخول.", "saei/Account/Profile/profile.html")
        ]
    };
}
