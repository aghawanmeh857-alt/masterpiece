import { arabicVoice, createVoicePlayer, noArabicVoice, warmAssistant } from './murshid-audio.js?v=2';

const el = (tag, className, text) => {
  const node = document.createElement(tag);
  if (className) node.className = className;
  if (text !== undefined) node.textContent = text;
  return node;
};
const icon = path => '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="' + path + '"/></svg>';
const icons = {
  mic: 'M9 6a3 3 0 0 1 6 0v6a3 3 0 0 1-6 0zM5 11v1a7 7 0 0 0 14 0v-1M12 19v3',
  send: 'M12 19V5m-6 6 6-6 6 6', close: 'M6 6l12 12M18 6 6 18',
  sound: 'M11 5 6 9H3v6h3l5 4zM16 9a4 4 0 0 1 0 6M19 6a8 8 0 0 1 0 12'
};
// What each suggestion is called, and the button that takes the member straight to joining it.
const kinds = {
  course: ['دورة', 'سجّل بالدورة'], job: ['وظيفة', 'قدّم على الوظيفة'], internship: ['تدريب', 'قدّم على التدريب'],
  project: ['مشروع', 'قدّم على المشروع'], event: ['فعالية', 'سجّل بالفعالية']
};
const money = value => Number(value).toLocaleString('en', { maximumFractionDigits: 2 }) + ' دولار';

function suggestion(pick) {
  const [label, action] = kinds[pick.kind];
  const card = el('article', 'guide-pick');
  if (pick.cover) {
    const image = el('img');
    image.alt = '';
    image.addEventListener('error', () => image.remove(), { once: true });
    image.src = pick.cover;
    card.append(image);
  }
  const body = el('div', 'guide-pick-body');
  const heading = el('h3');
  const title = el('bdi', '', pick.title);
  title.dataset.userContent = '';
  heading.append(title);
  const facts = el('ul', 'guide-pick-facts');
  const fact = (text, user) => {
    const item = el('li');
    const value = el('bdi', '', text);
    if (user) value.dataset.userContent = '';
    item.append(value);
    facts.append(item);
  };
  fact(label);
  if (pick.by) fact(pick.by, true);
  const free = pick.kind === 'course' || pick.kind === 'event' ? 'مجاني' : pick.kind === 'internship' ? 'بدون رسوم تدريب' : '';
  if (pick.price > 0) fact(pick.kind === 'job' ? money(pick.price) + ' / شهر' : money(pick.price));
  else if (free) fact(free);
  if (pick.kind === 'event' && pick.date) {
    fact(new Intl.DateTimeFormat(window.SaeiDateLocale || 'ar-JO', { day: 'numeric', month: 'long' }).format(new Date(pick.date)), true);
  }
  body.append(heading, facts);
  if (pick.skills.length || pick.sameField) {
    const why = el('p', 'guide-pick-why');
    why.append(el('span', '', pick.skills.length ? 'يطابق مهاراتك:' : 'ضمن مجالك'));
    if (pick.skills.length) {
      const names = el('bdi', '', pick.skills.join(' · '));
      names.dataset.userContent = '';
      why.append(' ', names);
    }
    body.append(why);
  }
  const link = el('a', 'guide-pick-action', action);
  link.href = pick.path;
  card.append(body, link);
  return card;
}

