(() => {
  const script = document.currentScript;
  const slot = document.querySelector('[data-saei-notifications]');
  if (!script || !slot || slot.dataset.mounted) return;
  slot.dataset.mounted = 'true';

  const site = new URL('../', script.src);
  const appRoot = new URL('../', site);
  const endpoint = new URL('notifications', appRoot);
  const app = window.OfoqFrontend;
  const el = (tag, text, className) => {
    const node = document.createElement(tag);
    node.textContent = text || '';
    if (className) node.className = className;
    return node;
  };
  const date = (value) => new Intl.DateTimeFormat('ar-JO', {
    dateStyle: 'medium', timeStyle: 'short', timeZone: 'Asia/Amman'
  }).format(new Date(value));

  async function setup() {
    let user = app?.user;
    if (!user) {
      const response = await fetch(new URL('SaeiAccess/Session', appRoot), { cache: 'no-store' });
      if (!response.ok) return;
      user = await response.json();
    }
    if (!user.signedIn) return;

    if (!document.querySelector('link[data-saei-assistant-style]')) {
      const stylesheet = el('link');
      stylesheet.rel = 'stylesheet';
      stylesheet.href = new URL('assets/account-assistant.css?v=1', site).href;
      stylesheet.dataset.saeiAssistantStyle = 'true';
      document.head.append(stylesheet);
    }

    const trigger = el('button', '', 'saei-notification-trigger');
    trigger.type = 'button';
    trigger.setAttribute('aria-label', 'الإشعارات');
    trigger.innerHTML = '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" width="21" height="21" aria-hidden="true"><path d="M18 8a6 6 0 1 0-12 0c0 7-3 7-3 9h18c0-2-3-2-3-9M10 21h4"/></svg>';
    const badge = el('span', '', 'saei-notification-badge');
    badge.hidden = true;
    trigger.append(badge);
    slot.append(trigger);
    if (!document.getElementById('rankApplicantsForm')) mountGuide(user);
    slot.hidden = false;

    const dialog = el('dialog', '', 'saei-account-dialog');
    dialog.dir = 'rtl';
    dialog.setAttribute('aria-label', 'إشعارات سعي');
    const heading = el('div', '', 'saei-dialog-heading');
    const close = el('button', 'إغلاق', 'saei-quiet-button');
    close.type = 'button';
    close.addEventListener('click', () => dialog.close());
    heading.append(el('h2', 'الإشعارات'), close);

    const readAll = el('button', 'تحديد الكل كمقروء', 'saei-quiet-button');
    readAll.type = 'button';
    readAll.disabled = true;
    const status = el('p', '', 'saei-dialog-status');
    status.setAttribute('role', 'status');
    const list = el('ul', '', 'saei-notification-list');
    dialog.append(heading, readAll, status, list);
    document.body.append(dialog);

    let refreshing = false;
    async function update() {
      if (refreshing) return;
      refreshing = true;
      try {
        const response = await fetch(endpoint, { cache: 'no-store', redirect: 'error' });
        if (!response.ok) throw new Error();
        const result = await response.json();
        badge.hidden = result.unread === 0;
        badge.textContent = result.unread > 99 ? '99+' : result.unread;
        trigger.setAttribute('aria-label', result.unread ? 'الإشعارات، ' + result.unread + ' غير مقروءة' : 'الإشعارات');
        readAll.disabled = result.unread === 0;
        list.replaceChildren();
        status.textContent = result.items.length ? '' : 'ما عندك إشعارات حاليًا.';
        for (const item of result.items) {
          const row = el('li');
          const button = el('button', '', 'saei-notification-link');
          button.type = 'button';
          if (!item.readAt) button.classList.add('is-unread');
          button.append(el('strong', item.title), el('span', item.message), el('small', date(item.createdAt)));
          if (item.meetingAt) button.append(el('span', 'الموعد: ' + date(item.meetingAt)));
          button.addEventListener('click', async () => {
            button.disabled = true;
            try {
              await markRead(item.id + '/read');
              const target = new URL(item.link, appRoot);
              const safe = target.origin === site.origin && target.pathname.startsWith(site.pathname);
              if (safe) {
                const theme = document.documentElement.dataset.theme || new URL(location.href).searchParams.get('theme');
                if (theme) target.searchParams.set('theme', theme);
                dialog.close();
                if (app?.navigate) app.navigate(target.href);
                else location.assign(target.href);
              } else await update();
            } catch {
              status.textContent = 'تعذّر تحديث الإشعار. حاول مجددًا.';
            } finally {
              button.disabled = false;
            }
          });
          row.append(button);
          list.append(row);
        }
      } catch {
        if (dialog.open) status.textContent = 'تعذّر تحميل الإشعارات. حاول مجددًا.';
      } finally {
        refreshing = false;
      }
    }

    async function markRead(action) {
      const response = await fetch(endpoint.href + '/' + action, {
        method: 'POST', redirect: 'error', headers: { RequestVerificationToken: user.requestToken }
      });
      if (!response.ok) throw new Error();
    }

    readAll.addEventListener('click', async () => {
      readAll.disabled = true;
      try {
        await markRead('read-all');
        await update();
      } catch {
        readAll.disabled = false;
        status.textContent = 'تعذّر حفظ التغيير. حاول مجددًا.';
      }
    });
    trigger.addEventListener('click', () => {
      dialog.showModal();
      update();
    });
    document.addEventListener('visibilitychange', () => {
      if (!document.hidden) update();
    });
    setInterval(() => {
      if (!document.hidden) update();
    }, 35000);
    update();
  }

  function mountGuide(user) {
    const launcher = el('button', 'مرشد', 'saei-quiet-button saei-guide-trigger');
    launcher.type = 'button';
    slot.prepend(launcher);
    const panel = el('dialog', '', 'saei-account-dialog saei-guide');
    panel.dir = 'rtl';
    panel.setAttribute('aria-label', 'مرشد سعي');
    const head = el('div', '', 'saei-dialog-heading');
    const close = el('button', 'إغلاق', 'saei-quiet-button');
    close.onclick = () => panel.close();
    head.append(el('h2', 'مرشد سعي'), close);
    const suggestions = el('div', '', 'guide-topics');
    const answer = el('p', 'كيف بقدر أساعدك في سعي؟');
    answer.setAttribute('role', 'status');
    const link = el('a', 'افتح القسم ←');
    link.hidden = true;
    const form = el('form');
    const field = el('input');
    field.required = true;
    field.maxLength = 300;
    field.placeholder = 'اسأل عن سعي…';
    field.setAttribute('aria-label', 'سؤالك');
    const send = el('button', 'إرسال', 'saei-quiet-button');
    form.append(field, send);
    const topics = user.role === 'admin' ? ['المدفوعات','الدروس','الشركات'] :
      user.role === 'company' ? ['نشر فرصة','المتقدمون'] : ['طلباتي','الدورات','فعالياتي','التدريب','الرسائل'];
    for (const topic of topics) {
      const button = el('button', topic, 'saei-quiet-button');
      button.onclick = () => { field.value = topic; form.requestSubmit(); };
      suggestions.append(button);
    }
    panel.append(head, suggestions, answer, link, form);
    document.body.append(panel);
    launcher.onclick = () => { panel.showModal(); field.focus(); };
    form.onsubmit = async event => {
      event.preventDefault();
      if (!field.value.trim() || send.disabled) return;
      send.disabled = link.hidden = true;
      answer.textContent = 'لحظة…';
      try {
        const response = await fetch(new URL('Assistant/Guide', appRoot), {
          method: 'POST', redirect: 'error',
          headers: { 'Content-Type': 'application/json', RequestVerificationToken: user.requestToken },
          body: JSON.stringify({text: field.value})
        });
        if (!response.ok) throw Error();
        const data = await response.json();
        answer.textContent = data.answer;
        if (data.link) { link.href = data.link; link.hidden = false; }
      } catch { answer.textContent = 'تعذّر الاتصال بمرشد. حدّث الصفحة وحاول مجددًا.'; }
      finally { send.disabled = false; }
    };
  }

  setup().catch(() => {});
})();
