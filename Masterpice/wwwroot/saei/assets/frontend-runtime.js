// A tab-local application session. Nothing is written to browser storage.
(() => {
  // Shared by page scripts that run before the translated document language is applied.
  try {
    window.SaeiDateLocale = localStorage.getItem('saei.interfaceLanguage') === 'en' ? 'en-GB' : 'ar-JO-u-nu-latn';
  } catch { window.SaeiDateLocale = 'ar-JO-u-nu-latn'; }
  // Why the server refused a request that came back without a message of its own.
  // How close an applicant is to what was asked for: the number, its name and a colour from red to green.
  window.SaeiMatch = score => {
    const [level, name] = score >= 80 ? [5, 'مطابقة ممتازة'] : score >= 60 ? [4, 'مطابقة جيدة']
      : score >= 40 ? [3, 'مطابقة متوسطة'] : score >= 20 ? [2, 'مطابقة ضعيفة'] : [1, 'مطابقة ضعيفة جدًا'];
    const badge = document.createElement('span');
    badge.className = 'saei-match is-' + level;
    const value = document.createElement('b');
    value.dir = 'ltr';
    value.textContent = score + '%';
    const bar = document.createElement('i');
    bar.setAttribute('aria-hidden', 'true');
    bar.style.setProperty('--score', score + '%');
    const label = document.createElement('span');
    label.textContent = name;
    badge.append(value, bar, label);
    return badge;
  };
  window.SaeiRefusal = (status) => ({
    400: 'تغيّر الحساب المسجّل بهالمتصفح. حدّث الصفحة وحاول مرة ثانية.',
    404: 'هذا العنصر انحذف أو مش تابع لحسابك الحالي. حدّث الصفحة.'
  })[status];
  // Keeps a "join" link closed until the interview starts, then opens it without a reload.
  window.SaeiInterviewGate = (link, startsAt) => {
    const start = new Date(startsAt).getTime();
    const href = link.getAttribute('href');
    const label = link.textContent;
    const check = () => {
      const left = start - Date.now();
      if (left > 0) {
        setTimeout(check, Math.min(left + 50, 30000));
        return;
      }
      link.setAttribute('href', href);
      link.textContent = label;
      link.removeAttribute('aria-disabled');
      link.style.opacity = link.style.cursor = '';
    };
    if (!(start > Date.now())) return link;
    link.removeAttribute('href');
    link.textContent = 'سوف يتفعّل وقت المقابلة';
    link.setAttribute('role', 'link');
    link.setAttribute('aria-disabled', 'true');
    link.style.opacity = '.6';
    link.style.cursor = 'not-allowed';
    check();
    return link;
  };
  const root = new URL('../', document.currentScript.src);
  const appRoot = new URL('../', root);
  function identityPage(action, next) {
    const page = new URL('SaeiAccess/' + action, appRoot);
    const target = next ? allowed(next) : null;
    if (target) {
      page.searchParams.set('next', target.pathname + target.search + target.hash);
    }
    return page;
  }
  function showLoginForDifferentRole(next) {
    const login = new URL('Identity/Account/Login', appRoot);
    const target = allowed(next);
    if (target) {
      login.searchParams.set('returnUrl', target.pathname + target.search + target.hash);
    }
    window.top.location.replace(login.href);
  }
  const makeSession = () => {
    const values = new Map(),
      documents = new Map();
    return {
      memory: {
        getItem: (key) => values.get(String(key)) ?? null,
        setItem: (key, value) => values.set(String(key), String(value)),
        removeItem: (key) => values.delete(String(key)),
        clear: () => values.clear()
      },
      user: { signedIn: false, role: 'member' },
      requireLogin(next = location.href) {
        if (this.user.signedIn) {
          if (this.user.role === 'member') return true;
          showLoginForDifferentRole(next);
          return false;
        }
        window.top.location.assign(identityPage('Login', next).href);
        return false;
      },
      addDocument(file) {
        const id = crypto.randomUUID(),
          url = URL.createObjectURL(file);
        const attachment = { id, url, name: file.name, size: file.size };
        documents.set(id, attachment);
        return attachment;
      },
      documentFor(id) {
        return documents.get(id) || null;
      },
      profile: {
        name: 'أليكس مورغان',
        email: 'alex@example.com',
        role: 'مصمم واجهات ومطوّر مواقع',
        location: 'عمّان، الأردن',
        bio: 'أحوّل الأفكار إلى تجارب رقمية واضحة وسهلة.',
        skills: 'تصميم الواجهات, Figma, HTML, CSS, JavaScript'
      },
      applications: [],
      registrations: [],
      enrollments: [],
      orders: [],
      activity: [],
      knownUsers: [],
      ideas: [],
      conversations: null,
      catalogs: {},
      savedRecords: [],
      cartRecords: [],
      person() {
        const userKey = (this.profile.userKey ||= String(this.profile.email || '')
          .trim()
          .toLowerCase());
        return {
          userKey,
          name: this.profile.name,
          email: this.profile.email,
          role: this.profile.role,
          location: this.profile.location,
          skills: this.profile.skills,
          resume: this.cvFile || null,
          portfolioUrl: this.profile.portfolioUrl || ''
        };
      },
      applicationDetails(form) {
        if (!form?.querySelector) return {};
        const read = (selector) => form.querySelector(selector)?.value?.trim() || '';
        const file = form.querySelector('input[type="file"]')?.files?.[0];
        return {
          name: read('[name="fullName"],#applicantName,#previewName') || this.profile.name,
          email: read('input[type="email"]') || this.profile.email,
          phone: read('[name="phone"]'),
          location: read('[name="location"]'),
          experience: read('[name="experience"],#applicantExperience'),
          message: read('[name="coverLetter"],#applicantExperience,#previewMessage,textarea'),
          portfolioUrl: read('[name="portfolio"],#applicantPortfolio'),
          resumeFile: file || null
        };
      },
      listing(kind, id) {
        const section =
          {
            project: 'projects',
            job: 'jobs',
            internship: 'internships',
            course: 'courses',
            event: 'events'
          }[kind] || kind;
        return [
          ...(this.contentChanges?.[section] || []),
          ...(section === 'jobs'
            ? this.companyJobs || []
            : section === 'internships'
              ? this.companyInternships || []
              : []),
          ...(this.catalogs[section] || [])
        ].find((row) => String(row.id) === String(id));
      },
      log(type, title, detail = '', person = this.person()) {
        if (person.userKey) {
          const known = this.knownUsers.find((row) => row.userKey === person.userKey);
          if (known) Object.assign(known, person);
          else this.knownUsers.push({ ...person });
        }
        this.activity.unshift({
          id: 'activity-' + (this.activity.length + 1),
          type,
          title,
          detail,
          person,
          date: new Date().toISOString()
        });
      },
      companyOwns(kind, id) {
        const row = this.listing(kind, id);
        if (!row) return false;
        const name = this.user.companyName;
        return (
          (Boolean(name) && (row.company === name || row.publisherName === name)) ||
          (row.publisherRole === 'company' &&
            (this.companyJobs || [])
              .concat(this.companyInternships || [])
              .some((item) => String(item.id) === String(id)))
        );
      },
      companyApplications() {
        return this.applications.filter(
          (row) => ['job', 'internship'].includes(row.kind) && (row.ownedByCompany || this.companyOwns(row.kind, row.id))
        );
      },
      reviewApplication(applicationId, status, scope, projectId) {
        const row = this.applications.find((item) => item.applicationId === applicationId);
        if (!row || !['قيد المراجعة', 'مقبول', 'مرفوض', 'تم التعيين', 'بدأ التدريب'].includes(status))
          return false;
        if (
          scope !== 'admin' &&
          !(scope === 'company' && this.companyApplications().includes(row)) &&
          !(scope === 'project' && row.kind === 'project' && String(row.id) === String(projectId) &&
            this.ideas.some((idea) => String(idea.id) === String(projectId) && idea.ownerUserId === this.profile.userKey))
        )
          return false;
        if (row.status === status) return true;
        row.status = status;
        row.reviewedAt = new Date().toISOString();
        this.log('decision', 'تحديث طلب: ' + row.title, status, {
          userKey: row.userKey,
          name: row.name,
          email: row.email
        });
        return true;
      },
      enrollCourse(course) {
        const person = this.person();
        if (
          this.enrollments.some(
            (row) => String(row.courseId) === String(course.id) && row.userKey === person.userKey
          )
        )
          return;
        this.enrollments.push({
          ...person,
          courseId: String(course.id),
          title: course.title,
          status: 'مسجّل',
          progress: 0,
          date: new Date().toISOString(),
          company: course.company || course.publisherName || ''
        });
        this.log('enrollment', 'التحاق بدورة: ' + course.title);
      },
      recordOrder(order) {
        const row = {
          ...order,
          id: 'order-' + (this.orders.length + 1),
          person: this.person(),
          date: new Date().toISOString(),
          status: 'مكتمل تجريبيًا'
        };
        this.orders.unshift(row);
        this.log('order', 'تأكيد طلب: ' + order.title, String(order.amount));
        return row;
      },
      toggleFavorite(kind, record, href) {
        const index = this.savedRecords.findIndex(
          (row) => row.kind === kind && String(row.id) === String(record.id)
        );
        this.saveListItem?.("favorite", kind, record.id, index < 0);
        if (index >= 0) this.savedRecords.splice(index, 1);
        else this.savedRecords.push({ kind, id: record.id, title: record.title, href });
        this.log(
          'favorite',
          (index >= 0 ? 'إزالة من المفضلة: ' : 'إضافة للمفضلة: ') + record.title
        );
      },
      settings: {
        availability: 'متاح للعمل الحر',
        projectUpdates: true,
        courseUpdates: true,
        communityUpdates: false
      },
      async persistParticipation(kind, id, details = {}) {
        if (!this.requireLogin()) return false;
        try {
          const { resumeFile, ...input } = details;
          const payload = JSON.stringify({ ...input, kind, id: Number(id), name: input.name || this.profile.name, email: input.email || this.profile.email });
          const headers = { RequestVerificationToken: this.user.requestToken };
          let body = payload;
          if (resumeFile) {
            body = new FormData();
            body.set('payload', payload);
            body.set('resume', resumeFile);
          } else headers['Content-Type'] = 'application/json';
          const response = await fetch(new URL('checkout/participation', appRoot), { method:'POST', redirect:'error', headers, body });
          if (!response.ok) {
            const failure = await response.json().catch(() => ({}));
            if (failure.code === 'ownProjectApplication') {
              const english = document.documentElement.lang === 'en';
              throw new Error(english
                ? 'You cannot apply for this project because you own it.'
                : failure.error);
            }
            throw new Error(failure.error || window.SaeiRefusal(response.status) || 'تعذّر حفظ الطلب. حاول مجددًا.');
          }
          return true;
        } catch (error) {
          window.alert(error.message || 'تعذّر حفظ الطلب. حاول مجددًا.');
          return false;
        }
      },
      async apply(kind, id, title, href, details = {}) {
        const person = this.person();
        const existing = this.applications.find(
          (row) => row.kind === kind && row.id === String(id) && row.userKey === person.userKey
        );
        if (!await this.persistParticipation(kind, id, details)) return false;
        if (existing) return existing;
        const row = {
          ...person,
          ...details,
          kind,
          id: String(id),
          title,
          href,
          status: 'قيد المراجعة',
          applicationId: 'application-' + (this.applications.length + 1) + '-' + Date.now(),
          date: new Date().toISOString()
        };
        this.applications.unshift(row);
        this.log('application', 'تقديم: ' + title, kind);
        return row;
      },
      async register(id, title, href) {
        if (!await this.persistParticipation("event", id)) return false;
        const person = this.person();
        if (
          !this.registrations.some((row) => row.id === String(id) && row.userKey === person.userKey)
        ) {
          this.registrations.unshift({
            ...person,
            id: String(id),
            title,
            href,
            date: new Date().toISOString(),
            status: 'مسجّل'
          });
          this.log('registration', 'تسجيل بفعالية: ' + title);
        }
        return true;
      }
    };
  };
  const allowed = (href) => {
    try {
      const url = new URL(href, root);
      return url.origin === root.origin &&
        url.pathname.startsWith(root.pathname) &&
        url.pathname.endsWith('.html') &&
        !url.pathname.endsWith('/app.html')
        ? url
        : null;
    } catch {
      return null;
    }
  };
  if (document.documentElement.dataset.appShell === 'true') {
    const session = makeSession();
    window.OfoqFrontend = session;
    const frame = document.getElementById('appPage');
    function pageFor(href) {
      const url = allowed(href);
      if (!url) return null;

      const page = url.pathname.slice(root.pathname.length).toLowerCase();
      if (page === 'auth/login/login.html' || page === 'auth/register/register.html') {
        const action = page.includes('/register/') ? 'Register' : 'Login';
        const next = url.searchParams.get('next');
        window.location.replace(identityPage(action, next ? new URL(next, url).href : null).href);
        return null;
      }

      const publisherProfile = page === 'account/profile/profile.html' &&
        Boolean(url.searchParams.get('user')?.trim());
      let role;
      if (page.startsWith('admin/')) role = 'admin';
      else if (page.startsWith('company/')) role = 'company';
      else if ((page.startsWith('account/') && !publisherProfile) ||
               page === 'academy/cart/cart.html' || page === 'freelance/owner/owner.html' ||
               page === 'meeting/meeting.html') role = page === 'meeting/meeting.html' ? 'any' : 'member';

      if (role && !session.user.signedIn) {
        window.location.replace(identityPage('Login', url.href).href);
        return null;
      }
      if (role && role !== 'any' && session.user.role !== role) {
        showLoginForDifferentRole(url.href);
        return null;
      }

      return url;
    }

    const catalog = window.SaeiCatalog;
    session.catalogData = {};
    session.catalogErrors = new Set();
    session.catalogRow = catalog.row;
    session.saveCatalog = (action, values, files) => catalog.post(appRoot, action, values, session.user.requestToken, files);
    session.removeContent = async (kind, id, english) => {
      const action = kind === 'projects' ? 'DeleteProject' : 'DeleteOpportunity';
      const input = {kind, id:Number(id)};
      return window.SaeiRemovalDialog.open({
        english, dark: frame.contentDocument?.documentElement.dataset.theme === 'dark',
        load: () => session.saveCatalog(action, input),
        remove: (stamp) => session.saveCatalog(action, {...input, confirmed:true, stamp})
      });
    };
    session.readCompanyOpportunities = (kind) => catalog.read(appRoot, kind, true);
    const reviewLabels = { Pending: 'قيد المراجعة', Accepted: 'مقبول', Hired: 'تم التعيين', Started: 'بدأ التدريب', Rejected: 'مرفوض' };
    session.companyReviewLabels = reviewLabels;
    session.saveCompanyReview = async (kind, id, status) => {
      const endpoint = new URL('CompanyData/Review', appRoot);
      endpoint.search = new URLSearchParams({ kind, id });
      const reply = await fetch(endpoint, {
        method: 'POST', redirect: 'error',
        headers: { 'Content-Type': 'application/json', RequestVerificationToken: session.user.requestToken },
        body: JSON.stringify({ status })
      });
      if (!reply.ok) {
        const result = await reply.json().catch(() => null);
        throw new Error(result?.error || window.SaeiRefusal(reply.status) || 'تعذّر حفظ حالة الطلب. حاول مجددًا.');
      }
      session.reviewApplication(kind + '-' + id, reviewLabels[status], 'company');
    };
    // With prepare, the server starts reading the resumes and answers at once.
    session.rankCompanyApplicants = async (kind, id, count, prepare = false) => {
      const endpoint = new URL('CompanyData/Rank', appRoot);
      endpoint.search = new URLSearchParams({ kind, id });
      const reply = await fetch(endpoint, {
        method: 'POST', redirect: 'error',
        headers: { 'Content-Type': 'application/json', RequestVerificationToken: session.user.requestToken },
        body: JSON.stringify({ count, prepare })
      });
      if (prepare) return null;
      const result = await reply.json().catch(() => null);
      if (!reply.ok || !result) throw new Error(result?.error || window.SaeiRefusal(reply.status) || 'تعذّر تحليل السير. حاول مجددًا.');
      return result;
    };
    session.saveCompanyInterview = async (request, values) => {
      const endpoint = new URL('CompanyData/Interview', appRoot);
      endpoint.search = new URLSearchParams({ kind: request.kind, id: request.applicationId.slice(request.kind.length + 1) });
      const reply = await fetch(endpoint, {
        method: 'POST', redirect: 'error',
        headers: { 'Content-Type': 'application/json', RequestVerificationToken: session.user.requestToken },
        body: JSON.stringify(values)
      });
      const result = await reply.json().catch(() => null);
      if (!reply.ok || !result) throw new Error(result?.error || window.SaeiRefusal(reply.status) || 'تعذّر حفظ موعد المقابلة.');
      Object.assign(request, result);
    };
    session.storeProject = (project) => {
      const items = session.catalogData.projects ||= [];
      const index = items.findIndex((item) => item.id === project.id);
      if (index === -1) items.unshift(project);
      else items[index] = project;
    };

    async function loadCatalog(url) {
      const section = url.pathname.slice(root.pathname.length).toLowerCase().split('/')[0];
      const kind = { jobs:'jobs', internships:'internships', freelance:'projects', academy:'courses', events:'events',
        account: session.user.role === 'member' ? 'projects' : null }[section];
      if (!kind) return;
      try {
        session.catalogData[kind] = await catalog.read(appRoot, kind);
        session.catalogErrors.delete(kind);
        if (kind === 'projects') {
          const previous = session.ideas;
          session.ideas = session.catalogData.projects.filter((item) => item.isOwner).map((item) => {
            const existing = previous.find((idea) => idea.id === item.id);
            return {
              ...existing,
              ...item,
              name: item.publisherName,
              ownerUserId: session.profile.userKey,
              category: item.rawCategory,
              skills: item.skills.join('، '),
              comments: existing?.comments || []
            };
          });
        }
      } catch {
        session.catalogErrors.add(kind);
      }
    }

    let navigation = 0;
    session.navigate = async (href, replace = false) => {
      const url = pageFor(href);
      if (!url) return;
      const requested = ++navigation;
      const page = url.pathname.slice(root.pathname.length).toLowerCase();
      const profile = ['account/profile/profile.html', 'account/dashboard/dashboard.html'].includes(page)
        && !url.searchParams.has('user');
      const company = page.startsWith('company/');
      await Promise.all([loadCatalog(url), profile ? loadParticipation() : company ? loadCompanyRecords() : null]);
      if (requested !== navigation) return;

      history[replace ? 'replaceState' : 'pushState']({ ofoq: true }, '', url);
      frame.contentWindow.location.replace(url.href);
      // A link to a section of the open dashboard does not reload it, so it is told about the new records.
      if (company) frame.contentWindow.dispatchEvent(new Event('ofoq:company-records'));
    };
    session.syncURL = (href) => {
      const url = allowed(href);
      if (url) history.replaceState({ ofoq: true }, '', url);
    };
    addEventListener('popstate', () => session.navigate(location.href, true));
    frame.addEventListener('load', () => {
      try {
        document.title = frame.contentDocument.title;
        session.syncURL(frame.contentWindow.location.href);
      } catch {}
    });

    async function loadCompanyRecords() {
      if (!session.user.signedIn || session.user.role !== 'company') return;
      try {
        const response = await fetch(new URL('CompanyData/Index', appRoot), {cache:'no-store'});
        if (!response.ok) return;
        const data = await response.json();
        const records = [];
        for (const [kind, rows] of [['job', data.jobApplications], ['internship', data.internshipApplications]]) {
          for (const row of rows) records.push({ ...row, kind, name:row.fullName, id:String(row.postId),
            applicationId:kind+'-'+row.applicationId, ownedByCompany:true, reviewedAt:row.reviewedAt, date:row.appliedAt, status:reviewLabels[row.status] || reviewLabels.Pending });
        }
        session.applications = records;
      } catch {}
    }

    session.refreshCompanyRecords = loadCompanyRecords;

    async function loadParticipation() {
      if (!session.user.signedIn || session.user.role !== 'member') return;
      try {
        const response = await fetch(new URL('checkout/mine', appRoot), {cache:'no-store'});
        if (!response.ok) return;
        const records = await response.json();
        const paths = {
          job: 'Jobs/Job/job', internship: 'Internships/Internship/internship',
          project: 'Freelance/Project/project', event: 'Events/Event/event', course: 'Academy/Course/course'
        };
        const applications = [], registrations = [], enrollments = [];
        for (const rows of Object.values(records)) for (const row of rows) {
          const id = String(row.id);
          const saved = { ...session.person(), ...row, id, href: new URL(paths[row.kind] + '.html?id=' + id, root).href };
          if (row.kind === 'course') enrollments.push({ ...saved, courseId: id });
          else if (row.kind === 'event') registrations.push({ ...saved, date: row.startsAt ? row.startsAt + '+03:00' : row.date });
          else {
            const labels = { Pending: 'قيد المراجعة', Shortlist: 'قيد المراجعة', Accepted: 'مقبول', Hired: 'تم التعيين', Started: 'بدأ التدريب', Rejected: 'مرفوض' };
            applications.push({ ...saved, applicationId: row.kind + '-' + id, status: labels[row.status] || row.status });
          }
        }
        session.applications = applications;
        session.registrations = registrations;
        session.enrollments = enrollments;
        session.learning = { ...session.learning, enrolled: enrollments.map(row => row.courseId), progress: session.learning?.progress || {} };
      } catch {}
    }

    session.memberProfileRequest = async (action, values) => {
      const form = Object.prototype.toString.call(values) === '[object FormData]';
      const headers = { RequestVerificationToken: session.user.requestToken };
      if (values && !form) headers['Content-Type'] = 'application/json';
      const response = await fetch(new URL('member-profile' + (action ? '/' + action : ''), appRoot), {
        cache: 'no-store', redirect: 'error', headers,
        method: values ? 'POST' : 'GET',
        body: values && !form ? JSON.stringify(values) : values
      });
      const result = await response.json().catch(() => null);
      if (!response.ok) throw new Error(result?.error || window.SaeiRefusal(response.status) || 'تعذّر حفظ بيانات الحساب. حاول مجددًا.');
      return result;
    };

    async function loadMemberProfile() {
      try {
        const result = await session.memberProfileRequest('');
        const { name, ...profile } = result.profile;
        Object.assign(session.profile, profile);
        if (name) session.profile.name = name;
        Object.assign(session.settings, result.settings);
        session.cv = { experience: result.experience };
        session.cvFile = result.resume;
        session.cvEducationFiles = result.certificates;
      } catch {}
    }

    async function start() {
      try {
        const response = await fetch(new URL('SaeiAccess/Session', appRoot), { cache: 'no-store' });
        if (response.ok) {
          const account = await response.json();
          if (account.signedIn) {
            session.user = {
              signedIn: true,
              role: account.role,
              avatar: account.avatar,
              displayName: account.displayName,
              companyName: account.companyName,
              companyNameToken: account.companyNameToken,
              requestToken: account.requestToken
            };
            session.profile.userKey = account.userId;
            session.profile.email = account.email || '';
            session.profile.name = account.displayName || account.email?.split('@')[0] || 'حسابي';
            if (account.role === 'member') {
              Object.assign(session.profile, { role:'', location:'', bio:'', skills:'' });
              await Promise.all([loadParticipation(), loadMemberProfile(), window.loadMemberLists(session, root)
                .catch(() => alert('تعذّر تحميل السلة والمفضلة. أعد تحميل الصفحة قبل التعديل.'))]);
            } else if (account.role === 'company') {
              await loadCompanyRecords();
            }
          }
        }
      } catch {}
      const route = new URLSearchParams(location.search).get('route') ||
        new URL('hero/userHero.html', root);
      const initial = pageFor(route);
      if (!initial) return;
      await loadCatalog(initial);
      history.replaceState({ ofoq: true }, '', initial);
      frame.src = initial.href;
    }

    start();
    return;
  }
  let shared;
  try {
    if (parent !== window) shared = parent.OfoqFrontend;
  } catch {}
  if (!shared && parent === window) {
    const shell = new URL('app.html', root);
    shell.searchParams.set('route', location.href);
    // Stop parsing the outgoing document so its page scripts do not execute
    // against a document being replaced by the application host.
    window.stop();
    location.replace(shell.href);
    return;
  }
  // Admin's embedded scene preview has its own isolated session.
  window.OfoqFrontend = shared || makeSession();
  const app = window.OfoqFrontend;
  if (!app.navigate) app.navigate = (href) => location.assign(href);
  if (!app.user.signedIn) {
    document.addEventListener('DOMContentLoaded', () => {
      const kind = document.body.dataset.kind;
      if (!['project', 'internship', 'event'].includes(kind)) return;
      const form = document.getElementById('previewForm');
      if (!form || form.hidden) return;

      form.hidden = true;
      const login = document.createElement('button');
      login.type = 'button';
      login.className = 'btn btn-orange';
      login.textContent = kind === 'event' ? 'سجّل الدخول للتسجيل' : 'سجّل الدخول للتقديم';
      login.addEventListener('click', () => app.requireLogin());
      form.before(login);
    });
  }
  document.addEventListener('submit', (event) => {
    const form = event.target;
    if (!form.matches('#applicationForm, #jobApplicationForm, #previewForm, #postForm, .comment-form')) return;
    if (!app.requireLogin()) {
      event.preventDefault();
      event.stopImmediatePropagation();
    }
  }, true);
  document.addEventListener('click', (event) => {
    if (
      event.defaultPrevented ||
      event.button !== 0 ||
      event.ctrlKey ||
      event.metaKey ||
      event.shiftKey ||
      event.altKey
    )
      return;
    const link = event.target.closest('a[href]');
    if (!link || link.hasAttribute('download') || (link.target && link.target !== '_self')) return;
    const url = allowed(link.href);
    if (!url || (url.pathname === location.pathname && url.search === location.search && url.hash))
      return;
    event.preventDefault();
    app.navigate(url.href);
  });
  const replace = history.replaceState.bind(history);
  history.replaceState = (...args) => {
    replace(...args);
    app.syncURL?.(location.href);
  };
  addEventListener('hashchange', () => app.syncURL?.(location.href));
})();
