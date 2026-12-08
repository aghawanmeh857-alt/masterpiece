(() => {
  function nestedUrl(value) {
    if (!value) return null;
    try {
      const target = new URL(value, location.href);
      return target.origin === location.origin ? target : null;
    } catch {
      return null;
    }
  }

  const parameters = new URLSearchParams(location.search);
  const destination = nestedUrl(parameters.get('returnUrl'));
  const next = nestedUrl(destination?.searchParams.get('next'));
  const theme = parameters.get('theme') || destination?.searchParams.get('theme') ||
    next?.searchParams.get('theme');
  document.documentElement.dataset.theme = theme === 'dark' ? 'dark' : 'light';

  document.addEventListener('DOMContentLoaded', () => {
    for (const button of document.querySelectorAll('[data-toggle-password]')) {
      button.addEventListener('click', () => {
        const input = document.getElementById(button.dataset.togglePassword);
        if (!input) return;
        const show = input.type === 'password';
        input.type = show ? 'text' : 'password';
        button.textContent = show ? 'إخفاء' : 'إظهار';
        button.setAttribute('aria-pressed', String(show));
      });
    }
  });
})();
