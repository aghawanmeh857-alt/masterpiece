(() => {
  if (window.SaeiInterfaceLanguageLoaded) return;
  window.SaeiInterfaceLanguageLoaded = true;
  const catalogUrl = new URL('./interface-en.json?v=final-35', document.currentScript.src);
  const assets = new URL('.',document.currentScript.src);
  const languageKey = 'saei.interfaceLanguage';

  let language = 'ar';
  try {
    if (localStorage.getItem(languageKey) === 'en') language = 'en';
  } catch {}
  window.addEventListener('storage', event => {
    if (event.key === languageKey && window === window.top && event.newValue !== language) location.reload();
  });
  document.documentElement.lang = language;
  document.documentElement.dir = language === 'en' ? 'ltr' : 'rtl';
  function initPicker() {
    if (!document.querySelector('.login-guide,#rankApplicantsForm,.saei-assistant-launcher,.saei-standing') &&
        !location.pathname.includes('/Meeting/')) {
      import(new URL('standing-guide.js?v=3', assets).href).then(module => module.mount(language,assets)).catch(()=>{});
    }
    const picker = document.getElementById('interfaceLanguage');
    const host = document.querySelector('.top-actions, .header-actions') || document.querySelector('.site-header .header-inner') || document.querySelector('header nav, header, .sidebar');
    if (host && !host.querySelector('.language-switch')) {
      const toggle = document.createElement('button');
      toggle.type = 'button';
      toggle.className = 'language-switch';
      toggle.textContent = language === 'ar' ? 'EN' : (host.querySelector('.auth-nav-actions') ? 'AR' : 'عربي');
      toggle.lang = language === 'ar' ? 'en' : 'ar';
      toggle.setAttribute('translate','no');
      toggle.setAttribute('aria-label',language === 'ar' ? 'English' : 'العربية');
      toggle.onclick = () => {
        try {
          localStorage.setItem(languageKey, toggle.lang);
          window.top.location.reload();
        } catch { toggle.textContent = language === 'ar' ? 'تعذّر حفظ اللغة' : 'Could not save language'; }
      };
      (host.querySelector('.auth-nav-actions') || host).prepend(toggle);
    }
    if (!picker) return;
    picker.value = language;
    picker.addEventListener('change', () => {
      try {
        localStorage.setItem(languageKey, picker.value);
        window.top.location.reload();
      } catch {
        picker.value = language;
      }
    });
  }

  if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', initPicker, { once: true });
  else initPicker();
  if (language === 'en') {
    const translations = new Map(Object.entries({
      "الرئيسية": "Home",
      "العمل الحر": "Freelance",
      "الأكاديمية": "Academy",
      "فرص التدريب": "Internships",
      "الوظائف": "Jobs",
      "الفعاليات": "Events",
      "الأقسام": "Sections",
      "الحساب": "Account",
      "الملف الشخصي": "Profile",
      "ملفي الشخصي ←": "My profile →",
      "لوحة المتابعة": "Dashboard",
      "المفضلة": "Favorites",
      "الرسائل": "Messages",
      "الإعدادات": "Settings",
      "مساحة الحساب": "Account workspace",
      "تسجيل الدخول": "Sign in",
      "تسجيل الخروج": "Sign out",
      "إنشاء حساب": "Create an account",
      "العودة للرئيسية ←": "Back to home →",
      "الوضع الليلي": "Dark mode",
      "☾ الوضع الليلي": "☾ Dark mode",
      "☀ الوضع النهاري": "☀ Light mode",
      "التبديل إلى الوضع الليلي": "Switch to dark mode",
      "التبديل إلى الوضع النهاري": "Switch to light mode",
      "الوضع النهاري": "Light mode",
      "أهلًا بك في سعي": "Welcome to Saei",
      "أهلًا بعودتك إلى سعي": "Welcome back to Saei",
      "تجمع منصة سعي فرص العمل والتدريب والدورات والمشاريع والفعاليات في مكان واحد. استكشف المجالات التي تهمّك وطوّر مهاراتك.": "Saei brings together jobs, internships, courses, projects, and events. Explore the fields that interest you and build your skills.",
      "تابع دوراتك وطلباتك من حسابك، أو توجّه إلى الاستقبال لاستكشاف أقسام المنصة والفرص المتاحة.": "Track your courses and applications from your account, or head to reception to explore the platform and discover new opportunities.",
      "مرّر الصفحة للوصول إلى الاستقبال والتعرّف على أقسام سعي. أنشئ حسابًا للتقديم على الفرص التي تناسبك ومتابعة طلباتك.": "Scroll to reception to discover what Saei offers. Create an account to apply for opportunities and track your applications.",
      "استكشف": "Explore",
      "خدمات سعي": "Saei services",
      "قسم المشاريع": "Projects",
      "قسم الدورات": "Courses",
      "قسم فرص التدريب": "Internships",
      "قسم الوظائف": "Jobs",
      "قسم الفعاليات": "Events",
      "شارك فكرة مشروعك أو قدّم على مشاريع تناسب مهاراتك.": "Share a project idea or apply for projects that match your skills.",
      "طوّر مهاراتك بدورات وتابع تقدّمك من حسابك.": "Build your skills with courses and track your progress in your account.",
      "اكتسب خبرة عملية وقدّم على فرص تدريب لدى الشركات.": "Gain hands-on experience and apply for internships with companies.",
      "ابحث عن وظيفة تناسب تخصصك وخبرتك.": "Find a job that matches your field and experience.",
      "اكتشف الورش واللقاءات القادمة وسجّل باللي بناسبك.": "Discover upcoming workshops and events and register for the ones that interest you.",
      "الخصوصية": "Privacy",
      "مساحتك.": "Your space.",
      "وتفضيلاتك.": "Your preferences.",
      "سعي / مساحتي": "Saei / My account",
      "بيانات الحساب": "Account details",
      "الاسم الظاهر": "Display name",
      "البريد الإلكتروني": "Email address",
      "حالة التفرّغ": "Availability",
      "متاح للعمل الحر": "Available for freelance work",
      "أبحث عن وظيفة": "Looking for a job",
      "غير متاح حاليًا": "Currently unavailable",
      "حدّد الإشعارات التي تريد ظهورها في جرس الإشعارات، ثم اضغط على تطبيق التغييرات.": "Choose which alerts appear in the notification bell, then select Apply changes.",
      "طلبات التقديم وتغيّرات الحالة على المشاريع التي تديرها.": "Applications and status changes for projects you manage.",
      "تذكيرات لمتابعة الدورات والدروس التي سجّلت فيها.": "Reminders to continue courses and lessons you enrolled in.",
      "تنبيهات عند إضافة فعاليات أو فرص جديدة على سعي.": "Alerts about new events and opportunities on Saei.",
      "تفضيلات الإشعارات": "Notification preferences",
      "تحديثات المشاريع": "Project updates",
      "تذكيرات التعلّم": "Learning reminders",
      "أخبار المجتمع": "Community news",
      "تطبيق التغييرات": "Apply changes",
      "إلغاء التعديلات": "Cancel changes",
      "عرض التفاصيل ←": "View details →",
      "عرض التفاصيل": "View details",
      "عرض الوظائف": "View jobs",
      "استكشف الوظائف ↓": "Explore jobs ↓",
      "استكشف المشاريع ←": "Explore projects →",
      "استكشف المشاريع": "Explore projects",
      "تصفّح المسارات ←": "Browse courses →",
      "اكتشف التدريبات ←": "Find internships →",
      "تصفّح الوظائف ←": "Browse jobs →",
      "استكشف الفعاليات ←": "Explore events →",
      "العنوان أو الجهة…": "Title or organization…",
      "ابحث عن مشروع أو مهارة…": "Project or skill…",
      "ابحث عن مسار أو مهارة…": "Search for a course or skill…",
      "ابحث عن تدريب أو مهارة…": "Training or skill…",
      "ابحث عن مهارة…": "Search for a skill…",
      "ابحث عن وظيفة": "Find a job",
      "الوظائف المتاحة": "Available jobs",
      "الفرص المتاحة": "Available opportunities",
      "المشاريع المتاحة": "Available projects",
      "الدورات المتاحة": "Available courses",
      "الفعاليات المتاحة": "Available events",
      "الترتيب حسب": "Sort by",
      "الأحدث": "Newest",
      "الأقدم": "Oldest",
      "بحث": "Search",
      "مسح الكل": "Clear all",
      "تطبيق": "Apply",
      "إلغاء": "Cancel",
      "إغلاق": "Close",
      "حفظ": "Save",
      "حذف": "Delete",
      "تعديل": "Edit",
      "عرض": "View",
      "المجال": "Field",
      "كل المجالات": "All fields",
      "نمط العمل": "Work arrangement",
      "كل الأنماط": "All arrangements",
      "نوع الدوام": "Employment type",
      "الخبرة المطلوبة": "Required experience",
      "الموقع": "Location",
      "متابعة التعلّم ←": "Continue learning →",
      "أضف للمفضلة": "Add to favorites",
      "السلة": "Cart",
      "سلة المشتريات": "Shopping cart",
      "الدفع": "Payment",
      "المدفوعات": "Payments",
      "إضافة إلى السلة": "Add to cart",
      "المجموع": "Total",
      "مجاني": "Free",
      "السعر": "Price",
      "الميزانية": "Budget",
      "الموعد": "Date",
      "العرض": "Offer",
      "المدة": "Duration",
      "تأكيد كلمة المرور": "Confirm password",
      "كلمة المرور": "Password",
      "نسيت كلمة المرور؟": "Forgot your password?",
      "تذكّرني": "Remember me",
      "إظهار": "Show",
      "إخفاء": "Hide",
      "جديد في سعي؟": "New to Saei?",
      "إنشاء حساب شركة": "Create a company account",
      "حساب شخصي": "Personal account",
      "حساب شركة": "Company account",
      "اسم الشركة": "Company name",
      "اسم المستخدم": "Username",
      "الإشعارات": "Notifications",
      "انتقل إلى المحتوى": "Skip to content",
      "يمكنك تعديل لغة الواجهة وتفضيلات الإشعارات.": "Change your interface language and notification preferences.",
      "تم حفظ التفضيلات في حسابك.": "Your preferences have been saved.",
      "أُعيد عرض إعداداتك المحفوظة.": "Your saved settings have been restored.",
      "العودة لبداية الجولة": "Back to the start",
      "الرسائل والتواصل": "Messages and contact",
      "جارٍ تجهيز جولة سعي…": "Loading the Saei tour…",
      "تابع التمرير للوصول إلى ختام الجولة ↓": "Keep scrolling to reach the end of the tour ↓",
      "تابع التمرير للانتقال إلى القسم التالي ↓": "Keep scrolling to visit the next section ↓",
      "لا توجد وظائف منشورة حاليًا": "No jobs are currently posted",
      "لا توجد مشاريع منشورة حاليًا": "No projects are currently posted",
      "لا توجد فعاليات منشورة حاليًا": "No events are currently posted",
      "أهلًا بعودتك إلى سعي.": "Welcome back to Saei.",
      "أنا مُرشد، أهلًا فيك!": "I'm Murshid. Welcome!",
      "خصوصيتك محفوظة": "Your privacy is protected",
      "إعادة إرسال تأكيد البريد": "Resend confirmation email",
      "جارٍ الانتقال إلى حسابك…": "Opening your account…",
      "فكرتك / الفريق المناسب": "Your idea / The right team",
      "عندك فكرة؟ خلّينا نبنيها معًا.": "Have an idea? Let’s build it together.",
      "شارك مشروعك وتواصل مع مستقلين يساعدونك على تنفيذه.": "Share your project and find freelancers who can help you build it.",
      "+ شارك مشروعًا": "+ Share a project",
      "مشاريع المتابَعين أولًا": "Projects from people you follow first",
      "الأعلى ميزانية": "Highest budget",
      "الأقل ميزانية": "Lowest budget",
      "الأقرب تسليمًا": "Soonest deadline",
      "كل المشاريع": "All projects",
      "برمجة وتطوير": "Software development",
      "تصميم": "Design",
      "تسويق رقمي": "Digital marketing",
      "خدمات مهنية": "Professional services",
      "♡ المفضلة": "♡ Favorites",
      "♡ أضف للمفضلة": "♡ Add to favorites",
      "♥ في المفضلة": "♥ In favorites",
      "مرشد": "Murshid",
      "مُرشد": "Murshid",
      "طلب العمل على المشروع": "Apply to work on the project",
      "ابحث عن مستقلين لفكرتك": "Find freelancers for your idea",
      "فكرتك والمساعدة التي تحتاجها": "Your idea and the help you need",
      "اشرح فكرتك والمهارات التي تبحث عنها…": "Describe your idea and the skills you need…",
      "ما المشروع الذي ترغب بتنفيذه؟": "What project would you like to build?",
      "اذكر خبراتك ومشاريعك السابقة ذات الصلة بهذا المشروع": "Describe your relevant experience and previous projects",
      "أُضيف المشروع إلى المفضلة.": "Project added to favorites.",
      "أُزيل المشروع من المفضلة.": "Project removed from favorites.",
      "عن بُعد": "Remote",
      "في الموقع": "On-site",
      "هجين": "Hybrid",
      "دوام كامل": "Full-time",
      "دوام جزئي": "Part-time",
      "عقد مؤقت": "Temporary contract",
      "مبتدئ": "Beginner",
      "متوسط": "Intermediate",
      "متقدم": "Advanced",
      "متوسط الخبرة": "Mid-level",
      "خبير": "Senior",
      "سعر ثابت": "Fixed price",
      "دورة": "Course",
      "فعالية": "Event",
      "فرصة تدريب": "Internship",
      "ورش العمل": "Workshops",
      "مهارات مهنية": "Career skills",
      "شهاداتي": "My certificates",
      "عرض الشهادة ←": "View certificate →",
      "تاريخ الإكمال": "Completion date",
      "جارٍ تحميل الشهادات…": "Loading certificates…",
      "لا توجد شهادات بعد. ستظهر شهادتك هنا بعد إكمال دورة.": "Your certificates will appear here after you complete a course.",
      "تعذّر تحميل الشهادات. أعد فتح التبويب للمحاولة مجددًا.": "Could not load certificates. Reopen this tab to try again.",
      "إشعارات سعي": "Saei notifications",
      "تحديد الكل كمقروء": "Mark all as read",
      "ما عندك إشعارات حاليًا.": "You have no notifications yet.",
      "تعذّر تحميل الإشعارات. حاول مجددًا.": "Couldn't load notifications. Try again.",
      "تعذّر تحديث الإشعار. حاول مجددًا.": "Couldn't update the notification. Try again.",
      "مرشد سعي": "Saei guide",
      "كيف بقدر أساعدك في سعي؟": "How can I help you with Saei?",
      "افتح القسم ←": "Open section →",
      "اسأل عن سعي…": "Ask about Saei…",
      "سؤالك": "Your question",
      "إرسال": "Send",
      "متابعة": "Follow",
      "تمّ تسجيل الدخول بنجاح": "Signed in successfully",
      "لغة الواجهة": "Interface language"
    }));
    document.documentElement.lang = 'en';
    document.documentElement.dir = 'ltr';
    for (const stylesheet of document.querySelectorAll('link[rel="stylesheet"][href*="bootstrap.rtl.min.css"]')) {
      stylesheet.href = stylesheet.href.replace('bootstrap.rtl.min.css', 'bootstrap.min.css');
    }
    const uiAttributes = ['aria-label', 'placeholder', 'data-label', 'title', 'alt', 'data-val-length', 'data-val-regex', 'data-val-range', 'data-val-phone', 'data-val-url', 'data-val-stringlength', 'data-val-minlength', 'data-val-maxlength', 'data-val-required', 'data-val-email', 'data-val-equalto'];
    const normalize = (value) => value.replace(/\s+/g, ' ').trim();
    const resultKinds = {
      المشاريع: 'project', الوظائف: 'job', الدورات: 'course',
      الفعاليات: 'event', الفرص: 'opportunity'
    };
    function translateGeneratedLabel(text) {
      const unread = /^الإشعارات، (\d+) غير مقروءة$/.exec(text);
      if (unread) return 'Notifications, ' + unread[1] + ' unread';
      const maxLength = /^الحد الأقصى (\d+) حرفًا\.$/.exec(text);
      if (maxLength) return 'Maximum length: ' + maxLength[1] + ' characters.';
      const fileSize = /^(.+) · ([\d.]+) ميغابايت$/.exec(text);
      if (fileSize) return fileSize[1] + ' · ' + fileSize[2] + ' MB';
      const counted = /^(.+) \((\d+)\)$/.exec(text);
      if (counted && translations.has(counted[1])) return translations.get(counted[1]) + ' (' + counted[2] + ')';
      const seat = /^احجز مقعدك · ([\d,.]+) دولار$/.exec(text);
      if (seat) return 'Book your seat · $' + seat[1];
      const fee = /^التقديم والدفع · ([\d,.]+) دولار$/.exec(text);
      if (fee) return 'Apply and pay · $' + fee[1];
      const applied = /^تم التقديم · (.+)$/.exec(text);
      if (applied) return 'Applied · ' + (translations.get(applied[1]) || applied[1]);
      const statusCount = /^(منشور|بانتظار المراجعة|حالات أخرى) · (\d+)$/.exec(text);
      if (statusCount && translations.has(statusCount[1])) return translations.get(statusCount[1]) + ' · ' + statusCount[2];
      const items = /^(\d+) عناصر$/.exec(text);
      if (items) return items[1] + (items[1] === '1' ? ' item' : ' items');
      const state = /^(وظيفة|تدريب|مشروع) · (.+)$/.exec(text);
      if (state && translations.has(state[2])) return ({وظيفة:'Job',تدريب:'Training',مشروع:'Project'})[state[1]] + ' · ' + translations.get(state[2]);
      const records = /^(\d+) سجل$/.exec(text);
      if (records) return records[1] + (records[1] === '1' ? ' record' : ' records');
      const payments = /^(\d+) دفعات مؤكدة · Sandbox$/.exec(text);
      if (payments) return payments[1] + ' confirmed payments · Sandbox';
      const requestCount = /^(?:(\d+) )?(طلب واحد|طلبان|طلبات|طلب) على (وظائف|تدريبات) شركتك$/.exec(text);
      if (requestCount) {
        const total = requestCount[1] || (requestCount[2] === 'طلبان' ? '2' : '1');
        return total + (total === '1' ? ' application' : ' applications') + (requestCount[3] === 'وظائف' ? ' for your jobs' : ' for your training openings');
      }
      const room = /^(\d+\s*\/\s*)(.+)$/.exec(text);
      if (room && translations.has(room[2])) return room[1] + translations.get(room[2]);
      const totals = /^(?:(\d+) )?(فرصة واحدة|فرصتان|فرص|فرصة) · (\d+) منشورة$/.exec(text);
      if (totals) {
        const total = totals[1] || (totals[2] === 'فرصتان' ? '2' : '1');
        return total + (total === '1' ? ' opportunity · ' : ' opportunities · ') + totals[3] + ' published';
      }
      const more = !catalogReady ? [] : [
        [/^(\d+) عناصر في سلتك$/, m => m[1] + ' items in your cart'],
        [/^(دفعة|طلب|محادثة|رسالة|تسجيل|سجل|عنصر) #(\d+)$/, m => ({دفعة:'Payment',طلب:'Order',محادثة:'Conversation',رسالة:'Message',تسجيل:'Registration',سجل:'Record',عنصر:'Item'})[m[1]] + ' #' + m[2]],
        [/^([\d.]+) ساعة · (\d+) دروس$/, m => m[1] + ' hours · ' + m[2] + ' lessons'],
        [/^(\$[\d.,]+) · (?:(\d+) (?:أسبوع|أسابيع)|(أسبوع واحد)|أسبوعان)$/, m => m[1] + ' · ' + (m[2] ? m[2] + ' weeks' : m[3] ? '1 week' : '2 weeks')],
        [/^(\d+) متقدمين$/, m => m[1] + ' applicants'],
        [/^(\d+) من (\d+) دروس$/, m => m[1] + ' of ' + m[2] + ' lessons'],
        [/^(\d+) من (\d+) مختارة$/, m => m[1] + ' of ' + m[2] + ' selected'],
        [/^الدرس (\d+) \/ (\d+)$/, m => 'Lesson ' + m[1] + ' / ' + m[2]],
        [/^(?:([\d.]+) ساعة(?: في المسار)? · )?(\d+) دروس تفاعلية(?: · (.+))?$/, m => (m[1] ? m[1] + ' hours · ' : '') + m[2] + ' interactive lessons' + (m[3] ? ' · ' + (translations.get(m[3]) || m[3]) : '')],
        [/^(وظيفة|تدريب) · (.+)$/, m => ({وظيفة:'Job',تدريب:'Internship'})[m[1]] + ' · ' + m[2].split(' · ').map(part => translations.get(part) || part).join(' · ')],
        [/^صفحة (\d+) من (\d+)$/, m => 'Page ' + m[1] + ' of ' + m[2]],
        [/^([\d.,]+) دولار · (?:(\d+) أسابيع|(أسبوع واحد)|أسبوعان) · (بسعر ثابت|مشروع مستمر)$/, m => '$' + m[1] + ' · ' + (m[2] ? m[2] + ' weeks' : m[3] ? '1 week' : '2 weeks') + ' · ' + (m[4] === 'بسعر ثابت' ? 'Fixed price' : 'Ongoing project')],
        [/^بند #(\d+)$/, m => 'Item #' + m[1]],
        [/^((?:المهارات المطابقة المذكورة في السيرة: (.+?)\. )?)(خبرة مباشرة في تنفيذ مسار عمل مماثل يغطي عدة متطلبات\.|خبرة تنفيذ مباشرة في عدة أجزاء من المتطلبات\.|خبرة تطبيقية في جزء من المتطلبات أو في نموذج أولي مشابه\.|خبرة في أعمال قريبة من المطلوب\.|الأعمال الموثقة في السيرة لا تكفي لإثبات خبرة مرتبطة بالمطلوب\.)(?: مهارات تحتاج تحقق: (.+?)\.)?(?: الطلب غير مكتمل \((\d+)%\)، وترتيبه بعد الطلبات المكتملة\.)?$/, m =>
          (m[2] ? 'Matching skills in the CV: ' + m[2].replaceAll('، ', ', ') + '. ' : '') + ({
            'خبرة مباشرة': 'Direct experience delivering similar work that covers several requirements.',
            'خبرة تنفيذ': 'Direct experience with several parts of the requirements.',
            'خبرة تطبيقية': 'Practical experience with one part of the requirements or a similar prototype.',
            'خبرة في': 'Experience with closely related work.',
            'الأعمال الموثقة': 'The work documented in the CV is not enough to show relevant experience.'
          })[m[3].split(' ').slice(0, 2).join(' ')] + (m[4] ? ' Skills to check: ' + m[4].replaceAll('، ', ', ') + '.' : '') + (m[5] ? ' The application is incomplete (' + m[5] + '%), so it comes after the complete ones.' : '')],
        [/^تم حذف (وظيفة|تدريب|مشروع|دورة|فعالية) «(.+)» من قبل (إدارة سعي|الشركة|صاحب المشروع)، وانتهى (طلبك|تسجيلك)\.$/, m => 'The ' + ({وظيفة:'job',تدريب:'training',مشروع:'project',دورة:'course',فعالية:'event'})[m[1]] + ' “' + m[2] + '” was deleted by ' + ({'إدارة سعي':'Saei administration','الشركة':'the company','صاحب المشروع':'the project owner'})[m[3]] + '. Your ' + (m[4] === 'طلبك' ? 'application' : 'registration') + ' has ended.'],
        [/^تم حذف (وظيفة|تدريب|مشروع) «(.+)» من حسابك من قبل إدارة سعي\.$/, m => 'The ' + ({وظيفة:'job',تدريب:'training',مشروع:'project',دورة:'course',فعالية:'event'})[m[1]] + ' “' + m[2] + '” was deleted from your account by Saei administration.'],
        [/^تم حذف شركة «(.+)» مع وظائفها وتدريباتها من قبل إدارة سعي\.$/, m => 'The company “' + m[1] + '” was deleted with its jobs and training by Saei administration.'],
        [/^مقابلتك ل(وظيفة|تدريب|مشروع) «(.+)»\.$/, m => 'Your interview for the ' + ({وظيفة:'job',تدريب:'training',مشروع:'project'})[m[1]] + ' “' + m[2] + '”.'],
        [/^مقابلتك مع (.+) ل(وظيفة|تدريب|مشروع) «(.+)»\.$/, m => 'Your interview with ' + m[1] + ' for the ' + ({وظيفة:'job',تدريب:'training',مشروع:'project'})[m[2]] + ' “' + m[3] + '”.'],
        [/^وصلتك رسالة من (.+) على سعي\.$/, m => 'You have a message from ' + m[1] + ' on Saei.'],
        [/^سحب متقدّم طلبه على «(.+)»\.$/, m => 'An applicant withdrew from “' + m[1] + '”.'],
        [/^تم عرض (\d+) من أصل (\d+) طلبًا\.(?: تم إخفاء (\d+) طلبات خارج العدد المطلوب\.)?(?: طلبات غير مقيّمة بالذكاء الاصطناعي: (\d+)\.)?$/, m =>
          'Showing ' + m[1] + ' of ' + m[2] + ' applications.' + (m[3] ? ' ' + m[3] + ' outside the requested number are hidden.' : '') + (m[4] ? ' Not assessed by AI: ' + m[4] + '.' : '')],
        [/^(.+) · (\d+)$/, m => translations.has(m[1]) ? translations.get(m[1]) + ' · ' + m[2] : null]
      ];
      for (const [pattern, build] of more) {
        const found = pattern.exec(text);
        const english = found && build(found);
        if (english) return english;
      }
      const result = /^(\d+) من (المشاريع|الوظائف|الدورات|الفعاليات|الفرص) المتاحة$/.exec(text);
      if (result) {
        const [, count, label] = result;
        const noun = resultKinds[label];
        const plural = noun === 'opportunity' ? 'opportunities' : noun + 's';
        return count + ' available ' + (count === '1' ? noun : plural);
      }
      const training = /^(?:(?:مكافأة شهرية ([\d,.]+) دولار|بدون مكافأة شهرية) · )?(?:رسوم التدريب ([\d,.]+) دولار|بدون رسوم تدريب)$/.exec(text);
      if (training) return [
        training[1] ? 'Monthly stipend $' + training[1] : null,
        training[2] ? 'Training fee $' + training[2] : 'No training fee'
      ].filter(Boolean).join(' · ');
      const salary = /^([\d,.]+) دولار \/ شهر$/.exec(text);
      if (salary) return '$' + salary[1] + ' / month';
      const count = /^(\d+) (دورات|وظائف|مشاريع|فعاليات|فرص)$/.exec(text);
      if (count) return count[1] + ' ' + ({دورات:'courses', وظائف:'jobs', مشاريع:'projects', فعاليات:'events', فرص:'opportunities'})[count[2]];
      const price = /^([\d,.]+)\s*دولار$/.exec(text);
      if (price) return '$' + price[1];
      const seatsLeft = /^باقي (\d+) (?:مقاعد|مقعد)$/.exec(text);
      if (seatsLeft) return seatsLeft[1] + " seats left";
      const posted = /^نُشر في\s+(\d{4}-\d{2}-\d{2}(?: \d{2}:\d{2})?)$/.exec(text);
      if (posted) return 'Published ' + posted[1];
      const duration = /^(\d+(?:\.\d+)?)\s*(أيام|أسبوع|أسابيع|أسبوعًا|أشهر|ساعة|ساعات|دقيقة|دقائق|دروس)$/.exec(text);
      if (duration) {
        const units = { أسبوع: 'week', أيام: 'day', أسابيع: 'week', 'أسبوعًا': 'week', أشهر: 'month', ساعة: 'hour', ساعات: 'hour', دقيقة: 'minute', دقائق: 'minute', دروس: 'lesson' };
        return duration[1] + ' ' + units[duration[2]] + (duration[1] === '1' ? '' : 's');
      }
      return null;
    }
    const translate = () => {
      const body = document.body;
      if (!body) return;
      const titled = catalogReady && /^(.+) — (إدارة )?سعي$/.exec(normalize(document.title));
      const pageTitle = translations.get(normalize(document.title)) || (titled && translations.has(titled[1])
        ? translations.get(titled[1]) + (titled[2] ? ' — Saei Admin' : ' — Saei') : null) || (titled && !titled[2] ? titled[1] + ' — Saei' : null);
      if (pageTitle && pageTitle !== document.title) document.title = pageTitle;
      for (const attribute of uiAttributes) {
        body.querySelectorAll('[' + attribute + ']').forEach(element => {
          if (element.closest('[data-user-content], [contenteditable], [translate=no]')) return;
          const original = normalize(element.getAttribute(attribute));
          const english = translations.get(original) || (attribute === 'aria-label' && translateGeneratedLabel(original));
          if (english && english !== element.getAttribute(attribute)) element.setAttribute(attribute, english);
        });
      }
      const walker = document.createTreeWalker(body, NodeFilter.SHOW_TEXT);
      while (walker.nextNode()) {
        const node = walker.currentNode;
        if (!/\p{Script=Arabic}/u.test(node.nodeValue)) continue;
        const owner = node.parentElement;
        if (owner.closest('script, style, textarea, [translate=no], [contenteditable], [data-user-content], .card-publisher, .listing-description, .project-description, .course-description, .card-popup-description, .chat-bubble:not(.chat-interview), .message-content, #profileName, #profileBio, #profileSkills, .listing-card h2, .project-card h2, .course-card h2')) continue;
        const arabic = normalize(node.nodeValue);
        const english = (translations.get(arabic) || translateGeneratedLabel(arabic))?.replace(/←(?=\s*$)/, "→").replace(/^(\s*)→(?=\s*\S)/, "$1←");
        if (!english) continue;
        if (owner.matches('option:not([value])')) owner.setAttribute('value', owner.value);
        node.nodeValue = node.nodeValue.replace(/\S[\s\S]*\S|\S/, () => english);
      }
    };

    let catalogReady = false;
    let scheduled = false;
    const syncTranslations = () => {
      if (scheduled) return;
      scheduled = true;
      requestAnimationFrame(() => {
        scheduled = false;
        translate();
      });
    };
    new MutationObserver(syncTranslations).observe(document.body, {
      subtree: true,
      childList: true,
      characterData: true,
      attributes: true,
      attributeFilter: uiAttributes
    });
    syncTranslations();
    fetch(catalogUrl).then(response => {
      if (!response.ok) throw new Error('English catalog unavailable');
      return response.json();
    }).then(catalog => {
      for (const [source, translated] of Object.entries(catalog)) {
        if (!translations.has(source)) translations.set(source, translated);
      }
      catalogReady = true;
      syncTranslations();
    }).catch(() => {});
  }
})();
