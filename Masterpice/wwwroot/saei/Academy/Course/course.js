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
  get('courseCover').src = course.coverImage?.url || OfoqLearning.cover(id);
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
  let progressReady = false;
  const pendingNotes = new Map();
  const savedNotes = new Map();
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
      await loadProgress();
      render();
    } catch (error) {
      get('classroom').hidden = true;
      get('contentAccess').textContent = error.message;
    }
  }

  const videoRoute = new URL('../../../checkout/lesson-video/', location.href);
  const player = get('lessonVideo');
  const playerError = get('lessonVideoError');
  player.addEventListener('error', () => { playerError.hidden = !player.hasAttribute('src'); });

  let activeVideo;
  const saves = new Map();
  function savePosition() {
    const item = activeVideo;
    if (!item || !progressReady || !player.readyState || !Number.isFinite(player.duration)) return;
    const seconds = player.ended ? 0 : Math.floor(player.currentTime);
    if (item.position === seconds) return;
    item.position = seconds;
    const write = async () => {
      try {
        await OfoqPayment.saveCourseProgress(id, item.id, { playbackSeconds: seconds });
      } catch {
        if (item.position === seconds) item.position = null;
        get('notesStatus').textContent = 'تعذّر حفظ موضع الفيديو.';
      }
    };
    saves.set(item.id, (saves.get(item.id) || Promise.resolve()).then(write));
  }
  player.addEventListener('loadedmetadata', () => {
    if (activeVideo?.position > 0 && activeVideo.position < player.duration)
      player.currentTime = activeVideo.position;
  });
  player.addEventListener('timeupdate', () => {
    if (activeVideo && Math.abs(player.currentTime - (activeVideo.position || 0)) >= 10) savePosition();
  });
  for (const event of ['pause', 'seeked', 'ended']) player.addEventListener(event, savePosition);
  addEventListener('pagehide', savePosition);
  document.addEventListener('visibilitychange', () => { if (document.hidden) savePosition(); });

  function showVideo(item) {
    let uploaded = null;
    if (item.videoUrl) {
      try {
        const source = new URL(item.videoUrl, location.origin);
        if (source.origin === videoRoute.origin && source.pathname.startsWith(videoRoute.pathname)) uploaded = source.href;
      } catch {}
    }
    player.hidden = !uploaded;
    player.setAttribute('aria-label', 'فيديو ' + item.title);
    if (activeVideo === item && player.getAttribute('src') === uploaded) return Boolean(uploaded);
    savePosition();
    activeVideo = uploaded ? item : null;
    playerError.hidden = true;
    if (uploaded) player.src = uploaded;
    else {
      player.removeAttribute('src');
      player.load();
    }
    return Boolean(uploaded);
  }

  function showLinks(item, uploadedVideo) {
    const resources = get('lessonResources');
    resources.replaceChildren();
    for (const [value, title] of [
      [uploadedVideo ? null : item.videoUrl, 'مشاهدة فيديو الدرس'],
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

  async function loadProgress() {
    if (!store.has(id) || !content.length || progressReady) return;
    try {
      const rows = await OfoqPayment.courseProgress(id);
      const progress = new Map(rows.map(row => [row.lessonId, row]));
      store.state.progress[id] = [];
      for (const [index, item] of content.entries()) {
        const row = progress.get(item.id);
        item.position = row?.playbackSeconds || 0;
        if (row?.isCompleted) store.state.progress[id].push(index);
        const notes = row?.notes || '';
        store.state.notes[id + ':' + index] = notes;
        savedNotes.set(index, notes);
      }
      store.save();
      get('lessonNotes').value = store.state.notes[id + ':' + lesson] || '';
      const latest = rows.filter(row => row.playbackSeconds > 0 && content.some(item => item.id === row.lessonId))
        .sort((a, b) => Date.parse(b.updatedAt) - Date.parse(a.updatedAt))[0];
      if (latest) lesson = content.findIndex(item => item.id === latest.lessonId);
      progressReady = true;
    } catch {
      get('notesStatus').textContent = 'تعذّر تحميل تقدّمك. حدّث الصفحة وحاول مجددًا.';
    }
  }

  function saveNote() {
    clearTimeout(noteTimer);
    const index = lesson;
    if (!progressReady || !content[index]) return;
    const field = get('lessonNotes');
    const value = field.value;
    const pending = pendingNotes.get(index);
    if ((pending ? pending.value : savedNotes.get(index)) === value) return;
    store.note(id, index, value);
    const change = { value };
    pendingNotes.set(index, change);
    change.done = (async () => {
      await pending?.done;
      try {
        await OfoqPayment.saveCourseProgress(id, content[index].id, { notes: value });
        savedNotes.set(index, value);
        if (lesson === index && field.value === value)
          get('notesStatus').textContent = 'تم حفظ الملاحظة في حسابك.';
      } catch {
        if (lesson === index && field.value === value)
          get('notesStatus').textContent = 'تعذّر حفظ الملاحظة. حاول مجددًا.';
      } finally {
        if (pendingNotes.get(index) === change) pendingNotes.delete(index);
      }
    })();
  }

  function showLesson() {
    const item = content[lesson];
    if (!item) return;
    get('lessonIndex').textContent = 'الدرس ' + (lesson + 1) + ' / ' + content.length;
    get('lessonTitle').textContent = item.title;
    get('lessonBody').textContent = item.content || '';
    get('lessonBody').hidden = !item.content?.trim();
    showLinks(item, showVideo(item));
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
      ? 'يمكنك متابعة الدروس وحفظ تقدّمك وملاحظاتك في حسابك.'
      : course.price ? 'تتوفر الدروس بعد تأكيد الدفع.' : 'التحق مجانًا لحفظ تقدّمك في حسابك.';
    get('completeLesson').disabled = !progressReady || !owned || !content[lesson];
    get('completeLesson').textContent = done ? '✓ مكتمل — إلغاء الإكمال' : 'تحديد الدرس كمكتمل';
    get('nextLesson').disabled = !content[lesson + 1];
    get('lessonNotes').disabled = !progressReady || !owned || !content[lesson];
    get('progressPercent').textContent = percent + '%';
    get('courseProgress').value = percent;
    const certificate = get('courseCertificate');
    certificate.hidden = !owned || !content.length || !content.every((_, i) => store.state.progress[id].includes(i));
    if (!certificate.hidden) certificate.href = '../../../checkout/course/' + encodeURIComponent(id) + '/certificate';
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
      await loadProgress();
      done();
    }
  }
  get('completeLesson').addEventListener('click', async () => {
    const index = lesson;
    if (!progressReady || !content[index]) return;
    const done = !store.state.progress[id].includes(index);
    const button = get('completeLesson');
    if (button.disabled) return;
    button.disabled = true;
    try {
      await OfoqPayment.saveCourseProgress(id, content[index].id, { isCompleted: done });
      store.complete(id, index, done);
    } catch {
      get('notesStatus').textContent = 'تعذّر تحديث حالة الدرس. حاول مجددًا.';
    } finally {
      render();
    }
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
  addEventListener('saei:checkout-confirmed', async () => {
    await loadContent();
    if (granted && content.length) get('classroom').scrollIntoView({ block: 'start' });
  });
})();
