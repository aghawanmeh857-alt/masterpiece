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
  const rows = {
    project: app.ideas.map((item) => ({
      title: item.title,
      description: item.description,
      href: new URL('Freelance/freelance.html#idea-' + item.id, root).href
    })),
    application: app.applications.map((item) => ({
      ...item,
      description:
        ({ project: 'مشروع', job: 'وظيفة', internship: 'تدريب' }[item.kind] || '') +
        ' · ' +
        item.status
    })),
    course: app.enrollments.map((row) => ({
      title: row.title,
      description: (row.totalLessons ? Math.round(100 * row.completedLessons / row.totalLessons) : row.progress || 0) + '% مكتمل',
      href: new URL('Academy/Course/course.html?id=' + row.courseId, root).href
    })),
    event: app.registrations.map((item) => ({
      ...item,
      description: 'تم تأكيد التسجيل'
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
  stats[3].querySelector('span').textContent = 'الفعاليات';
  document.querySelector('.preview-note').textContent =
    'تتبّع طلباتك وتسجيلاتك وتقدّمك في الدورات من حسابك.';
  const ammanOffset = new Intl.DateTimeFormat('en-US', { timeZone: 'Asia/Amman', timeZoneName: 'longOffset' });
  const ammanDate = new Intl.DateTimeFormat('ar-JO', { dateStyle: 'medium', timeStyle: 'short', timeZone: 'Asia/Amman' });
  function proposeInterview(item) {
    const dialog = document.createElement('dialog');
    dialog.className = 'interview-dialog';
    dialog.setAttribute('aria-label', 'اقتراح موعد مع صاحب المشروع');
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
        const endpoint = new URL('../checkout/project/' + encodeURIComponent(item.id) + '/interview-request', root);
        const response = await fetch(endpoint, {
          method: 'POST', redirect: 'error',
          headers: { 'Content-Type': 'application/json', RequestVerificationToken: app.user.requestToken },
          body: JSON.stringify({ date: date.toISOString() })
        });
        const result = await response.json().catch(() => null);
        if (!response.ok || !result) throw new Error(result?.error || 'تعذّر إرسال الموعد.');
        item.proposedInterviewAt = result.proposedInterviewAt;
        const shared = app.applications.find(row => row.kind === 'project' && row.id === item.id);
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
    get('activityCount').textContent = rows[filter].length + ' عناصر';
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
      const card = document.createElement('article');
      card.className = 'activity-card';
      card.dataset.activity = filter;
      const title = document.createElement('h3');
      title.textContent = item.title;
      const description = document.createElement('p');
      description.textContent = item.description;
      const link = document.createElement('a');
      link.href = item.href;
      link.textContent = 'فتح التفاصيل ←';
      card.append(title, description, link);
      if (filter === 'application' && item.interviewAt && item.interviewUrl) {
        const date = document.createElement('p');
        const provider = item.interviewProvider === 'zoom' ? 'Zoom' : 'Jitsi';
        date.textContent = 'موعد المقابلة عبر ' + provider + ' · ' + new Intl.DateTimeFormat('ar-JO', {
          dateStyle: 'medium', timeStyle: 'short', timeZone: 'Asia/Amman'
        }).format(new Date(item.interviewAt));
        const join = document.createElement('a');
        join.href = item.interviewUrl;
        join.textContent = 'الانضمام إلى مقابلة ' + provider + ' ↗';
        if (provider === 'Zoom') {
          join.target = '_blank';
          join.rel = 'noopener noreferrer';
        }
        card.append(date, join);
      }
      if (filter === 'application' && item.kind === 'project' && item.status !== 'مرفوض') {
        if (item.proposedInterviewAt) {
          const proposed = document.createElement('p');
          proposed.textContent = 'أُرسل الموعد المقترح لصاحب المشروع · ' + ammanDate.format(new Date(item.proposedInterviewAt));
          card.append(proposed);
        }
        const request = document.createElement('button');
        request.type = 'button';
        request.className = 'text-button';
        request.textContent = item.proposedInterviewAt ? 'تغيير الموعد المقترح' : 'اقترح موعد مقابلة';
        request.addEventListener('click', () => proposeInterview(item));
        card.append(request);
      }
      if (filter === 'application' && rows[filter].length) {
        const cancel = document.createElement('button');
        cancel.type = 'button';
        cancel.className = 'text-button';
        cancel.textContent = 'سحب الطلب';
        cancel.addEventListener('click', () => {
          app.log?.('withdrawal', 'سحب طلب: ' + item.title);
          app.applications = app.applications.filter(
            (row) => !(row.id === item.id && row.kind === item.kind)
          );
          rows.application = rows.application.filter((row) => row !== item);
          stats[1].querySelector('strong').textContent = app.applications.length;
          showSection(filter);
        });
        card.append(cancel);
      }
      if (filter === 'event' && rows.event.length) link.textContent = 'تفاصيل الفعالية ←';
      panel.append(card);
    }
  }
  buttons.forEach((button) =>
    button.addEventListener('click', () => showSection(button.dataset.filter))
  );
  showSection(new URLSearchParams(location.search).get('tab') || 'application');
})();
