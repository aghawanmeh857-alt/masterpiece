// Show saved records and keep progress from the current learning session.
(() => {
  function activityRows(app, root, theme = 'light') {
    const url = (href) => {
      try {
        const result = new URL(href, root);
        if (
          result.origin !== new URL(root).origin ||
          !['http:', 'https:'].includes(result.protocol)
        )
          return null;
        result.searchParams.set('theme', theme);
        return result.href;
      } catch {
        return null;
      }
    };
    const labels = { job: 'طلب وظيفة', internship: 'طلب تدريب', project: 'طلب مشروع' };
    const userKey = String(app.profile?.userKey || app.profile?.email || '').toLowerCase();
    const belongs = (item) => !userKey || !item.userKey || String(item.userKey).toLowerCase() === userKey;
    const rows = (app.applications || []).filter(belongs).map((item) => ({
      title: item.title,
      type: item.kind,
      label: labels[item.kind] || 'طلب تقديم',
      status: item.status || 'قيد المراجعة',
      date: item.date,
      href: url(item.href)
    }));
    const learning = app.learning || { enrolled: [], progress: {} };
    const courses = new Map((app.catalogData?.courses || app.courses || []).map((course) => [String(course.id), course]));
    for (const item of (app.enrollments || []).filter(belongs)) {
      const id = String(item.courseId ?? item.id);
      const course = courses.get(id);
      const lessonCount = course?.syllabus?.length || 0;
      const completed = new Set(
        (learning.progress?.[id] || []).filter(
          (index) => Number.isInteger(index) && index >= 0 && index < lessonCount
        )
      ).size;
      const percent = lessonCount ? Math.round((completed / lessonCount) * 100) : item.progress;
      rows.push({
        title: item.title || course?.title || 'دورة تعليمية',
        type: 'course',
        cover: course?.coverImage?.url || course?.imageUrl || item.coverImage?.url || item.imageUrl,
        label: 'دورة',
        status: percent === 100 || ['Completed', 'مكتملة'].includes(item.status) ? 'مكتملة' : 'مسجّل',
        date: item.date,
        percent,
        href: url('Academy/Course/course.html?id=' + encodeURIComponent(id))
      });
    }
    for (const item of (app.registrations || []).filter(belongs))
      rows.push({
        title: item.title,
        type: 'event',
        label: 'فعالية',
        status: 'تم التسجيل',
        date: item.date,
        href: url(item.href)
      });
    for (const item of (app.ideas || []).filter((idea) => idea.ownerUserId === app.profile.userKey))
      rows.push({
        title: item.title,
        type: 'post',
        label: 'منشور مشروع',
        status: 'منشور',
        date: item.createdAt || item.date,
        href: url('Freelance/Owner/owner.html?id=' + encodeURIComponent(item.id))
      });
    return rows;
  }
  if (typeof module !== 'undefined' && module.exports) {
    module.exports = { activityRows };
    return;
  }
  const panel = document.getElementById('profileActivity');
  if (!panel) return;
  // Publisher profiles never expose the current visitor's private activity.
  if (new URLSearchParams(location.search).has('user')) {
    panel.hidden = true;
    return;
  }
  const root = new URL('../../', location.href);
  const node = (tag, text, className) => {
    const element = document.createElement(tag);
    if (text !== undefined) element.textContent = text;
    if (className) element.className = className;
    return element;
  };
  const definitions = [
    [
      'activity',
      'كل نشاطي',
      'تابع تسجيلاتك وحالات طلباتك المحفوظة في حسابك.',
      'Account/Dashboard/dashboard.html',
      () => true
    ],
    [
      'courses',
      'دوراتي',
      'الدورات التي اشتريتها أو التحقت بها، مع متابعة تقدّمك.',
      'Academy/academy.html',
      (row) => row.type === 'course'
    ],
    [
      'jobs',
      'طلبات الوظائف',
      'الوظائف التي قدّمت عليها وحالة كل طلب.',
      'Jobs/jobs.html',
      (row) => row.type === 'job'
    ],
    [
      'internships',
      'طلبات التدريب',
      'فرص التدريب التي قدّمت عليها وحالة الطلبات.',
      'Internships/internships.html',
      (row) => row.type === 'internship'
    ],
    [
      'applications',
      'طلبات المشاريع',
      'المشاريع التي قدّمت لتنفيذها.',
      'Freelance/freelance.html',
      (row) => row.type === 'project'
    ],
    [
      'events',
      'فعالياتي',
      'الفعاليات التي سجلت فيها.',
      'Events/events.html',
      (row) => row.type === 'event'
    ],
    [
      'posts',
      'مشاريعي المنشورة',
      'أفكار المشاريع التي نشرتها وتستطيع تعديلها.',
      'Freelance/freelance.html#shareTitle',
      (row) => row.type === 'post'
    ]
  ];
  const panels = [];
  for (const [id, title, description, href, matches] of definitions) {
    const section = node('section', undefined, 'account-panel profile-section');
    section.id = 'profile-' + id;
    section.dataset.profileSection = id;
    const heading = node('h2', title);
    heading.id = section.id + '-title';
    section.setAttribute('aria-labelledby', heading.id);
    section.append(heading, node('p', description, 'profile-section-description'));
    const count = node('p', undefined, 'profile-section-count');
    count.setAttribute('role', 'status');
    const list = node('div', undefined, 'profile-activity-list');
    section.append(count, list);
    panel.before(section);
    panels.push({ id, section, list, count, href, matches });
  }
  panel.remove();
  function render() {
    const rows = activityRows(
      window.OfoqFrontend,
      root.href,
      document.documentElement.dataset.theme || 'light'
    );
    for (const entry of panels) {
      const app = window.OfoqFrontend;
      const key = String(app.profile.userKey || app.profile.email || '').toLowerCase();
      const items =
        entry.id === 'activity'
          ? rows.concat((app.activity || [])
              .filter((row) => !['application', 'enrollment', 'registration'].includes(row.type) &&
                (!row.person?.userKey || String(row.person.userKey).toLowerCase() === key))
              .map((row) => ({
                title: row.title,
                label: 'نشاط',
                date: row.date,
                status: row.detail || 'تم'
              })))
              .sort((left, right) => (Date.parse(right.date) || 0) - (Date.parse(left.date) || 0))
          : rows.filter(entry.matches);
      entry.section.dataset.count = String(items.length);
      if (entry.id === 'activity') {
        const preview = document.getElementById('activityPreviewList');
        preview.replaceChildren();
        for (const item of items.slice(0, 3)) {
          const row = node('article', undefined, 'activity-preview-row');
          row.append(node('h3', item.title), node('p', item.status), node('small', item.label));
          preview.append(row);
        }
        if (!items.length) preview.append(node('p', 'ستظهر هنا آخر طلباتك وتحديثاتها.', 'demo-note'));
      }
      entry.count.textContent = items.length === 1 ? 'عنصر واحد' : items.length + ' عناصر';
      entry.list.replaceChildren();
      if (!items.length) {
        const empty = node('div', undefined, 'profile-section-empty');
        empty.append(
          node('span', '◇', 'profile-empty-icon'),
          node('h3', 'لا توجد عناصر في هذا القسم بعد'),
          node('p', 'عندما تتفاعل مع هذا القسم ستظهر بياناتك هنا.')
        );
        const link = node('a', 'استكشف القسم ←', 'btn btn-orange');
        link.href = new URL(entry.href, root).href;
        empty.append(link);
        entry.list.append(empty);
        continue;
      }
      for (const item of items) {
        const card = node('article', undefined, 'profile-activity-card');
        const courseCard = entry.id === 'courses' && item.type === 'course';
        const body = courseCard ? node('div', undefined, 'profile-course-body') : card;
        if (courseCard) {
          card.classList.add('profile-course-card');
          const cover = node('div', undefined, 'profile-course-cover');
          cover.setAttribute('aria-hidden', 'true');
          const fallback = node('span', '▤');
          cover.append(fallback);
          try {
            const source = item.cover && new URL(item.cover, root);
            if (source && source.origin === root.origin && ['https:', 'http:'].includes(source.protocol)) {
              const image = node('img');
              image.alt = '';
              image.loading = 'lazy';
              image.addEventListener('load', () => { fallback.hidden = true; }, { once: true });
              image.addEventListener('error', () => image.remove(), { once: true });
              image.src = source.href;
              cover.append(image);
            }
          } catch {}
          card.append(cover, body);
        } else {
          body.append(node('small', item.label));
        }
        const title = node('h3', item.title);
        title.dir = 'auto';
        title.dataset.userContent = '';
        body.append(title, node('p', item.status, 'profile-activity-state'));
        if (item.percent !== undefined) {
          const progress = node('progress');
          progress.max = 100;
          progress.value = item.percent;
          progress.setAttribute('aria-label', 'تقدّم ' + item.title);
          body.append(progress, node('p', item.percent + '% مكتمل'));
        }
        if (item.href) {
          const link = node(
            'a',
            item.type === 'course' ? 'متابعة التعلّم ←' : 'عرض التفاصيل ←',
            'details-link'
          );
          link.href = item.href;
          body.append(link);
        }
        entry.list.append(card);
      }
    }
    dispatchEvent(new Event('ofoq:profile-activity'));
  }
  addEventListener('pageshow', render);
  addEventListener('saei:profile-updated', render);
  addEventListener('saei:profile-documents', render);
  render();
})();
