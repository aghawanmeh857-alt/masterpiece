(() => {
  // The company's chats with people who applied for its jobs and training.
  const app = window.OfoqFrontend;
  const api = new URL('../../company-messages/', document.currentScript.src);
  const node = (tag, text, css) => {
    const element = document.createElement(tag);
    if (text) element.textContent = text;
    if (css) element.className = css;
    return element;
  };

  async function request(path, body) {
    const options = { cache: 'no-store', redirect: 'error' };
    if (body) {
      options.method = 'POST';
      options.headers = { 'Content-Type': 'application/json', RequestVerificationToken: app.user.requestToken };
      options.body = JSON.stringify(body);
    }
    const response = await fetch(new URL(path, api), options);
    const result = response.status === 204 ? null : await response.json().catch(() => null);
    if (!response.ok) throw new Error(result?.error || window.SaeiRefusal(response.status) || 'تعذّر إتمام الطلب. حاول مرة ثانية.');
    return result;
  }

  function mount(panel, { interview, closed }) {
    panel.innerHTML = `<aside aria-labelledby="companyInboxTitle"><h2 id="companyInboxTitle">المحادثات</h2><input type="search" placeholder="ابحث عن متقدم" aria-label="ابحث عن متقدم"><div class="company-peers"></div><p class="company-peers-empty muted" hidden></p></aside><section class="company-chat" aria-labelledby="companyChatName"><p class="chat-empty">اختر متقدّمًا لتبدأ المحادثة.</p><header hidden><span data-photo></span><div class="company-chat-person"><h2 id="companyChatName" data-user-content></h2><small data-interview></small></div><select aria-label="الفرصة" hidden></select><div class="company-chat-actions"></div></header><div class="chat-messages" role="log" aria-live="polite" tabindex="0" hidden></div><form autocomplete="off" hidden><label class="visually-hidden" for="companyMessage">رسالتك</label><textarea id="companyMessage" rows="2" maxlength="1000" dir="auto" placeholder="اكتب رسالتك هنا…" required></textarea><button type="submit" class="primary">إرسال</button></form><p class="company-chat-status" role="status"></p></section>`;
    const find = selector => panel.querySelector(selector);
    const search = find('input'), list = find('.company-peers'), empty = find('.company-peers-empty');
    const header = find('header'), log = find('.chat-messages'), form = find('form'), input = find('textarea');
    const status = find('.company-chat-status'), choice = find('select'), actions = find('.company-chat-actions');
    let peers = [], selected = null, last = null, busy = false, inbox = '';

    const photo = peer => {
      const badge = node('span', peer.name.trim().charAt(0).toUpperCase(), 'member-avatar');
      badge.setAttribute('aria-hidden', 'true');
      if (peer.avatar) {
        const image = node('img');
        image.alt = '';
        image.onerror = () => image.remove();
        image.src = peer.avatar;
        badge.append(image);
      }
      return badge;
    };
    const requests = id => app.companyApplications().filter(row => row.recipientId === id);

    function renderPeers() {
      const query = search.value.trim().toLowerCase();
      const rows = peers.filter(peer => !query ||
        [peer.name, ...requests(peer.id).map(row => row.title)].join(' ').toLowerCase().includes(query));
      list.replaceChildren(...rows.map(peer => {
        const row = node('button', '', 'company-peer');
        row.type = 'button';
        row.dataset.peer = peer.id;
        row.setAttribute('aria-current', String(peer.id === selected?.id));
        const text = node('span');
        const name = node('strong', peer.name);
        name.dataset.userContent = '';
        const title = node('small', requests(peer.id).map(item => item.title).join('، '));
        title.dataset.userContent = '';
        text.append(name, title);
        row.append(photo(peer), text);
        row.onclick = () => open(peer.id);
        return row;
      }));
      empty.hidden = rows.length > 0;
      empty.textContent = peers.length ? 'لا توجد نتائج تطابق بحثك.' : 'أول ما يقدّم حدا على فرصك بتقدر تراسله من هون.';
    }

    // The meeting button works on the chosen opportunity when the person applied for more than one.
    function renderMeeting() {
      const rows = selected ? requests(selected.id).filter(row => !closed(row)) : [];
      const now = Date.now();
      const kept = choice.value;
      choice.replaceChildren(...rows.map(row => new Option(row.title, row.applicationId)));
      const next = rows.filter(row => new Date(row.interviewAt) > now)
        .sort((a, b) => new Date(a.interviewAt) - new Date(b.interviewAt))[0];
      choice.value = rows.some(row => row.applicationId === kept) ? kept : (next || rows[0])?.applicationId || '';
      choice.hidden = rows.length < 2;
      const row = rows.find(item => item.applicationId === choice.value);
      const note = find('[data-interview]');
      note.replaceChildren();
      actions.replaceChildren();
      if (!row) return;
      if (row.interviewAt) note.append(node('span', 'موعد المقابلة'), ': ', node('bdi', interview.date(row.interviewAt)));
      else if (row.proposedInterviewAt) note.append(node('span', 'موعد اقترحه المتقدّم'), ': ', node('bdi', interview.date(row.proposedInterviewAt)));
      const join = interview.join(row);
      if (join) actions.append(join);
      const plan = node('button', row.interviewAt ? 'تعديل الموعد' : 'تحديد مقابلة', join ? 'secondary' : 'primary');
      plan.type = 'button';
      plan.onclick = () => interview.open(row);
      actions.append(plan);
    }

    async function refreshThread(id) {
      const result = await request('thread?recipient=' + encodeURIComponent(id));
      if (selected?.id !== id) return;
      selected = result.member;
      find('#companyChatName').textContent = selected.name;
      if (header.hidden) find('[data-photo]').replaceChildren(photo(selected));
      find('.chat-empty').hidden = true;
      header.hidden = log.hidden = false;
      form.hidden = !selected.canSend;
      if (!selected.canSend) status.textContent = 'هذا الشخص سحب طلبه، فالمحادثة للقراءة فقط.';
      const newest = result.messages.at(-1)?.id || 0;
      if (newest === last) return;
      last = newest;
      window.SaeiChatThread.render(log, result.messages, selected.name);
    }

    async function open(id) {
      selected = { id };
      last = null;
      header.hidden = log.hidden = form.hidden = true;
      status.textContent = '';
      form.reset();
      list.querySelectorAll('.company-peer').forEach(row => row.setAttribute('aria-current', String(row.dataset.peer === id)));
      try {
        await app.refreshCompanyRecords();
        await refreshThread(id);
        if (selected?.id === id) renderMeeting();
      } catch {
        if (selected?.id === id) status.textContent = 'تعذّر فتح المحادثة.';
      }
    }

    async function refresh() {
      if (busy || document.hidden || panel.hidden || panel.closest('section[hidden]')) return;
      busy = true;
      try {
        const rows = await request('inbox');
        const version = JSON.stringify(rows);
        if (version !== inbox) {
          inbox = version;
          peers = rows;
          renderPeers();
        }
        if (selected && last !== null) await refreshThread(selected.id);
      } catch {
        if (!peers.length) {
          empty.hidden = false;
          empty.textContent = 'تعذّر تحميل المحادثات. حدّث الصفحة وحاول مجددًا.';
        }
      } finally {
        busy = false;
      }
    }

    search.oninput = renderPeers;
    choice.onchange = renderMeeting;
    input.onkeydown = event => {
      if (event.key === 'Enter' && !event.shiftKey && !event.isComposing) {
        event.preventDefault();
        form.requestSubmit();
      }
    };
    form.onsubmit = async event => {
      event.preventDefault();
      const send = form.querySelector('[type=submit]');
      const text = input.value.trim();
      const peer = selected;
      if (!text || send.disabled) return;
      send.disabled = true;
      status.textContent = '';
      try {
        await request('send', { recipient: peer.id, text });
        if (selected?.id === peer.id && input.value.trim() === text) input.value = '';
        await refreshThread(peer.id);
        await refresh();
      } catch (error) {
        status.textContent = error instanceof TypeError ? 'تعذّر إرسال الرسالة. حاول مجددًا.' : error.message;
      } finally {
        send.disabled = false;
      }
    };
    setInterval(refresh, 5000);
    return {
      refresh,
      open,
      async saved() {
        renderMeeting();
        if (selected) await refreshThread(selected.id).catch(() => {});
      }
    };
  }

  window.SaeiCompanyMessages = { mount };
})();
