(() => {
  const app = window.OfoqFrontend,
    sources = { jobs: (app.companyJobs ||= []), internships: (app.companyInternships ||= []) };
  const labels = { jobs: 'الوظائف', internships: 'فرص التدريب', applicants: 'المتقدمون' };
  const node = (tag, text, cls) => {
    const el = document.createElement(tag);
    if (text !== undefined) el.textContent = String(text);
    if (cls) el.className = cls;
    return el;
  };
  const all = () => [...sources.jobs, ...sources.internships];
  let current = 'jobs',
    saving = false;
  let applicantKind = 'job';
  const applicantFilters = {
    job: { query: '', opportunity: '', status: '' },
    internship: { query: '', opportunity: '', status: '' }
  };
  const panel = node('section');
  panel.id = 'companyJobsPanel';
  panel.hidden = true;
  panel.innerHTML =
    '<div class="company-opportunity-toolbar"><div><h2 id="companyOpportunityTitle"></h2><p id="companyOpportunitySummary" role="status"></p></div><button type="button" class="primary" id="newCompanyOpportunity">+ إضافة فرصة</button></div><div id="companyJobList" class="company-opportunity-grid"></div><div id="companyJobApplicants" class="company-applicant-list"></div>';
  const main = document.getElementById('main');
  main.insertBefore(panel, main.querySelector('footer'));
  const nav = document.getElementById('navigation');
  const navIcons = {
    jobs: '<rect x="3" y="7" width="18" height="14" rx="2"/><path d="M8 7V4h8v3M3 12a21 21 0 0 0 18 0M12 11v4"/>',
    internships: '<path d="m2 8 10-5 10 5-10 5L2 8Zm4 2v7l6 4 6-4v-7M22 8v8"/>',
    applicants:
      '<rect x="5" y="3" width="14" height="18" rx="2"/><circle cx="12" cy="9" r="2.5"/><path d="M8 17a4 4 0 0 1 8 0"/>'
  };
  for (const kind of Object.keys(labels)) {
    const button = node('button', labels[kind]);
    const icon = node('span', undefined, 'nav-icon');
    icon.setAttribute('aria-hidden', 'true');
    icon.innerHTML =
      '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.6" stroke-linecap="round" stroke-linejoin="round">' +
      navIcons[kind] +
      '</svg>';
    button.prepend(icon);
    button.type = 'button';
    button.dataset.companySection = kind;
    if (kind === 'jobs') button.id = 'companyJobsTab';
    nav.insertBefore(button, nav.querySelector('[data-view="companyActivity"]'));
    button.addEventListener('click', () => show(kind));
  }
  const dialog = node('dialog');
  dialog.id = 'companyOpportunityEditor';
  dialog.className = 'company-opportunity-dialog';
  dialog.innerHTML = `<form id="companyJobForm"><div class="dialog-heading"><div><p class="eyebrow">إدارة فرص شركتك</p><h2 id="companyJobEditorTitle"></h2></div><button type="button" class="icon-button" data-company-close aria-label="إغلاق">×</button></div><input name="id" type="hidden"><input name="kind" type="hidden"><div class="company-editor-grid"><label>عنوان الفرصة<input name="title" required minlength="3" maxlength="140"></label><label>اسم الشركة<input name="company" readonly></label><label>المجال<select name="category"><option value="development">برمجة وتطوير</option><option value="design">تصميم</option><option value="marketing">تسويق رقمي</option><option value="career">أخرى</option></select></label><label>نمط العمل<select name="location"><option value="remote">عن بُعد</option><option value="onsite">في الموقع</option><option value="hybrid">هجين</option></select></label><label><span id="companyContractLabel">نوع الدوام</span><select name="itemType"></select></label><label><span id="companyExtraLabel">الخبرة</span><select name="extra"></select></label><label>المقابل الشهري بالدولار<input name="offer" type="number" min="0" max="100000000" step="0.01" placeholder="اختياري"></label><label>آخر موعد للتقديم<input name="deadline" type="date" required></label><label class="company-field-wide">نبذة عن الفرصة<textarea name="description" required minlength="20" maxlength="3000" rows="3"></textarea></label><label class="company-field-wide">المتطلبات — كل متطلب بسطر<textarea name="requirements" required maxlength="3000" rows="3"></textarea></label></div><p id="companyJobStatus" role="status" class="form-error"></p><div class="dialog-actions"><button type="button" class="secondary" data-company-close>إلغاء</button><button type="submit" class="primary">نشر الفرصة</button></div></form>`;
  document.body.append(dialog);
  const form = dialog.querySelector('form'),
    status = dialog.querySelector('#companyJobStatus');
  window.OfoqPublishing.mount(form);
  const feeField = node('label');
  feeField.innerHTML =
    'رسوم التدريب على المتدرّب بالدولار — صفر للمجاني<input name="applicationFee" type="number" min="0" max="100000" step="0.01" value="0"><small>رسوم يدفعها المتدرّب للالتحاق. ضع صفرًا إذا كان التدريب دون رسوم.</small>';
  form.querySelector('.company-editor-grid').append(feeField);
  const options = (field, rows, value) => {
    field.replaceChildren(
      ...rows.map(([key, label]) => {
        const option = node('option', label);
        option.value = key;
        return option;
      })
    );
    if (value) field.value = value;
  };
  function edit(kind, record = null) {
    form.reset();
    status.textContent = '';
    form.elements.kind.value = kind;
    feeField.hidden = kind !== 'internships';
    form.elements.applicationFee.disabled = kind !== 'internships';
    form.elements.applicationFee.value = record?.applicationFee || 0;
    options(
      form.elements.itemType,
      kind === 'jobs'
        ? [
            ['full-time', 'دوام كامل'],
            ['part-time', 'دوام جزئي'],
            ['contract', 'عقد مؤقت']
          ]
        : [
            ['2-months', 'شهران'],
            ['3-months', '3 أشهر'],
            ['6-months', '6 أشهر']
          ],
      record?.itemType
    );
    options(
      form.elements.extra,
      kind === 'jobs'
        ? [
            ['junior', 'مبتدئ'],
            ['mid', 'متوسط الخبرة'],
            ['senior', 'خبير']
          ]
        : [
            ['paid', 'بمقابل مالي'],
            ['unpaid', 'دون مقابل مالي']
          ],
      kind === 'internships' && record ? (record.amount > 0 ? 'paid' : 'unpaid') : record?.extra
    );
    document.getElementById('companyContractLabel').textContent =
      kind === 'jobs' ? 'نوع الدوام' : 'مدة التدريب';
    document.getElementById('companyExtraLabel').textContent =
      kind === 'jobs' ? 'الخبرة المطلوبة' : 'مقابل التدريب';
    document.getElementById('companyJobEditorTitle').textContent =
      (record ? 'تعديل ' : 'إضافة ') + (kind === 'jobs' ? 'وظيفة' : 'فرصة تدريب');
    const companyName = app.user.companyName || '';
    form.elements.company.value = companyName;
    if (record)
      for (const key of [
        'id',
        'title',
        'category',
        'location',
        'deadline',
        'description',
        'requirements'
      ])
        form.elements[key].value = Array.isArray(record[key])
          ? record[key].join('\n')
          : (record[key] ?? '');
    form.elements.offer.value = record?.amount ?? '';
    window.OfoqPublishing.fill(form, record || {});
    const submit = form.querySelector('[type=submit]');
    submit.textContent = record ? 'حفظ التعديلات' : 'نشر الفرصة';
    submit.disabled = !companyName;
    if (!companyName) status.textContent = 'حسابك غير مرتبط باسم شركة محفوظ.';
    dialog.showModal();
    form.elements.title.focus();
  }
  const interviewDate = value => new Intl.DateTimeFormat(window.SaeiDateLocale || 'ar-JO', {
    dateStyle: 'medium', timeStyle: 'short'
  }).format(new Date(value));
  // The date field works in the device's own time.
  const localDateTime = value => {
    const date = new Date(value);
    return new Date(date.getTime() - date.getTimezoneOffset() * 60000).toISOString().slice(0, 16);
  };

  function interviewDialog() {
    const dialog = node('dialog', undefined, 'company-opportunity-dialog interview-editor');
    dialog.setAttribute('aria-labelledby', 'companyInterviewTitle');
    dialog.innerHTML = `<form autocomplete="off"><div class="dialog-heading"><div><h2 id="companyInterviewTitle">تحديد مقابلة</h2><p class="muted" data-person></p></div><button type="button" class="icon-button" data-cancel aria-label="إغلاق">×</button></div><div class="company-editor-grid"><label>موعد المقابلة · بتوقيت جهازك<input name="date" type="datetime-local" required></label><label>منصة الاجتماع<select name="provider"><option value="jitsi">Jitsi — رابط جاهز من الموقع</option><option value="zoom">Zoom — رابط جاهز</option></select></label><label class="company-field-wide" data-zoom hidden>رابط اجتماع Zoom<input name="url" type="url" dir="ltr" maxlength="1500" placeholder="https://zoom.us/j/123456789"></label></div><p class="muted">بعد الحفظ بيوصل المتقدّم إشعار ورسالة فيها الموعد ورابط الانضمام.</p><p role="alert" class="form-error"></p><div class="dialog-actions"><button type="button" class="secondary" data-cancel>إلغاء</button><button type="submit" class="primary">حفظ موعد المقابلة</button></div></form>`;
    const form = dialog.querySelector('form');
    const fields = form.elements;
    const error = form.querySelector('[role=alert]');
    const person = form.querySelector('[data-person]');
    let request;
    const provider = () => {
      const zoom = fields.provider.value === 'zoom';
      form.querySelector('[data-zoom]').hidden = !zoom;
      fields.url.required = zoom;
      fields.url.disabled = !zoom;
    };
    fields.provider.onchange = provider;
    form.oninput = () => { error.textContent = ''; };
    form.querySelectorAll('[data-cancel]').forEach(button => { button.onclick = () => dialog.close(); });
    form.onsubmit = async event => {
      event.preventDefault();
      const save = form.querySelector('[type=submit]');
      if (save.disabled || !form.reportValidity()) return;
      const date = new Date(fields.date.value);
      if (!Number.isFinite(date.getTime()) || date <= new Date()) {
        error.textContent = 'اختر موعدًا في المستقبل.';
        return;
      }
      save.disabled = true;
      try {
        await app.saveCompanyInterview(request, {
          provider: fields.provider.value, date: date.toISOString(), url: fields.url.value
        });
        render();
        document.getElementById('companyOpportunitySummary').textContent = 'تم حفظ المقابلة وظهر الموعد في طلبات المتقدّم.';
      } catch (failure) {
        error.textContent = failure instanceof TypeError ? 'تعذّر حفظ موعد المقابلة.' : failure.message;
      } finally {
        save.disabled = false;
      }
    };
    return {
      dialog,
      open(row) {
        request = row;
        form.reset();
        error.textContent = '';
        person.replaceChildren(node('bdi', row.name || ''), ' · ', node('bdi', row.title || ''));
        person.dataset.userContent = '';
        form.querySelector('h2').textContent = row.interviewAt ? 'تعديل الموعد' : 'تحديد مقابلة';
        const date = row.proposedInterviewAt || row.interviewAt;
        fields.date.value = date ? localDateTime(date) : '';
        fields.provider.value = row.interviewProvider || 'jitsi';
        fields.url.value = row.interviewProvider === 'zoom' ? row.interviewUrl : '';
        provider();
        dialog.showModal();
      }
    };
  }

  function show(kind) {
    current = kind;
    document
      .querySelectorAll('#main>section')
      .forEach((section) => (section.hidden = section !== panel));
    panel.hidden = false;
    document.getElementById('pageTitle').textContent = labels[kind];
    document.getElementById('breadcrumb').textContent = labels[kind];
    document.getElementById('pageDescription').textContent =
      kind === 'applicants'
        ? 'راجع الطلبات الواردة على فرص شركتك.'
        : 'أضف التفاصيل والمتطلبات وملف PDF لفرص شركتك.';
    document.getElementById('addButton').hidden = true;
    nav.querySelectorAll('button').forEach((button) => {
      if (button.dataset.companySection === kind) button.setAttribute('aria-current', 'page');
      else button.removeAttribute('aria-current');
    });
    document.getElementById('sidebar').classList.remove('open');
    document.getElementById('menuButton').setAttribute('aria-expanded', 'false');
    history.replaceState(null, '', '#' + kind);
    render();
  }
  nav.addEventListener('click', (event) => {
    if (event.target.closest('[data-view]')) panel.hidden = true;
  });
  document.addEventListener('click', (event) => {
    const target = event.target.closest('[data-company-open]');
    if (target) {
      show(target.dataset.companyOpen);
      if (target.hasAttribute('data-company-create')) edit(current);
    }
  });
  dialog.querySelectorAll('[data-company-close]').forEach((button) =>
    button.addEventListener('click', () => {
      if (!saving) dialog.close();
    })
  );
  dialog.addEventListener('cancel', (event) => {
    if (saving) event.preventDefault();
  });
  document.getElementById('newCompanyOpportunity').addEventListener('click', () => edit(current));
  form.addEventListener('input', (event) => {
    event.target.setCustomValidity('');
    if (app.user.companyName) status.textContent = '';
  });
  form.addEventListener('submit', async (event) => {
    event.preventDefault();
    const companyName = app.user.companyName;
    if (saving || !companyName) return;
    for (const field of form.querySelectorAll('[required]')) {
      field.value = field.value.trim();
      field.setCustomValidity(field.value ? '' : 'يرجى تعبئة الحقل.');
    }
    if (!form.reportValidity()) return;
    if (form.elements.deadline.value < new Date().toISOString().slice(0, 10)) {
      status.textContent = 'اختر موعدًا للتقديم لم ينتهِ بعد.';
      return;
    }
    const values = Object.fromEntries(new FormData(form)),
      kind = values.kind,
      old = sources[kind].find((row) => row.id === values.id);
    delete values.publisherImage;
    delete values.removePublisherImage;
    delete values.publisherPDF;
    delete values.removePublisherPDF;
    saving = true;
    form.querySelector('[type=submit]').disabled = true;
    status.textContent = 'جاري تجهيز المنشور…';
    try {
      await recordsReady;
      const publishing = await window.OfoqPublishing.read(form, { persisted: true });
      const saved = await app.saveCatalog('SaveOpportunity', {
        kind, id: values.id ? Number(values.id) : null,
        title: values.title, description: values.description, requirements: values.requirements,
        category: values.category, workMode: values.location, itemType: values.itemType, extra: values.extra,
        amount: values.offer === '' ? null : Number(values.offer),
        applicationFee: Number(values.applicationFee) || 0, deadline: values.deadline,
        publisherDetails: publishing.details.join('\n')
      }, window.OfoqPublishing.fileChanges(form));
      const record = app.catalogRow(kind, saved);
      if (old) Object.assign(old, record);
      else sources[kind].unshift(record);
      app.log?.('publish', (old ? 'تعديل فرصة: ' : 'نشر فرصة: ') + record.title);
      dialog.close();
      show(kind);
      dispatchEvent(new Event('ofoq:company-content'));
    } catch (error) {
      status.textContent = error.message;
    } finally {
      saving = false;
  let applicantKind = 'job';
  const applicantFilters = {
    job: { query: '', opportunity: '', status: '' },
    internship: { query: '', opportunity: '', status: '' }
  };
      form.querySelector('[type=submit]').disabled = false;
    }
  });
  async function changeStatus(row, kind, status, control) {
    control.disabled = true;
    try {
      if (status === 'Deleted') {
        if (!await app.removeContent(kind,row.id,document.documentElement.lang==='en')) return;
        app.applications = app.applications.filter(a => !(a.kind === (kind==='jobs'?'job':'internship') && String(a.id) === String(row.id)));
      } else await app.saveCatalog('ChangeOpportunityStatus', { kind, id: Number(row.id), status });
      if (status === 'Deleted') {
        const index = sources[kind].indexOf(row);
        if (index !== -1) sources[kind].splice(index, 1);
      } else {
        row.status = status.toLowerCase();
      }
      if (current === kind) {
        render();
        if (status === 'Deleted') document.getElementById('companyOpportunitySummary').textContent = 'تم حذف المحتوى وتوابعه مع حفظ الحسابات والسجلات المالية.';
      }
      dispatchEvent(new Event('ofoq:company-content'));
    } catch {
      document.getElementById('companyOpportunitySummary').textContent = 'تعذّر تحديث الفرصة. حاول مرة ثانية.';
    } finally {
      control.disabled = false;
    }
  }
  function attachment(row, container) {
    if (!row.pdf) return;
    const file = window.OfoqPublishing.documentFor(row.pdf);
    if (!file) return;
    const link = node('a', 'تحميل ملف PDF ↓', 'text-button');
    link.href = file.url;
    link.download = file.name;
    container.append(link);
  }
  const controls = document.createElement('div');
  controls.className = 'opportunity-filters';
  controls.innerHTML = '<input type="search" placeholder="ابحث بالعنوان أو الوصف" aria-label="بحث"><select aria-label="الحالة"><option value="">كل الحالات</option><option value="published">منشورة</option><option value="paused">متوقفة</option><option value="expired">منتهية</option></select><button type="button" class="secondary">مسح الكل</button>';
  document.getElementById('companyJobList').before(controls);
  const [query,filter,reset] = controls.children;
  query.oninput = filter.onchange = () => render();
  reset.onclick = () => {query.value = filter.value = '';render()};
  const localDay = new Intl.DateTimeFormat('sv-SE',{timeZone:'Asia/Amman'});
  const stateOf = row => row.deadline && row.deadline.slice(0,10) < localDay.format(new Date()) ? 'expired' : row.status;
  const loading = new Set(['jobs','internships']);
  const failed = new Set();
  function render() {
    const list = document.getElementById('companyJobList'),
      requests = document.getElementById('companyJobApplicants');
    list.replaceChildren();
    requests.replaceChildren();
    const applicantView = current === 'applicants';
    controls.hidden = applicantView;
    list.hidden = applicantView;
    requests.hidden = !applicantView;
    document.getElementById('newCompanyOpportunity').hidden = applicantView;
    document.getElementById('companyOpportunityTitle').textContent = labels[current];
    if (applicantView) {
      const allRequests = app.companyApplications();
      const rows = allRequests.filter(row => row.kind === applicantKind);
      const state = applicantFilters[applicantKind];
      const tabs = node('div', undefined, 'applicant-kind-tabs');
      tabs.setAttribute('role', 'group');
      tabs.setAttribute('aria-label', 'نوع المتقدمين');
      for (const [kind, title] of [['job', 'متقدمو الوظائف'], ['internship', 'متقدمو التدريب']]) {
        const tab = node('button', undefined, 'secondary');
        tab.type = 'button';
        tab.append(node('span', title), node('span', ' (' + allRequests.filter(row => row.kind === kind).length + ')'));
        tab.setAttribute('aria-pressed', String(kind === applicantKind));
        tab.onclick = () => {
          applicantKind = kind;
          render();
          requests.querySelector('[aria-pressed="true"]').focus();
        };
        tabs.append(tab);
      }
      const toolbar = node('div', undefined, 'table-toolbar applicant-filters');
      const search = node('input');
      search.type = 'search';
      search.setAttribute('aria-label', 'ابحث عن متقدم');
      search.placeholder = 'ابحث عن متقدم';
      search.value = state.query;
      const opportunity = node('select');
      opportunity.setAttribute('aria-label', 'الفرصة');
      opportunity.append(new Option('كل الفرص', ''));
      const titles = new Map(rows.map(row => [String(row.id), row.title]));
      for (const [id, title] of titles) opportunity.append(new Option(title, id));
      opportunity.value = state.opportunity;
      const statusFilter = node('select');
      statusFilter.setAttribute('aria-label', 'حالة الطلب');
      statusFilter.append(new Option('كل الحالات', ''));
      for (const [key, title] of Object.entries(app.companyReviewLabels || {})) {
        if ((key === 'Hired' && applicantKind === 'internship') || (key === 'Started' && applicantKind === 'job')) continue;
        statusFilter.append(new Option(title, key));
      }
      statusFilter.value = state.status;
      toolbar.append(search, opportunity, statusFilter);
      const tableWrap = node('div', undefined, 'panel table-scroll');
      const table = node('table', undefined, 'workspace-applicants');
      const headingRow = table.createTHead().insertRow();
      for (const title of ['الاسم', 'الفرصة', 'تاريخ التقديم', 'اكتمال الطلب', 'الحالة', 'الإجراءات']) {
        const column = node('th', title);
        column.scope = 'col';
        headingRow.append(column);
      }
      const body = table.createTBody();
      tableWrap.append(table);
      const empty = node('p', 'لا توجد طلبات مطابقة.', 'company-empty');
      const dialog = node('dialog', undefined, 'company-opportunity-dialog');
      dialog.setAttribute('aria-label', 'تفاصيل الطلب');
      const close = node('button', 'إغلاق', 'secondary');
      close.type = 'button';
      close.onclick = () => dialog.close();
      const details = node('div');
      dialog.append(close, details);
      const interview = interviewDialog();
      requests.append(tabs, toolbar, tableWrap, empty, dialog, interview.dialog);
      const listed = [];
      function applyFilters() {
        const query = state.query.trim().toLowerCase();
        let count = 0;
        for (const [request, row] of listed) {
          row.hidden = Boolean(
            (state.opportunity && String(request.id) !== state.opportunity) ||
            (state.status && request.status !== app.companyReviewLabels[state.status]) ||
            (query && ![request.name, request.title, request.email].filter(Boolean).join(' ').toLowerCase().includes(query))
          );
          if (!row.hidden) count++;
        }
        empty.hidden = count !== 0;
        tableWrap.hidden = count === 0;
      }
      search.oninput = () => { state.query = search.value; applyFilters(); };
      opportunity.onchange = () => { state.opportunity = opportunity.value; applyFilters(); };
      statusFilter.onchange = () => { state.status = statusFilter.value; applyFilters(); };
      document.getElementById('companyOpportunitySummary').textContent =
        rows.length + ' طلبات على فرص شركتك';
      for (const request of rows) {
        const card = node('article', undefined, 'panel company-applicant-card'),
          heading = node('div');
        heading.append(
          node('h3', request.name),
          node('p', request.title),
          node('p', request.email || ''),
          node('span', request.status, 'company-label')
        );
        const facts = node('dl', undefined, 'applicant-facts');
        const years = request.experienceYears;
        for (const [label, value] of [
          ['اكتمال الطلب', Number.isFinite(request.completeness) ? request.completeness + '%' : ''],
          ['رقم الهاتف', request.phone],
          ['المدينة / الدولة', request.kind === 'job' && request.location],
          ['سنوات الخبرة', years == null ? '' : years],
          ['الخبرات', request.experience],
          ['رسالة المتقدّم', request.coverLetter],
          ['السيرة الذاتية', request.resumeUrl ? '' : 'لم تُرفق سيرة ذاتية']
        ]) {
          if (value === '' || value == null || value === false) continue;
          const item = node('div');
          const detail = node('dd');
          const own = !['اكتمال الطلب', 'السيرة الذاتية'].includes(label);
          const content = node(own ? 'bdi' : 'span', value);
          if (own) content.dataset.userContent = '';
          detail.append(content);
          item.append(node('dt', label), detail);
          facts.append(item);
        }
        heading.append(facts);
        const actions = node('div', undefined, 'row-actions');
        for (const decision of (['تم التعيين','بدأ التدريب'].includes(request.status) ? [] : ['مقبول', 'مرفوض', 'قيد المراجعة'])) {
          const button = node('button', decision, 'secondary');
          button.type = 'button';
          button.disabled = request.status === decision;
          button.addEventListener('click', async () => {
            actions.querySelectorAll('button').forEach(b => b.disabled = true);
            button.textContent = 'جارٍ الحفظ…';
            try {
              const [status] = Object.entries(app.companyReviewLabels).find(([, label]) => label === decision);
              await app.saveCompanyReview(request.kind, request.applicationId.slice(request.kind.length + 1), status);
              render();
              document.getElementById('companyOpportunitySummary').textContent = 'تم تحديث حالة الطلب.';
              dispatchEvent(new Event('ofoq:company-content'));
            } catch (error) {
              document.getElementById('companyOpportunitySummary').textContent = error.message;
              button.textContent = decision;
              actions.querySelectorAll('button').forEach(b => b.disabled = b.textContent === request.status);
            }
          });
          actions.append(button);
        }
        if (/^[/]application-documents[/][a-f0-9]{32}[.](pdf|docx?)$/.test(request.resumeUrl || "")) {
          const cv = node('a', 'عرض السيرة الذاتية ↗', 'secondary');
          cv.href = request.resumeUrl;
          cv.target = '_blank';
          cv.rel = 'noopener';
          actions.append(cv);
        }
        if (request.portfolioUrl && /^https?:\/\//i.test(request.portfolioUrl)) {
          const portfolio = node('a', 'معرض الأعمال ↗', 'secondary');
          portfolio.href = request.portfolioUrl;
          portfolio.target = '_blank';
          portfolio.rel = 'noopener noreferrer';
          actions.append(portfolio);
        }
        card.append(heading, actions);
        const open = !['مرفوض', 'تم التعيين', 'بدأ التدريب'].includes(request.status);
        const interviewLines = [];
        if (open && request.interviewAt && request.interviewUrl) {
          interviewLines.push(['موعد المقابلة', request.interviewAt]);
          const zoom = request.interviewProvider === 'zoom';
          const room = new URL(request.interviewUrl, location.href).searchParams.get('room');
          const join = node('a', zoom ? 'الانضمام إلى مقابلة Zoom ↗' : 'الانضمام إلى مقابلة Jitsi ↗', 'secondary');
          join.href = zoom ? request.interviewUrl : 'https://meet.jit.si/' + encodeURIComponent(room || '');
          join.target = '_blank';
          join.rel = 'noopener noreferrer';
          actions.append(window.SaeiInterviewGate(join, request.interviewAt));
        }
        if (open && request.proposedInterviewAt) interviewLines.push(['موعد اقترحه المتقدّم', request.proposedInterviewAt]);
        if (open) {
          const schedule = node('button', request.interviewAt ? 'تعديل الموعد' : 'تحديد مقابلة', 'primary');
          schedule.type = 'button';
          schedule.onclick = () => interview.open(request);
          actions.insertBefore(schedule, actions.querySelector('a'));
        }
        for (const [label, value] of interviewLines) {
          const item = node('div', undefined, 'interview-fact');
          item.append(node('dt', label), node('dd'));
          item.lastChild.append(node('bdi', interviewDate(value)));
          facts.prepend(item);
        }
        const row = body.insertRow();
        for (const value of [request.name, request.title, request.date?.slice(0,10), Number.isFinite(request.completeness) ? request.completeness + '%' : '']) {
          const cell = row.insertCell();
          cell.append(node('bdi', value || '—'));
        }
        const stateCell = row.insertCell();
        stateCell.append(node('span', request.status, 'workspace-status'));
        for (const [label, value] of interviewLines) {
          const line = node('small', undefined, 'interview-line');
          line.append(node('span', label), node('bdi', interviewDate(value)));
          stateCell.append(line);
        }
        const actionCell = row.insertCell();
        const view = node('button', 'تفاصيل', 'secondary');
        view.type = 'button';
        view.onclick = () => { details.replaceChildren(card); dialog.showModal(); };
        actionCell.append(view);
        const cv = actions.querySelector('a[href^="/application-documents/"]');
        if (cv) actionCell.append(cv.cloneNode(true));
        listed.push([request, row]);
      }
      applyFilters();
    } else {
      const summary = document.getElementById('companyOpportunitySummary');
      if (loading.has(current)) {
        summary.textContent = 'جارٍ تحميل الفرص…';
        return;
      }
      if (failed.has(current)) {
        const retry = node('button','إعادة المحاولة','secondary');
        retry.type = 'button';
        retry.onclick = () => location.reload();
        summary.replaceChildren('تعذّر تحميل فرص الشركة.', retry);
        return;
      }
      const rows = sources[current].filter(row => (!filter.value || stateOf(row) === filter.value) &&
        [row.title,row.description,row.location].join(' ').toLowerCase().includes(query.value.trim().toLowerCase()));
      document.getElementById('companyOpportunitySummary').textContent = rows.length
        ? rows.length +
          ' فرص · ' +
          rows.filter((row) => stateOf(row) === 'published').length +
          ' منشورة'
        : '';
      if (!rows.length) list.append(node('p', sources[current].length ? 'لا توجد نتائج مطابقة.' : 'لا توجد فرص منشورة بعد.', 'company-empty'));
      for (const row of rows) {
        const card = node('article', undefined, 'panel company-opportunity-card');
        if (row.coverImage?.url) {
          const image = node('img', undefined, 'published-cover');
          image.src = row.coverImage.url;
          image.alt = '';
          image.loading = 'lazy';
          image.style.cssText = 'width:100%;max-height:240px;object-fit:cover;border-radius:10px';
          card.append(image);
        }
        card.append(
          node('span', stateOf(row) === 'expired' ? 'منتهية' : row.status === 'published' ? 'منشورة' : 'متوقفة', 'company-label'),
          node('h3', row.title),
          node('p', row.description)
        );
        const info = node('dl');
        for (const [label, value] of [
          ['نمط العمل',({remote:'عن بُعد',onsite:'في الموقع',hybrid:'هجين'})[row.location] || row.location],
          ['المتقدمون', String(app.companyApplications().filter(a => a.kind === (current === 'jobs' ? 'job' : 'internship') && String(a.id) === String(row.id)).length)],
          ['المقابل', row.offer],
          ['آخر موعد', row.deadline]
        ]) {
          const group = node('div');
          group.append(node('dt', label), node('dd', value));
          info.append(group);
        }
        card.append(info);
        const heading = card.querySelector('h3');
        heading.dataset.userContent = '';
        card.querySelector('p').dataset.userContent = '';
        const details = node('button',row.title,'text-button');
        details.type = 'button';
        details.onclick = () => {
          const modal = node('dialog',undefined,'company-opportunity-details');
          const close = node('button','إغلاق','secondary');
          close.onclick = () => modal.close();
          modal.addEventListener('close',()=>modal.remove(),{once:true});
          const title = node('h2',row.title);
          const description = node('p',row.description);
          const requirements = node('p',row.requirements || '');
          for (const field of [title,description,requirements]) field.dataset.userContent = '';
          modal.append(title,description,requirements,info.cloneNode(true),close);
          if (current === 'internships') {
            const payment = node('p', 'جارٍ تحميل ملخص المدفوعات.');
            payment.setAttribute('role', 'status');
            modal.insertBefore(payment, close);
            const endpoint = new URL('../../CompanyData/InternshipPaymentSummary', location.href);
            endpoint.searchParams.set('id', row.id);
            fetch(endpoint, { cache: 'no-store', redirect: 'error' }).then(async response => {
              if (!response.ok) throw new Error();
              const result = await response.json();
              if (!modal.open) return;
              if (!result.paidItems) {
                payment.textContent = result.isFree ? 'التدريب مجاني.' : 'لا توجد مدفوعات اختبارية مؤكدة.';
                return;
              }
              const title = node('strong', 'المدفوعات الاختبارية المؤكدة');
              const amount = new Intl.NumberFormat(document.documentElement.lang === 'en' ? 'en' : 'ar-JO', {
                style: 'currency', currency: 'USD'
              }).format(result.total);
              payment.replaceChildren(title, ' · ' + amount);
            }).catch(() => { if (modal.open) payment.textContent = 'تعذّر تحميل ملخص المدفوعات.'; });
          }
          document.body.append(modal);
          modal.showModal();
        };
        heading.replaceChildren(details);
        attachment(row, card);
        const actions = node('div', undefined, 'row-actions');
        const editButton = node('button', 'تعديل', 'secondary');
        editButton.type = 'button';
        editButton.addEventListener('click', () => edit(current, row));
        const pause = node(
          'button',
          row.status === 'published' ? 'إيقاف النشر' : 'إعادة النشر',
          'secondary'
        );
        pause.type = 'button';
        const kind = current;
        pause.addEventListener('click', () => changeStatus(row, kind, row.status === 'published' ? 'Paused' : 'Published', pause));
        const removeButton = node('button', 'حذف الفرصة', 'secondary company-delete-opportunity');
        removeButton.type = 'button';
        removeButton.setAttribute('aria-label', 'حذف الفرصة: ' + row.title);
        removeButton.addEventListener('click', () => {
          changeStatus(row, kind, 'Deleted', removeButton);
        });
        actions.append(editButton);
        if (row.status !== 'published' && stateOf(row) !== 'expired') actions.append(pause);
        actions.append(removeButton);
        card.append(actions);
        list.append(card);
      }
    }
  }
  addEventListener('ofoq:company-records', () => {
    if (current === 'applicants' && !panel.hidden && !panel.querySelector('dialog[open]')) render();
  });
  addEventListener('hashchange', () => {
    const kind = location.hash.slice(1);
    if (labels[kind]) show(kind);
  });
  const recordsReady = Promise.all(['jobs', 'internships'].map(async (kind) => {
    try {
      const rows = await app.readCompanyOpportunities(kind);
      sources[kind].splice(0, sources[kind].length, ...rows);
    } catch {
      failed.add(kind);
    } finally {
      loading.delete(kind);
    }
  }));
  recordsReady.then(() => {
    if (!panel.hidden) render();
    dispatchEvent(new Event('ofoq:company-content'));
  });
  if (labels[location.hash.slice(1)]) show(location.hash.slice(1));
  else render();
})();
