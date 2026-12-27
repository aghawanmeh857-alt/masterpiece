// Match the navbar to the ASP.NET Identity session loaded by the app.
(() => {
  const user = window.OfoqFrontend.user;
  const root = new URL('../../', document.currentScript.src);

  document.querySelectorAll('[data-auth]').forEach((element) => {
    element.hidden = element.dataset.auth === 'member' ? !user.signedIn : user.signedIn;
  });

  if (!user.signedIn) {
    const menu = document.querySelector('.account-menu');
    const actions = document.querySelector('.header-actions');
    if (menu && actions) {
      const login = actions.querySelector('.navbar-login') || menu.querySelector('[data-auth="guest"]');
      const register = menu.querySelector('.register-link');
      if (login && register) {
        login.classList.add('guest-signin');
        register.classList.add('guest-register');
        actions.append(login,register);
        menu.hidden = true;
      }
    }
  }
  if (user.signedIn) {
    const menu = document.querySelector('.account-menu-links');
    const summary = document.querySelector('.account-menu summary');
    if(summary){
      const avatar = user.avatar || window.OfoqFrontend.profile?.avatar;
      const name = user.companyName || user.displayName || window.OfoqFrontend.profile?.name || user.email || 'س';
      const badge = document.createElement(avatar ? 'img' : 'span');
      badge.dataset.userContent = '';
      badge.style.cssText='display:inline-grid;place-items:center;width:34px;height:34px;object-fit:cover;border-radius:50%;background:#10263f;color:#fff;border:2px solid #ff7a30';
      if(avatar){badge.src=avatar;badge.alt=name}
      else badge.textContent=name.trim()[0];
      summary.setAttribute('aria-label','الحساب');
      summary.replaceChildren(badge);
    }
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

