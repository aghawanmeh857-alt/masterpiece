document.querySelectorAll('form').forEach((form) => (form.autocomplete = 'off'));
const courses = window.OfoqCourses;

(function () {
  const get = (id) => document.getElementById(id),
    store = OfoqLearning.create(courses),
    id = new URLSearchParams(location.search).get('id') || 'web',
    course = courses.find((item) => item.id === id);
  get('year').textContent = new Date().getFullYear();
  if (!course) {
    get('detailContent').hidden = true;
    get('notFound').hidden = false;
    get('notFound').focus();
    return;
  }
  document.title = course.title + ' — سعي';
  get('detailTitle').textContent = course.title;
  get('detailDescription').textContent = course.description;
  get('courseInstructor').insertAdjacentHTML(
    'beforeend',
    OfoqPublishers.card(OfoqPublishers.forRecord('course', course))
  );
  get('courseCover').src = OfoqLearning.cover(id);
  get('coursePrice').textContent = course.price ? '$' + course.price : 'مجاني';
  get('courseFacts').textContent =
    course.hours +
    ' ساعة في المسار · ' +
    course.syllabus.length +
    ' دروس تفاعلية · ' +
    (course.level === 'beginner' ? 'مبتدئ' : 'متوسط');
  course.syllabus.forEach((title) => {
    const item = document.createElement('li');
    item.textContent = '✓ ' + title;
    get('learningOutcomes').append(item);
  });
  get('courseProject').hidden = !course.project;
  if (course.project) get('courseProject').textContent = 'مشروعك التطبيقي: ' + course.project;
  let lesson = store.has(id) ? store.state.current[id] : 0;
  let noteTimer;
  let content = [];
  let granted = false;
  let coursePdf;

  async function loadContent() {
    if (course.price > 0 && window.OfoqFrontend.user.role !== 'member') return;
    try {
      const result = await OfoqPayment.courseContent(id);
      content = result.lessons;
      coursePdf = result.detailsPdfUrl;
      granted = true;
      if (course.price > 0 && !store.has(id) && !await store.enroll([id])) return;
      if (!content[lesson]) lesson = 0;
      get('classroom').hidden = !content.length;
      get('contentAccess').textContent = content.length ? '' : 'لا توجد دروس منشورة لهذه الدورة بعد.';
      render();
    } catch (error) {
      get('classroom').hidden = true;
      get('contentAccess').textContent = error.message;
    }
  }

  function showLinks(item) {
    const resources = get('lessonResources');
    resources.replaceChildren();
    for (const [value, title] of [
      [item.videoUrl, 'مشاهدة فيديو الدرس'],
      [item.attachmentUrl, 'مرفق الدرس'],
      [coursePdf, 'ملف الدورة']
    ]) {
      if (!value?.trim()) continue;
      try {
        const url = new URL(value, location.origin);
        if (!['http:', 'https:'].includes(url.protocol)) continue;
        const link = document.createElement('a');
        link.className = 'learn-secondary';
        link.href = url.href;
        link.textContent = title;
        resources.append(link);
      } catch {}
    }
  }

  function saveNote() {
    clearTimeout(noteTimer);
    if (store.has(id))
      get('notesStatus').textContent = store.note(id, lesson, get('lessonNotes').value)
        ? 'تم حفظ الملاحظة على هذا المتصفح.'
        : 'الملاحظة متاحة خلال هذه الزيارة فقط.';
  }
  function showLesson() {
    const item = content[lesson];
    if (!item) return;
    get('lessonIndex').textContent = 'الدرس ' + (lesson + 1) + ' / ' + content.length;
    get('lessonTitle').textContent = item.title;
    get('lessonBody').textContent = item.content || '';
    get('lessonBody').hidden = !item.content?.trim();
    showLinks(item);
  }
  function render() {
    const owned = course.price > 0 ? granted : store.has(id),
      done = store.state.progress[id].includes(lesson),
      percent = store.percent(id);
    get('buyCourse').textContent = owned
      ? 'متابعة التعلّم ←'
      : course.price
        ? 'اشترِ الآن — $' + course.price
        : 'التحق مجانًا';
    get('addCart').hidden = owned || !course.price;
    get('addCart').textContent = store.state.cart.includes(id) ? 'إزالة من السلة' : 'أضف إلى السلة';
    get('wishCourse').textContent = store.state.wishlist.includes(id)
      ? '♥ في المفضلة'
      : '♡ أضف للمفضلة';
    get('wishCourse').setAttribute('aria-pressed', String(store.state.wishlist.includes(id)));
    get('previewAccess').textContent = owned
      ? 'أنت ملتحق بهذه الدورة. تقدّمك وملاحظاتك متاحة خلال هذه الزيارة.'
      : 'التحق مجانًا لحفظ تقدّمك خلال الزيارة.';
    get('completeLesson').disabled = !owned;
    get('completeLesson').textContent = done ? '✓ مكتمل — إلغاء الإكمال' : 'تحديد الدرس كمكتمل';
    get('nextLesson').disabled = !content[lesson + 1];
    get('lessonNotes').disabled = !owned;
    get('progressPercent').textContent = percent + '%';
    get('courseProgress').value = percent;
    get('progressSummary').textContent =
      (owned ? store.state.progress[id].length : 0) + ' من ' + course.syllabus.length + ' دروس';
    get('completionBanner').hidden = percent !== 100;
    get('curriculumList').replaceChildren(
      ...course.syllabus.map((title, index) => {
        const button = document.createElement('button');
        button.type = 'button';
        button.className = 'curriculum-lesson';
        button.textContent =
          (owned && store.state.progress[id].includes(index)
            ? '✓ '
            : !owned && index > 0
              ? '🔒 '
              : '▷ ') +
          (index + 1) +
          '. ' +
          title;
        button.setAttribute('aria-current', index === lesson ? 'step' : 'false');
        button.addEventListener('click', () => selectLesson(index));
        return button;
      })
    );
    showLesson();
  }
  function selectLesson(index) {
    if ((course.price > 0 && !granted) || (!store.has(id) && index > 0)) {
      purchase();
      return;
    }
    if (!content[index]) return;
    saveNote();
    lesson = index;
    store.remember(id, index);
    get('lessonNotes').value = store.state.notes[id + ':' + index] || '';
    get('notesStatus').textContent = '';
    render();
  }
  async function purchase() {
    if (!window.OfoqFrontend.requireLogin()) return;
    if (course.price > 0 ? granted : store.has(id)) {
      get('classroom').scrollIntoView({
        behavior: matchMedia('(prefers-reduced-motion: reduce)').matches ? 'instant' : 'smooth'
      });
      return;
    }
    const done = () => {
      render();
      get('classroom').scrollIntoView({ behavior: 'smooth' });
    };
    if (course.price) store.checkout([id], done);
    else {
      if (!await store.enroll([id])) return;
      done();
    }
  }
  get('completeLesson').addEventListener('click', () => {
    if (!store.has(id)) return;
    store.complete(id, lesson, !store.state.progress[id].includes(lesson));
    render();
  });
  get('nextLesson').addEventListener('click', () =>
    selectLesson(Math.min(course.syllabus.length - 1, lesson + 1))
  );
  get('buyCourse').addEventListener('click', purchase);
  get('addCart').addEventListener('click', () => {
    if (!window.OfoqFrontend.requireLogin()) return;
    store.toggle('cart', id);
    render();
  });
  get('wishCourse').addEventListener('click', () => {
    if (!window.OfoqFrontend.requireLogin()) return;
    store.toggle('wishlist', id);
    render();
  });
  get('lessonNotes').value = store.state.notes[id + ':' + lesson] || '';
  get('lessonNotes').addEventListener('input', () => {
    clearTimeout(noteTimer);
    noteTimer = setTimeout(saveNote, 400);
  });
  addEventListener('pagehide', saveNote);
  render();
  loadContent();
  addEventListener('saei:checkout-confirmed', loadContent);
})();
