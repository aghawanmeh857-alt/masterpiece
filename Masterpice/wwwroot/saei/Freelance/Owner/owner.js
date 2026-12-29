document.querySelectorAll('form').forEach((form) => (form.autocomplete = 'off'));
(function () {
  const statuses = {
    pending: 'جديد',
    shortlist: 'قائمة مختصرة',
    accepted: 'مقبول',
    rejected: 'مرفوض'
  };
  function localDateTime(value) {
    const date = new Date(value);
    if (!Number.isFinite(date.getTime())) return '';
    return new Date(date.getTime() - date.getTimezoneOffset() * 60000).toISOString().slice(0, 16);
  }
  const $ = (id) => document.getElementById(id),
    el = (tag, text, cls) => {
      const n = document.createElement(tag);
      if (text !== undefined) n.textContent = text;
      if (cls) n.className = cls;
      return n;
    };
  const id = new URLSearchParams(location.search).get('id');
  const app = window.OfoqFrontend;
  const projects = app.ideas.filter((idea) => idea.ownerUserId === app.profile.userKey);
  const project = id === null ? projects[0] : projects.find((p) => String(p.id) === id);
  const projectSelect = $('ownerProject');
  projects.forEach((item) => {
    const option = el('option', item.title);
    option.value = item.id;
    projectSelect.append(option);
  });
  projectSelect.value = project ? String(project.id) : '';
  projectSelect.addEventListener('change', () => {
    window.OfoqFrontend.navigate(
      window.siteThemeUrl('./owner.html?id=' + encodeURIComponent(projectSelect.value))
    );
  });
  $('ownerProjectTitle').textContent = project ? project.title : 'المنشور غير موجود';
  $('projectApplicantsPanel').hidden = !project;
  $('year').textContent = new Date().getFullYear();
  if (project) {
    const model = { records: [] };
    let selected = null;
    const applicantsUrl = new URL('../../../checkout/project/' + encodeURIComponent(project.id) + '/applicants', location.href);
    let applicants = [];
    const rankingForm = $('rankApplicantsForm');
    const rankingCount = $('rankApplicantCount');
    const rankingButton = $('rankApplicantsButton');
    const rankingStatus = $('applicantRankingStatus');
    const applicantSearch = $('applicantSearch');
    const applicantFilter = $('applicantFilter');
    const applicantsToolbar = applicantSearch.closest('.applicants-toolbar');
    let showAllApplicants = $('showAllApplicants');
    if (!showAllApplicants) {
      showAllApplicants = el('button', 'عرض كل المتقدّمين', 'btn btn-small-outline');
      showAllApplicants.id = 'showAllApplicants';
      showAllApplicants.type = 'button';
      rankingForm.append(showAllApplicants);
    }
    let rankedApplicants = null;
    let unevaluatedApplicants = [];
    const reviewStates = { pending: 'Pending', shortlist: 'Shortlist', accepted: 'Accepted', rejected: 'Rejected' };
    async function fetchApplicants() {
      const response = await fetch(applicantsUrl, { cache: 'no-store', redirect: 'error' });
      if (!response.ok) throw new Error('تعذّر تحميل طلبات المشروع. حدّث الصفحة وحاول مجددًا.');
      return response.json();
    }
    const requestRanking = body => fetch(applicantsUrl.href + '/rank', {
      method: 'POST', redirect: 'error',
      headers: { 'Content-Type': 'application/json', RequestVerificationToken: app.user.requestToken },
      body: JSON.stringify(body)
    });
    async function loadApplicants() {
      try {
        applicants = await fetchApplicants();
        rankingCount.max = applicants.length;
        rankingCount.disabled = applicants.length === 0;
        rankingButton.disabled = applicants.length === 0;
        if (applicants.length) rankingCount.value = Math.min(Number(rankingCount.value), applicants.length);
        render();
        // The resumes are read ahead, so the comparison is ready when it is asked for.
        if (applicants.length) requestRanking({ count: 1, prepare: true }).catch(() => {});
      } catch {
        notice('تعذّر تحميل طلبات المشروع. حدّث الصفحة وحاول مجددًا.');
      }
    }
    function notice(text) {
      $('applicantStatus').textContent = text;
    }
    function button(text, action, record, cls = 'btn btn-small-outline') {
      const b = el('button', text, cls);
      b.type = 'button';
      b.dataset.applicant = record.id;
      b.dataset.action = action;
      return b;
    }
    function render() {
      const statusKeys = { Pending: "pending", Shortlist: "shortlist", Accepted: "accepted", Rejected: "rejected" };
      model.records = applicants.map(row => ({
          id: String(row.applicationId),
          application: row,
          name: row.name || "متقدم للمشروع",
          specialty: row.role || 'متقدم للمشروع',
          experience: row.experience || '',
          message: row.message || 'لم يرفق رسالة.',
          rating: '—',
          price: row.proposedAmount || project.budget,
          weeks: row.weeks || project.weeks,
          skills: String(row.skills || '')
            .split(',')
            .filter(Boolean),
          status: statusKeys[row.status] || 'pending',
          proposedMeeting: row.proposedInterviewAt,
          meeting: row.interviewAt && row.interviewUrl && row.status !== "Rejected" ? {
            provider: row.interviewProvider, date: row.interviewAt,
            url: row.interviewUrl, page: row.interviewUrl
          } : null
        }));
      const query = applicantSearch.value.trim().toLowerCase();
      const status = applicantFilter.value;
      const recordsById = new Map(model.records.map((record) => [record.id, record]));
      const visible = rankedApplicants
        ? rankedApplicants.map((result, index) => ({
            record: recordsById.get(String(result.applicationId)), result, position: index + 1
          })).concat(unevaluatedApplicants.map((row) => ({
            record: recordsById.get(String(row.applicationId)), unevaluated: row
          }))).filter(({ record }) => record)
        : model.records.filter((record) =>
            (!status || record.status === status) &&
            (record.name + ' ' + record.specialty + ' ' + record.skills.join(' ')).toLowerCase().includes(query)
          ).map((record) => ({ record }));
      const hasRanking = rankedApplicants !== null;
      applicantsToolbar.hidden = hasRanking;
      applicantsToolbar.style.display = hasRanking ? 'none' : '';
      showAllApplicants.hidden = !hasRanking;
      showAllApplicants.style.display = hasRanking ? '' : 'none';
      $('applicantCount').textContent = model.records.length === 1 ? 'متقدم واحد' : model.records.length === 2 ? 'متقدمان' : model.records.length + ' متقدمين';
      $('applicantList').replaceChildren(
        ...visible.map(({ record: r, result, position, unevaluated }) => {
          const card = el('article', undefined, 'applicant-card'),
            heading = el('div', undefined, 'applicant-heading'),
            info = el('div'),
            avatar = el('a', r.name.slice(0, 1), 'candidate-avatar'),
            name = el('h3'),
            nameLink = el('a', r.name);
          for (const link of [avatar, nameLink]) {
            link.href = window.OfoqPublishers.url('Profile', r.application.recipientId);
            link.title = 'عرض البروفايل';
            link.dataset.userContent = '';
          }
          avatar.setAttribute('aria-hidden', 'true');
          avatar.tabIndex = -1;
          name.append(nameLink);
          info.append(
            name,
            el('p', [r.specialty, r.experience, r.application.email].filter(Boolean).join(' · '))
          );
          heading.append(
            avatar,
            info,
            el('span', statuses[r.status], 'candidate-state ' + r.status)
          );
          card.append(heading);
          if (result) {
            const assessment = el('div', undefined, 'applicant-ranking-result');
            const title = el('div', undefined, 'applicant-ranking-result-title');
            title.append(el('strong', 'الترتيب ' + position), el('span', result.score + ' / 100', 'candidate-state'));
            assessment.append(title, el('p', result.reason));
            if (result.evidence) {
              const excerpt = el('blockquote', result.evidence);
              excerpt.dir = 'auto';
              assessment.append(excerpt);
            }
            card.append(assessment);
          }
          if (unevaluated) {
            const note = el('div', undefined, 'applicant-ranking-result');
            const title = el('div', undefined, 'applicant-ranking-result-title');
            title.append(el('strong', 'غير مقيّم بالذكاء الاصطناعي'));
            note.append(title, el('p', unevaluated.reason === 'noResume'
              ? 'لم يُرفق المتقدّم سيرة ذاتية. راجع بياناته يدويًا، فالطلب ما زال قائمًا.'
              : 'تعذّرت قراءة نص السيرة المرفقة. افتح الملف وراجعه يدويًا.'));
            card.append(note);
          }
          const complete = Number(r.application.completeness);
          if (Number.isFinite(complete)) {
            const meter = el('div', undefined, 'candidate-completeness');
            const bar = el('progress');
            bar.max = 100;
            bar.value = complete;
            bar.setAttribute('aria-label', 'اكتمال الطلب');
            const percent = el('strong', complete + '%');
            percent.dir = 'ltr';
            meter.append(el('span', 'اكتمال الطلب'), bar, percent);
            if (!r.application.resumeUrl) meter.append(el('span', 'بدون سيرة ذاتية', 'candidate-state'));
            card.append(meter);
          }
          card.append(el('p', r.message, 'candidate-message'));
          const tags = el('div', undefined, 'candidate-skills');
          r.skills.forEach((skill) => tags.append(el('span', skill)));
          card.append(tags, el('p', '$' + r.price + ' · ' + (r.weeks == 1 ? 'أسبوع واحد' : r.weeks == 2 ? 'أسبوعان' : r.weeks + (r.weeks <= 10 ? ' أسابيع' : ' أسبوع')), 'candidate-offer'));
          if (r.proposedMeeting && r.status !== "rejected") {
            const preferred = new Intl.DateTimeFormat(window.SaeiDateLocale || 'ar-JO', {
              dateStyle: 'medium', timeStyle: 'short', timeZone: 'Asia/Amman'
            }).format(new Date(r.proposedMeeting));
            card.append(el('p', 'موعد اقترحه المتقدّم · ' + preferred, 'meeting-card'));
          }
          if (r.meeting) {
            const meeting = el('div', undefined, 'meeting-card');
            meeting.append(
              el(
                'strong',
                (r.meeting.provider === 'jitsi' ? 'غرفة سعي' : 'Zoom') +
                  ' · ' +
                  new Intl.DateTimeFormat(window.SaeiDateLocale || 'ar-JO', {
                    dateStyle: 'medium',
                    timeStyle: 'short',
                    timeZone: 'Asia/Amman'
                  }).format(new Date(r.meeting.date))
              )
            );
            const join = el('a', 'فتح المقابلة ↗', 'details-link');
            join.href = r.meeting.provider === 'zoom' ? r.meeting.page : window.siteThemeUrl(r.meeting.page);
            if (r.meeting.provider === 'zoom') {
              join.target = '_blank';
              join.rel = 'noopener noreferrer';
            }
            meeting.append(window.SaeiInterviewGate(join, r.meeting.date), button('نسخ رابط المقابلة', 'copy', r));
            card.append(meeting);
          }
          const actions = el('div', undefined, 'candidate-actions');
          actions.append(
            button('الملف والأعمال', 'profile', r),
            button('مراسلة', 'message', r),
            button(r.meeting ? 'تعديل الموعد' : 'تحديد مقابلة', 'meeting', r, 'btn btn-orange')
          );
          for (const [value, title] of [
            ['shortlist', 'قائمة مختصرة'],
            ['accepted', 'قبول'],
            ['rejected', 'رفض']
          ]) {
            const b = button(title, value, r);
            b.disabled = r.status === value;
            actions.append(b);
          }
          if (r.status === 'rejected' || r.status === 'accepted')
            actions.append(button('إعادة للمراجعة', 'pending', r));
          if (r.status === 'rejected')
            actions.querySelector('[data-action="meeting"]').disabled = true;
          card.append(actions);
          return card;
        })
      );
      if (!visible.length) {
        const message = rankedApplicants ? 'لا توجد سير قابلة للترتيب.' : 'لا توجد طلبات مطابقة.';
        $('applicantList').append(el('p', message, 'demo-note'));
      }
    }
    async function showRanking(data, count) {
      const results = data.applicants.slice(0, count);
      const unevaluated = data.unevaluated || [];
      const shown = [...results, ...unevaluated];
      const currentIds = new Set(applicants.map((record) => record.applicationId));
      if (data.total !== applicants.length || shown.some((result) => !currentIds.has(result.applicationId))) {
        const latest = await fetchApplicants();
        const latestIds = new Set(latest.map((record) => record.applicationId));
        if (shown.some((result) => !latestIds.has(result.applicationId)))
          throw new Error('تغيّرت طلبات المشروع أثناء التحليل. أعد الترتيب لعرض النتائج الحالية.');
        applicants = latest;
        rankingCount.max = latest.length;
      }
      rankedApplicants = results;
      unevaluatedApplicants = unevaluated;
      render();
      const outside = data.analyzed - results.length;
      const summary = ['تم عرض ' + results.length + ' من أصل ' + data.total + ' طلبًا.'];
      if (outside > 0) summary.push('تم إخفاء ' + outside + ' طلبات خارج العدد المطلوب.');
      if (unevaluated.length) summary.push('طلبات غير مقيّمة بالذكاء الاصطناعي: ' + unevaluated.length + '.');
      rankingStatus.textContent = summary.join(' ');
      rankingCount.value = Math.min(count, applicants.length);
    }
    rankingForm.addEventListener('submit', async (event) => {
      event.preventDefault();
      if (rankingButton.disabled || !rankingForm.reportValidity()) return;
      const count = Number(rankingCount.value);
      rankingButton.disabled = true;
      rankingCount.disabled = true;
      showAllApplicants.disabled = true;
      rankingForm.setAttribute('aria-busy', 'true');
      rankingStatus.textContent = 'جاري قراءة السير ومقارنتها بمتطلبات المشروع…';
      try {
        const response = await requestRanking({ count });
        const data = await response.json().catch(() => null);
        if (!response.ok || !data) throw new Error(data?.error || window.SaeiRefusal(response.status) || 'تعذّر تحليل السير. حاول مجددًا.');
        await showRanking(data, count);
      } catch (error) {
        rankingStatus.textContent = error.message || 'تعذّر تحليل السير. حاول مجددًا.';
      } finally {
        rankingForm.removeAttribute('aria-busy');
        rankingCount.disabled = false;
        rankingButton.disabled = false;
        showAllApplicants.disabled = false;
      }
    });
    showAllApplicants.addEventListener('click', () => {
      rankedApplicants = null;
      rankingStatus.textContent = '';
      applicantSearch.value = '';
      applicantFilter.value = '';
      render();
      applicantSearch.focus();
    });
    applicantSearch.addEventListener('input', render);
    applicantFilter.addEventListener('change', render);
    async function reviewApplicant(record, status) {
      const response = await fetch(applicantsUrl.href + '/' + record.id, {
        method: 'POST', redirect: 'error',
        headers: { 'Content-Type': 'application/json', RequestVerificationToken: app.user.requestToken },
        body: JSON.stringify({ status: reviewStates[status] })
      });
      if (!response.ok) {
        const result = await response.json().catch(() => null);
        throw new Error(result?.error || window.SaeiRefusal(response.status) || 'تعذّر حفظ حالة الطلب. حاول مجددًا.');
      }
      record.application.status = reviewStates[status];
      render();
      notice('تم تحديث حالة الطلب: ' + statuses[status]);
    }
    function openInterview(record) {
      selected = record.id;
      const form = $('meetingForm');
      form.reset();
      $('meetingError').textContent = '';
      $('meetingCandidate').textContent = 'مقابلة ' + record.name;
      form.elements.namedItem('date').value = record.proposedMeeting
        ? localDateTime(record.proposedMeeting)
        : record.meeting ? localDateTime(record.meeting.date) : '';
      form.elements.namedItem('provider').value = record.meeting?.provider || 'jitsi';
      form.elements.namedItem('url').value = record.meeting?.provider === 'zoom' ? record.meeting.url : '';
      providerFields();
      $('meetingDialog').showModal();
    }
    document.addEventListener('click', async (event) => {
      const b = event.target.closest('button');
      if (!b) return;
      if (b.dataset.close) $(b.dataset.close).close();
      if (!b.dataset.applicant) return;
      const r = model.records.find((item) => item.id === b.dataset.applicant);
      if (!r) return;
      selected = r.id;
      if (statuses[b.dataset.action]) {
        b.disabled = true;
        try {
          await reviewApplicant(r, b.dataset.action);
        } catch (error) {
          notice(error.message || 'تعذّر حفظ حالة الطلب. حاول مجددًا.');
          b.disabled = false;
        }
      }
      if (b.dataset.action === 'copy' && r.meeting) {
        try {
          await navigator.clipboard.writeText(r.meeting.page);
          notice('تم نسخ رابط المقابلة.');
        } catch {
          notice('تعذّر النسخ؛ يمكنك فتح المقابلة ونسخ الرابط.');
        }
      }
      if (b.dataset.action === 'profile') {
        const profileDialog = $('candidateProfile');
        const name = String(r.name || '');
        $('candidateProfileName').textContent = name;
        const initial = $('candidateProfileInitial');
        if (initial) initial.textContent = Array.from(name.trim())[0] || '•';
        $('candidateProfileBio').textContent = [r.specialty, r.experience].filter(Boolean).join(' · ');
        const skills = $('candidateProfileSkills');
        if (skills) {
          const tags = (Array.isArray(r.skills) ? r.skills : []).map(skill => {
            const tag = el('bdi', skill);
            tag.dataset.userContent = '';
            return tag;
          });
          skills.replaceChildren(...tags);
          skills.hidden = !tags.length;
        }
        $('candidatePortfolio').replaceChildren();
        for (const [title, url] of [
          ['السيرة الذاتية', (/^[/]application-documents[/][a-f0-9]{32}[.](pdf|docx?)$/.test(r.application.resumeUrl || '') ? r.application.resumeUrl : '')],
          ['معرض الأعمال', r.application.portfolioUrl]
        ]) {
          if (!url) continue;
          if (title === 'معرض الأعمال' && !/^https?:\/\//i.test(url)) continue;
          const link = el('a', undefined, 'candidate-attachment');
          const icon = el('span', title === 'السيرة الذاتية' ? '▤' : '◇', 'candidate-attachment-icon');
          const arrow = el('span', '↗', 'candidate-attachment-arrow');
          icon.setAttribute('aria-hidden', 'true');
          arrow.setAttribute('aria-hidden', 'true');
          link.append(icon, el('span', title), arrow);
          link.href = url;
          link.target = '_blank';
          link.rel = 'noopener noreferrer';
          $('candidatePortfolio').append(link);
        }
        if (!$('candidatePortfolio').children.length)
          $('candidatePortfolio').append(
            el('p', 'لم يرفق المتقدم سيرة أو رابط أعمال.', 'demo-note')
          );
        if (!profileDialog.open) profileDialog.showModal();
      }
      if (b.dataset.action === 'message') {
        const messages = new URL('../../Account/Messages/messages.html', location.href);
        messages.searchParams.set('recipient', r.application.recipientId);
        app.navigate(messages.href);
      }
      if (b.dataset.action === 'meeting') openInterview(r);
    });
    function providerFields() {
      const zoom = $('meetingForm').elements.provider.value === 'zoom';
      $('zoomField').hidden = !zoom;
      $('meetingForm').elements.url.required = zoom;
    }
    $('meetingForm').elements.provider.addEventListener('change', providerFields);
    $('meetingForm').addEventListener('input', () => ($('meetingError').textContent = ''));
    $('meetingForm').addEventListener('submit', async (event) => {
      event.preventDefault();
      const form = event.currentTarget;
      if (!form.reportValidity()) return;
      const when = new Date(form.elements.date.value);
      if (!Number.isFinite(when.getTime()) || when <= new Date()) {
        $('meetingError').textContent = 'اختر موعدًا في المستقبل.';
        return;
      }
      const record = model.records.find(item => item.id === selected);
      const submit = form.querySelector('button[type=submit]');
      if (!record || submit.disabled) return;
      submit.disabled = true;
      try {
        const response = await fetch(applicantsUrl.href + '/' + record.id + '/interview', {
          method: 'POST', redirect: 'error',
          headers: { 'Content-Type': 'application/json', RequestVerificationToken: app.user.requestToken },
          body: JSON.stringify({
            provider: form.elements.provider.value, date: when.toISOString(), url: form.elements.url.value
          })
        });
        const result = await response.json().catch(() => null);
        if (!response.ok) throw new Error(result?.error || window.SaeiRefusal(response.status) || 'تعذّر حفظ موعد المقابلة.');
        Object.assign(record.application, result);
        $('meetingDialog').close();
        render();
        notice('تم حفظ المقابلة وظهر الموعد في طلبات المتقدّم.');
      } catch (error) {
        $('meetingError').textContent = error.message || 'تعذّر حفظ موعد المقابلة.';
      } finally {
        submit.disabled = false;
      }
    });
    import(new URL('owner-assistant.js?v=voice-7', location.href).href).then(({ mountOwnerAssistant }) => {
      function findRecord(id) {
        const record = model.records.find((item) => item.id === String(id));
        if (!record) throw new Error('طلب التقديم غير ظاهر. حدّث الصفحة وحاول مجددًا.');
        return record;
      }
      mountOwnerAssistant({ app, project, actions: {
        rank: showRanking,
        shortlist: (id) => reviewApplicant(findRecord(id), 'shortlist'),
        schedule: (id) => openInterview(findRecord(id))
      } });
    }).catch(() => {});
    render();
    loadApplicants();
  }
})();
