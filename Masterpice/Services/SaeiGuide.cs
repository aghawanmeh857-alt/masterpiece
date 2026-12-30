namespace Masterpice;

internal sealed record SaeiGuide(string Id, string Hint, string[] Keywords, string Answer, string Path)
{
    // Common wordings that need no language model. Each one names something of the site, so other questions never match.
    private static readonly (string Id, System.Text.RegularExpressions.Regex Words)[] Phrases =
    [
        ("about", Words(@"^\W*(?:ممكن\s+|بدي\s+)?(?:تشرح\S*|[اإأ]شرح\S*|شرح|[اإ]حكي\S*|عرّ?فني|خبرني|شو\s+(?:هو\s+|هي\s+|هاد\s+|هذا\s+)?|ما\s+(?:هو|هي)|ايش|what\s+is|tell\s+me|explain)\s*(?:لي\s+|to\s+me\s+)?(?:عن\s+|about\s+)?(?:this\s+|the\s+)?(?:هذا\s+|هاد\s+)?(?:ال|هال)?(?:موقع|منصة|سعي|موقع سعي|منصة سعي|site|website|platform|saei)\W*$")),
        ("about", Words(@"^\W*(?:شو|ايش|ماذا)\s+(?:بقدر|فيني|ممكن|أستطيع)\s+(?:[أا]عمل|[أا]سوي|[أا]فعل)\s+(?:ب|في\s+)(?:ال|هال)?(?:موقع|منصة|سعي)\W*$")),
        ("about", Words(@"^\W*(?:ب?شو|كيف|بماذا)\s+(?:بتقدر|ممكن|فيك)\s+تساعدني\W*$")),
        ("about", Words(@"^\W*(?:مين|من)\s+(?:عمل|صمم|طو[ّ]?ر|صاحب|أصحاب|بنى|سوى)\s+(?:ال|هال)?(?:موقع|منصة|سعي)|لمين\s+(?:ال|هال)?(?:موقع|منصة)")),
        ("set-interview", Words(@"كيف.*(?:[أا]حدد|[أا]عمل|[أا]رتب|[أا]دخل|[أا]نضم).*مقابل|how.*interview")),
        ("confirm-hiring", Words(@"كيف.*(?:[أا]{1,2}كد|تأكيد|[أا]ثبت).*(?:تعيين|تدريب|موظف|توظيف)")),
        ("remove-opening", Words(@"كيف.*(?:[أا]حذف|[أا]شيل|[أا]لغي|حذف).*(?:وظيف|تدريب|فرص|إعلان|اعلان)")),
        ("publish-course", Words(@"كيف.*[أا]نشر.*(?:دورة|كورس)")),
        ("courses", Words(@"كيف.*(?:[أا]ضيف|[أا]نشئ|[أا]عمل|[أا]عدل).*(?:دورة|كورس)")),
        ("management", Words(@"كيف.*(?:[أا]وافق|[أا]قبل|[أا]رفض).*شرك|طلبات (?:ال)?شركات")),
        ("users", Words(@"(?:وين|كيف|كم).*(?:ال)?(?:مستخدمين|المستخدمين|حسابات|[أا]عضاء)")),
        ("freelance", Words(@"(?:[أا]قد[ّ]?م|التقديم|[أا]تقدم)\s+(?:على\s+|ع|ل)(?:ال)?(?:مشروع|مشاريع)")),
        ("learning", Words(@"(?:دورات|دورة|كورس\S*).*(?:سجلت|اشتريت|مسجل)")),
        ("events", Words(@"رابط\s+(?:ال)?(?:انضمام|فعالي|ورش)")),
        ("applications", Words(@"(?:انقبلت|قبلوني|رفضوني|انرفضت)\s+(?:ب|في|على)\s*\S*(?:وظيف|تدريب|مشروع)|حالة\s+(?:طلبي|التقديم|تقديمي)"))
    ];
    private static System.Text.RegularExpressions.Regex Words(string pattern) => new(pattern,
        System.Text.RegularExpressions.RegexOptions.IgnoreCase | System.Text.RegularExpressions.RegexOptions.CultureInvariant);
    public static SaeiGuide? ForPhrase(string question, SaeiGuide[] topics)
        => Phrases.Where(phrase => phrase.Words.IsMatch(question)).Select(phrase => topics.FirstOrDefault(topic => topic.Id == phrase.Id)).FirstOrDefault(topic => topic != null);


