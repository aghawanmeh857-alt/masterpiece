// Session-only company workspace. No authentication or public publishing backend.
(() => {
  const contentStates = { draft: 'مسودة', published: 'منشور', paused: 'متوقف', archived: 'مؤرشف' };
  const applicationStates = { pending: 'جديد', accepted: 'مقبول', rejected: 'مرفوض' };
  const typeLabel = (type) => (type === 'event' ? 'فعالية' : 'درس أكاديمي');
  function createWorkspace() {
    let serial = 20;
    const content = [];
    const applications = [];
    const find = (id) => content.find((item) => item.id === id);
    return {
      content,
      applications,
      find,
      save(record, id) {
        if (!['event', 'course'].includes(record.type) || !contentStates[record.status])
          throw new Error('يرجى مراجعة نوع المنشور وحالته.');
        if (record.title.trim().length < 3 || record.description.trim().length < 10)
          throw new Error('يرجى كتابة عنوان ووصف واضحين.');
        if (!Number.isInteger(record.capacity) || record.capacity < 1 || record.capacity > 10000)
          throw new Error('عدد المقاعد يجب أن يكون بين 1 و10000.');
        if (!Number.isFinite(record.price) || record.price < 0 || record.price > 100000)
          throw new Error('يرجى إدخال سعر صحيح.');
        if (
          record.type === 'event' &&
          (!record.eventDate ||
            Number.isNaN(new Date(record.eventDate).valueOf()) ||
            !record.venue.trim())
        )
          throw new Error('يرجى إدخال موعد ومكان الفعالية.');
        if (
          record.type === 'course' &&
          (!record.instructor.trim() ||
            !record.syllabus.trim() ||
            !Number.isFinite(record.hours) ||
            record.hours < 0.5 ||
            record.hours > 500)
        )
          throw new Error('أكمل بيانات المدرّب والمدة ومحتوى الدرس.');
        if (record.type === 'course' && record.video) {
          let url;
          try {
            url = new URL(record.video);
          } catch {
            throw new Error('أدخل رابط فيديو صحيحًا.');
          }
          if (!['https:', 'http:'].includes(url.protocol))
            throw new Error('رابط الفيديو يجب أن يبدأ بـ https:// أو http://.');
        }
        const old = id ? find(id) : null;
        if (id && !old) throw new Error('المنشور غير موجود.');
        if (old && old.type !== record.type) throw new Error('لا يمكن تغيير نوع المنشور.');
        const accepted = applications.filter(
          (item) => item.contentId === id && item.status === 'accepted'
        ).length;
        if (record.capacity < accepted)
          throw new Error('عدد المقاعد لا يمكن أن يكون أقل من عدد المقبولين.');
        const item = {
          ...record,
          title: record.title.trim(),
          description: record.description.trim(),
          id: old?.id || 'content-' + ++serial
        };
        if (old) Object.assign(old, item);
        else content.unshift(item);
        return item;
      },
      setPublication(id, status) {
        const item = find(id);
        if (!item || !contentStates[status]) throw new Error('تعذّر تغيير حالة النشر.');
        item.status = status;
      },
      review(id, status) {
        const application = applications.find((item) => item.id === id);
        if (!application || !applicationStates[status]) throw new Error('الطلب غير موجود.');
        const item = find(application.contentId);
        if (status === 'accepted' && application.status !== 'accepted') {
          if (item.status === 'archived')
            throw new Error('أعد تفعيل المنشور قبل قبول طلبات جديدة.');
          if (
            applications.filter(
              (other) => other.contentId === item.id && other.status === 'accepted'
            ).length >= item.capacity
          )
            throw new Error('اكتملت المقاعد المتاحة لهذا المنشور.');
        }
        application.status = status;
      }
    };
  }
  // Also exposed for checks of the company workflow without a browser.
  if (typeof module !== 'undefined' && module.exports) {
    module.exports = { createWorkspace };
    return;
  }

  const iconPaths = {
    overview:
      '<rect x="3" y="3" width="7" height="7" rx="2"/><rect x="14" y="3" width="7" height="7" rx="2"/><rect x="3" y="14" width="7" height="7" rx="2"/><rect x="14" y="14" width="7" height="7" rx="2"/>',
    events:
      '<rect x="3" y="5" width="18" height="16" rx="3"/><path d="M7 3v4m10-4v4M3 11h18m-13 5h2m4 0h2"/>',
    courses: '<path d="M12 5c-3-2-6-2-9-1v15c3-1 6-1 9 1 3-2 6-2 9-1V4c-3-1-6-1-9 1Zm0 0v15"/>',
    published: '<circle cx="12" cy="12" r="9"/><path d="m8 12 3 3 5-6"/>',
    applicants:
      '<circle cx="9" cy="8" r="3"/><path d="M3 21v-3a6 6 0 0 1 12 0v3m1-16a3 3 0 0 1 0 6m3 10v-3a6 6 0 0 0-2-4"/>',
    profile: '<path d="M4 21V5l8-3 8 3v16M2 21h20M8 8h1m6 0h1m-8 4h1m6 0h1m-6 9v-5h4v5"/>'
  };
  const icon = (key) =>
    '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.6" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">' +
    (iconPaths[key] || iconPaths.applicants) +
    '</svg>';
  document.querySelectorAll('#navigation [data-view]').forEach((button) => {
    button.querySelector('.nav-icon').innerHTML = icon(button.dataset.view);
  });
  const model = (window.OfoqFrontend.companyWorkspace ||= createWorkspace());
  const $ = (id) => document.getElementById(id);
  const fields = $('contentForm').elements;
  let current = 'overview',
    editingId = null,
    editingType = 'event',
    reviewingId = null,
    toastTimer;
  const views = {
    companyData: ['بيانات شركتي المحفوظة', 'الإعلانات والطلبات المرتبطة بحساب شركتك.'],
    students: ['الطلاب المسجّلون', 'الطلاب مجمّعون حسب الدورة التابعة لشركتك.'],
    employees: ['الموظفون', 'فريق الشركة والطلبات الوظيفية المقبولة.'],
    companyActivity: [
      'التسجيلات والطلبات',
      'التسجيلات والطلبات المالية المرتبطة بخدمات شركتك فقط.'
    ],
    overview: ['نظرة عامة', 'وظائفك وفرص التدريب والمتقدمون، في مساحة واحدة.'],
    events: ['الفعاليات', 'أنشئ فعاليات شركتك، وحدّث تفاصيلها وتحكّم بنشرها.'],
    courses: ['دروس الأكاديمية', 'شارك خبرة شركتك من خلال دروس ووحدات تعليمية.'],
    applicants: ['المتقدمون', 'راجع طلبات الفعاليات والدروس وحدّد المقبولين.'],
    profile: ['بيانات الشركة', 'عرّف بشركتك وحدّث بيانات التواصل وهويتها.']
  };
  const escape = (value) =>
    String(value).replace(
      /[&<>"']/g,
      (character) =>
        ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' })[character]
    );
  const badge = (state, application = false) =>
    `<span class="company-status ${state}">${(application ? applicationStates : contentStates)[state]}</span>`;
  const button = (text, action, id, className = 'secondary') =>
    `<button class="${className}" data-action="${action}" data-id="${id}">${text}</button>`;
  function toast(text) {
    $('toast').textContent = text;
    $('toast').classList.add('visible');
    clearTimeout(toastTimer);
    toastTimer = setTimeout(() => $('toast').classList.remove('visible'), 4000);
  }
  function show(view, updateHash = true) {
    current = ['companyData', 'overview', 'profile', 'students', 'employees', 'companyActivity'].includes(view)
      ? view
      : 'overview';
    $('companyPeopleView').hidden = !['students', 'employees', 'companyActivity'].includes(current);
    $('companyPeopleSearch').value = '';
    for (const [id, active] of [
      ['overviewView', 'overview'],
      ['companyDataView', 'companyData'],
      ['contentView', ['events', 'courses']],
      ['applicantsView', 'applicants'],
      ['profileView', 'profile']
    ])
      $(id).hidden = Array.isArray(active) ? !active.includes(current) : current !== active;
    $('pageTitle').textContent = $('breadcrumb').textContent = views[current][0];
    $('pageDescription').textContent = views[current][1];
    $('addButton').hidden = !['events', 'courses'].includes(current);
    $('addButton').textContent = current === 'courses' ? '+ درس جديد' : '+ فعالية جديدة';
    document.querySelectorAll('#navigation [data-view]').forEach((item) => {
      if (item.dataset.view === current) item.setAttribute('aria-current', 'page');
      else item.removeAttribute('aria-current');
    });
    $('sidebar').classList.remove('open');
    $('menuButton').setAttribute('aria-expanded', 'false');
    if (updateHash) history.replaceState(null, '', '#' + current);
    if (current === 'companyData') loadCompanyData();
    render();
  }
  async function loadCompanyData() {
    const status = $('companyDataStatus');
    const listings = $('companyDataListings');
    const applications = $('companyDataApplications');
    status.textContent = 'جارٍ تحميل سجلات الشركة…';
    listings.replaceChildren();
    applications.replaceChildren();

    function append(container, text) {
      const row = document.createElement('p');
      row.textContent = text;
      container.append(row);
    }

    try {
      const response = await fetch(new URL('../../CompanyData/Index', location.href), {
        cache: 'no-store'
      });
      if (!response.ok || !response.headers.get('Content-Type')?.includes('application/json')) {
        throw new Error('Company records unavailable');
      }
      const data = await response.json();
      const companyNames = data.companies.filter(Boolean);
      status.textContent = companyNames.join('، ') || 'حسابك غير مرتبط بشركة بعد.';
      for (const [label, rows] of [['وظيفة', data.jobs], ['تدريب', data.internships],
        ['دورة', data.courses], ['فعالية', data.events]]) {
        for (const row of rows) {
          append(listings, [label, row.title, row.status].filter(Boolean).join(' · '));
        }
      }
      if (!listings.children.length) append(listings, 'لا توجد منشورات محفوظة.');
      const app = window.OfoqFrontend;
      const reviewLabels = app.companyReviewLabels;
      for (const [kind, rows] of [['job', data.jobApplications], ['internship', data.internshipApplications]]) {
        for (const request of rows) {
          append(applications, [request.fullName, request.title].filter(Boolean).join(' · '));
          const row = applications.lastElementChild;
          const select = document.createElement('select');
          select.className = 'form-select form-select-sm w-auto d-inline-block ms-2';
          select.setAttribute('aria-label', 'حالة طلب ' + (request.fullName || request.title));
          for (const [value, label] of Object.entries(reviewLabels)) select.add(new Option(label, value));
          select.value = request.status in reviewLabels ? request.status : 'Pending';
          select.addEventListener('change', async () => {
            select.disabled = true;
            try {
              await app.saveCompanyReview(kind, request.applicationId, select.value);
              request.status = select.value;
              status.textContent = 'تم حفظ حالة الطلب.';
            } catch {
              select.value = request.status in reviewLabels ? request.status : 'Pending';
              status.textContent = 'تعذّر حفظ حالة الطلب. حاول مجددًا.';
            } finally { select.disabled = false; }
          });
          row.append(' · ', select);
        if (/^[/]application-documents[/][a-f0-9]{32}[.](pdf|docx?)$/.test(request.resumeUrl || '')) {
          const download = document.createElement('a');
          download.href = request.resumeUrl;
          download.textContent = 'تنزيل السيرة الذاتية ↓';
          row.append(' · ', download);
        }
        }
      }
      if (!applications.children.length) append(applications, 'لا توجد طلبات محفوظة.');
    } catch {
      status.textContent = 'تعذّر تحميل سجلات الشركة. أعد فتح القسم للمحاولة مرة أخرى.';
    }
  }
  function date(value, time = false) {
    return new Intl.DateTimeFormat(
      'ar-JO',
      time ? { dateStyle: 'medium', timeStyle: 'short' } : { dateStyle: 'medium' }
    ).format(new Date(value.length === 10 ? value + 'T12:00:00' : value));
  }
  function renderOverview() {
    const owned = [
      ...(window.OfoqFrontend.companyJobs || []),
      ...(window.OfoqFrontend.companyInternships || [])
    ];
    const requests = window.OfoqFrontend.companyApplications();
    const stats = [
      ['الوظائف', window.OfoqFrontend.companyJobs?.length || 0],
      ['فرص التدريب', window.OfoqFrontend.companyInternships?.length || 0],
      ['الفرص المنشورة', owned.filter((row) => row.status === 'published').length],
      ['المتقدمون', requests.length]
    ];
    $('stats').innerHTML = stats
      .map(
        ([title, total]) =>
          '<article class="stat"><div class="stat-top">' +
          title +
          '</div><strong>' +
          total +
          '</strong></article>'
      )
      .join('');
    $('recentContent').replaceChildren();
    for (const item of owned.slice(0, 4)) {
      const row = document.createElement('div');
      row.className = 'company-row';
      row.textContent = item.title + ' — ' + (item.status === 'published' ? 'منشورة' : 'متوقفة');
      $('recentContent').append(row);
    }
    if (!owned.length)
      $('recentContent').textContent = 'أضف وظيفة أو فرصة تدريب من قسم الوظائف والتدريب.';
    $('pendingApplicants').textContent = requests.length
      ? 'عدد الطلبات: ' + requests.length + ' — راجعها من قسم الوظائف والتدريب.'
      : 'لا توجد طلبات بعد.';
  }
  function labelTable(id) {
    const body = $(id);
    const labels = [...body.closest('table').querySelectorAll('thead th')].map(
      (cell) => cell.textContent
    );
    for (const row of body.rows)
      [...row.cells].forEach((cell, index) => (cell.dataset.label = labels[index]));
  }
  function renderContent() {
    const type = current === 'courses' ? 'course' : 'event';
    const query = $('contentSearch').value.trim().toLowerCase();
    const filtered = model.content.filter(
      (item) =>
        item.type === type &&
        (!$('contentStatus').value || item.status === $('contentStatus').value) &&
        (item.title + ' ' + item.category).toLowerCase().includes(query)
    );
    $('contentCaption').textContent = views[current][0];
    $('dateColumn').textContent = type === 'event' ? 'الموعد' : 'المدرّب / المدة';
    $('contentCount').textContent = filtered.length + ' منشورات';
    $('contentEmpty').hidden = filtered.length > 0;
    $('contentRows').innerHTML = filtered
      .map((item) => {
        const count = model.applications.filter(
          (application) => application.contentId === item.id
        ).length;
        const accepted = model.applications.filter(
          (application) => application.contentId === item.id && application.status === 'accepted'
        ).length;
        const stateAction =
          item.status === 'published'
            ? button('إيقاف النشر', 'pause', item.id)
            : button(item.status === 'draft' ? 'نشر' : 'إعادة النشر', 'publish', item.id);
        return `<tr><td class="content-title"><strong>${escape(item.title)}</strong><small>${escape(item.category)} · ${item.price ? '$' + item.price : 'مجاني'}</small></td><td>${type === 'event' ? escape(date(item.eventDate, true)) : escape(item.instructor) + '<br><small>' + item.hours + ' ساعات</small>'}</td><td>${badge(item.status)}</td><td><button class="count-button" data-action="applications" data-id="${item.id}" aria-label="عرض المتقدمين إلى ${escape(item.title)}">${count} متقدمين</button><br><small class="muted">${accepted} / ${item.capacity} مقاعد محجوزة</small></td><td><div class="row-actions">${button('تعديل', 'edit', item.id)}${stateAction}${item.status !== 'archived' ? button('أرشفة', 'archive', item.id, 'text-button') : ''}</div></td></tr>`;
      })
      .join('');
    labelTable('contentRows');
  }
  function renderApplications() {
    const select = $('applicantContent'),
      selected = select.value;
    select.innerHTML =
      '<option value="">كل المنشورات</option>' +
      model.content
        .map(
          (item) =>
            `<option value="${item.id}">${typeLabel(item.type)} · ${escape(item.title)}</option>`
        )
        .join('');
    select.value = model.find(selected) ? selected : '';
    const query = $('applicantSearch').value.trim().toLowerCase();
    const filtered = model.applications.filter(
      (item) =>
        (!select.value || item.contentId === select.value) &&
        (!$('applicantStatus').value || item.status === $('applicantStatus').value) &&
        (item.name + ' ' + item.skills).toLowerCase().includes(query)
    );
    $('applicantEmpty').hidden = filtered.length > 0;
    $('applicantCount').textContent = filtered.length + ' طلبات';
    $('applicantRows').innerHTML = filtered
      .map(
        (item) =>
          `<tr><td class="applicant-identity"><strong>${escape(item.name)}</strong><small>${escape(item.skills)}</small></td><td class="content-title">${escape(model.find(item.contentId).title)}</td><td>${escape(date(item.date))}</td><td>${badge(item.status, true)}</td><td>${button('عرض الطلب', 'application', item.id)}</td></tr>`
      )
      .join('');
    labelTable('applicantRows');
  }
  addEventListener('ofoq:company-content', renderOverview);
  function render() {
    renderOverview();
    if (['events', 'courses'].includes(current)) renderContent();
    if (current === 'applicants') renderApplications();
    if (['students', 'employees', 'companyActivity'].includes(current)) renderPeople();
  }
  function renderPeople() {
    const app = window.OfoqFrontend;
    const list = $('companyPeopleList');
    const query = $('companyPeopleSearch').value.trim().toLowerCase();
    list.replaceChildren();
    function person(row, target) {
      if (
        query &&
        ![row.name, row.email, row.title, row.courseTitle].join(' ').toLowerCase().includes(query)
      )
        return;
      const item = document.createElement('div');
      item.className = 'company-person';
      const name = document.createElement('strong');
      name.textContent = row.name || 'اسم غير متاح';
      const detail = document.createElement('span');
      detail.textContent = [row.email, row.title].filter(Boolean).join(' · ');
      detail.dir = 'auto';
      item.append(name, detail);
      target.append(item);
    }
    if (current === 'companyActivity') {
      const groups = [
        [
          'تسجيلات فعاليات الشركة',
          app.registrations
            .filter((row) => app.companyOwns('events', row.id))
            .map((row) => ({ ...row, title: row.title }))
        ],
        [
          'طلبات خدمات الشركة',
          (app.orders || []).flatMap((order) =>
            (order.items || [])
              .filter((row) => app.companyOwns(row.kind, row.id))
              .map((row) => ({
                ...order.person,
                title: row.title + ' · ' + (row.price || 0) + ' دولار · ' + order.status
              }))
          )
        ]
      ];
      for (const [heading, rows] of groups) {
        const group = document.createElement('article');
        group.className = 'panel';
        const title = document.createElement('h2');
        title.textContent = heading;
        group.append(title);
        const people = document.createElement('div');
        for (const row of rows) person(row, people);
        if (!people.children.length) {
          if (query) continue;
          const empty = document.createElement('p');
          empty.className = 'muted';
          empty.textContent = 'لا توجد سجلات بعد.';
          people.append(empty);
        }
        group.append(people);
        list.append(group);
      }
    } else if (current === 'students') {
      const courses = new Map(
        model.content.filter((row) => row.type === 'course').map((row) => [String(row.id), row])
      );
      for (const row of [...(app.catalogs.courses || []), ...(app.contentChanges?.courses || [])])
        if (app.companyOwns('courses', row.id)) courses.set(String(row.id), row);
      for (const course of courses.values()) {
        if ((app.removedContent?.courses || []).some((id) => String(id) === String(course.id)))
          continue;
        const group = document.createElement('article');
        group.className = 'panel';
        const heading = document.createElement('h2');
        heading.textContent = course.title;
        const rows = (app.enrollments || []).filter(
          (row) => String(row.courseId) === String(course.id)
        );
        if (
          (app.learning?.enrolled || []).some((id) => String(id) === String(course.id)) &&
          !rows.some((row) => row.email === app.profile.email)
        )
          rows.push({ name: app.profile.name, email: app.profile.email });
        const people = document.createElement('div');
        for (const row of rows)
          person(
            {
              ...row,
              title: (row.status || 'مسجّل') + ' · ' + (row.progress || 0) + '% مكتمل',
              courseTitle: course.title
            },
            people
          );
        if (!people.children.length) {
          if (query) continue;
          const empty = document.createElement('p');
          empty.className = 'muted';
          empty.textContent = 'لا يوجد طلاب مسجّلون في هذه الدورة بعد.';
          people.append(empty);
        }
        const count = document.createElement('small');
        count.textContent = rows.length + ' طلاب مسجّلين';
        group.append(heading, count, people);
        list.append(group);
      }
    } else {
      const staff = document.createElement('article');
      staff.className = 'panel';
      const title = document.createElement('h2');
      title.textContent = 'موظفو الشركة';
      staff.append(title);
      for (const row of app.companyEmployees || []) person(row, staff);
      if (staff.children.length === 1 && !query) {
        const empty = document.createElement('p');
        empty.className = 'muted';
        empty.textContent = 'لا يوجد موظفون مسجّلون بعد.';
        staff.append(empty);
      }
      if (staff.children.length > 1) list.append(staff);
      const jobs = app.companyJobs || [];
      const accepted = app
        .companyApplications()
        .filter((row) => row.kind === 'job' && row.status === 'مقبول');
      if (accepted.length) {
        const group = document.createElement('article');
        group.className = 'panel';
        const heading = document.createElement('h2');
        heading.textContent = 'طلبات وظائف مقبولة';
        group.append(heading);
        const note = document.createElement('p');
        note.className = 'muted';
        note.textContent = 'قبول الطلب لا يعني تسجيل المتقدم موظفًا تلقائيًا.';
        group.append(note);
        const people = document.createElement('div');
        for (const row of accepted)
          person(
            {
              name: row.name || app.profile.name,
              email: row.email || app.profile.email,
              title: row.title
            },
            people
          );
        if (people.children.length) {
          group.append(people);
          list.append(group);
        }
      }
    }
    if (!list.children.length) {
      const empty = document.createElement('p');
      empty.className = 'panel muted';
      empty.textContent = query ? 'لا توجد نتائج تطابق بحثك.' : 'لا توجد سجلات لعرضها حاليًا.';
      list.append(empty);
    }
  }
  $('companyPeopleSearch').addEventListener('input', renderPeople);
  window.addEventListener('ofoq:company-content', () => {
    if (['students', 'employees', 'companyActivity'].includes(current)) renderPeople();
  });
  function openEditor() {
    toast('الدورات والورش والفعاليات يديرها أدمن الموقع.');
  }
  function openApplication(id) {
    const application = model.applications.find((item) => item.id === id);
    if (!application) return;
    reviewingId = id;
    $('applicantName').textContent = application.name;
    $('applicantSkills').textContent = application.skills;
    $('applicationTitle').textContent = model.find(application.contentId).title;
    $('applicationMessage').textContent = application.message;
    $('applicationEmail').textContent = application.email;
    $('applicationState').innerHTML = badge(application.status, true);
    $('acceptApplicant').disabled = application.status === 'accepted';
    $('rejectApplicant').disabled = application.status === 'rejected';
    if (!$('applicantDialog').open) $('applicantDialog').showModal();
  }
  document.addEventListener('click', (event) => {
    const target = event.target.closest('button');
    if (!target) return;
    if (target.dataset.view) {
      $('contentSearch').value = '';
      $('contentStatus').value = '';
      show(target.dataset.view);
    }
    if (target.dataset.create) openEditor(target.dataset.create);
    if (target.dataset.close) $(target.dataset.close).close();
    const { action, id } = target.dataset;
    if (['edit', 'pause', 'publish', 'archive', 'application'].includes(action)) return;
    if (action === 'edit') openEditor(model.find(id).type, id);
    if (action === 'application') openApplication(id);
    if (action === 'applications') {
      $('applicantSearch').value = '';
      $('applicantStatus').value = '';
      show('applicants');
      $('applicantContent').value = id;
      renderApplications();
    }
    const nextState = { pause: 'paused', publish: 'published', archive: 'archived' }[action];
    if (nextState) {
      model.setPublication(id, nextState);
      render();
      toast('حالة المنشور الآن: ' + contentStates[nextState] + ' · داخل المعاينة');
    }
  });
  $('contentForm').addEventListener('input', (event) => {
    event.target.setCustomValidity?.('');
    $('editorError').textContent = '';
  });
  $('contentForm').addEventListener('submit', (event) => event.preventDefault());
  for (const [id, state] of [
    ['acceptApplicant', 'accepted'],
    ['rejectApplicant', 'rejected']
  ])
    $(id).addEventListener('click', () => {
      try {
        model.review(reviewingId, state);
        openApplication(reviewingId);
        render();
        toast(state === 'accepted' ? 'تم قبول الطلب في المعاينة.' : 'تم رفض الطلب في المعاينة.');
      } catch (error) {
        toast(error.message);
        $('applicationState').textContent = error.message;
      }
    });
  const companyForm = $('companyForm');
  const companyName = window.OfoqFrontend.user.companyName;
  if (companyName) {
    companyForm.elements.companyName.value = companyName;
    for (const label of document.querySelectorAll('[data-company-name]')) {
      label.textContent = companyName;
    }
  }
  const companyFields = ['companyName', 'email', 'industry', 'location', 'bio'];
  let companyValues = Object.fromEntries(
    companyFields.map((key) => [key, companyForm.elements[key].value])
  );
  const companyDetails = document.createElement('article');
  companyDetails.className = 'panel company-details-card';
  companyDetails.innerHTML =
    '<div class="panel-heading"><h2>هوية الشركة</h2><button type="button" class="primary" id="editCompanyData">تعديل البيانات</button></div><dl class="company-details-fields"></dl>';
  companyForm.before(companyDetails);
  const companyDialog = document.createElement('dialog');
  companyDialog.id = 'companyProfileDialog';
  companyDialog.setAttribute('aria-labelledby', 'companyProfileDialogTitle');
  companyDialog.innerHTML =
    '<div class="dialog-heading"><h2 id="companyProfileDialogTitle">تعديل بيانات الشركة</h2><button type="button" class="icon-button" aria-label="إغلاق">×</button></div>';
  companyForm.classList.remove('panel');
  companyForm.querySelector('h2').remove();
  companyForm.querySelector('[type="submit"]').textContent = 'حفظ التغييرات';
  document.body.append(companyDialog);
  companyDialog.append(companyForm);
  function renderCompanyDetails() {
    const fields = companyDetails.querySelector('dl');
    fields.replaceChildren();
    for (const [key, label] of [
      ['companyName', 'اسم الشركة'],
      ['email', 'البريد الإلكتروني للعمل'],
      ['industry', 'المجال'],
      ['location', 'الموقع'],
      ['bio', 'نبذة عن الشركة']
    ]) {
      const group = document.createElement('div');
      if (key === 'bio') group.className = 'company-details-wide';
      const term = document.createElement('dt');
      term.textContent = label;
      const value = document.createElement('dd');
      value.textContent = companyValues[key];
      value.dir = 'auto';
      group.append(term, value);
      fields.append(group);
    }
  }
  const editCompanyButton = companyDetails.querySelector('button');
  const saveCompanyButton = companyForm.querySelector('[type="submit"]');
  const companyProfileStatus = document.createElement('p');
  companyProfileStatus.className = 'form-error';
  companyProfileStatus.setAttribute('role', 'alert');
  saveCompanyButton.before(companyProfileStatus);
  editCompanyButton.addEventListener('click', () => {
    companyProfileStatus.textContent = '';
    for (const key of companyFields) {
      companyForm.elements[key].value = companyValues[key];
      companyForm.elements[key].setCustomValidity('');
    }
    companyDialog.showModal();
    companyForm.elements.companyName.focus();
  });
  companyDialog.querySelector('button').addEventListener('click', () => {
    if (!saveCompanyButton.disabled) companyDialog.close();
  });
  companyDialog.addEventListener('cancel', (event) => {
    if (saveCompanyButton.disabled) event.preventDefault();
  });
  companyDialog.addEventListener('close', () => editCompanyButton.focus());
  renderCompanyDetails();
  companyForm.addEventListener('input', (event) => {
    event.target.setCustomValidity('');
    companyProfileStatus.textContent = '';
  });
  companyForm.addEventListener('submit', async (event) => {
    event.preventDefault();
    if (saveCompanyButton.disabled) return;
    const form = event.currentTarget;
    for (const field of form.querySelectorAll('[required]'))
      if (!field.value.trim()) field.setCustomValidity('يرجى تعبئة هذا الحقل.');
    if (!form.reportValidity()) return;
    const values = Object.fromEntries(companyFields.map((key) => [key, form.elements[key].value.trim()]));
    const user = window.OfoqFrontend.user;
    const nameChanged = values.companyName !== user.companyName;
    if (nameChanged) {
      saveCompanyButton.disabled = true;
      companyProfileStatus.textContent = 'جارٍ حفظ اسم الشركة…';
      try {
        const response = await fetch(new URL('../../CompanyData/UpdateName', location.href), {
          method: 'POST',
          redirect: 'error',
          body: new URLSearchParams({
            companyName: values.companyName,
            __RequestVerificationToken: user.companyNameToken || ''
          })
        });
        if (!response.headers.get('Content-Type')?.includes('application/json')) throw new Error();
        const result = await response.json();
        if (!response.ok) throw new Error(result.message);
        user.companyName = values.companyName = result.companyName;
      } catch (error) {
        companyProfileStatus.textContent = error.message || 'تعذّر حفظ اسم الشركة. حاول مرة ثانية.';
        return;
      } finally {
        saveCompanyButton.disabled = false;
      }
    }
    document
      .querySelectorAll('[data-company-name]')
      .forEach((item) => (item.textContent = values.companyName));
    for (const [id, key] of [
      ['companyIndustry', 'industry'],
      ['companyLocation', 'location'],
      ['companyBio', 'bio']
    ])
      $(id).textContent = form.elements[key].value.trim();
    window.OfoqFrontend.companyProfile = { name: values.companyName, bio: values.bio };
    companyValues = values;
    renderCompanyDetails();
    companyDialog.close();
    toast(nameChanged ? 'تم حفظ اسم الشركة.' : 'تم تحديث بيانات الشركة في هذه الجلسة.');
  });
  for (const id of ['contentSearch', 'contentStatus'])
    $(id).addEventListener(id === 'contentSearch' ? 'input' : 'change', renderContent);
  for (const id of ['applicantSearch', 'applicantContent', 'applicantStatus'])
    $(id).addEventListener(id === 'applicantSearch' ? 'input' : 'change', renderApplications);
  $('addButton').addEventListener('click', () =>
    openEditor(current === 'courses' ? 'course' : 'event')
  );
  $('emptyCreate').addEventListener('click', () =>
    openEditor(current === 'courses' ? 'course' : 'event')
  );
  $('menuButton').addEventListener('click', () => {
    const open = $('sidebar').classList.toggle('open');
    $('menuButton').setAttribute('aria-expanded', String(open));
  });
  document.addEventListener('keydown', (event) => {
    if (event.key === 'Escape') {
      $('sidebar').classList.remove('open');
      $('menuButton').setAttribute('aria-expanded', 'false');
    }
  });
  function theme(value) {
    const dark = value === 'dark';
    document.documentElement.dataset.theme = dark ? 'dark' : 'light';
    document.documentElement.style.colorScheme = dark ? 'dark' : 'light';
    $('themeToggle').textContent = dark ? '☀ الوضع النهاري' : '☾ الوضع الليلي';
    document.querySelector('meta[name="theme-color"]').content = dark ? '#0b1526' : '#f3f6fb';
    const url = new URL(location.href);
    url.searchParams.set('theme', dark ? 'dark' : 'light');
    history.replaceState(null, '', url);
    document.querySelectorAll('a[href]').forEach((link) => {
      const target = new URL(link.href, location.href);
      if (target.origin === location.origin && target.pathname.endsWith('.html')) {
        target.searchParams.set('theme', dark ? 'dark' : 'light');
        link.href = target.href;
      }
    });
  }
  $('themeToggle').addEventListener('click', () =>
    theme(document.documentElement.dataset.theme === 'dark' ? 'light' : 'dark')
  );
  $('today').textContent = new Intl.DateTimeFormat('ar-JO', {
    dateStyle: 'long',
    timeZone: 'Asia/Amman'
  }).format(new Date());
  $('year').textContent = new Date().getFullYear();
  theme(new URLSearchParams(location.search).get('theme'));
  show(location.hash.slice(1), false);
  window.addEventListener('hashchange', () => show(location.hash.slice(1), false));
})();
