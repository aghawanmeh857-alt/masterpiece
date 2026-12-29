(() => {
  // The interview line above a member's chat: its time, the join button, and setting or suggesting a time.
  const appRoot = new URL('../../../', document.currentScript.src);
  const node = (tag, text, css) => {
    const element = document.createElement(tag);
    if (text) element.textContent = text;
    if (css) element.className = css;
    return element;
  };
  const dateText = value => new Intl.DateTimeFormat(window.SaeiDateLocale || 'ar-JO', {
    dateStyle: 'medium', timeStyle: 'short'
  }).format(new Date(value));
  // The date field works in the device's own time.
  const localDateTime = value => {
    const date = new Date(value);
    return new Date(date.getTime() - date.getTimezoneOffset() * 60000).toISOString().slice(0, 16);
  };

  function openDialog(row, saved) {
    const dialog = node('dialog', '', 'interview-dialog chat-meeting-dialog');
    dialog.setAttribute('aria-labelledby', 'chatMeetingTitle');
    dialog.innerHTML = `<form autocomplete="off"><h2 id="chatMeetingTitle"></h2><p data-user-content></p><label>موعد المقابلة · بتوقيت جهازك<input class="form-control" name="date" type="datetime-local" required></label><label data-owner>منصة الاجتماع<select class="form-control form-select" name="provider"><option value="jitsi">غرفة سعي — مكالمة داخل الموقع</option><option value="zoom">Zoom — رابط جاهز</option></select></label><label data-zoom hidden>رابط اجتماع Zoom<input class="form-control" name="url" type="url" dir="ltr" maxlength="1500" placeholder="https://zoom.us/j/123456789"></label><p role="alert" class="form-error"></p><div class="dialog-buttons"><button class="btn btn-orange" type="submit"></button><button class="btn btn-small-outline" type="button">إلغاء</button></div></form>`;
    const form = dialog.querySelector('form');
    const fields = form.elements;
    const error = form.querySelector('[role=alert]');
    const save = form.querySelector('[type=submit]');
    form.querySelector('h2').textContent = !row.owner ? 'اقتراح موعد مقابلة' : row.interviewAt ? 'تعديل الموعد' : 'تحديد مقابلة';
    form.querySelector('[data-user-content]').textContent = row.title || '';
    save.textContent = row.owner ? 'حفظ موعد المقابلة' : 'إرسال الموعد';
    form.querySelector('[data-owner]').hidden = !row.owner;
    const date = row.proposedInterviewAt || row.interviewAt;
    if (date) fields.date.value = localDateTime(date);
    fields.provider.value = row.interviewProvider || 'jitsi';
    if (row.interviewProvider === 'zoom') fields.url.value = row.interviewUrl;
    const provider = () => {
      const zoom = row.owner && fields.provider.value === 'zoom';
      form.querySelector('[data-zoom]').hidden = !zoom;
      fields.url.required = zoom;
      fields.url.disabled = !zoom;
    };
    fields.provider.onchange = provider;
    provider();
    form.oninput = () => { error.textContent = ''; };
    form.querySelector('[type=button]').onclick = () => dialog.close();
    dialog.addEventListener('close', () => dialog.remove(), { once: true });
    form.onsubmit = async event => {
      event.preventDefault();
      if (save.disabled || !form.reportValidity()) return;
      const chosen = new Date(fields.date.value);
      if (!Number.isFinite(chosen.getTime()) || chosen <= new Date()) {
        error.textContent = 'اختر موعدًا في المستقبل.';
        return;
      }
      save.disabled = true;
      try {
        const path = row.owner
          ? 'checkout/project/' + row.postId + '/applicants/' + row.applicationId + '/interview'
          : 'checkout/' + row.kind + '/' + row.postId + '/interview-request';
        const response = await fetch(new URL(path, appRoot), {
          method: 'POST', redirect: 'error',
          headers: { 'Content-Type': 'application/json', RequestVerificationToken: window.OfoqFrontend.user.requestToken },
          body: JSON.stringify({ provider: fields.provider.value, date: chosen.toISOString(), url: fields.url.value })
        });
        const result = await response.json().catch(() => null);
        if (!response.ok) throw new Error(result?.error || window.SaeiRefusal(response.status) || 'تعذّر حفظ موعد المقابلة.');
        dialog.close();
        saved();
      } catch (failure) {
        error.textContent = failure instanceof TypeError ? 'تعذّر حفظ موعد المقابلة.' : failure.message;
        save.disabled = false;
      }
    };
    document.body.append(dialog);
    dialog.showModal();
  }

  window.SaeiMeetingBar = (bar, saved) => {
    let rows = [], version = '', chosen = '';
    const key = row => row.kind + row.applicationId;
    function draw() {
      const now = Date.now();
      // The closest coming interview is shown first when there is more than one application.
      const next = rows.filter(row => new Date(row.interviewAt) > now)
        .sort((a, b) => new Date(a.interviewAt) - new Date(b.interviewAt))[0];
      const row = rows.find(item => key(item) === chosen) || next || rows[0];
      bar.replaceChildren();
      bar.hidden = !row;
      if (!row) return;
      const info = node('div', '', 'chat-meeting-info');
      if (rows.length > 1) {
        const choice = node('select', '', 'form-control form-select');
        choice.setAttribute('aria-label', 'الفرصة');
        choice.dataset.userContent = '';
        choice.append(...rows.map(item => new Option(item.title || '', key(item))));
        choice.value = key(row);
        choice.onchange = () => { chosen = choice.value; draw(); };
        info.append(choice);
      } else {
        const title = node('strong', row.title);
        title.dataset.userContent = '';
        info.append(title);
      }
      const line = (label, value) => {
        const small = node('small');
        small.append(node('span', label), ': ', node('bdi', dateText(value)));
        info.append(small);
      };
      if (row.interviewAt) line('موعد المقابلة', row.interviewAt);
      if (row.proposedInterviewAt) line(row.owner ? 'موعد اقترحه المتقدّم' : 'الموعد اللي اقترحته', row.proposedInterviewAt);
      if (!row.interviewAt && !row.proposedInterviewAt) info.append(node('small', 'ما في مقابلة محددة بعد.'));
      const actions = node('div', '', 'chat-meeting-actions');
      if (row.interviewAt && row.interviewUrl) {
        const zoom = row.interviewProvider === 'zoom';
        const join = node('a', zoom ? 'الانضمام إلى مقابلة Zoom ↗' : 'الدخول إلى غرفة المقابلة', 'btn btn-orange');
        join.href = row.interviewUrl;
        if (zoom) { join.target = '_blank'; join.rel = 'noopener noreferrer'; }
        actions.append(window.SaeiInterviewGate(join, row.interviewAt));
      }
      const plan = node('button', !row.owner ? 'اقتراح موعد' : row.interviewAt ? 'تعديل الموعد' : 'تحديد مقابلة', 'btn btn-small-outline');
      plan.type = 'button';
      plan.onclick = () => openDialog(row, saved);
      actions.append(plan);
      bar.append(info, actions);
    }
    return {
      show(interviews) {
        const now = JSON.stringify(interviews);
        if (now === version) return;
        version = now;
        rows = interviews;
        draw();
      },
      clear() { rows = []; version = chosen = ''; draw(); }
    };
  };
})();
