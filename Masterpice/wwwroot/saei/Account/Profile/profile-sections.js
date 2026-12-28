(() => {
  if (new URLSearchParams(location.search).has('user')) return;
  const main = document.getElementById('mainContent'),
    stack = main.querySelector('.account-stack'),
    identity = main.querySelector('.profile-identity');
  main.classList.add('profile-organized');
  const personal = document.getElementById('aboutTitle').closest('section');
  personal.id = 'profile-personal';
  personal.dataset.profileSection = 'personal';
  document.getElementById('aboutTitle').textContent = 'معلوماتي الشخصية';
  const info = document.createElement('dl');
  info.className = 'profile-personal-info';
  personal.querySelector('h2').after(info);
  function personalInfo() {
    info.replaceChildren();
    for (const [label, key] of [
      ['الاسم الكامل', 'name'],
      ['البريد الإلكتروني', 'email'],
      ['المسمى المهني', 'role'],
      ['الموقع', 'location']
    ]) {
      const group = document.createElement('div'),
        term = document.createElement('dt'),
        value = document.createElement('dd');
      term.textContent = label;
      value.dataset.userContent = '';
      value.textContent = window.OfoqFrontend.profile[key] || 'غير محدد';
      value.dir = 'auto';
      group.append(term, value);
      info.append(group);
    }
  }
  const fields = document.createElement('div');
  fields.className = 'profile-fields';
  info.before(fields);
  fields.append(info);
  const documents = document.getElementById('profilePublicDocuments');
  personalInfo();
  addEventListener('saei:profile-updated', personalInfo);
  const edit = document.getElementById('editProfile');
  const personalHeader = document.createElement('div');
  personalHeader.className = 'profile-panel-heading';
  personal.prepend(personalHeader);
  personalHeader.append(document.getElementById('aboutTitle'));
  for (const [id, title] of [
    ['profileBio', 'نبذة عني'],
    ['profileSkills', 'مهاراتي']
  ]) {
    const element = document.getElementById(id),
      box = document.createElement('section'),
      heading = document.createElement('h3');
    box.className = 'profile-info-block';
    heading.textContent = title;
    element.before(box);
    const empty = document.createElement('div');
    empty.className = 'profile-empty-field';
    const hint = document.createElement('p');
    hint.textContent = id === 'profileBio' ? 'ما أضفت نبذة عنك بعد.' : 'ما أضفت مهاراتك بعد.';
    const add = document.createElement('button');
    add.type = 'button';
    add.className = 'btn';
    add.textContent = id === 'profileBio' ? 'أضف نبذة' : 'أضف مهارات';
    add.addEventListener('click', () => {
      edit.click();
      document.getElementById(id === 'profileBio' ? 'editBio' : 'editSkills')?.focus();
    });
    empty.append(hint, add);
    box.append(heading, element, empty);
  }
  document.getElementById('profileCV').dataset.profileSection = 'cv';
  const certificates = document.createElement('section');
  certificates.id = 'profile-certificates';
  certificates.dataset.profileSection = 'certificates';
  certificates.className = 'account-panel profile-section';
  certificates.innerHTML = '<h2>شهاداتي</h2><p role="status"></p><div class="record-list"></div>';
  stack.append(certificates);
  const issuedCertificates = document.createElement('section');
  issuedCertificates.className = 'cv-issued-certificates';
  issuedCertificates.innerHTML = '<h4>شهادات سعي</h4><p role="status"></p><div class="record-list"></div>';
  document.getElementById('cvEducationList').before(issuedCertificates);

  async function loadCertificates() {
    const status = certificates.querySelector('[role="status"]');
    const list = certificates.querySelector('.record-list');
    if (certificates.dataset.loading === 'true') return;
    certificates.dataset.loading = 'true';
    status.textContent = 'جارٍ تحميل الشهادات…';
    try {
      const checkout = new URL('../../../checkout/', location.href);
      const response = await fetch(new URL('certificates', checkout), {
        cache: 'no-store', redirect: 'error'
      });
      if (!response.ok) throw new Error('Certificate list unavailable');
      const rows = await response.json();
      list.replaceChildren();
      const issuedTitles = new Map();
      const seen = new Set();
      for (const row of rows) {
        if (seen.has(row.courseId)) continue;
        seen.add(row.courseId);
        issuedTitles.set(row.courseId, row.title);
        const certificate = new URL('course/' + encodeURIComponent(row.courseId) + '/certificate', checkout).href;
        list.append(window.SaeiRecordCard.build({
          kind: 'certificate', title: row.title || 'دورة تعليمية', label: 'شهادة إتمام', date: row.completedAt,
          status: 'صادرة من سعي', actions: [window.SaeiRecordCard.action('عرض الشهادة ←', certificate, true)]
        }).card);
      }
      window.OfoqFrontend.issuedCertificateTitles = Array.from(issuedTitles.values()).filter(Boolean);
      status.textContent = rows.length ? '' : 'لا توجد شهادات بعد. ستظهر شهادتك هنا بعد إكمال دورة.';
    } catch {
      status.textContent = 'تعذّر تحميل الشهادات. أعد فتح التبويب للمحاولة مجددًا.';
    } finally {
      issuedCertificates.querySelector('[role="status"]').textContent = status.textContent;
      issuedCertificates.querySelector('.record-list').replaceChildren(
        ...Array.from(list.children, card => card.cloneNode(true))
      );
      delete certificates.dataset.loading;
    }
  }

  const definitions = [
    ['personal','معلوماتي ومهاراتي'],
    ['posts','مشاريعي'],
    ['applications','طلباتي'],
    ['courses','تعلّمي'],
    ['cv','ملفاتي']
  ];
  const sections = {
    personal:['personal'], posts:['posts'], applications:['jobs','internships','applications','events'],
    courses:['courses','certificates'], cv:['cv','portfolio']
  };
  const nav = document.createElement('div');
  nav.className = 'profile-section-nav';
  nav.setAttribute('role', 'tablist');
  nav.setAttribute('aria-label', 'أقسام حسابي');
  nav.setAttribute('aria-orientation', 'horizontal');
  const buttons = [];
  for (const [id, label] of definitions) {
    const panel = stack.querySelector(`[data-profile-section="${id}"]`);
    if (!panel) continue;
    panel.classList.add('profile-section');
    panel.setAttribute('role', 'tabpanel');
    panel.setAttribute('tabindex', '0');
    const button = document.createElement('button');
    button.type = 'button';
    button.id = 'profile-tab-' + id;
    button.dataset.profileTab = id;
    button.setAttribute('role', 'tab');
    button.setAttribute('aria-controls', panel.id);
    panel.setAttribute('aria-labelledby', button.id);
    const name = document.createElement('span');
    name.textContent = label;
    button.append(name);
    button.addEventListener('click', () => select(id));
    buttons.push(button);
    nav.append(button);
  }
  identity.after(nav);
  const paths = {
    personal: 'M4 21v-2a8 8 0 0 1 16 0v2M12 11a4 4 0 1 0 0-8 4 4 0 0 0 0 8',
    purchases: 'M3 5h18v14H3zM3 10h18M7 15h4',
    courses: 'M3 4h7l2 2 2-2h7v16h-7l-2 2-2-2H3zM12 6v16',
    jobs: 'M8 7V3h8v4M3 7h18v14H3zM3 12h18',
    internships: 'M3 9l9-5 9 5-9 5zM6 11v7l6 3 6-3v-7',
    applications: 'M4 5h6l2 3h8v13H4z',
    events: 'M4 5h16v16H4zM8 3v4m8-4v4M4 11h16',
    posts: 'M5 3h10l4 4v14H5zM9 12h6m-6 4h6',
    cv: 'M5 3h10l4 4v14H5zM9 12h6m-6 4h6'
  };
  for (const button of buttons) {
    const icon = document.createElement('span');
    icon.className = 'profile-nav-icon';
    icon.setAttribute('aria-hidden', 'true');
    icon.innerHTML =
      '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.5" stroke-linecap="round" stroke-linejoin="round"><path d="' +
      (paths[button.dataset.profileTab] || paths.posts) +
      '"/></svg>';
    button.prepend(icon);
  }
  const hero = main.querySelector('.account-heading');
  const breadcrumb = hero.querySelector('h1');
  breadcrumb.textContent = 'حسابي / الملف الشخصي';
  hero.replaceChildren(breadcrumb);
  const identityText = document.createElement('div');
  identityText.className = 'identity-text';
  identity.querySelector('#profileAvatar').after(identityText);
  identity.classList.add('profile-centered');
  const avatar = document.getElementById('profileAvatar');
  const camera = document.getElementById('chooseAvatar');
  const avatarFrame = document.createElement('div');
  avatarFrame.className = 'profile-avatar-frame';
  avatar.before(avatarFrame);
  avatarFrame.append(avatar, camera);
  camera.setAttribute('aria-label', 'تغيير صورة الحساب');
  camera.title = 'تغيير صورة الحساب';
  camera.innerHTML = '<svg width="19" height="19" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linejoin="round" aria-hidden="true"><path d="M4 7h4l2-3h4l2 3h4a2 2 0 0 1 2 2v9a2 2 0 0 1-2 2H4a2 2 0 0 1-2-2V9a2 2 0 0 1 2-2Z"/><circle cx="12" cy="13" r="3.5"/></svg>';
  identityText.append(...['profileName', 'profileRole', 'profileLocation'].map(id => document.getElementById(id)));
  identity.append(edit);
  const overview = document.createElement('div');
  overview.className = 'profile-overview';
  for (const [label, count] of [
    ['الدورات', (window.OfoqFrontend.learning?.enrolled || []).length],
    ['طلبات تقديم', window.OfoqFrontend.applications.length],
    ['فعاليات مسجّلة', window.OfoqFrontend.registrations.length]
  ]) {
    const item = document.createElement('div'),
      value = document.createElement('strong'),
      text = document.createElement('span');
    value.textContent = String(count);
    text.textContent = label;
    item.append(value, text);
    overview.append(item);
  }
  personal.append(overview);
  if (documents) {
    const documentSection = document.createElement('section');
    documentSection.className = 'account-panel profile-fields profile-documents-section';
    documentSection.dataset.profileSection = 'portfolio';
    documentSection.id = 'profile-documents';
    const documentTitle = document.createElement('h3');
    documentTitle.textContent = 'السيرة الذاتية ومعرض الأعمال';
    documentSection.append(documentTitle, documents);
    stack.append(documentSection);
  }
  main.append(main.querySelector('.preview-note'));
  const preview = document.getElementById('activityPreview');
  function select(id, update = true) {
    id = Object.keys(sections).find(key => sections[key].includes(id)) || id;
    if (!buttons.some((button) => button.dataset.profileTab === id)) id = 'personal';
    if (id === 'purchases') location.href = '../Dashboard/dashboard.html#profile-purchases';
    if (id === 'courses' || id === 'cv') loadCertificates();
    if (id === 'posts') loadOwnedProjects();
    preview.hidden = true;
    for (const panel of stack.querySelectorAll('[data-profile-section]'))
      panel.hidden = !sections[id].includes(panel.dataset.profileSection);
    for (const button of buttons) {
      const active = button.dataset.profileTab === id;
      button.setAttribute('aria-selected', String(active));
      button.tabIndex = active ? 0 : -1;
    }
    if (update) history.replaceState(null, '', '#' + id);
  }
  function fromHash() {
    const hash = decodeURIComponent(location.hash.slice(1)) || new URLSearchParams(location.search).get('section');
    select(
      {
        profileCV: 'cv',
        portfolioTitle: 'portfolio',
        profilePortfolio: 'portfolio',
        profileActivity: 'courses',
        mainContent: 'personal'
      }[hash] ||
        hash ||
        'personal',
      false
    );
  }
  nav.addEventListener('keydown', (event) => {
    const index = buttons.indexOf(event.target);
    if (index < 0) return;
    let next;
    if (['ArrowDown', 'ArrowLeft'].includes(event.key)) next = (index + 1) % buttons.length;
    else if (['ArrowUp', 'ArrowRight'].includes(event.key))
      next = (index - 1 + buttons.length) % buttons.length;
    else if (event.key === 'Home') next = 0;
    else if (event.key === 'End') next = buttons.length - 1;
    else return;
    event.preventDefault();
    buttons[next].focus();
    select(buttons[next].dataset.profileTab);
  });
  edit.addEventListener('click', () => select('personal'), true);
  addEventListener('hashchange', fromHash);
  addEventListener('ofoq:profile-activity', () => {
    for (const button of buttons) {
      const count = button.querySelector('.profile-nav-count'),
        panel = document.getElementById(button.getAttribute('aria-controls'));
      if (count) count.textContent = panel.dataset.count || '0';
    }
  });
  let projectRequest = 0;
  async function loadOwnedProjects() {
    const panel = document.getElementById('profile-posts');
    if (!panel) return;
    const seq = ++projectRequest;
    const title = panel.querySelector('h2');
    const publish = document.createElement('a');
    publish.className = 'btn btn-orange';
    publish.textContent = '+ نشر مشروع';
    publish.href = '../../Freelance/freelance.html?publish=1';
    const message = document.createElement('p');
    message.setAttribute('role','status');
    message.textContent = 'جارٍ التحميل…';
    const header = document.createElement('div');
    header.className = 'owned-projects-header';
    header.append(title, publish);
    panel.replaceChildren(header, message);
    try {
      const catalog = window.SaeiCatalog || window.parent.SaeiCatalog;
      const data = await catalog.read(new URL('../../../',location.href),'projects');
      if (seq !== projectRequest) return;
      const rows = data.filter(row=>row.isOwner);
      message.textContent = rows.length ? '' : 'لا توجد مشاريع منشورة بعد.';
      for(const project of rows) {
        const card = document.createElement('article');
        card.className = 'owned-project';
        const name = document.createElement('h3');
        name.dataset.userContent = '';
        name.textContent = project.title;
        card.append(name);
        const actions = document.createElement('div');
        actions.className = 'owned-project-actions';
        for (const [label, path, emphasis] of [
          ['تعديل', 'freelance.html?edit=', 'secondary'],
          ['إدارة الطلبات', 'Owner/owner.html?id=', 'primary']
        ]) {
          const link = document.createElement('a');
          link.textContent = label;
          link.href = '../../Freelance/'+path+encodeURIComponent(project.id);
          link.className = 'owned-project-action ' + emphasis;
          actions.append(link);
        }
        const archive = document.createElement('button');
        archive.type = 'button';
        archive.textContent = 'حذف نهائي';
        archive.onclick = async () => {
          archive.disabled = true;
          try {
            if (!await window.OfoqFrontend.removeContent('projects',project.id,document.documentElement.lang==='en')) {archive.disabled=false;return}
            window.OfoqFrontend.ideas = window.OfoqFrontend.ideas.filter(item=>String(item.id)!==String(project.id));
            await loadOwnedProjects();
            panel.querySelector('[role=status]').textContent = 'تم حذف المحتوى وتوابعه مع حفظ الحسابات والسجلات المالية.';
          } catch(error){message.textContent=error.message;archive.disabled=false}
        };
        const menu = document.createElement('details');
        menu.className = 'owned-project-menu';
        const trigger = document.createElement('summary');
        trigger.title = 'المزيد من الإجراءات';
        trigger.setAttribute('aria-label', trigger.title);
        const dots = document.createElement('span');
        dots.setAttribute('aria-hidden', 'true');
        dots.textContent = '⋮';
        trigger.append(dots);
        menu.append(trigger, archive);
        menu.addEventListener('keydown', event => {
          if (event.key === 'Escape' && menu.open) {
            menu.open = false;
            trigger.focus();
          }
        });
        actions.append(menu);
        card.append(actions);
        panel.append(card);
      }
    } catch {
      message.textContent = 'تعذّر تحميل المشاريع.';
      const retry = document.createElement('button');
      retry.textContent = 'إعادة المحاولة';
      retry.onclick = loadOwnedProjects;
      panel.append(retry);
    }
  }
  fromHash();
})();
