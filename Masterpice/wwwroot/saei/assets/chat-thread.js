(() => {
  // Draws a chat. Used by the member's messages page and the company dashboard.
  function element(tag, text, css) {
    const node = document.createElement(tag);
    node.textContent = text || '';
    if (css) node.className = css;
    return node;
  }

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
      const join = element('a', zoom ? 'الانضمام إلى مقابلة Zoom ↗' : 'الدخول إلى غرفة المقابلة', 'btn btn-orange');
      join.href = link.href;
      if (zoom) {
        join.target = '_blank';
        join.rel = 'noopener noreferrer';
      }
      card.append(window.SaeiInterviewGate(join, startsAt));
    }
    return card;
  }

  function render(log, messages, peerName) {
    log.replaceChildren();
    if (!messages.length) log.append(element('p', 'ابدأ المحادثة بإرسال أول رسالة.', 'chat-empty'));
    // Only the latest message about an opportunity holds its appointment.
    const subject = message => message.mine + message.text.split('\n')[1];
    const current = new Map(messages.filter(message => message.interview).map(message => [subject(message), message.id]));
    for (const message of messages) {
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
      row.append(element('small', message.mine ? 'أنت' : peerName, 'chat-message-sender'), bubble);
      log.append(row);
    }
    log.scrollTop = log.scrollHeight;
  }

  window.SaeiChatThread = { render };
})();
