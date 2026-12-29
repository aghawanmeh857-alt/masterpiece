(() => {
  const script = document.currentScript;
  const slot = document.querySelector('[data-saei-notifications]');
  if (!script || window.SaeiAccountToolsReady) return;

  const account = document.querySelector('.workspace-account');
  if (account) {
    document.addEventListener('click', event => {
      if (!account.contains(event.target)) account.open = false;
    });
    document.addEventListener('keydown', event => {
      if (event.key === 'Escape' && account.open) {
        account.open = false;
        account.querySelector('summary').focus();
      }
    });
  }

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
  const date = (value) => new Intl.DateTimeFormat(window.SaeiDateLocale || 'ar-JO', {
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
      stylesheet.href = new URL('assets/account-assistant.css?v=4', site).href;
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
    if (!document.getElementById('rankApplicantsForm')) mountGuide(user);
    if (!slot) return;
    slot.append(trigger);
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

    const icons = {
      meeting: '<rect x="3" y="6" width="12" height="12" rx="3"/><path d="m15 10 6-4v12l-6-4Z"/>',
      removed: '<path d="M4 7h16M9 7V4h6v3M6 7l1 13h10l1-13M10 11v5M14 11v5"/>',
      message: '<path d="M4 5h16v11H9l-5 4Z"/>',
      other: '<path d="M18 8a6 6 0 1 0-12 0c0 7-3 7-3 9h18c0-2-3-2-3-9M10 21h4"/>'
    };
    function iconFor(item) {
      const kind = item.meetingAt ? 'meeting' : item.title.startsWith('تم حذف') ? 'removed'
        : item.link.includes('recipient=') ? 'message' : 'other';
      const icon = el('span', '', 'saei-notification-icon is-' + kind);
      icon.setAttribute('aria-hidden', 'true');
      icon.innerHTML = '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round">' + icons[kind] + '</svg>';
      return icon;
    }

    let refreshing = false;
    let startTimer;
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
        remind(result.items);
        // An interview that is about to start is announced at its time, not at the next check.
        const waits = result.items.map(item => new Date(item.meetingAt || 0) - Date.now()).filter(left => left > 0);
        clearTimeout(startTimer);
        if (waits.length && Math.min(...waits) < 35000) startTimer = setTimeout(update, Math.min(...waits) + 500);
        list.replaceChildren();
        status.textContent = result.items.length ? '' : 'ما عندك إشعارات حاليًا.';
        for (const item of result.items) {
          const row = el('li', '', 'saei-notification-card');
          row.classList.toggle('is-unread', !item.readAt);
          const button = el('button', '', 'saei-notification-link');
          button.type = 'button';
          // An interview shows its own time; anything else shows when it arrived.
          const text = el('span', '', 'saei-notification-text');
          text.append(el('strong', item.title), el('span', item.message),
            el('small', item.meetingAt ? 'الموعد: ' + date(item.meetingAt) : date(item.createdAt)));
          button.append(iconFor(item), text);
          button.addEventListener('click', () => openItem(item, button));
          row.append(button);
          if (item.joinUrl) row.append(joinLink(item));
          list.append(row);
        }
      } catch {
        if (dialog.open) status.textContent = 'تعذّر تحميل الإشعارات. حاول مجددًا.';
      } finally {
        refreshing = false;
      }
    }

    async function openItem(item, button) {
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
    }

    // Opens the interview itself: the site's room here, or Zoom in a new tab.
    function joinLink(item, done) {
      const link = el('a', 'ادخل المقابلة', 'saei-notification-join');
      const target = new URL(item.joinUrl, appRoot);
      const inside = target.origin === site.origin;
      link.href = target.href;
      if (!inside) {
        link.target = '_blank';
        link.rel = 'noopener noreferrer';
      }
      link.addEventListener('click', event => {
        if (inside) {
          event.preventDefault();
          openItem({ ...item, link: target.href }, link);
        } else markRead(item.id + '/read').then(update).catch(() => {});
        done?.();
      });
      return link;
    }

    // An interview reminder also appears on the page itself, once in each tab.
    function remind(items) {
      const titles = ['تذكير: عندك مقابلة خلال ساعة', 'مقابلتك بتبدأ خلال دقائق'];
      const item = items.find(row => !row.readAt && (row.joinUrl ||
        titles.includes(row.title) && new Date(row.meetingAt) > Date.now()));
      if (!item) return;
      try {
        const key = 'saei.reminder.' + item.id;
        if (sessionStorage.getItem(key)) return;
        sessionStorage.setItem(key, '1');
      } catch {
        if (document.querySelector('.saei-meeting-reminder')) return;
      }
      document.querySelector('.saei-meeting-reminder')?.remove();
      const banner = el('div', '', 'saei-meeting-reminder');
      banner.setAttribute('role', 'alert');
      const text = el('div');
      text.append(el('strong', item.title), el('span', item.message), el('small', date(item.meetingAt)));
      let open;
      if (item.joinUrl) open = joinLink(item, () => banner.remove());
      else {
        open = el('button', 'فتح', 'saei-reminder-open');
        open.type = 'button';
        open.addEventListener('click', () => { banner.remove(); openItem(item, open); });
      }
      const hide = el('button', '×', 'saei-reminder-close');
      hide.type = 'button';
      hide.setAttribute('aria-label', 'إغلاق');
      hide.addEventListener('click', () => banner.remove());
      banner.append(text, open, hide);
      document.body.append(banner);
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
    const guide = import(new URL('assets/murshid-guide.js?v=2', site).href).then(module => module.mountGuide(user, { site, appRoot }));
    guide.catch(() => {});
    window.openSaeiGuide = () => guide.then(open => open()).catch(() => location.reload());
    const launcher = el('button', 'مرشد', 'saei-quiet-button saei-guide-trigger');
    launcher.type = 'button';
    launcher.onclick = window.openSaeiGuide;
    if (slot) slot.prepend(launcher);
  }

  window.SaeiAccountToolsReady = setup();
  window.SaeiAccountToolsReady.catch(() => {});
})();
