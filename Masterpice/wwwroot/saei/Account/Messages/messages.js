(() => {
  const get = (id) => document.getElementById(id);
  const year = get('year');
  if (year) year.textContent = new Date().getFullYear();
  const form = get('messageForm');
  if (!form) return;
  const social = new URL('../../../social/', document.currentScript.src);
  const app = window.OfoqFrontend;
  const list = document.querySelector('.conversation-list');
  const log = get('chatMessages');
  const input = get('messageInput');
  const status = get('messageStatus');
  let selected = null;
  let lastMessageId = null;
  let inboxVersion = '';
  let refreshing = false;

  async function request(path, body, signal) {
    const options = { signal, cache: 'no-store', redirect: 'error' };
    if (body) {
      options.method = 'POST';
      options.headers = { 'Content-Type': 'application/json', RequestVerificationToken: app.user.requestToken };
      options.body = JSON.stringify(body);
    }
    const response = await fetch(new URL(path, social), options);
    const result = response.status === 204 ? null : await response.json().catch(() => null);
    if (!response.ok) throw Object.assign(new Error(result?.error || 'تعذّر إتمام الطلب. حاول مرة ثانية.'), { status: response.status });
    return result;
  }

  function element(tag, text, css) {
    const node = document.createElement(tag);
    node.textContent = text || '';
    if (css) node.className = css;
    return node;
  }

  const options = get('chatOptions');
  const panel = get('chatName').closest('.chat-panel');
  document.addEventListener('click', event => {
    if (!options.contains(event.target) || event.target.closest('.thread-options')) options.open = false;
  });
  document.addEventListener('keydown', event => {
    if (event.key === 'Escape' && options.open) {
      options.open = false;
      options.querySelector('summary').focus();
    }
  });
  get('copyHandle').onclick = async () => {
    const peer = selected;
    try {
      await navigator.clipboard.writeText('@' + peer.username);
      if (selected === peer) status.textContent = 'تم نسخ اسم المستخدم.';
    } catch {
      status.textContent = 'تعذّر النسخ. يمكنك نسخ الاسم من أعلى المحادثة.';
    }
  };

  // An appointment sent by the site when an interview is set. Its lines are "label: value".
  function interviewCard(message, replaced) {
    const card = element('div', '', message.mine ? 'chat-bubble chat-interview mine' : 'chat-bubble chat-interview');
    const [heading, ...lines] = message.text.split('\n');
    card.append(element('strong', heading));
    const facts = element('dl', '');
    let startsAt;
    for (const line of lines) {
      const at = line.indexOf(': ');
      const value = element('bdi', line.slice(at + 2));
      const when = value.textContent.match(/^(\d{4}-\d\d-\d\d) (\d\d:\d\d) /);
      if (when) startsAt = new Date(when[1] + 'T' + when[2] + ':00+03:00');
      if (when) value.textContent = new Intl.DateTimeFormat(window.SaeiDateLocale || 'ar-JO', {
        weekday: 'long', day: 'numeric', month: 'long', year: 'numeric', hour: 'numeric', minute: '2-digit', timeZone: 'Asia/Amman'
      }).format(startsAt);
      else value.dataset.userContent = '';
      const item = element('div', '');
      const detail = element('dd', '');
      detail.append(value);
      if (when) detail.append(element('small', 'بتوقيت عمّان'));
      item.append(element('dt', line.slice(0, at)), detail);
      facts.append(item);
    }
    card.append(facts);
    if (replaced) {
      card.append(element('small', 'تغيّر هالموعد. التفاصيل الجديدة بالرسالة الأحدث.'));
      return card;
    }
    const link = new URL(message.link || '', location.href);
    const zoom = link.protocol === 'https:' && /(^|\.)zoom\.us$/i.test(link.hostname);
    if (zoom || (link.origin === location.origin && link.pathname.endsWith('/saei/Meeting/meeting.html'))) {
      const join = element('a', zoom ? 'الانضمام إلى مقابلة Zoom ↗' : 'الانضمام إلى مقابلة Jitsi ↗', 'btn btn-orange');
      join.href = link.href;
      if (zoom) {
        join.target = '_blank';
        join.rel = 'noopener noreferrer';
      }
      card.append(window.SaeiInterviewGate(join, startsAt));
    }
    return card;
  }

  const companyNote = element('p', 'هاي رسالة تلقائية من الشركة. لتغيير الموعد اقترح موعد ثاني من طلباتي.', 'chat-company-note');
  companyNote.hidden = true;
  form.after(companyNote);

  function updateIdentity(peer) {
    const photo = get('chatAvatar');
    if (photo.hidden || selected?.avatar !== peer.avatar || selected?.name !== peer.name) {
      photo.replaceChildren(avatar(peer));
      photo.hidden = false;
    }
    options.hidden = peer.company;
    if (!peer.company) {
      get('chatProfile').href = window.OfoqPublishers.url('Profile', peer.id);
      get('chatProfile').title = 'عرض البروفايل';
    }
    selected = peer;
    get('chatName').textContent = peer.name;
    get('chatRole').textContent = peer.company ? 'حساب شركة' : '@' + peer.username;
    get('followMember').textContent = peer.following ? 'إلغاء المتابعة' : 'متابعة المشاريع';
    get('followMember').setAttribute('aria-pressed', String(peer.following));
    form.hidden = peer.company;
    companyNote.hidden = !peer.company;
  }

  async function refreshThread(id) {
    const result = await request('thread?recipient=' + encodeURIComponent(id));
    if (selected?.id !== id) return;
    updateIdentity(result.member);
    const last = result.messages.at(-1)?.id || 0;
    if (lastMessageId === last) return;
    lastMessageId = last;
    log.replaceChildren();
    if (!result.messages.length) log.append(element('p', 'ابدأ المحادثة بإرسال أول رسالة.', 'chat-empty'));
    // Only the latest message about an opportunity holds its appointment.
    const subject = message => message.mine + message.text.split('\n')[1];
    const current = new Map(result.messages.filter(message => message.interview).map(message => [subject(message), message.id]));
    for (const message of result.messages) {
      const row = element('div', '', message.mine ? 'chat-message-row mine' : 'chat-message-row');
      const bubble = message.interview ? interviewCard(message, current.get(subject(message)) !== message.id)
        : element('p', message.text, message.mine ? 'chat-bubble mine' : 'chat-bubble');
      if (!message.interview) bubble.dir = 'auto';
      const timestamp = Date.parse(message.sentAt);
      if (Number.isFinite(timestamp)) {
        const time = element('time', new Intl.DateTimeFormat(window.SaeiDateLocale || 'ar-JO', { hour: '2-digit', minute: '2-digit' }).format(timestamp), 'chat-message-meta');
        time.dateTime = new Date(timestamp).toISOString();
        bubble.append(time);
      }
      row.append(element('small', message.mine ? 'أنت' : selected.name, 'chat-message-sender'), bubble);
      log.append(row);
    }
    log.scrollTop = log.scrollHeight;
  }

  async function openPeer(peer) {
    options.open = false;
    options.hidden = true;
    get('chatAvatar').hidden = true;
    get('chatProfile').removeAttribute('href');
    get('chatProfile').removeAttribute('title');
    get('chatName').textContent = peer.name || 'المحادثة';
    get('chatRole').textContent = '';
    selected = peer;
    for (const button of document.querySelectorAll('.member-match')) {
      button.setAttribute('aria-current', String(button.dataset.peer === peer.id));
    }
    lastMessageId = null;
    form.reset();
    form.hidden = true;
    companyNote.hidden = true;
    status.textContent = '';
    log.replaceChildren();
    try { await refreshThread(peer.id); }
    catch { if (selected?.id === peer.id) log.append(element('p', 'تعذّر فتح المحادثة.')); }
  }

  async function refreshInbox() {
    const peers = await request('inbox');
    const version = JSON.stringify(peers);
    if (version === inboxVersion) return;
    inboxVersion = version;
    list.replaceChildren(...peers.map(memberRow));
    get('noConversations').hidden = list.hidden || peers.length !== 0;
  }

  async function refreshProjects() {
    const projects = await request('projects');
    const list = get('followedProjects');
    list.replaceChildren();
    for (const project of projects) {
      const item = element('li', '');
      const link = element('a', project.title);
      link.href = '../../Freelance/Project/project.html?id=' + encodeURIComponent(project.id);
      item.append(link);
      list.append(item);
    }
    if (!projects.length) list.append(element('li', 'ما في منشورات جديدة من الأشخاص اللي بتتابعهم.'));
  }

  const search = get('conversationSearch');
  const results = get('memberResults');
  const hint = get('memberSearchStatus');
  let delay, pending;

  function avatar(peer) {
    const badge = element('span', peer.name.trim().charAt(0).toUpperCase(), 'member-avatar');
    badge.setAttribute('aria-hidden', 'true');
    if (peer.avatar) {
      const image = element('img');
      image.alt = '';
      image.loading = 'lazy';
      image.onerror = () => image.remove();
      image.src = peer.avatar;
      badge.append(image);
    }
    return badge;
  }

  function memberRow(peer) {
    // The picture opens the profile, and the rest of the row opens the chat.
    const row = element('div', '', 'member-match');
    const chat = element('button', '', 'member-open');
    chat.type = 'button';
    row.dataset.peer = peer.id;
    row.setAttribute('aria-current', String(selected?.id === peer.id));
    chat.title = 'فتح محادثة مع ' + peer.name;
    const info = element('span', '', 'member-info');
    const name = element('strong', peer.name);
    name.dir = 'auto';
    const username = element('small', peer.company ? 'حساب شركة' : '@' + peer.username);
    if (!peer.company) username.dir = 'ltr';
    info.append(name, username);
    row.onclick = async event => {
      if (event.target.closest('a')) return;
      await openPeer(peer);
      if (selected?.id === peer.id && !form.hidden) {
        input.focus({ preventScroll: true });
        panel.scrollIntoView({ block: 'nearest' });
      }
    };
    const profile = element(peer.company ? 'span' : 'a', '', 'member-profile');
    if (!peer.company) {
      profile.href = window.OfoqPublishers.url('Profile', peer.id);
      profile.title = 'عرض البروفايل';
      profile.setAttribute('aria-label', 'عرض البروفايل');
    }
    profile.append(avatar(peer));
    chat.append(info);
    row.append(profile, chat);
    return row;
  }

  function findMembers() {
    clearTimeout(delay);
    pending?.abort();
    const query = search.value.trim();
    const length = Array.from(query.replace(/^@+/, '').trim()).length;
    hint.textContent = query && length < 2 ? 'اكتب حرفين على الأقل.' : '';
    results.replaceChildren();
    results.hidden = length < 2;
    list.hidden = length >= 2;
    get('noConversations').hidden = length >= 2 || list.childElementCount > 0;
    if (length < 2) return;
    const controller = pending = new AbortController();
    delay = setTimeout(async () => {
      hint.textContent = 'جارٍ البحث…';
      try {
        const peers = await request('search?q=' + encodeURIComponent(query), null, controller.signal);
        if (controller.signal.aborted) return;
        results.replaceChildren(...peers.map(memberRow));
        results.scrollTop = 0;
        hint.textContent = peers.length ? '' : 'ما لقينا حساب بهذا الاسم.';
      } catch (error) {
        if (!controller.signal.aborted) hint.textContent = error.message;
      }
    }, 180);
  }

  search.addEventListener('input', findMembers);
  get('findMember').addEventListener('submit', event => { event.preventDefault(); findMembers(); });

  get('followMember').addEventListener('click', async (event) => {
    const peer = selected;
    if (!peer) return;
    const button = event.currentTarget;
    button.disabled = true;
    try {
      const result = await request('follow', { recipient: peer.id, following: !peer.following });
      if (selected?.id === peer.id) updateIdentity({ ...peer, following: result.following });
      await refreshProjects();
    } catch (error) { status.textContent = error.message; }
    finally { button.disabled = false; }
  });

  form.addEventListener('submit', async (event) => {
    event.preventDefault();
    const peer = selected;
    const text = input.value.trim();
    const submit = form.querySelector('button[type=submit]');
    if (!peer || !text || submit.disabled) return;
    submit.disabled = true;
    try {
      await request('send', { recipient: peer.id, text });
      if (selected?.id === peer.id && input.value.trim() === text) input.value = '';
      status.textContent = 'تم إرسال الرسالة.';
      await Promise.all([refreshThread(peer.id), refreshInbox()]);
    } catch (error) { status.textContent = error.message; }
    finally { submit.disabled = false; }
  });

  const recipient = new URLSearchParams(location.search).get('recipient');
  if (recipient) openPeer({ id: recipient });
  refreshProjects().catch(() => {});
  async function refresh() {
    if (refreshing || document.hidden) return;
    refreshing = true;
    try { await Promise.all([refreshInbox(), selected && refreshThread(selected.id)]); }
    catch {}
    finally { refreshing = false; }
  }
  refresh();
  setInterval(refresh, 4500);
})();
