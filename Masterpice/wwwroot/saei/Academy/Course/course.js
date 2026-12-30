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
  if (course.price > 0) get('courseNotice').textContent = 'الدفع متاح عبر PayPal. احفظ تقدّمك في حسابك أثناء التعلّم.';
  if (course.instructor) get('courseInstructor').insertAdjacentHTML(
    'beforeend',
    OfoqPublishers.card(OfoqPublishers.forRecord('course', course))
  );
  get('courseCover').src = course.coverImage?.url || OfoqLearning.cover(id);
  get('coursePrice').textContent = course.price ? '$' + course.price : 'مجاني';
  function renderOutline() {
    get('learningOutcomes').replaceChildren();
    get('learningOutcomes').closest('.outcomes').hidden = !course.syllabus.length && !course.project;
    get('courseFacts').textContent =
      [
        course.hours ? course.hours + ' ساعة في المسار' : '',
        course.syllabus.length + ' دروس تفاعلية',
        { beginner: 'مبتدئ', intermediate: 'متوسط', advanced: 'متقدم' }[course.level] || course.level
      ].filter(Boolean).join(' · ');
    course.syllabus.forEach((title) => {
      const item = document.createElement('li');
      item.textContent = '✓ ' + title;
      get('learningOutcomes').append(item);
    });
    get('courseProject').hidden = !course.project;
    if (course.project) get('courseProject').textContent = 'مشروعك التطبيقي: ' + course.project;
  }
  renderOutline();
  let lesson = store.has(id) ? store.state.current[id] : 0;
  let noteTimer;
  let progressReady = false;
  const pendingNotes = new Map();
  const savedNotes = new Map();
  let content = [];
  let granted = false;
  let coursePdf;

  const action = get('buyCourse');
  const intro = document.querySelector('.course-intro');
  const purchasePanel = intro.querySelector('.purchase-panel');
  let checkingAccess = course.price > 0 && window.OfoqFrontend.user.role === 'member';
  let loading = false;

  async function loadContent(recheck = false) {
    if (course.price > 0 && window.OfoqFrontend.user.role !== 'member') return;
    try {
      loading = true;
      action.disabled = true;
      action.textContent = 'جارٍ التحقق من الدروس…';
      get('contentAccess').textContent = '';
      const result = await OfoqPayment.courseContent(id);
      content = result.lessons;
      course.syllabus = content.map(item => item.title);
      renderOutline();
      coursePdf = result.detailsPdfUrl;
      granted = true;
      if (course.price > 0 && !store.has(id) && !await store.enroll([id])) {
        throw new Error('تعذّر مزامنة التسجيل. حاول مجددًا.');
      }
      if (!content[lesson]) lesson = 0;
      get('classroom').hidden = !content.length;
      get('contentAccess').textContent = content.length ? '' : recheck
        ? 'تم التحقق الآن. لم ينشر المدرّس أي درس بعد.'
        : 'لا توجد دروس منشورة لهذه الدورة بعد.';
      await loadProgress();
    } catch (error) {
      get('classroom').hidden = true;
      get('contentAccess').textContent = error.message;
    } finally {
      checkingAccess = false;
      loading = false;
      action.disabled = false;
      render();
    }
  }

  const videoRoute = new URL('../../../checkout/lesson-video/', location.href);
  const player = get('lessonVideo');
  const playerError = get('lessonVideoError');
  player.addEventListener('error', () => { playerError.hidden = !player.hasAttribute('src'); });

  let activeVideo;
  const completing = new Set();
  const retryCompletion = new Set();
  const certificateDialog = get('certificateDialog');
  certificateDialog.addEventListener('close', () => get('certificateFrame').removeAttribute('src'));
  const saves = new Map();
  // played contains only rendered intervals. Seeking changes currentTime without filling gaps.
  function captureWatch(item) {
    const played = player.played;
    const ranges = [...(item.ranges || [])];
    for (let i = 0; i < played.length; i++) {
      const start = Math.round(played.start(i) * 1000);
      const end = Math.round(played.end(i) * 1000);
      if (end > start) ranges.push({ start, end });
    }
    const merged = [];
    for (const range of ranges.sort((a, b) => a.start - b.start)) {
      const previous = merged.at(-1);
      if (previous && range.start <= previous.end + 1) previous.end = Math.max(previous.end, range.end);
      else merged.push({ ...range });
    }
    item.ranges = merged;
    item.durationMs = Math.round(player.duration * 1000);
    return { durationMs: item.durationMs, played: merged };
  }

  function savePosition(event) {
    const item = activeVideo;
    if (!item || !progressReady || !player.readyState || !Number.isFinite(player.duration) ||
        player.ended || completing.has(item.id)) return;
    const seconds = Math.floor(player.currentTime);
    const completed = store.state.progress[id].includes(content.indexOf(item));
    if (item.position === seconds && event?.type !== 'playing' && event?.type !== 'pause') return;
    item.position = seconds;
    const change = { playbackSeconds: seconds };
    if (!completed) Object.assign(change, captureWatch(item));
    const write = async () => {
      try {
        await OfoqPayment.saveCourseProgress(id, item.id, change);
      } catch {
        if (item.position === seconds) item.position = null;
        get('notesStatus').textContent = 'تعذّر حفظ موضع الفيديو.';
      }
    };
    saves.set(item.id, (saves.get(item.id) || Promise.resolve()).then(write));
  }
  player.addEventListener('playing', savePosition);
  player.addEventListener('loadedmetadata', () => {
    if (activeVideo?.position > 0 && activeVideo.position < player.duration)
      player.currentTime = activeVideo.position;
  });
  player.addEventListener('timeupdate', () => {
    if (activeVideo && Math.abs(player.currentTime - (activeVideo.position || 0)) >= 10) savePosition();
  });
  player.addEventListener('ended', () => {
    const item = activeVideo;
    if (!player.ended || !progressReady || !item || item !== content[lesson] ||
        store.state.progress[id].includes(lesson)) return;
    const { durationMs, played } = captureWatch(item);
    const covered = played.length && played[0].start <= 1 ? played[0].end : 0;
    if (played.length !== 1 || covered < durationMs - Math.min(50, durationMs / 100)) {
      player.currentTime = Math.max(0, covered / 1000 - 0.1);
      item.position = null;
      get('completionStatus').textContent = 'بقيت أجزاء لم تشاهدها. اضغط تشغيل للمتابعة من أول جزء ناقص.';
      return;
    }
    setCompletion(lesson, true);
  });
  for (const event of ['pause', 'seeked']) player.addEventListener(event, savePosition);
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
        const history = row?.watchHistory ? JSON.parse(row.watchHistory) : null;
        const sameVideo = history?.Source === item.videoUrl;
        item.ranges = sameVideo ? history.Ranges.map(r => ({ start: r.Start, end: r.End })) : [];
        item.position = sameVideo || row?.isCompleted ? row?.playbackSeconds || 0 : 0;
        if (row?.isCompleted) store.state.progress[id].push(index);
        const notes = row?.notes || '';
        store.state.notes[id + ':' + index] = notes;
        savedNotes.set(index, notes);
      }
      store.save();
      const latest = rows.filter(row => row.playbackSeconds > 0 && content.some(item => item.id === row.lessonId))
        .sort((a, b) => Date.parse(b.updatedAt) - Date.parse(a.updatedAt))[0];
      if (latest) lesson = content.findIndex(item => item.id === latest.lessonId);
      // Reopen at the video that was left in the middle, or at the first lesson still to finish.
      const finished = index => store.state.progress[id].includes(index);
      if (!latest || finished(lesson)) lesson = Math.max(0, content.findIndex((_, index) => !finished(index)));
      get('lessonNotes').value = store.state.notes[id + ':' + lesson] || '';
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
    const waiting = owned && !content.length;
    const learning = course.price > 0 && granted;
    intro.classList.toggle('is-learning', learning);
    purchasePanel.hidden = checkingAccess || learning;
    get('refreshLessons').hidden = !learning || !get('classroom').hidden;
    get('refreshLessons').disabled = loading;
    const full = !owned && course.isFull;
    action.disabled = loading || full;
    action.textContent = full ? 'وصلت الدورة إلى الحد الأقصى للمقاعد.'
      : loading ? 'جارٍ التحقق من الدروس…'
      : waiting ? 'تحقّق من دروس جديدة'
      : owned ? 'متابعة التعلّم ←'
      : course.price
        ? 'اشترِ الآن — $' + course.price
        : 'التحق مجانًا';
    get('addCart').hidden = owned || full || !course.price;
    get('addCart').textContent = store.state.cart.includes(id) ? 'إزالة من السلة' : 'أضف إلى السلة';
    get('wishCourse').textContent = store.state.wishlist.includes(id)
      ? '♥ في المفضلة'
      : '♡ أضف للمفضلة';
    get('wishCourse').setAttribute('aria-pressed', String(store.state.wishlist.includes(id)));
    get('previewAccess').textContent = waiting ? 'ستظهر الدروس هنا عند نشرها.' : owned
      ? 'يمكنك متابعة الدروس وحفظ تقدّمك وملاحظاتك في حسابك.'
      : course.price ? 'تتوفر الدروس بعد تأكيد الدفع.' : 'التحق مجانًا لحفظ تقدّمك في حسابك.';
    const current = content[lesson];
    const saving = completing.has(current?.id);
    const retry = retryCompletion.has(current?.id);
    const button = get('completeLesson');
    button.disabled = !progressReady || !owned || !current || saving;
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
    button.hidden = Boolean(activeVideo && !done && !retry);
    if (retry && !done) button.textContent = 'إعادة حفظ الإكمال';
    get('completionStatus').textContent = saving ? 'جارٍ حفظ التقدّم…'
      : retry ? 'تعذّر حفظ التقدّم. حاول مرة أخرى.'
      : activeVideo && progressReady && !done ? 'يُحتسب الدرس بعد مشاهدة الفيديو كاملًا دون تخطّي أي جزء.' : '';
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
      if (!content.length || get('classroom').hidden) await loadContent(true);
      if (get('classroom').hidden) return;
      get('lessonTitle').setAttribute('tabindex', '-1');
      get('lessonTitle').focus({ preventScroll: true });
      get('classroom').scrollIntoView({
        behavior: matchMedia('(prefers-reduced-motion: reduce)').matches ? 'instant' : 'smooth'
      });
      return;
    }
    const done = () => {
      render();
      if (content.length) get('classroom').scrollIntoView({ behavior: 'smooth' });
    };
    if (course.price) store.checkout([id], done);
    else {
      if (!await store.enroll([id])) return;
      await loadProgress();
      done();
    }
  }
  async function setCompletion(index, done) {
    const item = content[index];
    if (!progressReady || !item || completing.has(item.id)) return;
    completing.add(item.id);
    retryCompletion.delete(item.id);
    render();
    try {
      await saves.get(item.id);
      const change = { isCompleted: done };
      change.playbackSeconds = 0;
      if (done && item.durationMs) {
        change.durationMs = item.durationMs;
        change.played = item.ranges;
      }
      await OfoqPayment.saveCourseProgress(id, item.id, change);
      item.position = 0;
      if (!done) {
        item.ranges = [];
        if (item === activeVideo) player.load();
      }
      store.complete(id, index, done);
    } catch {
      retryCompletion.add(item.id);
      return;
    } finally {
      completing.delete(item.id);
      render();
    }

    const certificate = get('courseCertificate');
    if (done && !certificate.hidden && !certificateDialog.open) {
      get('certificateFrame').src = certificate.href;
      certificateDialog.showModal();
    }
  }

  get('completeLesson').addEventListener('click', () => {
    setCompletion(lesson, !store.state.progress[id].includes(lesson));
  });

  get('nextLesson').addEventListener('click', () =>
    selectLesson(Math.min(course.syllabus.length - 1, lesson + 1))
  );
  get('refreshLessons').addEventListener('click', () => loadContent(true));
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
