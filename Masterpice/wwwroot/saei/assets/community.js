// Published projects and their discussions.
(() => {
  const get = (id) => document.getElementById(id);
  if (!get('postForm')) return;
  const app = window.OfoqFrontend;
  const form = get('postForm');
  const submit = form.querySelector('[type="submit"]');
  const postStatus = get('postStatus');
  let editingId = null;
  window.OfoqPublishing.mount(form);
  const weeks = document.createElement('label');
  weeks.textContent = 'مدة تنفيذ المشروع بالأسابيع';
  weeks.innerHTML +=
    '<input name="weeks" type="number" min="1" max="104" value="3" required class="form-control">';
  form.insertBefore(weeks, form.querySelector('.publisher-fields'));
  form.addEventListener('reset', () => {
    editingId = null;
  });
  // A new project must not be saved over one whose editing was closed without saving.
  get('openPost').addEventListener('click', () => {
    if (!editingId) return;
    form.reset();
    get('postName').value = app.profile.name;
  });
  const text = (card, selector, value) => {
    card.querySelector(selector).textContent = value;
  };
  function render() {
    get('ideaFeed').replaceChildren();
    get('community').hidden = true;
    const editId = new URLSearchParams(location.search).get('edit');
    for (const idea of app.ideas) {
      if (String(idea.id) !== editId) continue;
      const card = get('ideaCardTemplate').content.firstElementChild.cloneNode(true);
      card.id = 'idea-' + idea.id;
      text(card, '.idea-avatar', idea.name[0]);
      text(card, '.idea-author', idea.name);
      text(card, '.idea-category', idea.category);
      text(card, '.idea-title', idea.title);
      text(card, '.idea-description', idea.description);
      window.OfoqPublishing.appendCover(card.querySelector('.idea-title'), idea);
      text(card, '.idea-budget', idea.budget ? '$' + idea.budget : 'الميزانية بالاتفاق');
      for (const skill of idea.skills
        .split(/[,،]/)
        .map((value) => value.trim())
        .filter(Boolean)) {
        const tag = document.createElement('span');
        tag.textContent = skill;
        card.querySelector('.idea-skills').append(tag);
      }
      window.OfoqComments.mount({
        kind: 'projects', id: idea.id, form: card.querySelector('form'),
        list: card.querySelector('.idea-comments'), status: card.querySelector('.comment-status'),
        name: card.querySelector('.comment-name'), message: card.querySelector('.comment-message'),
        count: card.querySelector('.comment-count'), disclosure: card.querySelector('details')
      });
      if (idea.ownerUserId !== app.profile.userKey || !app.user.signedIn) {
        get('ideaFeed').append(card);
        continue;
      }
      const edit = document.createElement('button');
      edit.type = 'button';
      edit.className = 'text-button';
      edit.textContent = 'تعديل مشروعي';
      edit.addEventListener('click', () => {
        form.reset();
        editingId = idea.id;
        for (const [id, key] of [
          ['postName', 'name'],
          ['postTitle', 'title'],
          ['postDescription', 'description'],
          ['postCategory', 'category'],
          ['postBudget', 'budget'],
          ['postSkills', 'skills']
        ])
          get(id).value = idea[key] || '';
        form.elements.weeks.value = idea.weeks || 3;
        window.OfoqPublishing.fill(form, idea);
        bootstrap.Modal.getOrCreateInstance(get('postModal')).show();
      });
      card.append(edit);
      const applicants = document.createElement('a');
      applicants.className = 'text-button';
      applicants.textContent = 'المتقدمون وإدارة الطلبات ←';
      applicants.href = new URL(
        'Owner/owner.html?id=' + encodeURIComponent(idea.id),
        location.href
      ).href;
      card.append(applicants);
      edit.dataset.editOwned = String(idea.id);
      const remove = document.createElement('button');
      remove.type = 'button';
      remove.className = 'text-button';
      remove.textContent = 'حذف منشوري';
      remove.addEventListener('click', async () => {
        remove.disabled = true;
        try {
          if (!await app.removeContent('projects',idea.id,document.documentElement.lang==='en')) {remove.disabled=false;return}
          app.ideas = app.ideas.filter((row) => row.id !== idea.id);
          app.catalogData.projects = app.catalogData.projects.filter((row) => row.id !== idea.id);
          dispatchEvent(new Event('ofoq:projects-changed'));
          render();
        } catch (error) {
          text(card, '.comment-status', error.message);
          remove.disabled = false;
        }
      });
      card.append(remove);
      get('ideaFeed').append(card);
    }
  }
  form.addEventListener('input', (event) => event.target.setCustomValidity(''));
  form.addEventListener('submit', async (event) => {
    event.preventDefault();
    if (submit.disabled) return;
    for (const [id, min] of [
      ['postTitle', 5],
      ['postDescription', 20]
    ]) {
      get(id).value = get(id).value.trim();
      get(id).setCustomValidity(
        get(id).value.length >= min ? '' : 'أدخل ' + min + ' أحرف على الأقل.'
      );
    }
    if (!form.reportValidity()) return;
    const old = app.ideas.find((row) => row.id === editingId && row.ownerUserId === app.profile.userKey);
    submit.disabled = true;
    postStatus.textContent = '';
    let idea;
    try {
      const attachment = await window.OfoqPublishing.read(form, { persisted: true });
      const saved = await app.saveCatalog('SaveProject', {
        id: old ? Number(old.id) : null,
        title: get('postTitle').value, description: get('postDescription').value,
        category: get('postCategory').value, budget: Number(get('postBudget').value),
        skills: get('postSkills').value, weeks: Number(form.elements.weeks.value),
        publisherDetails: attachment.details.join('\n')
      }, window.OfoqPublishing.fileChanges(form));
      const project = app.catalogRow('projects', saved);
      idea = {
        ...project, name: project.publisherName, category: project.rawCategory,
        skills: project.skills.join('، '), ownerUserId: app.profile.userKey, comments: old?.comments || []
      };
      app.storeProject(project);
      if (old) Object.assign(old, idea);
      else app.ideas.unshift(idea);
      dispatchEvent(new Event('ofoq:projects-changed'));
    } catch (error) {
      postStatus.textContent = error.message || 'تعذّر نشر المشروع. حاول مرة ثانية.';
      return;
    } finally {
      submit.disabled = false;
    }
    app.log?.('project', (old ? 'تعديل مشروع: ' : 'نشر مشروع: ') + idea.title);
    render();
    form.reset();
    const modal = bootstrap.Modal.getInstance(get('postModal'));
    get('postModal').addEventListener('hidden.bs.modal', () => get('idea-' + idea.id)?.focus(), {
      once: true
    });
    modal.hide();
  });
  get('postModal').addEventListener('show.bs.modal', () => {
    if (!get('postName').value) get('postName').value = app.profile.name;
  });
  render();
  const params = new URLSearchParams(location.search);
  if (app.user.signedIn) {
    if (params.has('publish')) get('openPost').click();
    if (params.has('edit')) get('ideaFeed').querySelector('[data-edit-owned]')?.click();
  }
})();
