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

  async function request(path, body) {
    const options = { cache: 'no-store', redirect: 'error' };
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

  function updateIdentity(peer) {
    selected = peer;
    get('chatName').textContent = peer.name;
    get('chatRole').textContent = '@' + peer.username;
    get('followMember').textContent = peer.following ? 'إلغاء المتابعة' : 'متابعة المشاريع';
    get('followMember').setAttribute('aria-pressed', String(peer.following));
    get('followMember').hidden = false;
    get('startMeeting').hidden = false;
    form.hidden = false;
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
    for (const message of result.messages) {
      const row = element('div', '', message.mine ? 'chat-message-row mine' : 'chat-message-row');
      const bubble = element('p', message.text, message.mine ? 'chat-bubble mine' : 'chat-bubble');
      bubble.dir = 'auto';
      const timestamp = Date.parse(message.sentAt);
      if (Number.isFinite(timestamp)) {
        const time = element('time', new Intl.DateTimeFormat('ar-JO', { hour: '2-digit', minute: '2-digit' }).format(timestamp), 'chat-message-meta');
        time.dateTime = new Date(timestamp).toISOString();
        bubble.append(time);
      }
      row.append(element('small', message.mine ? 'أنت' : selected.name, 'chat-message-sender'), bubble);
      log.append(row);
    }
    log.scrollTop = log.scrollHeight;
  }

  async function openPeer(peer) {
    selected = peer;
    lastMessageId = null;
    form.reset();
    form.hidden = true;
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
    list.replaceChildren();
    for (const peer of peers) {
      const button = element('button', '');
      button.type = 'button';
      const label = element('span', '');
      label.append(element('strong', peer.name), element('small', '@' + peer.username));
      button.append(label);
      button.addEventListener('click', () => openPeer(peer));
      list.append(button);
    }
    get('noConversations').hidden = peers.length !== 0;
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

  get('findMember').addEventListener('submit', async (event) => {
    event.preventDefault();
    const hint = get('memberSearchStatus');
    hint.textContent = '';
    try {
      const peer = await request('find?username=' + encodeURIComponent(get('conversationSearch').value.trim()));
      await openPeer(peer);
    } catch (error) {
      hint.textContent = error.status === 404 ? 'ما لقينا مستخدم بهذا الاسم.' : error.message;
    }
  });

  get('usernameForm').addEventListener('submit', async (event) => {
    event.preventDefault();
    try {
      const account = await request('me', { username: get('myUsernameInput').value });
      get('myUsername').textContent = '@' + account.username;
      get('usernameStatus').textContent = 'تم حفظ اسم المستخدم.';
      event.target.reset();
    } catch (error) { get('usernameStatus').textContent = error.message; }
  });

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
  request('me').then((account) => { get('myUsername').textContent = '@' + account.username; })
    .catch((error) => { get('usernameStatus').textContent = error.message; });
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
