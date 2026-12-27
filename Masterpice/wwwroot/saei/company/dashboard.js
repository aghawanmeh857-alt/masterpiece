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
    jobs: '<rect x="2" y="7" width="20" height="14" rx="2"/><path d="M8 7V4h8v3M2 12q10 5 20 0M12 12v4"/>',
    students: '<path d="m2 8 10-5 10 5-10 5L2 8Zm4 2v7l6 4 6-4v-7M22 8v8"/>',
    sent: '<path d="M21 3 3 10l7 4 4 7 7-18Zm0 0L10 14"/>',
    employees: '<circle cx="12" cy="7" r="4"/><path d="M4 21a8 7 0 0 1 16 0"/>',
    companyActivity: '<rect x="5" y="4" width="14" height="17" rx="2"/><rect x="9" y="2" width="6" height="4" rx="1"/><path d="M9 11h6m-6 5h4"/>',
    companyData: '<path d="M3 7h18v14H3zM3 7V4h7l3 3M8 13h8"/>',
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
    students: ['المتدربون', 'المقبولون في التدريب والمتدربون الحاليون.'],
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
    document.querySelectorAll('#navigation button').forEach((item) => {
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
          if (request.experience) row.append(' · الخبرة: ', request.experience);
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
  function overviewRow(title, subtitle, status, section, symbol) {
    const row = document.createElement('button');
    row.type = 'button';
    row.className = 'company-row';
    row.dataset.companyOpen = section;
    const mark = document.createElement('span');
    mark.className = 'overview-icon';
    if (symbol) mark.innerHTML = icon(symbol);
    else mark.textContent = title.trim().slice(0, 1);
    const copy = document.createElement('span');
    const name = document.createElement('strong');
    name.textContent = title;
    const note = document.createElement('small');
    note.textContent = subtitle;
    copy.append(name, note);
    const badge = document.createElement('span');
    badge.className = 'overview-state';
    badge.textContent = status;
    if (status === 'منشورة' || status === 'مقبول') badge.classList.add('positive');
    row.append(mark, copy, badge);
    return row;
  }

  function renderOverview() {
    const app = window.OfoqFrontend;
    const jobs = app.companyJobs || [];
    const internships = app.companyInternships || [];
    const owned = [...jobs, ...internships].sort((a,b)=>String(b.date).localeCompare(String(a.date)));
    const requests = app.companyApplications().sort((a,b)=>String(b.date).localeCompare(String(a.date)));
    const stats = [
      ['الوظائف', jobs.length, 'jobs'],
      ['فرص التدريب', internships.length, 'students'],
      ['الفرص المنشورة', owned.filter(row => row.status === 'published').length, 'sent'],
      ['المتقدمون', requests.length, 'applicants']
    ];
    $('stats').innerHTML = stats.map(([title, total, symbol]) =>
      '<article class="stat"><span class="overview-icon">' + icon(symbol) +
      '</span><div class="stat-top">' + title + '</div><strong>' + total + '</strong></article>'
    ).join('');
    $('stats').querySelectorAll('.stat').forEach((tile,index)=>{
      tile.dataset.companyOpen = ['jobs','internships','jobs','applicants'][index];
      tile.tabIndex = 0;
      tile.setAttribute('role','button');
      tile.style.cursor = 'pointer';
      tile.onkeydown = event => {
        if (['Enter',' '].includes(event.key)) {event.preventDefault();tile.click()}
      };
    });
    const modes = { remote: 'عن بُعد', onsite: 'في الموقع', hybrid: 'هجين' };
    const posts = $('recentContent');
    posts.replaceChildren();
    for (const item of owned.slice(0, 4)) {
      const job = jobs.includes(item);
      const text = [job ? 'وظيفة' : 'تدريب', modes[item.location] || item.location,item.date].filter(Boolean).join(' · ');
      posts.append(overviewRow(item.title, text, item.status === 'published' ? 'منشورة' : 'متوقفة',
        job ? 'jobs' : 'internships', job ? 'jobs' : 'students'));
    }
    if (!owned.length) posts.textContent = 'أضف وظيفة أو فرصة تدريب لتظهر هنا.';
    const applicants = $('pendingApplicants');
    applicants.replaceChildren();
    for (const request of requests.slice(0, 4)) {
      applicants.append(overviewRow(request.name || 'متقدّم', [request.title,request.date?.slice(0,10)].filter(Boolean).join(' · '), request.status || 'جديد', 'applicants'));
    }
    if (!requests.length) applicants.textContent = 'لا توجد طلبات بعد.';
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
      const avatar = document.createElement(row.avatar ? 'img' : 'span');
      avatar.style.cssText = 'display:inline-grid;place-items:center;width:42px;height:42px;border-radius:50%;background:#10263f;color:white;object-fit:cover';
      if (row.avatar) { avatar.src = row.avatar; avatar.alt = ''; }
      else avatar.textContent = name.textContent.trim()[0] || '';
      item.append(avatar,name, detail);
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
    } else {
      const training = current === 'students';
      const confirmed = training ? 'بدأ التدريب' : 'تم التعيين';
      const rows = app.companyApplications().filter(row => row.kind === (training ? 'internship' : 'job'));
      for (const state of [confirmed, 'مقبول']) {
        const group = document.createElement('article');
        group.className = 'panel';
        const title = document.createElement('h2');
        group.append(title);
        let count = 0;
        for (const row of rows.filter(r => r.status === state)) {
          const entry = document.createElement('div');
          person(row,entry);
          if (!entry.childElementCount) continue;
          count++;
          entry.firstChild.dataset.userContent = '';
          const meta = document.createElement('p');
          meta.textContent = state;
          entry.append(meta);
          if (row.reviewedAt) {
            const date = document.createElement('time');
            date.textContent = String(row.reviewedAt).slice(0,10);
            entry.append(date);
          }
          if (state === 'مقبول') {
            const button = document.createElement('button');
            button.type = 'button';
            button.className = 'primary';
            button.textContent = training ? 'تأكيد بدء التدريب' : 'تأكيد التعيين';
            button.onclick = async () => {
              if (button.disabled || !confirm(button.textContent + ' — ' + row.name + '?')) return;
              button.disabled = true;
              button.setAttribute('aria-busy','true');
              try {
                await app.saveCompanyReview(row.kind,row.applicationId.slice(row.kind.length+1),training ? 'Started' : 'Hired');
                renderPeople();
                toast(confirmed);
              } catch(error) {
                toast(error.message);
                button.disabled = false;
                button.removeAttribute('aria-busy');
              }
            };
            entry.append(button);
          }
          group.append(entry);
        }
        title.textContent = state === 'مقبول' ? 'المقبولون' : training ? 'المتدربون' : 'الموظفون';
        title.append(document.createElement('span'));
        title.lastChild.textContent = ' (' + count + ')';
        if (!count) {
          const empty = document.createElement('p');
          empty.textContent = 'لا توجد سجلات لعرضها حاليًا.';
          group.append(empty);
        }
        list.append(group);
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
  const companyFields = ['companyName', 'email', 'industry', 'location', 'phone', 'websiteUrl', 'contactPerson', 'bio'];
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
      ['phone', 'هاتف الشركة'],
      ['websiteUrl', 'الموقع الإلكتروني (اختياري)'],
      ['contactPerson', 'مسؤول التواصل'],
      ['bio', 'نبذة عن الشركة']
    ]) {
      if (!companyFields.includes(key)) continue;
      const group = document.createElement('div');
      if (key === 'bio') group.className = 'company-details-wide';
      const term = document.createElement('dt');
      term.textContent = label;
      const value = document.createElement('dd');
      value.dataset.userContent = '';
      value.textContent = companyValues[key] || '—';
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
  editCompanyButton.disabled = true;
  const profileState = document.createElement('p');
  profileState.setAttribute('role','status');
  const upload = document.createElement('input');
  upload.type = 'file';
  upload.accept = 'image/png,image/jpeg,image/webp';
  upload.hidden = true;
  const logoButton = document.createElement('button');
  logoButton.type = 'button';
  logoButton.className = 'secondary';
  logoButton.textContent = 'تغيير شعار الشركة';
  logoButton.onclick = () => upload.click();
  function showLogo(url) {
    if (!url?.startsWith('/') || url.startsWith('//')) return;
    for (const badge of document.querySelectorAll('.company-profile-preview .company-symbol,.workspace-account .admin-avatar,.company-details-card .profile-logo')) {
      const img = document.createElement('img');
      img.src = url;
      img.alt = '';
      img.style.cssText = 'width:100%;height:100%;object-fit:contain';
      badge.replaceChildren(img);
    }
  }
  const companyLogo = document.createElement('span');
  companyLogo.className = 'profile-logo';
  companyLogo.style.cssText = 'display:inline-block;width:64px;height:64px;vertical-align:middle;margin-inline-end:12px';
  companyLogo.dataset.userContent = '';
  companyLogo.textContent = companyName?.[0] || '';
  companyDetails.append(companyLogo,logoButton,upload,profileState);
  upload.onchange = async () => {
    const image = upload.files[0];
    if (!image || logoButton.disabled) return;
    const data = new FormData();
    data.append('image', image);
    logoButton.disabled = true;
    profileState.textContent = 'جارٍ الحفظ…';
    try {
      const response = await fetch(new URL('../../CompanyData/Logo',location.href), {
        method:'POST',redirect:'error',body:data,headers:{RequestVerificationToken:window.OfoqFrontend.user.requestToken}
      });
      if (!response.ok) throw new Error();
      showLogo((await response.json()).logoUrl);
      profileState.textContent = 'تم تحديث الشعار.';
    } catch { profileState.textContent = 'تعذّر رفع الشعار. اختر صورة PNG أو JPG أو WebP بحد أقصى 2 ميغابايت.'; }
    finally { logoButton.disabled = false; upload.value = ''; }
  };
  async function loadProfile() {
    profileState.textContent = 'جارٍ التحميل…';
    try {
      const response = await fetch(new URL('../../CompanyData/Profile',location.href), {cache:'no-store',redirect:'error'});
      if (!response.ok) throw new Error();
      const data = await response.json();
      for (const key of companyFields) companyValues[key] = data[key] || '';
      for (const [id,key] of [['companyIndustry','industry'],['companyLocation','location'],['companyBio','bio']]) {
        $(id).dataset.userContent = '';
        $(id).textContent = companyValues[key];
      }
      showLogo(data.logoUrl);
      renderCompanyDetails();
      profileState.textContent = '';
      editCompanyButton.disabled = false;
    } catch {
      const retry = document.createElement('button');
      retry.type = 'button';
      retry.textContent = 'إعادة المحاولة';
      retry.onclick = loadProfile;
      profileState.replaceChildren('تعذّر تحميل ملف الشركة.',retry);
    }
  }
  loadProfile();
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
    const nameChanged = companyFields.some(key => values[key] !== companyValues[key]);
    if (nameChanged) {
      saveCompanyButton.disabled = true;
      companyProfileStatus.textContent = 'جارٍ الحفظ…';
      try {
        const response = await fetch(new URL('../../CompanyData/UpdateName', location.href), {
          method: 'POST',
          redirect: 'error',
          body: new URLSearchParams({
            ...values,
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
    toast(nameChanged ? 'تم تحديث بيانات الشركة.' : 'لا توجد تغييرات.');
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
    $('themeToggle').setAttribute('aria-label', dark ? 'الوضع النهاري' : 'الوضع الليلي');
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
