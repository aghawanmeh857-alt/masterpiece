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
    if (document.documentElement.lang !== 'en') {
      const form = document.querySelector('.auth-form-panel form');
      if (form) {
        const messages = new Map([
          ['Incorrect password.', 'كلمة المرور الحالية غير صحيحة.'],
          ['Invalid token.', 'رابط إعادة التعيين غير صالح أو منتهي الصلاحية. اطلب رابطًا جديدًا.'],
          ['The email address is not valid.', 'أدخل بريدًا إلكترونيًا صحيحًا.'],
          ['The Email field is not a valid e-mail address.', 'أدخل بريدًا إلكترونيًا صحيحًا.'],
          ['The password and confirmation password do not match.', 'كلمتا المرور غير متطابقتين.'],
          ["Passwords must have at least one non alphanumeric character.", 'أضف رمزًا خاصًا إلى كلمة المرور.'],
          ["Passwords must have at least one digit ('0'-'9').", 'أضف رقمًا إلى كلمة المرور.'],
          ["Passwords must have at least one lowercase ('a'-'z').", 'أضف حرفًا إنجليزيًا صغيرًا إلى كلمة المرور.'],
          ["Passwords must have at least one uppercase ('A'-'Z').", 'أضف حرفًا إنجليزيًا كبيرًا إلى كلمة المرور.']
        ]);
        const translate = (message) => {
          const min = message.match(/^Passwords must be at least (\d+) characters\.$/);
          if (min) return 'يجب أن تحتوي كلمة المرور على ' + min[1] + ' أحرف على الأقل.';
          return messages.get(message) || message;
        };
        const sync = () => {
          for (const error of form.querySelectorAll('.validation-summary-errors li, .field-validation-error')) {
            const current = error.textContent.trim();
            const translated = translate(current);
            if (translated !== current) error.textContent = translated;
          }
        };
        for (const input of form.querySelectorAll('input[required]')) {
          const email = input.type === 'email';
          if (input.hasAttribute('data-val-required')) input.setAttribute('data-val-required', email ? 'أدخل بريدك الإلكتروني.' : 'هذا الحقل مطلوب.');
          if (input.hasAttribute('data-val-email')) input.setAttribute('data-val-email', 'أدخل بريدًا إلكترونيًا صحيحًا.');
          if (input.hasAttribute('data-val-equalto')) input.setAttribute('data-val-equalto', 'كلمتا المرور غير متطابقتين.');
          if (input.hasAttribute('data-val-length')) {
            const minimum = input.getAttribute('data-val-length-min');
            const maximum = input.getAttribute('data-val-length-max');
            if (minimum && maximum) input.setAttribute('data-val-length', 'استخدم ما بين ' + minimum + ' و' + maximum + ' حرفًا.');
          }
        }
        sync();
        new MutationObserver(sync).observe(form, { childList: true, subtree: true, characterData: true });
      }
    }
    for (const button of document.querySelectorAll('[data-toggle-password]')) {
      button.addEventListener('click', () => {
        const input = document.getElementById(button.dataset.togglePassword);
        if (!input) return;
        const show = input.type === 'password';
        input.type = show ? 'text' : 'password';
        button.textContent = document.documentElement.lang === 'en' ? (show ? 'Hide' : 'Show') : (show ? 'إخفاء' : 'إظهار');
        button.setAttribute('aria-pressed', String(show));
      });
    }
  });
})();