export function mountGuide(user, { appRoot }) {
  const style = el('link');
  style.rel = 'stylesheet';
  style.href = new URL('murshid-guide.css?v=2', import.meta.url).href;
  document.head.append(style);

  const panel = el('dialog', 'saei-account-dialog saei-guide');
  panel.setAttribute('aria-label', 'مرشد سعي');
  const scene = el('div', 'guide-scene');
  scene.setAttribute('aria-hidden', 'true');
  const stage = el('div', 'guide-stage');
  const still = el('img');
  still.alt = '';
  still.src = new URL('../Freelance/Owner/murshid.webp', import.meta.url).href;
  stage.append(still);
  scene.append(stage);

  const talk = el('div', 'guide-talk');
  const head = el('header', 'guide-head');
  const close = el('button', 'guide-icon');
  close.type = 'button';
  close.setAttribute('aria-label', 'إغلاق');
  close.innerHTML = icon(icons.close);
  close.onclick = () => panel.close();
  head.append(el('h2', '', 'مرشد سعي'), close);

  const log = el('div', 'guide-log');
  const asked = el('p', 'guide-asked');
  asked.hidden = true;
  asked.dataset.userContent = '';
  const answer = el('p', 'guide-answer', 'كيف بقدر أساعدك في سعي؟');
  answer.setAttribute('role', 'status');
  const listen = el('button', 'guide-listen');
  listen.type = 'button';
  listen.hidden = true;
  listen.innerHTML = icon(icons.sound);
  listen.append(el('span', '', 'اسمع الرد'));
  const picks = el('div', 'guide-picks');
  const lines = el('ul', 'guide-lines');
  const open = el('a', 'guide-open', 'افتح الصفحة');
  open.hidden = lines.hidden = true;
  log.append(asked, answer, lines, open, listen, picks);

  const status = el('p', 'guide-status');
  status.setAttribute('role', 'status');
  const form = el('form', 'guide-form');
  const field = el('input');
  field.required = true;
  field.maxLength = 300;
  field.placeholder = 'اسأل عن سعي…';
  field.setAttribute('aria-label', 'سؤالك');
  const mic = el('button', 'guide-icon guide-mic');
  mic.type = 'button';
  mic.title = 'إملاء صوتي. قد يستخدم المتصفح خدمة خارجية لتحويل الكلام إلى نص.';
  mic.setAttribute('aria-label', mic.title);
  mic.setAttribute('aria-pressed', 'false');
  mic.innerHTML = icon(icons.mic);
  const send = el('button', 'guide-icon guide-send');
  send.setAttribute('aria-label', 'إرسال');
  send.innerHTML = icon(icons.send);
  form.append(field, mic, send);
  talk.append(head, log, status, form);
  panel.append(scene, talk);
  document.body.append(panel);

  // The figure is optional. Answers never wait for it.
  let figure, loading;
  function loadFigure() {
    loading ??= import('./murshid-presenter.js?v=5')
      .then(({ present }) => present(panel, { bust: true }))
      .then(play => {
        figure = play;
        figure.face(getComputedStyle(panel).direction === 'rtl' ? 1 : -1);
        if (mode) figure(mode);
      }).catch(() => { loading = null; });
  }
  let mode = '';
  function act(next) {
    mode = next;
    figure?.(next);
  }
  const presenter = {
    start(text) { mode = ''; figure?.say(text); },
    stop() { figure?.hush(); }
  };

  const synthesis = window.speechSynthesis;
  let reading;
  function speakLocally(text) {
    if (!panel.open) return;
    const voice = synthesis && window.SpeechSynthesisUtterance && arabicVoice();
    if (!voice) {
      status.textContent = noArabicVoice;
      figure?.say(text, { silent: true });
      return;
    }
    const phrase = reading = new SpeechSynthesisUtterance(text);
    phrase.voice = voice;
    phrase.lang = voice.lang;
    phrase.onstart = () => { if (reading === phrase) presenter.start(text); };
    phrase.onboundary = event => { if (reading === phrase) figure?.word(event.charIndex); };
    phrase.onend = phrase.onerror = () => {
      if (reading !== phrase) return;
      reading = null;
      presenter.stop();
    };
    synthesis.speak(phrase);
  }
  const player = createVoicePlayer(user.requestToken, presenter, speakLocally);
  function stopReading() {
    player.stop();
    if (reading) {
      reading = null;
      synthesis.cancel();
    }
    presenter.stop();
  }

  const Recognition = window.SpeechRecognition || window.webkitSpeechRecognition;
  let recognition;
  function stopListening() {
    const current = recognition;
    recognition = null;
    mic.setAttribute('aria-pressed', 'false');
    mic.setAttribute('aria-label', mic.title);
    current?.abort();
  }
  mic.onclick = () => {
    if (recognition) { recognition.stop(); return; }
    if (!Recognition) {
      status.textContent = 'الإملاء الصوتي غير متاح في هذا المتصفح. اكتب سؤالك.';
      return;
    }
    stopReading();
    const current = new Recognition();
    const failed = () => {
      if (recognition !== current) return;
      stopListening();
      act('');
      status.textContent = 'تعذّر الإملاء. تأكد من إذن الميكروفون أو اكتب سؤالك.';
    };
    current.lang = document.documentElement.lang === 'en' ? 'en-US' : 'ar-JO';
    current.interimResults = true;
    current.onresult = event => {
      if (recognition !== current || !panel.open) return;
      const text = [...event.results].map(result => result[0].transcript).join('').trim();
      if (!text) return;
      // The words appear while the person is still talking. The question is sent when they stop.
      field.value = text.slice(0, field.maxLength);
      if (event.results[event.results.length - 1].isFinal) form.requestSubmit();
    };
    current.onerror = failed;
    current.onend = () => {
      if (recognition !== current) return;
      stopListening();
      act('');
      status.textContent = '';
    };
    try {
      recognition = current;
      current.start();
      mic.setAttribute('aria-pressed', 'true');
      mic.setAttribute('aria-label', 'إيقاف الاستماع');
      status.textContent = 'مرشد يسمعك الآن…';
      act('listen');
    } catch { failed(); }
  };
  field.addEventListener('input', stopReading);
  panel.addEventListener('close', () => {
    stopListening();
    stopReading();
    status.textContent = '';
    act('');
  });

  let turn = 0;
  let previous = '';
  form.onsubmit = async event => {
    event.preventDefault();
    const question = field.value.trim();
    if (!question || send.disabled) return;
    const current = ++turn;
    stopReading();
    stopListening();
    send.disabled = mic.disabled = listen.hidden = open.hidden = lines.hidden = true;
    status.textContent = '';
    asked.textContent = question;
    asked.hidden = false;
    answer.textContent = 'لحظة…';
    picks.replaceChildren();
    act('think');
    try {
      const response = await fetch(new URL('Assistant/Guide', appRoot), {
        method: 'POST', redirect: 'error',
        headers: { 'Content-Type': 'application/json', RequestVerificationToken: user.requestToken },
        body: JSON.stringify({ text: question, previous, language: document.documentElement.lang })
      });
      if (!response.ok) throw Error();
      const data = await response.json();
      if (current !== turn) return;
      // The question stays in the field when sending fails, so it can be sent again.
      field.value = '';
      answer.textContent = data.answer;
      picks.append(...(data.picks || []).map(suggestion));
      lines.replaceChildren(...(data.lines || []).map(row => {
        const item = el('li');
        const title = el('bdi', '', row.title);
        title.dataset.userContent = '';
        item.append(title, el('span', '', row.note));
        return item;
      }));
      lines.hidden = !lines.children.length;
      open.hidden = !data.link;
      if (data.link) open.href = data.link;
      // A follow-up such as "how do I apply for it" needs the last question that named a subject.
      if (/دور|كورس|وظ|شغل|تدريب|مشروع|مشاريع|فعالي|ورش|course|job|intern|training|project|event/i.test(question)) previous = question;
      log.scrollTop = 0;
      listen.hidden = false;
      listen.onclick = () => {
        stopReading();
        status.textContent = '';
        if (panel.open) player.play(data.answer, data.voice);
      };
      act('');
      listen.onclick();
    } catch {
      act('');
      answer.textContent = 'تعذّر الاتصال بمرشد. حدّث الصفحة وحاول مجددًا.';
    } finally { send.disabled = mic.disabled = false; }
  };

  return function open() {
    if (!panel.open) {
      panel.showModal();
      warmAssistant(user.requestToken);
      loadFigure();
      if (figure) figure('wave');
    }
    field.focus();
  };
}
