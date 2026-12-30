// One card for every saved record: applications, courses, events, certificates and purchases.
(() => {
  const paths = {
    job: 'M8 7V4h8v3M3 7h18v13H3zM3 12h18',
    internship: 'M2 9l10-5 10 5-10 5zM6 11.5V17c3 3 9 3 12 0v-5.5',
    project: 'M4 5h6l2 3h8v12H4zM9 14h6',
    course: 'M4 5c3-1 6-1 8 1 2-2 5-2 8-1v14c-3-1-6-1-8 1-2-2-5-2-8-1zM12 6v14',
    event: 'M4 5h16v16H4zM8 3v4m8-4v4M4 11h16',
    certificate: 'M12 3a6 6 0 1 0 0 12 6 6 0 0 0 0-12M9 14l-1 7 4-2 4 2-1-7M10 9l1.5 1.5L14 8',
    purchase: 'M3 6h18v13H3zM3 10h18M7 15h4',
    post: 'M5 3h10l4 4v14H5zM9 12h6m-6 4h6'
  };
  const states = [
    ['good', /^(مقبول|تم التعيين|مكتملة|تم التسجيل|تم تأكيد التسجيل|منشور|تم الدفع|صادرة من سعي)/],
    ['bad', /^(مرفوض|ملغ)/],
    ['info', /^(مسجّل|تم الاهتمام)/]
  ];
  const el = (tag, className, text) => {
    const node = document.createElement(tag);
    if (className) node.className = className;
    if (text !== undefined) node.textContent = text;
    return node;
  };
  function day(value, timed) {
    const date = new Date(value);
    if (!value || !Number.isFinite(date.getTime())) return null;
    const time = el('time', 'record-date', new Intl.DateTimeFormat(window.SaeiDateLocale || 'ar-JO', {
      dateStyle: 'medium', ...(timed && { timeStyle: 'short' }), timeZone: 'Asia/Amman'
    }).format(date));
    time.dateTime = date.toISOString();
    return time;
  }
  function action(label, href, primary = false) {
    const node = el(href ? 'a' : 'button', 'record-action' + (primary ? ' is-primary' : ''), label);
    if (href) node.href = href; else node.type = 'button';
    return node;
  }
  function build({ kind, title, label, status, date, percent, cover, actions = [] }) {
    const card = el('article', 'record-card');
    card.dataset.kind = kind || 'post';
    const icon = el('span', 'record-icon');
    icon.setAttribute('aria-hidden', 'true');
    icon.innerHTML = '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.6" stroke-linecap="round" stroke-linejoin="round"><path d="' + (paths[kind] || paths.post) + '"/></svg>';
    if (cover) {
      const image = el('img');
      image.alt = '';
      image.loading = 'lazy';
      image.addEventListener('error', () => image.remove(), { once: true });
      image.src = cover;
      icon.append(image);
    }
    const body = el('div', 'record-body');
    // The isolated name keeps its own direction while the heading follows the page.
    const heading = el('h3', 'record-title');
    const name = el('bdi', '', title);
    name.dataset.userContent = '';
    heading.append(name);
    const facts = el('div', 'record-facts');
    if (label) facts.append(el('span', 'record-kind', label));
    // An event shows when it takes place, with its hour.
    const time = day(date, kind === 'event');
    if (time) facts.append(time);
    body.append(heading, facts);
    if (percent !== undefined) {
      const row = el('div', 'record-progress');
      const bar = el('progress');
      bar.max = 100;
      bar.value = percent;
      bar.setAttribute('aria-label', 'تقدّم ' + title);
      row.append(bar, el('span', '', percent + '%'));
      body.append(row);
    }
    card.append(icon, body);
    if (status) {
      const pill = el('span', 'record-state', status);
      pill.dataset.state = states.find(([, test]) => test.test(status))?.[0] || 'wait';
      card.append(pill);
    }
    const bar = el('div', 'record-actions');
    bar.append(...actions);
    card.append(bar);
    return { card, body, actions: bar };
  }
  window.SaeiRecordCard = { build, action, note: text => el('p', 'record-note', text) };
})();
