// Match the navbar to the ASP.NET Identity session loaded by the app.
(() => {
  const user = window.OfoqFrontend.user;
  const root = new URL('../../', document.currentScript.src);

  document.querySelectorAll('[data-auth]').forEach((element) => {
    element.hidden = element.dataset.auth === 'member' ? !user.signedIn : user.signedIn;
  });

  if (user.signedIn) {
    const menu = document.querySelector('.account-menu-links');
    if (user.role !== 'member') {
      document.querySelectorAll('.account-menu-links a[href*="/Account/"], .shopping-cart-link, .project-favorites-link')
        .forEach((element) => { element.hidden = true; });

      if (menu) {
        const link = document.createElement('a');
        if (user.role === 'admin') {
          link.href = new URL('Home/Management', root).href;
          link.textContent = 'إدارة سعي';
        } else {
          link.href = new URL('saei/company/dashboard.html', root).href;
          link.textContent = 'لوحة الشركة';
        }
        menu.append(link);
      }
    }
    if (menu && !menu.querySelector('[data-logout]')) {
      const logout = document.createElement('button');
      logout.type = 'button';
      logout.className = 'text-button';
      logout.dataset.logout = '';
      logout.textContent = 'تسجيل الخروج';
      menu.append(logout);
    }
  }

  document.addEventListener('click', (event) => {
    if (!event.target.closest('[data-logout]')) return;
    const page = new URL('SaeiAccess/Logout', root);
    const theme = document.documentElement.dataset.theme;
    if (theme === 'dark' || theme === 'light') page.searchParams.set('theme', theme);
    window.top.location.assign(page.href);
  });
})();

