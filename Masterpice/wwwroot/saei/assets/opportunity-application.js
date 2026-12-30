(function () {
  const app = window.OfoqFrontend;
  const messages = {
    owner: ['لا يمكنك التقديم على المشروع لأنه مشروعك.', 'You cannot apply for this project because you own it.'],
    applied: ['سبق أن قدّمت على هذه الفرصة.', 'You have already applied for this opportunity.'],
    closed: ['انتهى التقديم على هذه الفرصة.', 'Applications for this opportunity are closed.'],
    guest: ['سجّل الدخول لتقديم طلبك.', 'Sign in to apply.'],
    role: ['التقديم متاح لحسابات الأفراد.', 'Applications are available to member accounts.'],
    full: ['اكتملت مقاعد هذه الفعالية.', 'This event is fully booked.'],
    ended: ['انتهى موعد الفعالية.', 'This event has ended.'],
    bookGuest: ['سجّل الدخول لحجز مقعدك.', 'Sign in to book your seat.'],
    bookRole: ['حجز المقاعد متاح لحسابات الأفراد.', 'Booking is available to member accounts.']
  };

  // ?apply=1 turns the details page into a screen for the form alone, with the key facts beside it.
  const address = new URL(location.href);
  if (address.searchParams.get('apply') === '1') {
    const event = document.body.dataset.kind === 'event';
    document.body.classList.add('apply-screen');
    address.searchParams.delete('apply');
    const back = document.querySelector('#mainContent > .details-link');
    back.href = address.href;
    back.textContent = '→ العودة إلى التفاصيل';
    document.querySelector('.opportunity-heading .eyebrow').textContent = event ? 'سعي / حجز مقعد' : 'سعي / تقديم طلب';
  }

  function stateFor(record, kind) {
    const today = new Intl.DateTimeFormat('sv-SE', { timeZone: 'Asia/Amman' }).format(new Date());
    const member = app.user.signedIn && app.user.role === 'member';
    const userKey = member ? app.person().userKey : null;
    const saved = member && app.applications.some(row =>
      row.kind === kind && String(row.id) === String(record.id) && row.userKey === userKey);
    const closed = record.status && record.status.toLowerCase() !== 'published' ||
      record.deadline && record.deadline.slice(0, 10) < today;
    const status = kind === 'project' && record.isOwner ? 'owner' : saved ? 'applied' : closed ? 'closed' : !app.user.signedIn ? 'guest' : !member ? 'role' : null;
    return status;
  }

  function text(status) {
    return messages[status][document.documentElement.lang === 'en' ? 1 : 0];
  }

  function gate(record, kind, panel, form, shortcut) {
    const state = stateFor(record, kind);
    const status = kind === 'event' ? state !== 'closed' && record.seatsLeft === 0 ? 'full' : { closed: 'ended', guest: 'bookGuest', role: 'bookRole' }[state] : state;
    const notice = panel.querySelector('.opportunity-gate');
    const login = panel.querySelector('.opportunity-login');
    if (status) {
      form.hidden = true;
      notice.hidden = false;
      notice.textContent = text(status);
      login.hidden = !['guest', 'bookGuest'].includes(status);
      if (!login.hidden) login.addEventListener('click', () => app.requireLogin());
    }
    if (shortcut) shortcut.addEventListener('click', (event) => {
      event.preventDefault();
      const field = Array.from(form.elements).find(input => input.getClientRects().length > 0);
      const target = field || (!login.hidden && login) || panel.querySelector('[data-payment-id]:not([hidden])') || panel;
      target.focus({ preventScroll: true });
      panel.scrollIntoView({ block: 'start' });
    });
    if (!status) {
      if (kind !== 'event') enhance(form);
      prefill(form);
    }
    return !status;
  }

  function prefill(form) {
    if (!app.user.signedIn || app.user.role !== 'member') return;
    const fields = [
      [form.querySelector('[name="fullName"], #previewName, #applicantName'), app.profile.name],
      [form.querySelector('input[type="email"]'), app.profile.email],
      [form.querySelector('[name="location"]'), app.profile.location],
      [form.querySelector('[name="portfolio"], #applicantPortfolio'), app.profile.portfolioUrl]
    ];
    for (const [input, value] of fields) {
      if (input && !input.value && typeof value === 'string') input.value = value;
    }
    form.dispatchEvent(new Event('saei:filled'));
  }

  // The same rules on every application form: name and email are required, the rest strengthens the application.
  function enhance(form) {
    if (form.querySelector('.application-completeness')) return;
    const fields = [...form.querySelectorAll('input:not([type="hidden"]), textarea, select')];
    for (const field of fields) {
      const label = form.querySelector('label[for="' + field.id + '"]');
      if (!label) continue;
      const mark = document.createElement('span');
      mark.className = 'field-mark' + (field.required ? ' required' : '');
      mark.textContent = field.required ? 'إلزامي' : 'اختياري';
      label.append(' ', mark);
    }
    const note = document.createElement('p');
    note.className = 'application-note';
    note.textContent = 'الاسم والبريد الإلكتروني إلزاميان. باقي الحقول اختيارية، وإضافتها تحسّن تقييم طلبك.';
    form.prepend(note);

    const meter = document.createElement('div');
    meter.className = 'application-completeness';
    const row = document.createElement('div');
    const title = document.createElement('span');
    title.textContent = 'اكتمال الطلب';
    const value = document.createElement('strong');
    value.dir = 'ltr';
    row.append(title, value);
    const bar = document.createElement('progress');
    bar.max = fields.length;
    bar.setAttribute('aria-label', 'اكتمال الطلب');
    const hint = document.createElement('small');
    hint.textContent = 'يقيس تعبئة الحقول فقط، وليس درجة كفاءتك.';
    meter.append(row, bar, hint);
    const submit = form.querySelector('button[type="submit"]');
    (submit.closest('.application-footer') || submit).before(meter);

    const update = () => {
      const filled = fields.filter((field) => field.type === 'file' ? field.files.length : field.value.trim()).length;
      bar.value = filled;
      value.textContent = Math.round(100 * filled / fields.length) + '%';
    };
    for (const event of ['input', 'change', 'saei:filled']) form.addEventListener(event, update);
    form.addEventListener('reset', () => setTimeout(update));
    update();
  }

  function summary(record, labels) {
    const header = document.getElementById('opportunityCompany');
    const publisher = record.company || record.publisherName;
    if (window.SaeiPublisher) header.append(window.SaeiPublisher.strip(record));
    else if (publisher) header.append(document.createTextNode(publisher));
    for (const value of [record.location, record.itemType]) {
      if (!value) continue;
      const badge = document.createElement('span');
      badge.textContent = labels[value] || value;
      header.append(badge);
    }
  }

  // The same confirmation after applying to a job, a training or a project.
  function sent(box) {
    const link = document.createElement('a');
    link.className = 'btn btn-orange';
    link.href = new URL('../../Account/Dashboard/dashboard.html?tab=application', location.href).href;
    link.textContent = 'متابعة طلباتي ←';
    const title = document.createElement('h3');
    title.textContent = 'تم تقديم الطلب';
    const note = document.createElement('p');
    note.textContent = 'أُضيف طلبك إلى لوحة المتابعة. الحالة: قيد المراجعة.';
    const mark = document.createElement('span');
    mark.setAttribute('aria-hidden', 'true');
    mark.textContent = '✓';
    box.className = 'application-sent';
    box.replaceChildren(mark, title, note, link);
    box.tabIndex = -1;
    box.hidden = false;
    box.focus();
  }

  window.SaeiOpportunityApplication = { sent, gate, prefill, enhance, stateFor, text, summary };
})();