    // Exact subjects of a member's account and applications, matched against the normalized question.
    private static readonly (SaeiGuide Topic, System.Text.RegularExpressions.Regex Words)[] Exact =
    [
        (new("reset-mail", "a password reset or confirmation email did not arrive", [], "تأكد من مجلد الرسائل غير المرغوبة، وإنك كاتب نفس بريد حسابك. إذا ما وصل، اطلب الرابط مرة ثانية من «نسيت كلمة المرور».", "Identity/Account/ForgotPassword"), Words(@"(?:ما|لم|مش) ?(?:وصل|اجا|يصل).*(?:ايميل|بريد|رمز|رابط|رساله)|(?:ايميل|بريد|رابط).*(?:ما|لم) (?:وصل|اجا)|email.*(?:not|n.t) (?:arrive|come|receive)")),
        (new("password", "changing or recovering the password (كلمة المرور, كلمة السر)", [], "من إعدادات الحساب اضغط «تغيير كلمة المرور»، واكتب الحالية ثم الجديدة. وإذا نسيتها، استخدم «نسيت كلمة المرور» في صفحة الدخول وبيوصلك رابط على بريدك.", "saei/Account/Settings/settings.html"), Words(@"كلم[هة] (?:ال)?(?:سر|مرور)|باسورد|password")),
        (new("delete-account", "deleting the own account (أحذف حسابي)", [], "حذف الحساب بتعمله إدارة سعي، وما في زر إله داخل حسابك حاليًا.", "saei/Account/Settings/settings.html"), Words(@"(?:احذف|حذف|امسح|الغي|اسكر).*حساب|(?:delete|close).*account")),
        (new("cv", "the CV or resume (سيرة ذاتية): uploading or building it, experience", [], "من ملفك الشخصي افتح قسم السيرة الذاتية، واكتب خبراتك أو ارفع ملف سيرتك. وبتقدر ترفق السيرة كمان مع كل طلب تقديم.", "saei/Account/Profile/profile.html#cv"), Words(@"سير(?:ه|ة|تي)(?: ال)? ?ذاتي|سيرتي|\bcv\b|سي في|resume")),
        (new("photo", "changing the profile picture (صورتي)", [], "من ملفك الشخصي اضغط «تغيير صورة الحساب»، واختر صورة JPG أو PNG أو WebP حتى 2 ميجابايت.", "saei/Account/Profile/profile.html"), Words(@"(?:صورتي|صوره (?:الحساب|البروفايل|الملف)|profile (?:photo|picture))")),
        (new("username", "changing the username (اسم المستخدم)", [], "اسم المستخدم بتختاره عند إنشاء الحساب، وما في شاشة لتغييره حاليًا. اسمك الظاهر بتقدر تعدّله من ملفك الشخصي.", "saei/Account/Profile/profile.html"), Words(@"اسم (?:ال)?مستخدم|يوزر|username")),
        (new("name", "editing the own name, profession, bio, skills", [], "من ملفك الشخصي اضغط «تعديل الملف»، وعدّل الاسم والمسمى المهني والنبذة والمهارات، ثم احفظ.", "saei/Account/Profile/profile.html"), Words(@"(?:اعدل|تعديل|اغير|تغيير|مش مزبوط|غلط).*(?:اسمي|ملفي|بياناتي|مهاراتي|نبذ)|(?:اسمي|بياناتي) .*(?:اعدل|اغير|غلط)|(?:اضيف|ضيف).*(?:مهارات|نبذ)")),
        (new("follow", "following or unfollowing a project publisher (متابعة الناشر)", [], "على بطاقة أي مشروع بتلاقي صورة الناشر وجنبها زر «متابعة». اضغطه لتتابعه، واضغطه مرة ثانية لإلغاء المتابعة.", "saei/Freelance/freelance.html"), Words(@"(?:اتابع|متابعه|المتابعه|متابع).*(?:ناشر|شخص|عضو|حساب|صاحب)|(?:الغي|الغاء).*متابع|\b(?:un)?follow\b")),
        (new("contact-company", "contacting a company the member applied to", [], "الشركة بتقدر تراسلك بعد ما تقدّم على فرصها، وبتلاقي رسالتها في الرسائل وبتقدر ترد عليها من هناك.", "saei/Account/Messages/messages.html"), Words(@"(?:اتواصل|احكي|اراسل|ابعت|تواصل|مراسله).*شرك|contact.*compan")),
        (new("contact-owner", "contacting the owner of a project", [], "اضغط صورة الناشر على بطاقة المشروع لتفتح بروفايله، ثم اضغط «مراسلة».", "saei/Freelance/freelance.html"), Words(@"(?:اتواصل|احكي|اراسل|ابعت|تواصل|مراسله).*(?:صاحب|ناشر)|contact.*(?:owner|publisher)")),
        (new("meeting", "starting a video meeting (اجتماع فيديو)", [], "من الرسائل افتح المحادثة، واضغط النقاط الثلاث، ثم اختر «اجتماع فيديو».", "saei/Account/Messages/messages.html"), Words(@"اجتماع|مكالم|video (?:call|meeting)")),
        (new("cancel-event", "cancelling an event booking", [], "ما في إلغاء للحجز من داخل الموقع حاليًا. حجوزاتك بتلاقيها في فعالياتي.", "saei/Account/Dashboard/dashboard.html?tab=event"), Words(@"(?:الغي|الغاء|اكنسل|كنسل).*(?:حجز|فعالي|مقعد|ورش)|cancel.*(?:booking|event|seat)")),
        (new("event-approval", "whether an event booking needs approval, seats of events", [], "لا، حجز الفعالية ما بيحتاج موافقة. المجانية بتتأكد فورًا، والمدفوعة بعد الدفع. ولما تخلص المقاعد بيتسكّر الحجز.", "saei/Events/events.html"), Words(@"(?:لازم|بحتاج|محتاج|تحتاج|بدها|في).*موافق.*(?:فعالي|حجز|ورش)|(?:فعالي|حجز|ورش).*(?:لازم|بحتاج|بدها|تحتاج).*موافق")),
        (new("refund", "getting money back (استرداد)", [], "ما في طلب استرداد من داخل الموقع حاليًا، فراجع التفاصيل والسعر قبل ما تدفع.", "saei/Academy/Cart/cart.html"), Words(@"(?:ارجع|استرد|استرجاع|رجع|ترجيع).*(?:فلوس|مصاري|مبلغ|دفع|مال)|refund|money back")),
        (new("pay-safe", "whether payment is safe", [], "الدفع بيتم على صفحة PayPal نفسها، وسعي ما بيطلب رقم بطاقتك. وحاليًا الدفع تجريبي.", "saei/Academy/Cart/cart.html"), Words(@"(?:دفع|بطاقه|بطاقتي|فيزا).*(?:امن|امان|محمي)|(?:امن|امان).*دفع|safe.*pay|pay.*safe")),
        (new("withdraw", "withdrawing an application (أسحب طلبي)", [], "من طلباتي اضغط «سحب الطلب» جنب الطلب. بيشتغل ما دام الطلب قيد المراجعة.", "saei/Account/Dashboard/dashboard.html?tab=application"), Words(@"(?:اسحب|سحب|الغي|الغاء|احذف|تراجع).*(?:طلب|تقديم)|withdraw")),
        (new("cannot-apply", "why the member cannot apply or the button is disabled", [], "إذا الزر مقفل، غالبًا إنك مقدّم من قبل، أو انتهى الموعد، أو اكتملت المقاعد. والتقديم متاح لحسابات الأعضاء، مش لحسابات الشركات.", "saei/Account/Dashboard/dashboard.html?tab=application"), Words(@"(?:ليش|ليه|لماذا).*(?:ما|مش|لا).*(?:اقدم|التقديم|اسجل|احجز|بقدر)|(?:الزر|التقديم) (?:مقفل|مسكر|ما بشتغل)|can.?t apply")),
        (new("who-saw", "whether the company or owner saw or answered the application", [], "الموقع ما بيبيّن مين فتح طلبك، بس أول ما تتغيّر حالته بيوصلك إشعار وبتشوفها في طلباتي.", "saei/Account/Dashboard/dashboard.html?tab=application"), Words(@"(?:شاف|فتح|قرا).*(?:طلب|سيرتي)|(?:طلبي).*(?:شاف|انشاف)")),
        (new("filters", "filtering and searching lists", [], "في كل قسم بتلاقي لوحة التصفية جنب البطاقات. في الأكاديمية مثلًا بتصفّي حسب المجال والمستوى والسعر والمدة والمقاعد.", "saei/Academy/academy.html"), Words(@"افلتر|فلتر|فلاتر|تصفي|ابحث عن شي|\bfilter")),
        (new("difference", "the difference between training, jobs and freelance", [], "الوظيفة شغل براتب مع شركة، والتدريب فترة محددة لتكسب خبرة وممكن يكون إله رسوم أو مكافأة، والعمل الحر مشروع واحد بميزانية ومدة بتتفق عليها مع صاحبه.", "saei/index.html"), Words(@"الفرق.*(?:تدريب|وظ|مشروع|مشاريع|عمل حر|دور|فعالي)|difference")),
        (new("ranking", "how applicants are ranked by the assistant", [], "صاحب المشروع بيقدر يطلب مني ترتيب المتقدمين حسب خبرتهم الموجودة بالسيرة الذاتية. الترتيب للمساعدة بس، والقرار إله.", "saei/Account/Dashboard/dashboard.html"), Words(@"(?:ترتيب|ترتب|تختار|بتختار|تقييم|بتقيم).*متقدم|متقدمين.*(?:ذكاء|ترتيب)|rank.*applicant"))
    ];
    public static SaeiGuide? ForExact(string normalized) => Exact.Where(row => row.Words.IsMatch(normalized)).Select(row => row.Topic).FirstOrDefault();

