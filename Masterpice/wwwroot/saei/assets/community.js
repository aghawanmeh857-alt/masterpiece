// Projects are stored in the catalog. Comments belong to the current visit.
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
  const text = (card, selector, value) => {
    card.querySelector(selector).textContent = value;
  };
  function render() {
    get('ideaFeed').replaceChildren();
    get('community').hidden = app.ideas.length === 0;
    for (const idea of app.ideas) {
      const card = get('ideaCardTemplate').content.firstElementChild.cloneNode(true);
      card.id = 'idea-' + idea.id;
      text(card, '.idea-avatar', idea.name[0]);
      text(card, '.idea-author', idea.name);
      text(card, '.idea-category', idea.category);
      text(card, '.idea-title', idea.title);
      text(card, '.idea-description', idea.description);
      text(card, '.idea-budget', idea.budget ? '$' + idea.budget : 'الميزانية بالاتفاق');
      for (const skill of idea.skills
        .split(/[,،]/)
        .map((value) => value.trim())
        .filter(Boolean)) {
        const tag = document.createElement('span');
        tag.textContent = skill;
        card.querySelector('.idea-skills').append(tag);
      }
      const comments = card.querySelector('.idea-comments');
      const showComments = () => {
        comments.replaceChildren();
        text(card, '.comment-count', idea.comments.length + ' تعليقات');
        for (const comment of idea.comments) {
          const row = document.createElement('p'),
            name = document.createElement('strong');
          name.textContent = comment.name + ': ';
          row.append(name, document.createTextNode(comment.text));
          comments.append(row);
        }
      };
      showComments();
      const commentForm = card.querySelector('form');
      commentForm.querySelector('.comment-name').value = app.profile.name;
      commentForm.addEventListener('submit', (event) => {
        event.preventDefault();
        const name = commentForm.querySelector('.comment-name'),
          message = commentForm.querySelector('.comment-message');
        name.value = name.value.trim();
        message.value = message.value.trim();
        name.setCustomValidity(name.value.length >= 2 ? '' : 'اكتب اسمًا من حرفين على الأقل.');
        message.setCustomValidity(message.value ? '' : 'اكتب تعليقًا.');
        if (!commentForm.reportValidity()) return;
        idea.comments.push({ name: name.value, text: message.value });
        app.log?.('comment', 'إضافة ملاحظة على مشروع: ' + idea.title);
        message.value = '';
        showComments();
        text(card, '.comment-status', 'أُضيف تعليقك.');
      });
      commentForm.addEventListener('input', (event) => event.target.setCustomValidity(''));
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
      const remove = document.createElement('button');
      remove.type = 'button';
      remove.className = 'text-button';
      remove.textContent = 'حذف منشوري';
      remove.addEventListener('click', async () => {
        if (!confirm('هل تريد حذف مشروع «' + idea.title + '»؟')) return;
        remove.disabled = true;
        try {
          await app.saveCatalog('ArchiveProject', { id: Number(idea.id) });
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
      const attachment = await window.OfoqPublishing.read(form);
      const saved = await app.saveCatalog('SaveProject', {
        id: old ? Number(old.id) : null,
        title: get('postTitle').value, description: get('postDescription').value,
        category: get('postCategory').value, budget: Number(get('postBudget').value),
        skills: get('postSkills').value, weeks: Number(form.elements.weeks.value)
      });
      const project = { ...app.catalogRow('projects', saved), ...attachment };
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
})();
