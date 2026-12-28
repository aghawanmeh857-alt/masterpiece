const panel = document.querySelector('.login-guide');
const form = document.querySelector('form#account');
const continuation = document.getElementById('loginContinue');
let successPoseReady;
const guide = panel
  ? import('./murshid-presenter.js?v=5')
      .then(({ present }) => present(panel, { onSuccessPose: () => successPoseReady?.() }))
      .catch(() => {
        panel.dataset.pose = panel.dataset.result || '';
        return null;
      })
  : Promise.resolve(null);

async function continueAfterSuccess(destination) {
  if (panel) {
    panel.closest('.auth-shell')?.classList.add('auth-shell-success');
    panel.querySelector('.guide-caption')?.setAttribute('role','status');
  }
  const redirect = () => location.replace(destination);
  const deadline = setTimeout(redirect, 4500);
  successPoseReady = () => {
    clearTimeout(deadline);
    setTimeout(redirect, 1450);
  };
  if (panel) {
    panel.dataset.result = 'yes';
    panel.dataset.message = panel.closest('[lang="en"]') ? 'Signed in successfully' : 'تم تسجيل دخولك بنجاح';
  }
  const play = await guide;
  if (play) {
    play('yes');
  } else {
    const caption = panel?.querySelector('.guide-caption');
    if (caption) caption.textContent = panel.dataset.message;
    if (panel) panel.dataset.pose = 'yes';
    successPoseReady();
  }
}

if (continuation) continueAfterSuccess(continuation.href);

function showSuccess(destination) {
  const formPanel = form.closest('.auth-form-panel');
  const english = document.documentElement.lang === 'en' ||
    formPanel.closest('[lang="en"]') !== null;
  const status = document.createElement('div');
  status.className = 'auth-success-content';
  status.setAttribute('role', 'status');
  const title = document.createElement('h2');
  title.id = 'formTitle';
  title.textContent = english ? 'Signed in successfully' : 'تم تسجيل دخولك بنجاح';
  const message = document.createElement('p');
  message.textContent = english ? 'Opening your account…' : 'جارٍ الانتقال إلى حسابك…';
  const link = document.createElement('a');
  link.className = 'btn btn-orange';
  link.href = destination;
  link.textContent = english ? 'Continue' : 'متابعة';
  status.append(title, message, link);
  formPanel.closest('.auth-shell').classList.add('auth-shell-success');
  formPanel.replaceChildren(status);
}

let submitting = false;
form?.addEventListener('submit', async event => {
  if (event.defaultPrevented) return;
  event.preventDefault();
  if (submitting) return;
  submitting = true;
  const button = form.querySelector('button[type="submit"]');
  let summary = form.querySelector('.auth-errors[role="alert"]');
  if (!summary) {
    summary = document.createElement('div');
    summary.className = 'auth-errors';
    summary.setAttribute('role', 'alert');
    form.prepend(summary);
  }
  button.disabled = true;
  let leaving = false;
  try {
    const response = await fetch(form.action, {
      method: 'POST',
      body: new URLSearchParams(new FormData(form))
    });
    if (!response.ok) throw new Error('Login request failed');
    const page = new DOMParser().parseFromString(await response.text(), 'text/html');
    const next = page.getElementById('loginContinue');
    if (response.redirected && next) {
      const destination = new URL(next.getAttribute('href'), response.url);
      if (destination.origin !== location.origin) throw new Error('Invalid login destination');
      leaving = true;
      continueAfterSuccess(destination.href).catch(() => location.replace(destination.href));
      showSuccess(destination.href);
    } else if (response.redirected) {
      leaving = true;
      location.assign(response.url);
    } else {
      const errors = page.querySelector('#account .auth-errors[role="alert"]');
      if (errors) summary.replaceChildren(...errors.childNodes);
      for (const field of form.querySelectorAll('[data-valmsg-for]')) {
        const name = field.dataset.valmsgFor;
        const source = [...page.querySelectorAll('[data-valmsg-for]')]
          .find(node => node.dataset.valmsgFor === name);
        field.textContent = source?.textContent || '';
      }
      (await guide)?.('no');
    }
  } catch {
    if (summary) summary.textContent = 'تعذّر إتمام الطلب. حاول مرة أخرى.';
  } finally {
    if (!leaving) {
      // The stylesheet hides a summary that still carries the 'valid' class.
      summary.classList.remove('validation-summary-valid');
      submitting = false;
      button.disabled = false;
    }
  }
});