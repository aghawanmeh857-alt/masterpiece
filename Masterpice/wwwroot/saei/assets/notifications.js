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
    if (slot) slot.prepend(launcher);
    const panel = el('dialog', '', 'saei-account-dialog saei-guide');
    panel.dir = 'rtl';
    panel.setAttribute('aria-label', 'مرشد سعي');
    const head = el('div', '', 'saei-dialog-heading');
    const close = el('button', 'إغلاق', 'saei-quiet-button');
    close.onclick = () => panel.close();
    head.append(el('h2', 'مرشد سعي'), close);
    const answer = el('p', 'كيف بقدر أساعدك في سعي؟');
    answer.setAttribute('role', 'status');
    const listen = el('button', 'اسمع الرد', 'saei-quiet-button');
    listen.type = 'button';
    listen.hidden = true;
    const form = el('form');
    const field = el('input');
    field.required = true;
    field.maxLength = 300;
    field.placeholder = 'اسأل عن سعي…';
    field.setAttribute('aria-label', 'سؤالك');
    const send = el('button', 'إرسال', 'saei-quiet-button');
    const mic = el('button', '', 'saei-quiet-button');
    mic.type = 'button';
    mic.title = 'إملاء صوتي. قد يستخدم المتصفح خدمة خارجية لتحويل الكلام إلى نص.';
    mic.setAttribute('aria-label', mic.title);
    mic.setAttribute('aria-pressed', 'false');
    mic.innerHTML = '<svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" aria-hidden="true"><rect x="9" y="3" width="6" height="12" rx="3"/><path d="M5 11v1a7 7 0 0 0 14 0v-1M12 19v3m-3 0h6"/></svg>';
    const micStatus = el('p', '', 'saei-dialog-status');
    micStatus.setAttribute('role', 'status');
    const Recognition = window.SpeechRecognition || window.webkitSpeechRecognition;
    let recognition;
    function resetMic() {
      recognition = null;
      mic.setAttribute('aria-pressed', 'false');
      mic.setAttribute('aria-label', mic.title);
    }
    function cancelMic() {
      const current = recognition;
      resetMic();
      current?.abort();
      micStatus.textContent = '';
    }
    mic.onclick = () => {
      if (recognition) { recognition.stop(); return; }
      if (!Recognition) {
        micStatus.textContent = 'الإملاء الصوتي غير متاح في هذا المتصفح. اكتب سؤالك.';
        return;
      }
      stopReading();
      const current = new Recognition();
      recognition = current;
      current.lang = document.documentElement.lang === 'en' ? 'en-US' : 'ar-JO';
      current.continuous = false;
      current.interimResults = false;
      current.onresult = event => {
        if (recognition !== current || !panel.open) return;
        const text = event.results[event.resultIndex]?.[0]?.transcript?.trim();
        if (!text) return;
        field.value = [field.value.trim(), text].filter(Boolean).join(' ').slice(0, field.maxLength);
        micStatus.textContent = 'راجع السؤال قبل الإرسال.';
        field.focus();
      };
      current.onerror = () => {
        if (recognition !== current) return;
        resetMic();
        micStatus.textContent = 'تعذّر الإملاء. تأكد من إذن الميكروفون أو اكتب سؤالك.';
      };
      current.onend = () => {
        if (recognition !== current) return;
        resetMic();
        if (micStatus.dataset.listening === micStatus.textContent) micStatus.textContent = '';
      };
      try {
        current.start();
        mic.setAttribute('aria-pressed', 'true');
        mic.setAttribute('aria-label', 'إيقاف الاستماع');
        micStatus.textContent = 'مرشد يسمعك الآن…';
        micStatus.dataset.listening = micStatus.textContent;
      } catch {
        resetMic();
        micStatus.textContent = 'تعذّر الإملاء. تأكد من إذن الميكروفون أو اكتب سؤالك.';
      }
    };
    panel.addEventListener('close', cancelMic);
    form.append(field, mic, send);
    panel.append(head, answer, listen, form, micStatus);
    document.body.append(panel);
    let player, reading, generation = 0;
    function stopReading() {
      generation++;
      player?.stop();
      if (reading) window.speechSynthesis.cancel();
      reading = null;
    }
    function browserVoice(text) {
      if (!panel.open || !window.speechSynthesis || !window.SpeechSynthesisUtterance) return;
      const phrase = reading = new SpeechSynthesisUtterance(text);
      phrase.lang = 'ar-JO';
      const local = speechSynthesis.getVoices().find(v => v.localService && v.lang.startsWith('ar'));
      if (local) phrase.voice = local;
      phrase.onend = phrase.onerror = () => { if (reading === phrase) reading = null; };
      speechSynthesis.speak(phrase);
    }
    panel.addEventListener('close', stopReading);
    field.addEventListener('input', stopReading);
    window.openSaeiGuide = () => { if (!panel.open) panel.showModal(); field.focus(); };
    launcher.onclick = window.openSaeiGuide;
    form.onsubmit = async event => {
      event.preventDefault();
      if (!field.value.trim() || send.disabled) return;
      stopReading();
      cancelMic();
      send.disabled = mic.disabled = listen.hidden = true;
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
        listen.hidden = false;
        listen.onclick = () => {
          stopReading();
          const turn = generation;
          if (!panel.open) return;
          import(new URL('assets/murshid-audio.js', site).href).then(({ createVoicePlayer }) => {
            if (!panel.open || turn !== generation) return;
            player ??= createVoicePlayer(user.requestToken, { start() {}, stop() {} }, browserVoice);
            player.play(data.answer, data.voice);
          }).catch(() => { if (turn === generation) browserVoice(data.answer); });
        };
      } catch { answer.textContent = 'تعذّر الاتصال بمرشد. حدّث الصفحة وحاول مجددًا.'; }
      finally { send.disabled = mic.disabled = false; }
    };
  }

  window.SaeiAccountToolsReady = setup();
  window.SaeiAccountToolsReady.catch(() => {});
})();
