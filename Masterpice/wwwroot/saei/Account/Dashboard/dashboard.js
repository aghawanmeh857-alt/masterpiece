(function () {
  // Simple front-end previews. Updates stay on the current page only.
  window.componentsReady
    .then(() => {
      document.getElementById('year').textContent = new Date().getFullYear();
    })
    .catch(() => {});

  const profileForm = document.getElementById('profileForm');

  // This part runs only on the Profile page.
  if (profileForm) {
    const editButton = document.getElementById('editProfile');
    const cancelButton = document.getElementById('cancelEdit');
    const status = document.getElementById('profileStatus');
    let profile = {
      name: 'أليكس مورغان',
      role: 'مصمم واجهات ومطوّر مواقع',
      location: 'عمّان، الأردن',
      bio: 'أحوّل الأفكار إلى تجارب رقمية واضحة وسهلة. أستمتع ببناء المواقع والعمل مع أشخاص يهتمون بجودة التصميم.',
      skills: 'تصميم الواجهات, Figma, HTML, CSS, JavaScript'
    };

    function showProfile() {
      document.getElementById('profileName').textContent = profile.name;
      document.getElementById('profileRole').textContent = profile.role;
      document.getElementById('profileLocation').textContent = profile.location;
      document.getElementById('profileBio').textContent = profile.bio;
      document.getElementById('profileAvatar').textContent = profile.name[0].toUpperCase();
      const skills = document.getElementById('profileSkills');
      skills.replaceChildren();
      profile.skills
        .split(',')
        .map((skill) => skill.trim())
        .filter(Boolean)
        .forEach((skill) => {
          const tag = document.createElement('span');
          tag.textContent = skill;
          tag.dir = 'auto';
          skills.append(tag);
        });
      document.getElementById('profileSkillCount').textContent = skills.children.length;
    }

    function closeEditor() {
      profileForm.hidden = true;
      editButton.hidden = false;
      editButton.focus();
    }

    editButton.addEventListener('click', () => {
      profileForm
        .querySelectorAll('input, textarea')
        .forEach((input) => input.setCustomValidity(''));
      document.getElementById('editName').value = profile.name;
      document.getElementById('editRole').value = profile.role;
      document.getElementById('editLocation').value = profile.location;
      document.getElementById('editBio').value = profile.bio;
      document.getElementById('editSkills').value = profile.skills;
      profileForm.hidden = false;
      editButton.hidden = true;
      status.textContent = '';
      document.getElementById('editName').focus();
    });

    cancelButton.addEventListener('click', closeEditor);
    profileForm.addEventListener('input', (event) => {
      event.target.setCustomValidity('');
    });

    showProfile();
  }

  // The dashboard reflects only actions from this tab's current visit.
  const app = window.OfoqFrontend;
  const get = (id) => document.getElementById(id);
  const root = new URL('../../', location.href);
  const buttons = [...document.querySelectorAll('[data-filter]')];
  const panel = get('activityTitle').closest('section');
  panel.querySelectorAll('[data-activity]').forEach((card) => card.remove());
  const list = document.createElement('div');
  list.className = 'record-list';
  panel.append(list);
  const rows = {
    project: app.ideas.map((item) => ({
      title: item.title,
      kind: 'post', label: 'مشروع', status: 'منشور', date: item.createdAt || item.date,
      href: new URL('Freelance/freelance.html#idea-' + item.id, root).href
    })),
    application: app.applications.map((item) => ({
      ...item,
      label: { project: 'مشروع', job: 'وظيفة', internship: 'تدريب' }[item.kind]
    })),
    course: app.enrollments.map((row) => ({
      title: row.title,
      id: row.courseId, kind: 'course', label: 'دورة', date: row.date,
      percent: row.totalLessons ? Math.round(100 * row.completedLessons / row.totalLessons) : row.progress || 0,
      href: new URL('Academy/Course/course.html?id=' + row.courseId, root).href
    })),
    event: app.registrations.map((item) => ({
      ...item,
      kind: 'event', label: 'فعالية', status: 'تم تأكيد التسجيل'
    }))
  };
  const eventButton = document.createElement('button');
  eventButton.type = 'button';
  eventButton.dataset.filter = 'event';
  eventButton.textContent = 'فعالياتي';
  panel.querySelector('.activity-toolbar').append(eventButton);
  buttons.push(eventButton);
  const labels = {
    project: 'منشوراتي',
    application: 'طلباتي',
    course: 'تعلّمي',
    event: 'فعالياتي'
  };
  const stats = document.querySelectorAll('.stat-card');
  [rows.project.length, rows.application.length, rows.course.length, rows.event.length].forEach(
    (value, index) => {
      stats[index].querySelector('strong').textContent = value;
      stats[index].querySelector('small').hidden = true;
    }
  );
  stats[2].querySelector('span').textContent = 'الدورات';
  stats[3].querySelector('span').textContent = 'الفعاليات';
  document.querySelector('.preview-note').textContent =
    'تتبّع طلباتك وتسجيلاتك وتقدّمك في الدورات من حسابك.';
  const ammanOffset = new Intl.DateTimeFormat('en-US', { timeZone: 'Asia/Amman', timeZoneName: 'longOffset' });
  const ammanDate = new Intl.DateTimeFormat(window.SaeiDateLocale || 'ar-JO', { dateStyle: 'medium', timeStyle: 'short', timeZone: 'Asia/Amman' });
  // Isolated so a Latin provider name beside it cannot reorder the Arabic date.
  function dateText(value) {
    const time = document.createElement('bdi');
    time.className = 'record-when';
    time.textContent = ammanDate.format(new Date(value));
    return time;
  }
  function proposeInterview(item) {
    const dialog = document.createElement('dialog');
    dialog.className = 'interview-dialog';
    dialog.setAttribute('aria-label', item.kind === 'project' ? 'اقتراح موعد مع صاحب المشروع' : 'اقتراح موعد مع الشركة');
    dialog.innerHTML = '<form><h2>اقتراح موعد مقابلة</h2><label>الموعد بتوقيت عمّان <input class="form-control" type="datetime-local" required></label><p class="profile-status" role="status"></p><div class="dialog-buttons"><button class="btn btn-orange" type="submit">إرسال الموعد</button><button class="btn btn-small-outline" type="button">إلغاء</button></div></form>';
    const form = dialog.querySelector('form');
    const dateField = form.querySelector('input');
    const feedback = form.querySelector('[role=status]');
    const submit = form.querySelector('[type=submit]');
    form.querySelector('[type=button]').addEventListener('click', () => dialog.close());
    dialog.addEventListener('close', () => dialog.remove(), { once: true });
    form.addEventListener('submit', async (event) => {
      event.preventDefault();
      if (submit.disabled || !form.reportValidity()) return;
      const wallClock = new Date(dateField.value + ':00Z');
      const offset = ammanOffset.formatToParts(wallClock).find(part => part.type === 'timeZoneName').value.slice(3) || '+00:00';
      const date = new Date(dateField.value + ':00' + offset);
      if (!Number.isFinite(date.getTime()) || date <= new Date()) {
        feedback.textContent = 'اختر موعدًا في المستقبل.';
        return;
      }
      submit.disabled = true;
      try {
        const endpoint = new URL('../checkout/' + item.kind + '/' + encodeURIComponent(item.id) + '/interview-request', root);
        const response = await fetch(endpoint, {
          method: 'POST', redirect: 'error',
          headers: { 'Content-Type': 'application/json', RequestVerificationToken: app.user.requestToken },
          body: JSON.stringify({ date: date.toISOString() })
        });
        const result = await response.json().catch(() => null);
        if (!response.ok || !result) throw new Error(result?.error || window.SaeiRefusal(response.status) || 'تعذّر إرسال الموعد.');
        item.proposedInterviewAt = result.proposedInterviewAt;
        const shared = app.applications.find(row => row.kind === item.kind && row.id === item.id);
        if (shared) shared.proposedInterviewAt = result.proposedInterviewAt;
        dialog.close();
        showSection('application');
      } catch (error) {
        feedback.textContent = error.message || 'تعذّر إرسال الموعد.';
        submit.disabled = false;
      }
    });
    document.body.append(dialog);
    dialog.showModal();
  }
  function showSection(filter) {
    if (!rows[filter]) filter = 'application';
    panel.querySelectorAll('[data-activity]').forEach((card) => card.remove());
    get('activityTitle').textContent = labels[filter];
    get('activityDescription').textContent = 'نشاطك الحالي في ' + labels[filter];
    get('activityCount').textContent = rows[filter].length === 1 ? 'عنصر واحد' : rows[filter].length === 2 ? 'عنصران' : rows[filter].length + ' عناصر';
    buttons.forEach((button) =>
      button.setAttribute('aria-pressed', String(button.dataset.filter === filter))
    );
    const items = rows[filter].length
      ? rows[filter]
      : [
          {
            title: 'لا يوجد نشاط بعد',
            description: 'ابدأ باستكشاف الفرص والدورات، وسيظهر نشاطك هنا.',
            href: new URL(
              filter === 'course'
                ? 'Academy/academy.html'
                : filter === 'event'
                  ? 'Events/events.html'
                  : 'Freelance/freelance.html',
              root
            ).href
          }
        ];
    for (const item of items) {
      const { action, note, build } = window.SaeiRecordCard;
      const link = action('فتح التفاصيل ←', item.href);
      const { card, body, actions } = build({
        ...item,
        status: item.kind === 'course' ? (item.percent === 100 ? 'مكتملة' : 'مسجّل') : item.status,
        actions: [link]
      });
      card.dataset.activity = filter;
      if (item.kind === 'course' && item.percent === 100) {
        link.textContent = 'مراجعة الدروس ←';
        actions.prepend(action('عرض الشهادة', new URL('../checkout/course/' + encodeURIComponent(item.id) + '/certificate', root).href, true));
      }
      if (item.description && !rows[filter].length) body.append(note(item.description));
      if (filter === 'application' && item.interviewAt && item.interviewUrl) {
        const date = note('');
        const provider = item.interviewProvider === 'zoom' ? 'Zoom' : 'غرفة سعي';
        date.append('موعد المقابلة عبر ' + provider, dateText(item.interviewAt));
        const join = action(provider === 'Zoom' ? 'الانضمام إلى مقابلة Zoom ↗' : 'الدخول إلى غرفة المقابلة', item.interviewUrl, true);
        if (provider === 'Zoom') {
          join.target = '_blank';
          join.rel = 'noopener noreferrer';
        }
        actions.before(date);
        actions.prepend(window.SaeiInterviewGate(join, item.interviewAt));
      }
      if (filter === 'application' && ['project', 'job', 'internship'].includes(item.kind) &&
          !['مرفوض', 'تم التعيين', 'بدأ التدريب'].includes(item.status)) {
        if (item.proposedInterviewAt) {
          const proposed = note(item.kind === 'project' ? 'أُرسل الموعد المقترح لصاحب المشروع' : 'أُرسل الموعد المقترح للشركة');
          proposed.append(dateText(item.proposedInterviewAt));
          actions.before(proposed);
        }
        const request = action(item.proposedInterviewAt ? 'تغيير الموعد المقترح' : 'اقترح موعد مقابلة');
        request.addEventListener('click', () => proposeInterview(item));
        actions.append(request);
      }
      if (filter === 'application' && item.status === 'قيد المراجعة') {
        const cancel = action('سحب الطلب');
        cancel.classList.add('is-danger');
        cancel.addEventListener('click', async () => {
          const english = document.documentElement.lang === 'en';
          if (!confirm(english
            ? 'Withdraw this application? It will be removed for you and the publisher.'
            : 'سحب هذا الطلب؟ سيُحذف من حسابك ومن قائمة صاحب الفرصة.')) return;
          cancel.disabled = true;
          try {
            const response = await fetch(new URL('../checkout/withdraw/' + item.kind + '/' + encodeURIComponent(item.id), root), {
              method: 'POST', redirect: 'error',
              headers: { 'Content-Type': 'application/json', RequestVerificationToken: app.user.requestToken }
            });
            if (!response.ok) {
              const failure = await response.json().catch(() => null);
              throw new Error(failure?.error || window.SaeiRefusal(response.status) || 'تعذّر سحب الطلب. حدّث الصفحة وحاول مجددًا.');
            }
          } catch (error) {
            alert(error instanceof TypeError ? 'تعذّر سحب الطلب. حدّث الصفحة وحاول مجددًا.' : error.message);
            cancel.disabled = false;
            return;
          }
          app.log?.('withdrawal', 'سحب طلب: ' + item.title);
          app.applications = app.applications.filter(
            (row) => !(row.id === item.id && row.kind === item.kind)
          );
          rows.application = rows.application.filter((row) => row !== item);
          stats[1].querySelector('strong').textContent = app.applications.length;
          showSection(filter);
        });
        actions.append(cancel);
      }
      if (filter === 'event' && rows.event.length) link.textContent = 'تفاصيل الفعالية ←';
      list.append(card);
    }
  }
  buttons.forEach((button) =>
    button.addEventListener('click', () => showSection(button.dataset.filter))
  );
  showSection(new URLSearchParams(location.search).get('tab') || 'application');
})();
