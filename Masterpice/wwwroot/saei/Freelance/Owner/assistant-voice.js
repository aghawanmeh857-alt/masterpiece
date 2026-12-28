import { arabicVoice, createVoicePlayer, noArabicVoice } from '../../assets/murshid-audio.js?v=2';

export function addAssistantVoice({ form, input, submit, dialog, presenter, token }) {
  const status = document.createElement('p');
  status.className = 'saei-dialog-status saei-voice-status';
  status.setAttribute('role', 'status');
  form.append(status);

  const button = document.createElement('button');
  button.type = 'button';
  button.className = 'saei-quiet-button saei-voice-button';
  button.innerHTML = '<svg width="17" height="17" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><rect x="9" y="3" width="6" height="12" rx="3"/><path d="M5 11v1a7 7 0 0 0 14 0v-1M12 19v3m-3 0h6"/></svg>';
  button.title = 'احكِ مع مُرشد. قد يستخدم المتصفح خدمة خارجية لتحويل كلامك إلى نص.';
  function setListening(active) {
    button.setAttribute('aria-label', active ? 'إيقاف الاستماع' : 'احكِ مع مُرشد');
    button.setAttribute('aria-pressed', String(active));
  }
  setListening(false);
  form.insertBefore(button, submit);

  const Recognition = window.SpeechRecognition || window.webkitSpeechRecognition;
  const synthesis = window.speechSynthesis;
  let listening = null;
  let utterance = null;

  const cloud = createVoicePlayer(token, presenter, speakLocally);
  function stopSpeaking() {
    cloud.stop();
    if (!utterance) return;
    utterance = null;
    presenter.stop();
    synthesis.cancel();
  }

  input.addEventListener('input', stopSpeaking);

  function speak(text, ticket) {
    if (!dialog.open || !text) return;
    stopSpeaking();
    cloud.play(text, ticket);
  }

  function speakLocally(text) {
    if (!text || !dialog.open || !synthesis || !window.SpeechSynthesisUtterance) return;
    stopSpeaking();
    const reply = new window.SpeechSynthesisUtterance(text);
    const voice = arabicVoice();
    if (!voice) {
      status.textContent = noArabicVoice;
      return;
    }
    reply.voice = voice;
    reply.lang = voice.lang;
    const start = () => {
      if (utterance === reply && dialog.open) presenter.start(text);
    };
    reply.onstart = reply.onresume = start;
    reply.onpause = () => { if (utterance === reply) presenter.stop(); };
    reply.onboundary = event => {
      if (utterance === reply) presenter.boundary(event.charIndex);
    };
    reply.onend = () => {
      if (utterance !== reply) return;
      presenter.stop(true);
      utterance = null;
    };
    reply.onerror = (event) => {
      if (utterance !== reply) return;
      utterance = null;
      presenter.stop();
      if (event.error !== 'canceled' && event.error !== 'interrupted')
        status.textContent = 'الصوت غير متاح الآن. بتقدر تقرأ الرد بالمحادثة.';
    };
    utterance = reply;
    synthesis.speak(reply);
  }

  button.addEventListener('click', () => {
    if (!Recognition) {
      status.textContent = 'الإملاء الصوتي غير متاح في هذا المتصفح. اكتب سؤالك بالمحادثة.';
      return;
    }
    if (listening) {
      listening.stop();
      return;
    }
    if (submit.disabled) return;
    stopSpeaking();
    const recognition = new Recognition();
    recognition.lang = 'ar-JO';
    recognition.continuous = false;
    recognition.interimResults = true;
    recognition.onresult = (event) => {
      if (!dialog.open || listening !== recognition || submit.disabled) return;
      const text = [...event.results].map(result => result[0].transcript).join('').trim();
      if (!text) return;
      // The words appear while the person is still talking. The question is sent when they stop.
      input.value = [...text].slice(0, 400).join('');
      if (!event.results[event.results.length - 1].isFinal) return;
      status.textContent = '';
      form.requestSubmit();
    };
    recognition.onerror = (event) => {
      if (listening !== recognition || event.error === 'aborted') return;
      delete status.dataset.listening;
      status.textContent = event.error === 'not-allowed' || event.error === 'service-not-allowed'
        ? 'الميكروفون غير متاح. اسمح باستخدامه من المتصفح أو اكتب سؤالك.'
        : 'تعذّر تحويل الصوت إلى نص. جرّب مرة ثانية أو اكتب سؤالك.';
    };
    recognition.onend = () => {
      if (listening !== recognition) return;
      listening = null;
      setListening(false);
      if (status.dataset.listening === 'true') {
        status.textContent = '';
        delete status.dataset.listening;
      }
    };
    try {
      listening = recognition;
      recognition.start();
      setListening(true);
      status.dataset.listening = 'true';
      status.textContent = 'عم بسمعك…';
    } catch {
      listening = null;
      status.textContent = 'تعذّر تشغيل الميكروفون. اكتب سؤالك بالمحادثة.';
    }
  });

  dialog.addEventListener('close', () => {
    if (listening) {
      const current = listening;
      listening = null;
      current.abort();
    }
    setListening(false);
    status.textContent = '';
    delete status.dataset.listening;
    stopSpeaking();
  });

  return {
    prepareRequest() {
      if (listening) listening.abort();
      status.textContent = '';
      stopSpeaking();
    },
    renderReply(entry, text, ticket) {
      if (!text) return;
      const play = document.createElement('button');
      play.type = 'button';
      play.className = 'saei-quiet-button saei-play-reply';
      const label = document.createElement('span');
      label.textContent = 'اسمع الرد';
      play.innerHTML = '<svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="M11 5 6 9H3v6h3l5 4V5Zm5 4a4 4 0 0 1 0 6m3-9a8 8 0 0 1 0 12"/></svg>';
      play.append(label);
      play.addEventListener('click', () => speak(text, ticket));
      entry.append(play);
      if (!input.value.trim()) speak(text, ticket);
    }
  };
}
