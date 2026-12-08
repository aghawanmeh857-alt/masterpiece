(function () {
  // These forms preview the interface only. Nothing is saved or sent.
  const form = document.getElementById('authForm');
  const password = document.getElementById('password');
  const confirmation = document.getElementById('confirmPassword');
  const email = document.getElementById('email');
  const params = new URLSearchParams(location.search);
  const companyAccount = params.get('account') === 'company';

  function checkPasswords() {
    if (confirmation) {
      confirmation.setCustomValidity(
        confirmation.value !== password.value ? 'يجب أن تتطابق كلمتا المرور.' : ''
      );
    }
  }

  password.addEventListener('input', checkPasswords);
  if (confirmation) confirmation.addEventListener('input', checkPasswords);

  document.querySelectorAll('[data-toggle-password]').forEach((button) => {
    button.addEventListener('click', () => {
      const input = document.getElementById(button.dataset.togglePassword);
      const show = input.type === 'password';
      input.type = show ? 'text' : 'password';
      button.textContent = show ? 'إخفاء' : 'إظهار';
      button.setAttribute('aria-pressed', String(show));
    });
  });

  form.addEventListener('submit', (event) => {
    event.preventDefault();
    checkPasswords();
    if (!form.reportValidity()) return;

    const services = {
      freelance: 'Freelance/freelance.html',
      jobs: 'Jobs/jobs.html',
      internships: 'Internships/internships.html',
      academy: 'Academy/academy.html',
      events: 'Events/events.html',
      profile: 'Account/Profile/profile.html'
    };
    const service = params.get('service');
    const servicePage = Object.hasOwn(services, service) ? services[service] : services.freelance;
    let nextPage = new URL('../../' + servicePage, location.href).href;
    const requestedNext = params.get('next');
    if (requestedNext) {
      try {
        const url = new URL(requestedNext, location.href);
        const root = new URL('../../', location.href);
        if (
          url.origin === root.origin &&
          url.pathname.startsWith(root.pathname) &&
          url.pathname.endsWith('.html') &&
          !/\/(Auth|Admin|company)\//i.test(url.pathname)
        )
          nextPage = url.href;
      } catch {}
    }
    window.OfoqFrontend.user = { signedIn: true, role: companyAccount ? 'company' : 'member' };
    window.OfoqFrontend.memory.setItem('ofoq-demo-signed-in', 'true');
    const address = email.value.trim();
    window.OfoqFrontend.profile.name = address.split('@')[0];
    window.OfoqFrontend.profile.email = address;
    window.OfoqFrontend.log?.('account', 'إنشاء حساب');
    // Clear passwords immediately after previewing the form.
    form.reset();
    checkPasswords();
    document.querySelectorAll('[data-toggle-password]').forEach((button) => {
      document.getElementById(button.dataset.togglePassword).type = 'password';
      button.textContent = 'إظهار';
      button.setAttribute('aria-pressed', 'false');
    });
    form.hidden = true;
    const success = document.getElementById('authSuccess');
    const destination = success.querySelector('a');
    destination.href = window.siteThemeUrl(
      companyAccount ? '../../company/dashboard.html' : nextPage
    );
    destination.textContent = companyAccount
      ? 'افتح لوحة الشركة ←'
      : 'تابع إلى سعي ←';
    success.hidden = false;
    success.focus();
  });

  document.getElementById('tryAgain').addEventListener('click', () => {
    document.getElementById('authSuccess').hidden = true;
    form.hidden = false;
    form.querySelector('input').focus();
  });

  window.componentsReady
    .then(() => {
      document.getElementById('year').textContent = new Date().getFullYear();
    })
    .catch(() => {});
})();
