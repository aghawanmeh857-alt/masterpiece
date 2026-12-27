const pageData = {
  section: 'jobs',
  noun: 'jobs',
  action: 'عرض الوظيفة',
  types: [
    ['full-time', 'دوام كامل'],
    ['part-time', 'دوام جزئي'],
    ['contract', 'عقد مؤقت']
  ],
  extras: [
    ['junior', 'مبتدئ'],
    ['mid', 'متوسط الخبرة'],
    ['senior', 'خبير']
  ],
  items: []
};

(function () {
  // The list and detail pages read the same example data.
  const kind = document.body.dataset.kind;
  if (window.OfoqFrontend?.contentFor)
    pageData.items = window.OfoqFrontend.contentFor('jobs');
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
    } else {
      addFact('الجهة', record.company);
      addFact('الموقع', record.location);
      addFact('النوع', record.itemType);
      addFact('المقابل', record.offer);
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
      }
    }
  }

  // The application opens here without storing or sending its contents.
  const applicationDialog = get('jobApplicationDialog');
  const applicationForm = get('jobApplicationForm');
  const applicationStatus = get('jobApplicationStatus');
  get('applyForJob').addEventListener('click', () => {
    if (!record || !window.OfoqFrontend.requireLogin()) return;
    applicationForm.reset();
    applicationForm.hidden = false;
    applicationStatus.hidden = true;
    get('applicationJobTitle').textContent = record.title;
    applicationDialog.showModal();
  });
  get('closeJobApplication').addEventListener('click', () => applicationDialog.close());
  applicationDialog.addEventListener('close', () => applicationForm.reset());
  applicationForm.addEventListener('submit', async (event) => {
    event.preventDefault();
    applicationForm.querySelectorAll('input:not([type]), textarea').forEach((input) => {
      input.value = input.value.trim();
    });
    if (!applicationForm.reportValidity()) return;
    if (!await window.OfoqFrontend.apply(
      'job',
      record.id,
      record.title,
      location.href,
      window.OfoqFrontend.applicationDetails?.(event.currentTarget) || {}
    )) return;
    applicationForm.reset();
    applicationForm.hidden = true;
    applicationStatus.textContent = 'أُضيف طلبك إلى لوحة المتابعة. الحالة: قيد المراجعة.';
    applicationStatus.hidden = false;
    applicationStatus.focus();
  });
})();