    // Writing, translating and solving are never questions about the site.
    private static readonly System.Text.RegularExpressions.Regex Chore = Words(@"^\W*(?:ممكن\s+|بدي\s+)?(?:اكتب|تكتب|الف|ترجم|تترجم|حل|حلل|لخص|تلخص)(?:\s*لي)?\s\S+|^\W*(?:write|translate|solve|summari[sz]e)\s");
    public static bool IsChore(string normalized) => Chore.IsMatch(normalized);

    private static readonly System.Text.RegularExpressions.Regex Hello = Words(@"^\W*(?:مرحب\S*|هلا|هلو|اهلا|اهلين|السلام عليكم|سلام|صباح الخير|مساء الخير|كيفك|كيف حالك|شو اخبارك|hi|hello|hey)(?:\s+(?:مرشد|يا مرشد|وسهلا|فيك|murshid))?\W*$");
    private static readonly System.Text.RegularExpressions.Regex Thanks = Words(@"^\W*(?:شكرا\S*|يسلمو\S*|مشكور\S*|يعطيك العافيه|تمام|ممتاز|thanks|thank you)(?:\s+(?:مرشد|يا مرشد|الك|كثير|كتير|جزيلا|a lot|murshid))?\W*$");
    public static string? Courtesy(string normalized) => Hello.IsMatch(normalized) ? "أهلًا فيك! كيف بقدر أساعدك في سعي؟"
        : Thanks.IsMatch(normalized) ? "على الرحب والسعة! إذا احتجت أي شي في سعي أنا هون." : null;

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
            new("courses", "managing courses", ["دورة","دورات","كورس"], "من إدارة الدورات اضغط إضافة دورة واملأ بياناتها، وبتقدر تعدّلها بأي وقت.", "Courses"),
            new("publish-course", "publishing a course so that members see it (أنشر دورة)", ["نشر دورة"], "أضف دروس الدورة أول، ثم من إدارة الدورات اضغط «نشر الدورة» جنبها. بعدها بتظهر للأعضاء في الأكاديمية.", "Courses"),
            new("users", "the users and members of the site, finding or deleting a user (المستخدمين)", ["مستخدم","أعضاء","اعضاء"], "من قائمة لوحة الإدارة افتح المستخدمين لتشوف كل الحسابات وتبحث فيها.", "Users"),
            new("lessons", "managing course lessons and videos", ["درس","دروس","فيديو"], "افتح الدورات، ثم إدارة الدروس للدورة المطلوبة، وأضف الدرس وارفع ملف الفيديو.", "Courses"),
            new("events", "managing events", ["فعالي","فعاليات"], "من إدارة الفعاليات أضف الفعالية وموعدها ورابط الانضمام.", "Events"),
            new("management", "admin dashboard, company requests, statistics", ["شرك","إحصا","احصا","لوحة"], "من لوحة الإدارة راجع طلبات الشركات وإحصاءات سعي.", "Home/Management")
        ],
        SaeiPageAccess.Company => [
            new("applicants", "reviewing applicants, accepting or rejecting them", ["متقدم","طلبات","قبول","رفض"], "من لوحة الشركة اختر المتقدمون، ثم فلتر حسب الفرصة وافتح التفاصيل لتحدد حالة الطلب أو موعد مقابلة.", "saei/company/dashboard.html"),
            new("company-ranking", "comparing or ranking applicants with AI", ["ترتيب","رتب","قارن","مقارن","افضل","أفضل"], "من المتقدمون اختر الفرصة واكتب عدد النتائج واضغط رتّب المتقدمين. بقرأ السير الذاتية وبقارنها بمتطلبات الفرصة ومهاراتها مع سبب كل نتيجة، والقرار بيضل إلك.", "saei/company/dashboard.html#applicants"),
            new("company-messages", "messages and chat with applicants, joining an interview", ["رسال","رسائل","مراسل","محادث"], "من الرسائل في لوحة الشركة بتراسل أي شخص قدّم على فرصك، ومن نفس المحادثة بتحدد المقابلة وبتنضم إلها وقت الموعد.", "saei/company/dashboard.html#messages"),
            new("confirm-hiring", "confirming that an accepted applicant was hired or started the training, employees and trainees of the company", ["تعيين","موظف","متدرب"], "بعد ما تقبل المتقدّم افتح «الموظفون» للوظائف أو «المتدربون» للتدريب، واضغط تأكيد التعيين أو تأكيد بدء التدريب جنب اسمه.", "saei/company/dashboard.html"),
            new("remove-opening", "deleting or removing a job or a training opportunity", ["حذف","احذف","أحذف"], "افتح الوظائف أو فرص التدريب، واضغط «حذف الفرصة» على بطاقتها. الفرصة بتختفي من الموقع وبيوصل إشعار للي قدّموا عليها.", "saei/company/dashboard.html"),
            new("set-interview", "how to set an interview appointment with an applicant (أحدد مقابلة)", ["مقابل"], "من «المتقدمون» افتح تفاصيل المتقدّم واضغط «تحديد مقابلة» واختر الموعد. بيوصله إشعار ورسالة فيها التفاصيل، وبتنضم إلها من نفس المحادثة وقت الموعد.", "saei/company/dashboard.html#applicants"),
            new("publish", "publishing or editing jobs and training opportunities", ["نشر","وظيف","وظائف","تدريب","فرصة"], "افتح الوظائف أو فرص التدريب، أضف الفرصة وحدد آخر موعد ثم انشرها. رسوم التدريب صفر للتدريب المجاني.", "saei/company/dashboard.html"),
            new("account", "company profile details, password, sign in, sign out", ["كلمة المرور","كلمة السر","حساب"], "عدّل بيانات الشركة من الملف الشخصي في لوحة الشركة. لتغيير كلمة المرور استخدم «نسيت كلمة المرور» في صفحة الدخول.", "saei/company/dashboard.html")
        ],
        _ => [
            .. Exact.Select(row => row.Topic),
            new("enroll", "only courses (دورة): what the academy section is, how to find, buy or enroll in a new course", ["التسجيل بدورة"], "افتح الأكاديمية واختر الدورة. إذا كانت مجانية سجّل فيها مباشرة، وإذا كانت مدفوعة أضفها للسلة وأكمل الدفع، وبعدها بتلاقيها في تعلّمي.", "saei/Academy/academy.html"),
            new("learning", "courses the user already has (دورتي): continuing or finishing lessons, videos, progress, completion certificate (شهادة)", ["دورة","دورات","كورس","درس","دروس","شهاد","فيديو"], "افتح تعلّمي ثم اختر الدورة. بعد إكمال جميع الدروس يظهر زر عرض شهادة الإتمام.", "saei/Account/Dashboard/dashboard.html?tab=course"),
            new("join-event", "only events (فعالية, ورشة): what the events section is, how to register for an event or workshop", ["التسجيل بفعالية"], "افتح الفعالية واضغط «احجز مقعدك»، وأكّد اسمك وبريدك. المجانية بتتأكد فورًا والمدفوعة بعد الدفع، وبتلاقيها في فعالياتي مع رابط الانضمام.", "saei/Events/events.html"),
            new("events", "events the user already registered for, event join link", ["فعالية","فعاليات","ورشة"], "من فعالياتي افتح التفاصيل لتجد رابط الانضمام بعد التسجيل.", "saei/Account/Dashboard/dashboard.html?tab=event"),
            new("messages", "chatting with members", ["رسال","رسائل","محادث"], "ابحث باسم المستخدم في الرسائل ثم افتح المحادثة.", "saei/Account/Messages/messages.html"),
            new("freelance", "what the freelance section (العمل الحر) is, how to apply to a project of someone else (أقدم على مشروع)", ["العمل الحر"], "افتح العمل الحر واختر المشروع، ثم اضغط التقديم. بتفتحلك شاشة تكتب فيها بياناتك وترفق سيرتك، وبتتابع الرد من طلباتي.", "saei/Freelance/freelance.html"),
            new("publish-project", "how to publish or post an own new project (أنشر مشروع)", ["نشر مشروع"], "افتح العمل الحر واضغط «انشر مشروعك»، ثم اكتب التفاصيل والميزانية والمهارات المطلوبة.", "saei/Freelance/freelance.html"),
            new("projects", "managing own published projects, their applicants and interviews", ["مشروع","مشاريع","متقدم","مقابل"], "من مشاريعي اختر المشروع ثم افتح المتقدمين لمراجعة الطلبات وتحديد المقابلات.", "saei/Account/Dashboard/dashboard.html"),
            new("applications", "status of own applications, own interview appointment, withdrawing an application", ["طلباتي","طلب التقديم","حالة طلبي"], "راجع حالة التقديم ومواعيد المقابلات في طلباتي، ويمكنك سحب الطلب قبل صدور القرار.", "saei/Account/Dashboard/dashboard.html?tab=application"),
            new("favorites", "saved or favourite items", ["المفضلة"], "اضغط القلب على أي بطاقة لحفظها، وبتلاقي كل المحفوظات في المفضلة.", "saei/Account/Favorites/favorites.html"),
            new("notifications", "site notifications and alerts", ["إشعار","اشعار"], "اضغط الجرس في الشريط العلوي لتشوف إشعاراتك، مثل قبول طلبك أو موعد مقابلة.", "saei/Account/Dashboard/dashboard.html"),
            new("company-account", "how a company or employer joins the site and publishes jobs", ["حساب شركة"], "الشركة بتنشئ حسابها من صفحة التسجيل باختيار حساب شركة، وبعد موافقة الإدارة بتقدر تنشر وظائف وفرص تدريب.", "Identity/Account/RegisterCompany"),
            new("training", "only training (تدريب): what training opportunities are, how to apply or register for training", ["تدريب"], "افتح فرص التدريب واختر الفرصة ثم اضغط التقديم واملأ بياناتك. إذا كانت برسوم بتدفع أول، وبعدها بيوصل طلبك للشركة.", "saei/Internships/internships.html"),
            new("jobs", "only jobs (وظيفة): what the jobs section is, how to apply for a job", ["وظيف","وظائف"], "افتح الوظيفة واضغط التقديم، واملأ اسمك وبريدك. إرفاق سيرتك وخبراتك بيساعد الشركة تقيّم طلبك، وبتتابع الرد من طلباتي.", "saei/Jobs/jobs.html"),
            new("payment", "cart, checkout, PayPal, payment", ["دفع","بايبال","سلة","paypal"], "راجع السلة وأكّد الطلب في PayPal التجريبي. بعد التأكيد تظهر الدورات والفعاليات في لوحة المتابعة.", "saei/Academy/Cart/cart.html"),
            new("account", "own profile and account settings in general, sign in, sign out", ["ملفي","حسابي"], "من صورتك في الشريط العلوي بتفتح ملفك الشخصي وإعدادات الحساب، ومن نفس القائمة بتسجّل خروج.", "saei/Account/Profile/profile.html")
        ]
    };
}
