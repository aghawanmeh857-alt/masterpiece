// The shell owns the member's lists across page changes. Persist only changed items.
window.loadMemberLists = async function (app, root) {
  const endpoint = new URL('../member-lists', root);
  const learning = 'ofoq-learning-v1';
  const training = 'ofoq-internship-cart-v1';
  const projects = 'ofoq-project-favorites-v1';
  const internships = 'ofoq-saved-internships-v1';
  const paths = {
    courses: 'Academy/Course/course', projects: 'Freelance/Project/project',
    events: 'Events/Event/event', jobs: 'Jobs/Job/job', internships: 'Internships/Internship/internship'
  };
  function item(row) {
    const kind = Object.keys(paths).find(k => row[k.slice(0, -1) + 'Id'] != null);
    if (!kind) return null;
    const id = String(row[kind.slice(0, -1) + 'Id']);
    const href = new URL(paths[kind] + '.html?id=' + id, root).href;
    const coverImage = row.imageUrl ? { url: row.imageUrl } : null;
    return { kind, id, href, title: row.title, price: row.price, applicationFee: row.price,
      coverImage, available: row.available !== false };
  }
  const response = await fetch(endpoint, { cache: 'no-store', redirect: 'error' });
  if (!response.ok) throw new Error('تعذّر تحميل السلة والمفضلة');
  const data = await response.json();
  const cart = data.cart.map(item).filter(Boolean);
  const favorites = data.favorites.map(item).filter(Boolean);
  const ids = (rows, kind) => rows.filter(x => x.kind === kind).map(x => x.id);
  app.memory.setItem(learning, JSON.stringify({ cart: ids(cart, 'courses'), wishlist: ids(favorites, 'courses') }));
  app.memory.setItem(training, JSON.stringify(cart.filter(x => x.kind === 'internships')));
  app.memory.setItem(projects, JSON.stringify(ids(favorites, 'projects')));
  app.memory.setItem(internships, JSON.stringify(ids(favorites, 'internships')));
  app.cartRecords = cart.filter(x => x.kind === 'events');
  app.savedRecords = favorites.filter(x => ['events', 'jobs'].includes(x.kind));
  app.savedTitles = favorites;
  app.activity = data.activity;

  let pending = Promise.resolve();
  app.saveListItem = (list, kind, id, added) => {
    pending = pending.then(async () => {
      const result = await fetch(endpoint, {
        method: 'POST', redirect: 'error', keepalive: true,
        headers: { 'Content-Type': 'application/json', RequestVerificationToken: app.user.requestToken },
        body: JSON.stringify({ list, kind, id: Number(id), added })
      });
      if (!result.ok) throw new Error();
    }).catch(() => {
      alert('لم يُحفظ التغيير في حسابك. أعد تحميل الصفحة وحاول مجددًا.');
      location.reload();
    });
    return pending;
  };
  const save = app.memory.setItem;
  const sync = (list, kind, before = [], after = []) => {
    const oldIds = new Set(before.map(x => String(x.id ?? x)));
    const newIds = new Set(after.map(x => String(x.id ?? x)));
    for (const id of oldIds) if (!newIds.has(id)) app.saveListItem(list, kind, id, false);
    for (const id of newIds) if (!oldIds.has(id)) app.saveListItem(list, kind, id, true);
  };
  app.memory.setItem = (key, value) => {
    const previous = app.memory.getItem(key);
    save(key, value);
    if (previous === value || ![learning, training, projects, internships].includes(key)) return;
    const before = JSON.parse(previous);
    const after = JSON.parse(value);
    if (key === learning) {
      sync('cart', 'courses', before.cart, after.cart);
      sync('favorite', 'courses', before.wishlist, after.wishlist);
    } else if (key === training) sync('cart', 'internships', before, after);
    else sync('favorite', key === projects ? 'projects' : 'internships', before, after);
  };
};