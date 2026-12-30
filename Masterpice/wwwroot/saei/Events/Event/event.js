const pageData = {
  section: 'events',
  noun: 'events',
  action: 'عرض الفعالية',
  types: [
    ['workshop', 'ورشة عمل'],
    ['meetup', 'لقاء'],
    ['talk', 'جلسة حوارية']
  ],
  extras: [
    ['free', 'مجاني'],
    ['paid', 'مدفوع']
  ],
  items: []
};

(function () {
  // The list and detail pages read the same example data.
  const kind = document.body.dataset.kind;
  if (window.OfoqFrontend?.contentFor)
    pageData.items = window.OfoqFrontend.contentFor('events');
  const records = kind === 'course' ? courses : kind === 'project' ? projects : pageData.items;
  const requestedId = new URLSearchParams(location.search).get('id');
  const record =
    requestedId === null ? records[0] : records.find((item) => String(item.id) === requestedId);
  const get = (id) => document.getElementById(id);

  window.componentsReady
    .then(() => {
      get('year').textContent = new Date().getFullYear();
    })
    .catch(() => {});

  const detailLabels = {
    '2-months': 'شهران',
    '3-months': '3 أشهر',
    '6-months': '6 أشهر',
    development: 'برمجة وتطوير',
    design: 'تصميم',
    marketing: 'تسويق رقمي',
    career: 'مهارات مهنية',
    beginner: 'مبتدئ',
    intermediate: 'متوسط',
    remote: 'عن بُعد',
    onsite: 'من مقر العمل',
    hybrid: 'هجين',
    'full-time': 'دوام كامل',
    'part-time': 'دوام جزئي',
    contract: 'عقد مؤقت',
    workshop: 'ورشة عمل',
    path: 'مسار تعلّم',
    talk: 'جلسة حوارية',
    meetup: 'لقاء'
  };

  function addFact(label, value) {
    const row = document.createElement('div');
    const term = document.createElement('dt');
    const description = document.createElement('dd');
    if (value == null || value === '') return;
    term.textContent = label;
    description.textContent =
      kind === 'event' && value === 'remote' ? 'عبر الإنترنت' : detailLabels[value] || value;
    row.append(term, description);
    get('detailFacts').append(row);
  }

  function showList(id, values) {
    values = (values || []).filter((value) => typeof value === 'string' && value.trim());
    get(id).closest('section').hidden = !values.length;
    values.forEach((value) => {
      const item = document.createElement('li');
      item.textContent = value;
      get(id).append(item);
    });
  }

  if (!record) {
    get('detailContent').hidden = true;
    get('notFound').hidden = false;
    get('notFound').focus();
  } else {
    document.title = record.title + ' — SAEI';
    get('detailTitle').textContent = record.title;
    window.SaeiOpportunityApplication.summary(record, detailLabels);
    get('detailDescription').textContent = record.description;
    window.OfoqPublishing.appendCover(get('detailDescription'), record);
    if (record.company || record.publisherName) get('detailDescription').insertAdjacentHTML(
      'afterend',
      window.OfoqPublishers.card(window.OfoqPublishers.forRecord(kind, record))
    );
    addFact('المجال', record.category);

    if (kind === 'project') {
      addFact('الميزانية', '$' + record.budget);
      addFact(
        'المدة',
        record.weeks === 1
          ? 'أسبوع واحد'
          : record.weeks === 2
            ? 'أسبوعان'
            : record.weeks + ' أسابيع'
      );
      addFact('نوع المشروع', record.type === 'fixed' ? 'بسعر ثابت' : 'مشروع مستمر');
      showList('detailTasks', [
        record.description,
        'الاتفاق على نطاق العمل والمراحل قبل البدء.',
        'عرض العمل وتطبيق الملاحظات.'
      ]);
      showList(
        'detailRequirements',
        record.skills.map((skill) => 'خبرة في ' + skill)
      );
      get('projectConversation').hidden = false;
    } else if (kind === 'course') {
      addFact('المدرّب', record.instructor);
      addFact('المستوى', record.level);
      addFact(
        'المدة',
        record.hours +
          (record.hours >= 3 && record.hours <= 10 ? ' ساعات · ' : ' ساعة · ') +
          record.sessions +
          ' جلسات'
      );
      addFact('السعر', record.price ? '$' + record.price + ' (مثال)' : 'مجاني');
      get('tasksTitle').textContent = 'ما الذي ستتعلّمه؟';
      showList('detailTasks', record.syllabus);
      get('requirementsTitle').textContent = 'مشروعك التطبيقي';
      showList('detailRequirements', [record.project]);
      get('courseLessons').hidden = false;
      record.syllabus.forEach((title) => {
        const lesson = document.createElement('details');
        const summary = document.createElement('summary');
        summary.textContent = title;
        const text = document.createElement('p');
        text.textContent =
          'نبذة توضيحية للدرس: ' + title + '. تدرّب على هذا الموضوع أثناء تنفيذ: ' + record.project;
        const label = document.createElement('label');
        const checkbox = document.createElement('input');
        checkbox.type = 'checkbox';
        label.append(checkbox, ' تحديد هذه الوحدة التوضيحية كمقروءة');
        lesson.append(summary, text, label);
        get('lessonList').append(lesson);
      });
      get('lessonList').addEventListener('change', () => {
        const read = get('lessonList').querySelectorAll('input:checked').length;
        get('lessonProgress').max = record.syllabus.length;
        get('lessonProgress').value = read;
        get('lessonStatus').textContent =
          read + ' من أصل ' + record.syllabus.length + ' وحدات مقروءة';
      });
      get('previewFormTitle').textContent = 'معاينة التسجيل بالمسار';
    } else {
      addFact('الجهة', record.company);
      addFact('الموقع', record.location);
      addFact('النوع', record.itemType);
      addFact('المقابل', record.offer);
      addFact(
        kind === 'event' ? 'تاريخ الفعالية' : 'آخر موعد للتقديم',
        record.deadline ? new Intl.DateTimeFormat(window.SaeiDateLocale || 'ar-JO', { dateStyle: 'medium', timeZone: 'UTC' }).format(
          new Date(record.deadline + 'T12:00:00Z')
        ) : 'يُحدّد لاحقًا'
      );
      showList('detailTasks', record.details);
      showList('detailRequirements', record.requirements);
      if (kind === 'event') {
        addFact('الوقت', record.eventTime?.slice(11));
        addFact('المكان', record.venue);
        addFact('المقاعد المتبقية', record.seatsLeft);
        get('tasksTitle').textContent = 'برنامج الفعالية';
        get('previewFormTitle').textContent = 'حجز مقعد';
      }
    }
  }

  function showEventLinks(ticket) {
    for (const [value, title] of [[ticket.meetingUrl, 'افتح رابط الفعالية'], [ticket.detailsPdfUrl, 'ملف الفعالية']]) {
      if (!value) continue;
      const url = new URL(value, location.origin);
      if (!['http:', 'https:'].includes(url.protocol)) continue;
      const link = document.createElement('a');
      link.className = 'btn btn-orange';
      link.href = url.href;
      link.textContent = title;
      get('previewForm').after(link);
    }
  }

  async function showFreeTicket(justBooked) {
    get('previewForm').hidden = true;
    get('bookSeat').hidden = true;
    get('previewSuccess').hidden = false;
    if (justBooked && record.seatsLeft > 0) {
      const seats = [...get('detailFacts').querySelectorAll('dt')].find(term => term.textContent === 'المقاعد المتبقية');
      if (seats) seats.nextElementSibling.textContent = record.seatsLeft = record.seatsLeft - 1;
    }
    try {
      const ticket = await OfoqPayment.access('events', record.id);
      if (ticket.granted) showEventLinks(ticket);
    } catch {
      get('previewSuccess').querySelector('p').textContent = 'تم حجز مقعدك. حدّث الصفحة لتحميل تفاصيل اللقاء.';
    }
  }

  if (!record) return;
  const saved = window.OfoqFrontend.registrations.some(row => String(row.id) === String(record.id));
  if (saved) get('bookSeat').hidden = true;
  else if (!window.SaeiOpportunityApplication.gate(record, 'event', get('eventBooking'), get('previewForm'), get('bookSeat'))) return;

  // Paid events pay on this screen; the seat is booked once the payment is confirmed.
  if (record && kind === 'event' && record.reward > 0) {
    const form = get('previewForm');
    form.hidden = true;
    get('previewFormTitle').textContent = 'دفع تذكرة الفعالية';
    const button = document.createElement('button');
    button.type = 'button';
    button.className = 'btn btn-orange detail-payment-button';
    button.textContent = 'دفع ←';
    button.setAttribute('aria-label', 'دفع تذكرة الفعالية ' + record.title);
    button.dataset.paymentTitle = record.title;
    button.dataset.paymentId = record.id;
    button.dataset.paymentKind = 'تذكرة الفعالية';
    form.after(button);

    async function refreshTicket() {
      if (!window.OfoqFrontend.user.signedIn || window.OfoqFrontend.user.role !== 'member') return;
      try {
        const ticket = await OfoqPayment.access('events', record.id);
        if (!ticket.granted || button.hidden) return;
        button.hidden = true;
        get('previewFormTitle').textContent = 'تم تأكيد تذكرتك';
        showEventLinks(ticket);
        removeEventListener('saei:checkout-confirmed', refreshTicket);
      } catch {}
    }

    refreshTicket();
    addEventListener('saei:checkout-confirmed', refreshTicket);
  }

  if (saved && !record.reward) showFreeTicket();
  get('previewForm').addEventListener('input', (event) => event.target.setCustomValidity(''));
  get('previewForm').addEventListener('submit', async (event) => {
    event.preventDefault();
    const form = event.currentTarget;
    form.querySelectorAll('[required]').forEach((input) => {
      input.setCustomValidity(input.value.trim() ? '' : 'يرجى إدخال نص.');
    });
    if (!record || record.reward > 0 || !form.reportValidity()) return;
    if (!await window.OfoqFrontend.register(record.id, record.title, location.href)) return;
    form.reset();
    await showFreeTicket(true);
    get('previewSuccess').focus();
  });


})();
