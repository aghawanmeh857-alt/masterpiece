// The project publisher: small picture, name, link to the profile, and follow or unfollow.
(() => {
  const social = new URL('../../social/', document.currentScript.src);
  const app = window.OfoqFrontend;
  const changed = 'saei:follow-changed';

  async function follow(id, following) {
    const response = await fetch(new URL('follow', social), {
      method: 'POST', cache: 'no-store', redirect: 'error',
      headers: { 'Content-Type': 'application/json', RequestVerificationToken: app.user.requestToken },
      body: JSON.stringify({ recipient: id, following })
    });
    if (!response.ok) throw new Error('follow ' + response.status);
    for (const row of app.catalogData?.projects || []) if (row.ownerId === id) row.isFollowed = following;
    dispatchEvent(new CustomEvent(changed, { detail: { id, following } }));
  }

  // One button serves the cards, the project page and the profile.
  function followButton(id, name, following, returnTo) {
    const button = document.createElement('button');
    button.type = 'button';
    button.className = 'publisher-follow';
    const show = () => {
      button.textContent = following ? 'إلغاء المتابعة' : 'متابعة';
      button.setAttribute('aria-pressed', String(following));
      button.title = name;
    };
    show();
    button.addEventListener('click', async (event) => {
      event.preventDefault();
      if (!app.requireLogin(returnTo) || !id) return;
      button.disabled = true;
      try {
        await follow(id, !following);
      } catch {
        button.textContent = 'تعذّر الحفظ. حاول مجددًا';
        setTimeout(show, 2500);
      } finally {
        button.disabled = false;
      }
    });
    addEventListener(changed, function update(event) {
      // The list may have been drawn again without this button.
      if (!button.isConnected) return removeEventListener(changed, update);
      if (event.detail.id !== id) return;
      following = event.detail.following;
      show();
    });
    return button;
  }

  function strip(project) {
    const publisher = window.OfoqPublishers.forRecord('project', project);
    const id = project.ownerId;
    const box = document.createElement('div');
    box.className = 'publisher-strip';
    const link = document.createElement(id || !app.user.signedIn ? 'a' : 'span');
    link.className = 'publisher-strip-account';
    if (link.tagName === 'A') {
      link.href = id ? window.OfoqPublishers.url('Profile', id) : location.href;
      if (!id) link.addEventListener('click', (event) => {
        event.preventDefault();
        app.requireLogin();
      });
      link.title = 'عرض البروفايل';
    }
    const image = document.createElement('img');
    image.src = publisher.avatar;
    image.alt = '';
    image.width = image.height = 38;
    image.loading = 'lazy';
    image.addEventListener('error', () => {
      image.src = window.OfoqPublishers.forRecord('project', { ...project, ownerAvatar: null }).avatar;
    }, { once: true });
    const name = document.createElement('bdi');
    name.dataset.userContent = '';
    name.textContent = publisher.name;
    link.append(image, name);
    box.append(link);
    if (project.isOwner) {
      const own = document.createElement('span');
      own.className = 'publisher-own';
      own.textContent = 'مشروعك';
      box.append(own);
    } else if (link.tagName === 'A') box.append(followButton(id, publisher.name, project.isFollowed === true));
    return box;
  }

  window.SaeiPublisher = { strip, followButton, social };
})();
