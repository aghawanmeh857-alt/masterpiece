const pageData = {
  section: 'internships',
  noun: 'internships',
  action: 'التقديم على التدريب',
  types: [
    ['2-months', 'شهران'],
    ['3-months', '3 أشهر'],
    ['6-months', '6 أشهر']
  ],
  extras: [
    ['paid', 'بمكافأة للمتدرّب'],
    ['unpaid', 'دون مقابل مالي']
  ],
  items: []
};

(function () {
  // The list and detail pages read the same example data.
  const kind = document.body.dataset.kind;
  if (window.OfoqFrontend?.contentFor)
    pageData.items = window.OfoqFrontend.contentFor('internships');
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
    development: 'التطوير',
    design: 'التصميم',
    marketing: 'التسويق',
    career: 'المسار المهني والمجتمع',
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
    term.textContent = label;
    description.textContent =
      kind === 'event' && value === 'remote' ? 'عبر الإنترنت' : detailLabels[value] || value;
    row.append(term, description);
    get('detailFacts').append(row);
  }

  function showList(id, values) {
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
    get('detailDescription').textContent = record.description;
    window.OfoqPublishing.appendCover(get('detailDescription'), record);
    window.OfoqPublishing.appendPdf(get('detailDescription'), record);
    get('detailDescription').insertAdjacentHTML(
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
      get('messageField').hidden = true;
      get('previewMessage').required = false;
    } else {
      addFact('الجهة', record.company);
      addFact('نمط العمل', record.location);
      addFact('مدة التدريب', record.itemType);
      addFact(Number(record.applicationFee || 0) > 0 ? 'رسوم التدريب' : 'المكافأة', record.offer);
      addFact(
        kind === 'event' ? 'تاريخ الفعالية' : 'آخر موعد للتقديم',
        record.deadline ? new Intl.DateTimeFormat('ar-JO', { dateStyle: 'medium', timeZone: 'UTC' }).format(
          new Date(record.deadline + 'T12:00:00Z')
        ) : 'يُحدّد لاحقًا'
      );
      showList('detailTasks', record.details);
      showList('detailRequirements', record.requirements);
      if (kind === 'event') {
        addFact('الوقت', record.eventTime);
        addFact('المكان', record.venue);
        get('tasksTitle').textContent = 'برنامج الفعالية';
        get('previewFormTitle').textContent = 'التسجيل في الفعالية';
        get('messageField').hidden = true;
        get('previewMessage').required = false;
      }
    }
  }

  const paidTraining = Number(record?.applicationFee || 0) > 0;
  let paymentConfirmed = false;
  if (paidTraining) {
    get('previewForm').hidden = true;
    const pay = document.createElement('button');
    pay.type = 'button';
    pay.className = 'btn btn-orange';
    pay.textContent = 'التقديم والدفع · ' + record.applicationFee + ' دولار';
    pay.dataset.paymentTitle = record.title;
    pay.dataset.paymentKind = 'رسوم التدريب';
    pay.dataset.paymentType = 'internships';
    pay.dataset.paymentId = record.id;
    const existing = window.OfoqFrontend.applications.find(
      (row) =>
        row.kind === 'internship' &&
        String(row.id) === String(record.id) &&
        row.userKey === window.OfoqFrontend.person?.().userKey
    );
    if (existing) {
      pay.disabled = true;
      pay.textContent = 'تم التقديم · ' + existing.status;
    }
    get('previewForm').before(pay);

    async function refreshTrainingAccess() {
      if (!window.OfoqFrontend.user.signedIn || window.OfoqFrontend.user.role !== 'member') return;
      try {
        const access = await OfoqPayment.access('internships', record.id);
        if (!access.granted) return;
        paymentConfirmed = true;
        pay.hidden = true;
        get('previewForm').hidden = false;
        get('trainingFormNotice').textContent = 'تم تأكيد الدفع. يمكنك الآن تعبئة نموذج التقديم.';
        get('previewMessage').parentElement.querySelector('small').textContent = 'حتى 1000 حرف.';
      } catch {}
    }

    if (!existing) refreshTrainingAccess();
    if (!existing) addEventListener('saei:checkout-confirmed', refreshTrainingAccess);
  }
  const saved = window.OfoqFrontend.applications.some(row => row.kind === 'internship' && String(row.id) === String(record?.id));
  if (saved) {
    get('previewForm').hidden = true;
    get('previewSuccess').hidden = false;
  }
  get('previewForm').addEventListener('input', (event) => event.target.setCustomValidity(''));
  get('previewForm').addEventListener('submit', async (event) => {
    event.preventDefault();
    const form = event.currentTarget;
    form.querySelectorAll('[required]').forEach((input) => {
      input.setCustomValidity(input.value.trim() ? '' : 'يرجى إدخال نص.');
    });
    if (!record || (paidTraining && !paymentConfirmed) || !form.reportValidity()) return;
    const details = window.OfoqFrontend.applicationDetails?.(form) || {};
    if (paidTraining) {
      const submit = form.querySelector('[type=submit]');
      if (submit.disabled) return;
      submit.disabled = true;
      try {
        await OfoqPayment.applyForTraining(record.id, {
          fullName: details.name,
          email: details.email,
          coverLetter: details.message || ''
        });
      } catch (error) {
        get('trainingFormNotice').textContent = error.message;
        return;
      } finally {
        submit.disabled = false;
      }
    }
    if (!await window.OfoqFrontend.apply('internship', record.id, record.title, location.href, details)) return;
    form.reset();
    form.hidden = true;
    get('previewSuccess').querySelector('h3') &&
      (get('previewSuccess').querySelector('h3').textContent = 'تم تقديم الطلب');
    get('previewSuccess').querySelector('p') &&
      (get('previewSuccess').querySelector('p').textContent =
        'يمكنك متابعة نشاطك من لوحة حسابك.');
    get('previewSuccess').hidden = false;
    get('previewSuccess').focus();
  });


})();
