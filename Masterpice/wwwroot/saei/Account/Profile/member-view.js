// Another member's profile, opened from a project. It shows only what the member shares publicly.
window.SaeiMemberView = async (id) => {
  const app = window.OfoqFrontend;
  const get = (name) => document.getElementById(name);
  const grid = document.querySelector('.account-grid');
  const heading = document.querySelector('.account-heading');
  const title = heading.querySelector('h1');
  const lead = heading.querySelector('p:last-child');
  const element = (tag, text, css) => {
    const node = document.createElement(tag);
    if (text != null) node.textContent = text;
    if (css) node.className = css;
    return node;
  };
  grid.hidden = true;
  document.querySelector('.preview-note').hidden = true;
  if (!app.user.signedIn) return void app.requireLogin();
  title.textContent = 'جارٍ تحميل الحساب…';
  let member;
  try {
    const response = await fetch(new URL('profile?user=' + encodeURIComponent(id), window.SaeiPublisher.social), {
      cache: 'no-store', redirect: 'error'
    });
    if (response.ok) member = await response.json();
  } catch {}
  if (!member) {
    title.textContent = 'الحساب غير موجود';
    lead.textContent = 'قد يكون الحساب محذوفًا أو غير متاح للعرض.';
    return;
  }
  if (member.mine) return void location.replace('profile.html');

  document.title = member.name + ' — سعي';
  heading.querySelector('.eyebrow').textContent = 'سعي / الناشر';
  title.textContent = 'حساب الناشر';
  lead.textContent = 'تعرّف على الناشر وتواصل معه.';
  const user = (name, value) => {
    get(name).textContent = value || '';
    get(name).hidden = !value;
    get(name).dataset.userContent = '';
  };
  user('profileName', member.name);
  user('profileRole', member.role);
  user('profileLocation', '@' + member.username);
  get('profileLocation').dir = 'ltr';
  document.querySelector('.availability').textContent = member.availability;
  const image = element('img');
  image.src = window.OfoqPublishers.forRecord('project', { persisted: true, publisherName: member.name, ownerAvatar: member.avatar }).avatar;
  image.alt = '';
  image.width = image.height = 96;
  get('profileAvatar').replaceChildren(image);
  get('profileAvatar').classList.add('member-avatar');

  const stats = document.querySelector('.profile-stats');
  stats.replaceChildren();
  const stat = (label, value) => {
    const box = element('div');
    const number = element('strong', value);
    box.append(number, element('small', label));
    stats.append(box);
    return number;
  };
  stat('المشاريع', member.projects.length);
  const followers = stat('المتابعون', member.followers);
  stats.hidden = false;

  const actions = element('div', null, 'profile-publisher-actions');
  const message = element('a', 'مراسلة ↗', 'btn btn-orange');
  message.href = window.OfoqPublishers.url('Messages', member.id);
  actions.append(window.SaeiPublisher.followButton(member.id, member.name, member.following), message);
  get('editProfile').after(actions);
  addEventListener('saei:follow-changed', (event) => {
    if (event.detail.id === member.id) followers.textContent = member.followers += event.detail.following ? 1 : -1;
  });

  get('aboutTitle').textContent = 'نبذة';
  if (member.bio) user('profileBio', member.bio);
  else {
    get('profileBio').hidden = true;
    get('profileBio').after(element('p', 'لم تُضف نبذة بعد.', 'about-text'));
  }
  get('profileSkills').replaceChildren(...member.skills.split(/[,،]/).map((skill) => skill.trim()).filter(Boolean).map((skill) => {
    const tag = element('span', skill);
    tag.dir = 'auto';
    tag.dataset.userContent = '';
    return tag;
  }));
  const links = get('profilePublicDocuments');
  links.replaceChildren();
  if (/^https?:\/\//i.test(member.portfolioUrl)) {
    const link = element('a', 'عرض الأعمال ↗', 'details-link');
    link.href = member.portfolioUrl;
    link.target = '_blank';
    link.rel = 'noopener noreferrer';
    links.append(link);
  }

  const panel = element('section', null, 'account-panel member-projects');
  panel.append(element('h2', 'المشاريع المنشورة'));
  if (!member.projects.length) panel.append(element('p', 'لا توجد مشاريع منشورة حاليًا.', 'demo-note'));
  for (const project of member.projects) {
    const link = element('a');
    link.href = '../../Freelance/Project/project.html?id=' + project.id;
    const name = element('bdi', project.title);
    name.dataset.userContent = '';
    link.append(name, element('span', 'عرض التفاصيل ←'));
    panel.append(link);
  }
  document.querySelector('.account-stack').append(panel);
  grid.hidden = false;
};
