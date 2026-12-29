import { addAssistantVoice } from './assistant-voice.js?v=6';
import { warmAssistant } from '../../assets/murshid-audio.js?v=2';

export function mountOwnerAssistant({ app, project, actions }) {
  const form = document.getElementById('rankApplicantsForm');
  if (!form || document.getElementById('ownerAssistantButton')) return;

  const el = (tag, text, className) => {
    const node = document.createElement(tag);
    node.textContent = text || '';
    if (className) node.className = className;
    return node;
  };
  if (!document.querySelector('link[data-saei-assistant-style]')) {
    const stylesheet = el('link');
    stylesheet.rel = 'stylesheet';
    stylesheet.href = new URL('../../assets/account-assistant.css?v=1', import.meta.url).href;
    stylesheet.dataset.saeiAssistantStyle = 'true';
    document.head.append(stylesheet);
  }

  const avatarStyle = el('link');
  avatarStyle.rel = 'stylesheet';
  avatarStyle.href = new URL('owner-assistant.css?v=7', import.meta.url).href;
  document.head.append(avatarStyle);

  const open = el('button', '', 'saei-assistant-launcher');
  open.type = 'button';
  open.id = 'ownerAssistantButton';
  open.setAttribute('aria-label', 'افتح محادثة مُرشد');
  open.setAttribute('aria-haspopup', 'dialog');
  open.setAttribute('aria-controls', 'ownerAssistantDialog');
  const stage = el('span', '', 'saei-assistant-stage');
  stage.classList.add('guide-stage');
  stage.append(el('span', 'مُرشد', 'saei-assistant-avatar-label'));
  open.append(stage, el('span', 'أهلًا، كيف أساعدك بمشروعك؟', 'saei-assistant-greeting'));

  const dialog = el('dialog', '', 'saei-account-dialog saei-assistant-popup');
  dialog.id = 'ownerAssistantDialog';
  dialog.dir = 'rtl';
  dialog.setAttribute('aria-label', 'مُرشد، مساعد سعي لصاحب المشروع');

  const heading = el('div', '', 'saei-dialog-heading');
  const close = el('button', '×', 'saei-assistant-close');
  close.setAttribute('aria-label', 'إغلاق المحادثة');
  close.type = 'button';
  close.addEventListener('click', () => dialog.close());
  const title = el('div', '', 'saei-assistant-name');
  const name = el('div');
  name.append(el('h2', 'مُرشد'), el('small', 'مساعد صاحب المشروع'));
  title.append(name);
  heading.append(title, close);
  const history = el('div', '', 'saei-assistant-history');
  history.setAttribute('role', 'log');
  const status = el('p', '', 'saei-dialog-status');
  status.setAttribute('role', 'status');
  const chatForm = el('form', '', 'saei-assistant-form');
  const input = el('input');
  input.type = 'text';
  input.required = true;
  input.maxLength = 400;
  input.placeholder = 'اسأل عن المتقدّمين أو المقابلات…';
  input.setAttribute('aria-label', 'سؤالك لمُرشد');
  const submit = el('button', '', 'saei-assistant-send');
  submit.setAttribute('aria-label', 'إرسال');
  submit.title = 'إرسال';
  submit.innerHTML = '<svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="M12 19V5m-6 6 6-6 6 6"/></svg>';
  submit.type = 'submit';
  chatForm.append(input, submit);

  const start = el('div', '', 'saei-assistant-start');
  const suggestions = el('div', '', 'saei-assistant-suggestions');
  start.append(el('h3', 'كيف أساعدك؟'), el('p', 'اسأل عن مشروعك أو اختر أمرًا للبدء.'), suggestions);
  for (const text of ['اعرض المتقدّمين', 'رتّب أفضل 5 متقدّمين', 'اعرض المقابلات القادمة']) {
    const button = el('button', text, 'saei-quiet-button');
    button.type = 'button';
    button.addEventListener('click', () => {
      input.value = text;
      chatForm.requestSubmit();
    });
    suggestions.append(button);
  }
  const panel = el('div', '', 'saei-assistant-panel');
  const body = el('div', '', 'saei-assistant-body');
  const footer = el('div', '', 'saei-assistant-footer');
  body.append(start, history);
  footer.append(status, chatForm);
  panel.append(heading, body, footer);
  const dialogPortrait = el('span', '', 'saei-assistant-avatar');
  dialogPortrait.setAttribute('aria-hidden', 'true');
  const portraitImage = el('img');
  portraitImage.alt = '';
  portraitImage.src = new URL('murshid.webp', import.meta.url).href;
  dialogPortrait.append(portraitImage);
  dialog.append(panel, dialogPortrait);
  document.body.append(open, dialog);
  import(new URL('../../assets/guide-avoid.js', import.meta.url).href).then(({ avoidContent }) => avoidContent(open)).catch(() => {});
  import('../../assets/murshid-presenter.js?v=5').then(async ({ present }) => {
    const play = await present(open, { fullBody: true });
    stage.append(el('span', 'مُرشد', 'saei-assistant-avatar-label'));
    open.addEventListener('pointerenter', () => play('wave'));
  }).catch(() => {});
  const reducedMotion = matchMedia('(prefers-reduced-motion: reduce)');
  let model, loading, spokenText;
  function prepareModel() {
    if (loading || reducedMotion.matches) return;
    const url = new URL('../../3D/business-male-4.glb', import.meta.url);
    const geometry = fetch(url).then(response => {
      if (!response.ok) throw new Error('Murshid model unavailable');
      return response.arrayBuffer();
    });
    loading = Promise.all([import('./murshid-motion.js?v=5'), geometry])
      .then(([module, data]) => module.createPresenter(dialogPortrait, data))
      .then(presenter => {
        model = presenter;
        if (spokenText && dialog.open) model?.start(spokenText);
      }).catch(error => {
        loading = null;
        console.warn('Murshid 3D unavailable', error);
      });
  }
  // Keep the initial project render responsive and respect data-saving preferences.
  function warmUp() {
    if (!document.hidden && open.isConnected && !navigator.connection?.saveData) prepareModel();
  }
  if (window.requestIdleCallback) window.requestIdleCallback(warmUp, { timeout: 1800 });
  else setTimeout(warmUp, 650);
  open.addEventListener('pointerenter', prepareModel, { once: true });
  open.addEventListener('focus', prepareModel, { once: true });

  const presenter = {
    start(text) {
      if (reducedMotion.matches) return;
      spokenText = text;
      dialogPortrait.classList.add('is-speaking');
      model?.start(text);
    },
    boundary(index) { model?.boundary(index); },
    stop(settle = false) {
      spokenText = '';
      dialogPortrait.classList.remove('is-speaking');
      model?.stop(settle);
    }
  };
  const voice = addAssistantVoice({ form: chatForm, input, submit, dialog, presenter, token: app.user.requestToken });
  open.addEventListener('click', () => {
    dialog.showModal();
    warmAssistant(app.user.requestToken);
    prepareModel();
    input.focus();
  });

  function appendMessage(text, user = false) {
    const entry = el('div', '', user ? 'saei-assistant-message is-user' : 'saei-assistant-message');
    entry.append(el('p', text));
    history.append(entry);
    body.scrollTop = body.scrollHeight;
    return entry;
  }
  const time = (value) => new Intl.DateTimeFormat(window.SaeiDateLocale || 'ar-JO', {
    dateStyle: 'medium', timeStyle: 'short', timeZone: 'Asia/Amman'
  }).format(new Date(value));
  const statuses = { Pending: 'قيد المراجعة', Shortlist: 'قائمة مختصرة', Accepted: 'مقبول', Rejected: 'مرفوض' };
  const endpoint = new URL('../../../assistant/project/' + encodeURIComponent(project.id) + '/chat', location.href);

  chatForm.addEventListener('submit', async (event) => {
    event.preventDefault();
    const message = input.value.trim();
    if (!message || submit.disabled) return;
    voice.prepareRequest();
    submit.disabled = true;
    start.hidden = true;
    status.textContent = 'جاري تنفيذ الطلب…';
    appendMessage(message, true);
    try {
      const response = await fetch(endpoint, {
        method: 'POST', redirect: 'error',
        headers: { 'Content-Type': 'application/json', RequestVerificationToken: app.user.requestToken },
        body: JSON.stringify({ message })
      });
      const data = await response.json().catch(() => null);
      if (!response.ok || !data) throw new Error(data?.reply || window.SaeiRefusal(response.status) || 'تعذّر تشغيل مساعد سعي. حاول مجددًا.');

      input.value = '';
      if (data.ranking) await actions.rank(data.ranking, data.ranking.count);
      const entry = appendMessage(data.reply);
      voice.renderReply(entry, data.spoken || data.reply, data.voice);
      if (data.applicants?.length || data.interviews?.length) {
        const list = el('ul');
        for (const applicant of data.applicants || [])
          list.append(el('li', applicant.name + ' · طلب رقم ' + applicant.applicationId + ' · ' + (statuses[applicant.status] || 'طلب مشروع')));
        for (const interview of data.interviews || []) {
          const times = [];
          if (interview.confirmed) times.push('مؤكّد: ' + time(interview.confirmed));
          if (interview.proposed) times.push('مقترح: ' + time(interview.proposed));
          list.append(el('li', interview.name + ' · طلب رقم ' + interview.applicationId + ' · ' + times.join(' · ')));
        }
        entry.append(list);
      }
      if (data.ranking) {
        const view = el('button', 'عرض الترتيب على الصفحة', 'saei-quiet-button');
        view.type = 'button';
        view.addEventListener('click', () => dialog.close());
        entry.append(view);
      }

      if (data.action && ['schedule', 'shortlist'].includes(data.action.type)) {
        const schedule = data.action.type === 'schedule';
        const confirm = el('button', schedule ? 'فتح تحديد الموعد' : 'تأكيد القائمة المختصرة', 'saei-quiet-button');
        confirm.type = 'button';
        const cancel = el('button', 'إلغاء', 'saei-quiet-button');
        cancel.type = 'button';
        cancel.addEventListener('click', () => {
          confirm.remove();
          cancel.remove();
        });
        confirm.addEventListener('click', async () => {
          confirm.disabled = true;
          cancel.disabled = true;
          try {
            if (schedule) dialog.close();
            await actions[data.action.type](data.action.applicationId);
            if (!schedule) entry.append(el('p', 'تم تحديث حالة الطلب.'));
            confirm.remove();
            cancel.remove();
          } catch (error) {
            if (schedule && !dialog.open) dialog.showModal();
            entry.append(el('p', error.message || 'تعذّر تنفيذ الإجراء.'));
            confirm.disabled = false;
            cancel.disabled = false;
          }
        });
        entry.append(confirm, cancel);
      }
      body.scrollTop = body.scrollHeight;
      status.textContent = '';
    } catch (error) {
      status.textContent = error.message || 'تعذّر تشغيل مساعد سعي.';
    } finally {
      submit.disabled = false;
      if (dialog.open) input.focus();
    }
  });
}
