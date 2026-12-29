(() => {
  const root = new URL('../../', document.currentScript.src);
  const get = id => document.getElementById(id);

  function mount({ kind, id, form, list, status, name, message, count, disclosure }) {
    if (!form || !/^\d+$/.test(id || '')) return;
    const app = window.OfoqFrontend;
    const endpoint = new URL('publication-comments/' + kind + '/' + id, root);
    const submit = form.querySelector('button[type="submit"]');
    name.readOnly = true;
    name.value = app.user.signedIn ? app.profile.name : '';
    name.placeholder = 'اسم حسابك في سعي';
    message.maxLength = 1000;
    let loaded = false;
    let loading;
    let comments = [];

    function render() {
      list.replaceChildren();
      for (const comment of comments) {
        const row = document.createElement('p');
        const author = document.createElement('strong');
        const person = document.createElement(comment.userId && window.OfoqPublishers ? 'a' : 'span');
        row.className = 'detail-comment';
        person.textContent = comment.name;
        if (person.tagName === 'A') {
          person.className = 'comment-author';
          person.href = window.OfoqPublishers.url('Profile', comment.userId);
          person.title = 'عرض البروفايل';
        }
        author.append(person, ': ');
        row.append(author, document.createTextNode(comment.text));
        list.append(row);
      }
      if (count) count.textContent = comments.length ? comments.length + ' تعليقات' : 'لا توجد تعليقات بعد';
    }

    function load() {
      if (loading || loaded) return loading;
      loading = (async () => {
        try {
          const response = await fetch(endpoint, { cache: 'no-store' });
          if (!response.ok) throw new Error();
          comments = await response.json();
          loaded = true;
          render();
        } catch {
          status.textContent = 'تعذّر تحميل التعليقات.';
        }
      })().finally(() => { loading = null; });
      return loading;
    }

    form.addEventListener('input', () => message.setCustomValidity(''));
    form.addEventListener('submit', async event => {
      event.preventDefault();
      if (!app.requireLogin() || submit.disabled) return;
      const text = message.value.trim();
      message.setCustomValidity(text ? '' : 'اكتب تعليقًا.');
      if (!form.reportValidity()) return;
      submit.disabled = true;
      try {
        await load();
        const response = await fetch(endpoint, {
          method: 'POST',
          redirect: 'error',
          headers: { 'Content-Type': 'application/json', RequestVerificationToken: app.user.requestToken },
          body: JSON.stringify({ text })
        });
        if (!response.ok) throw new Error();
        comments.unshift(await response.json());
        comments = comments.slice(0, 50);
        message.value = '';
        render();
        status.textContent = 'تم نشر تعليقك.';
      } catch {
        status.textContent = 'تعذّر حفظ التعليق. حاول مجددًا.';
      } finally {
        submit.disabled = false;
      }
    });
    if (disclosure) disclosure.addEventListener('toggle', () => { if (disclosure.open) load(); });
    else load();
  }

  window.OfoqComments = { mount };
  const form = get('detailCommentForm');
  if (!form) return;
  const section = location.pathname.toLowerCase();
  const kind = section.includes('/freelance/') ? 'projects'
    : section.includes('/internships/') ? 'internships'
    : section.includes('/events/') ? 'events' : 'jobs';
  mount({
    kind, id: new URLSearchParams(location.search).get('id'), form,
    list: get('detailComments'), status: get('commentStatus'),
    name: get('commentName'), message: get('commentText')
  });
})();
