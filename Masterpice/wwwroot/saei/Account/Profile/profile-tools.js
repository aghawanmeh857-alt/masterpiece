(() => {
  const app = window.OfoqFrontend;
  if (new URLSearchParams(location.search).has('user')) return;
  const node = (tag, text, cls) => {
    const el = document.createElement(tag);
    if (text !== undefined) el.textContent = text;
    if (cls) el.className = cls;
    return el;
  };
  const main = document.getElementById('mainContent');
  const stack = main.querySelector('.account-stack');
  const cv = node('section', undefined, 'account-panel');
  cv.id = 'profileCV';
  cv.innerHTML = `<header class="cv-page-heading"><span class="cv-eyebrow">ملفك المهني</span><h2>سيرتك الذاتية، مرتّبة وجاهزة.</h2><p>ارفع سيرتك الجاهزة أو حدّث خبراتك وأرفق شهاداتك في مكان واحد.</p></header>
  <form id="cvForm"><div class="cv-section-grid">
  <section class="cv-editor-card" aria-labelledby="cvExperienceTitle"><div class="cv-card-heading"><span class="cv-card-icon" aria-hidden="true">01</span><div><h3 id="cvExperienceTitle">الخبرات والمهارات</h3><p>خلّي خبرتك تحكي عنك.</p></div></div><label for="cvExperience">الخبرات العملية</label><textarea class="form-control" id="cvExperience" rows="5" maxlength="4000" placeholder="المسمى الوظيفي، الجهة، الفترة وأبرز إنجازاتك"></textarea></section>
  <section class="cv-editor-card" aria-labelledby="cvEducationTitle"><div class="cv-card-heading"><span class="cv-card-icon" aria-hidden="true">02</span><div><h3 id="cvEducationTitle">التعليم والشهادات</h3><p>أضف ما يثبت مهاراتك وإنجازاتك.</p></div></div><label class="cv-dropzone" for="cvEducation"><span class="cv-upload-symbol" aria-hidden="true">↑</span><strong>اختر صور أو ملفات الشهادات</strong><span>PDF · JPG · PNG · WebP</span><input id="cvEducation" type="file" data-managed-upload accept=".pdf,.jpg,.jpeg,.png,.webp,application/pdf,image/jpeg,image/png,image/webp" multiple aria-describedby="cvEducationHelp cvEducationStatus"></label><p id="cvEducationHelp" class="cv-field-help">حتى 5 مرفقات · 10 ميغابايت للملف. الاختيار الجديد يستبدل المرفقات الحالية.</p><p id="cvEducationStatus" class="cv-feedback" role="status"></p><div id="cvEducationList" class="cv-education-list"></div></section>
  </div><div class="cv-save-row"><p id="cvStatus" class="cv-feedback" role="status"></p><button class="btn btn-orange" type="submit">حفظ بيانات السيرة</button></div></form>
  <div class="profile-tools-actions"><button id="viewCV" class="text-button" type="button">عرض السيرة</button><button id="downloadCV" class="text-button" type="button">تحميل السيرة ↓</button></div><article id="cvPreview" hidden></article>`;
  stack.append(cv);
  const upload = node('div', undefined, 'cv-file-upload');
  upload.innerHTML =
    '<div class="cv-card-heading"><span class="cv-file-badge" aria-hidden="true">PDF</span><div><h3>ملف السيرة الذاتية</h3><p>نسختك الجاهزة للتقديم والمشاركة.</p></div><span class="cv-format-badge">حتى 10 MB</span></div><label class="cv-dropzone cv-resume-dropzone" for="cvFile"><span class="cv-upload-symbol" aria-hidden="true">↑</span><strong>اختر ملف سيرتك الذاتية</strong><span>ملف PDF من جهازك</span><input id="cvFile" type="file" data-managed-upload accept=".pdf,application/pdf" aria-describedby="cvFileName cvFileStatus"></label><p id="cvFileName" class="cv-current-file"></p><p id="cvFileStatus" class="cv-feedback" role="status"></p><small class="cv-field-help">المرفقات محفوظة في حسابك.</small>';
  cv.querySelector('#cvForm').before(upload);
  upload.append(cv.querySelector('.profile-tools-actions'));
  upload.after(cv.querySelector('#cvPreview'));
  const get = (id) => document.getElementById(id);
  const localText = (ar, en) => document.documentElement.lang === 'en' ? en : ar;
  const details = (app.cv ||= { experience: '', education: '', languages: '' });
  for (const [key, id] of [['experience', 'cvExperience']]) get(id).value = details[key];
  async function saveDocuments(type, files) {
    const form = new FormData();
    for (const file of files) form.append('uploads', file);
    return app.memberProfileRequest('files/' + type, form);
  }
  let educationRequest = 0;
  function renderEducation() {
    get('cvEducationList').replaceChildren();
    for (const file of app.cvEducationFiles || []) {
      const row = node('article', undefined, 'cv-education-file');
      if (file.kind === 'image') {
        const image = node('img');
        image.src = file.url;
        image.alt = file.name;
        row.append(image);
      } else row.append(node('span', 'PDF', 'cv-education-icon'));
      const copy = node('div');
      copy.append(
        node('strong', file.name),
        node('small', (file.size / 1024 / 1024).toFixed(2) + ' ميغابايت')
      );
      const actions = node('div', undefined, 'cv-education-actions');
      const view = node('a', 'عرض');
      view.href = file.url;
      view.target = '_blank';
      view.rel = 'noopener';
      view.setAttribute('aria-label', localText('عرض ', 'View ') + file.name);
      const download = node('a', 'تحميل');
      download.href = file.url;
      download.download = file.name;
      download.setAttribute('aria-label', localText('تحميل ', 'Download ') + file.name);
      actions.append(view, download);
      row.append(copy, actions);
      get('cvEducationList').append(row);
    }
  }
  get('cvEducation').addEventListener('change', async () => {
    const request = ++educationRequest,
      files = [...get('cvEducation').files];
    if (!files.length) return;
    get('cvEducationStatus').textContent = 'جاري تجهيز المرفقات…';
    try {
      if (files.length > 5) throw new Error('يمكن إرفاق 5 ملفات كحد أقصى.');
      await Promise.all(files.map(file => window.OfoqPublishing.validateEducationFile(file)));
      if (request !== educationRequest) return;
      app.cvEducationFiles = await saveDocuments('education', files);
      renderEducation();
      get('cvEducationStatus').textContent = 'تم حفظ المرفقات في حسابك.';
    } catch (error) {
      if (request !== educationRequest) return;
      get('cvEducationStatus').textContent = error.message;
      get('cvEducation').value = '';
    }
  });
  renderEducation();
  let fileRequest = 0;
  get('cvFileName').textContent = app.cvFile
    ? localText('الملف الحالي: ', 'Current file: ') + app.cvFile.name
    : 'لم ترفع ملفًا بعد.';
  get('cvFile').addEventListener('change', async () => {
    const request = ++fileRequest,
      file = get('cvFile').files[0];
    if (!file) return;
    get('cvFileStatus').textContent = 'جاري تجهيز الملف…';
    try {
      await window.OfoqPublishing.validatePDFFile(file);
      if (request !== fileRequest) return;
      [app.cvFile] = await saveDocuments('resume', [file]);
      app.log?.('document', 'تحديث ملف السيرة الذاتية', file.name);
      get('cvFileName').textContent = localText('الملف الحالي: ', 'Current file: ') + app.cvFile.name;
      get('cvFileStatus').textContent = 'سيرتك جاهزة للعرض والتحميل.';
      window.dispatchEvent(new Event('saei:profile-documents'));
      get('cvPreview').replaceChildren();
      get('cvPreview').hidden = true;
    } catch (error) {
      if (request !== fileRequest) return;
      get('cvFileStatus').textContent = error.message;
      get('cvFile').value = '';
    }
  });
  function sheet() {
    const section = node('section');
    section.append(
      node('h1', app.profile.name),
      node('p', app.profile.role),
      node('p', app.profile.location + ' · ' + app.profile.email)
    );
    for (const [heading, text] of [
      ['نبذة مهنية', app.profile.bio],
      ['المهارات', app.profile.skills],
      ['الخبرات العملية', details.experience],
      ['التعليم والشهادات', (app.cvEducationFiles || []).map((file) => file.name).join('\n')],
      ['شهادات سعي', (app.issuedCertificateTitles || []).join('\n')]
    ]) {
      if (!text) continue;
      section.append(node('h2', heading), node('p', text));
    }
    return section;
  }
  get('cvForm').addEventListener('submit', async (event) => {
    event.preventDefault();
    const experience = get('cvExperience').value.trim();
    try {
      await app.memberProfileRequest('experience', { experience });
      details.experience = experience;
      get('cvStatus').textContent = 'تم حفظ بيانات سيرتك.';
    } catch (error) { get('cvStatus').textContent = error.message; return; }
    get('cvPreview').replaceChildren(sheet());
  });
  get('viewCV').onclick = () => {
    const preview = get('cvPreview');
    if (!preview.hidden) {
      preview.hidden = true;
      return;
    }
    if (app.cvFile) {
      const frame = node('iframe');
      frame.src = app.cvFile.url;
      frame.title = 'معاينة ملف السيرة الذاتية';
      frame.className = 'cv-file-preview';
      preview.replaceChildren(frame);
    } else preview.replaceChildren(sheet());
    preview.hidden = false;
  };
  get('downloadCV').onclick = () => {
    if (app.cvFile) {
      const link = node('a');
      link.href = app.cvFile.url;
      link.download = app.cvFile.name;
      document.body.append(link);
      link.click();
      link.remove();
      return;
    }
    const content =
      '<!doctype html><html lang="ar" dir="rtl"><meta charset="utf-8"><title>السيرة الذاتية</title><style>body{font:16px Arial;max-width:850px;margin:40px auto;padding:24px;color:#14263d;line-height:1.9}p{white-space:pre-wrap}h1,h2{color:#b64012}</style>' +
      sheet().outerHTML +
      '</html>';
    const url = URL.createObjectURL(new Blob([content], { type: 'text/html;charset=utf-8' }));
    const a = node('a');
    a.href = url;
    a.download = 'SAEI-CV.html';
    a.click();
    setTimeout(() => URL.revokeObjectURL(url), 1000);
  };
  get('portfolioTitle').closest('section').remove();
})();
