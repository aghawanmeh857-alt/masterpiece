(() => {
  const money = (value) => Number(value).toLocaleString('en', { maximumFractionDigits: 2 }) + ' دولار';
  const date = (value) => value?.slice(0, 10) || '';
  const split = (value, separator) => String(value || '').split(separator).map((entry) => entry.trim()).filter(Boolean);
  const categories = { التطوير: 'development', التصميم: 'design', التسويق: 'marketing', أخرى: 'career',
    'برمجة وتطوير': 'development', Web: 'development', 'تسويق رقمي': 'marketing' };
  const levels = { مبتدئ: 'beginner', متوسط: 'intermediate', متقدم: 'advanced' };

  function link(value) {
    if (!value) return null;
    try {
      const url = new URL(value, location.origin);
      if (url.protocol === 'https:' || url.protocol === 'http:') return { url: url.href };
    } catch {}
    return null;
  }

  function row(kind, item) {
    const common = {
      id: String(item.id), persisted: true, title: item.title || '', description: item.description || '',
      category: categories[item.category] || item.category || 'career', company: item.company || '',
      date: date(item.createdAt), deadline: date(item.deadline), details: split(item.publisherDetails, /\r?\n/),
      requirements: split(item.requirements, /\r?\n/), skills: split(item.skills, /[,،\n]/),
      coverImage: link(item.imageUrl), pdf: link(item.detailsPdfUrl),
      status: (item.status || 'Published').toLowerCase(), symbol: '↗'
    };
    if (kind === 'jobs' || kind === 'internships') {
      const training = kind === 'internships';
      return {
        ...common, logoUrl: item.logoUrl, location: item.workMode || '', amount: item.amount, reward: item.amount || 0,
        itemType: training ? (item.durationMonths ? item.durationMonths + '-months' : '') : item.itemType || '',
        extra: training ? (item.applicationFee > 0 ? 'fee' : item.amount > 0 ? 'paid' : 'unpaid') : item.extra || '',
        applicationFee: item.applicationFee || 0,
        offer: training
          ? [
              item.amount > 0 ? 'مكافأة شهرية ' + money(item.amount) : null,
              item.applicationFee > 0 ? 'رسوم التدريب ' + money(item.applicationFee) : item.amount > 0 ? 'بدون رسوم تدريب' : 'دون مقابل مالي'
            ].filter(Boolean).join(' · ')
          : item.amount == null ? 'بالاتفاق' : money(item.amount) + ' / شهر'
      };
    }
    if (kind === 'projects') {
      return {
        ...common, budget: item.budget || 0, rawCategory: item.category,
        weeks: item.durationDays ? Math.ceil(item.durationDays / 7) : 0,
        ownerAvatar: item.ownerAvatar, ownerId: item.ownerId || null, publisherName: item.ownerName || 'صاحب المشروع', isOwner: item.isOwner, isFollowed: item.isFollowed === true,
        type: item.projectType || 'fixed', icon: 'code', color: 'orange'
      };
    }
    if (kind === 'courses') {
      return {
        ...common, isFull: item.isFull === true, instructor: item.instructor || '', syllabus: item.syllabus || [], price: item.price || 0,
        hours: Math.round((item.durationMinutes || 0) / 6) / 10, sessions: item.syllabus?.length || 0,
        level: levels[item.level] || item.level || '', format: 'path'
      };
    }
    return {
      ...common, itemType: '', location: '', extra: item.price > 0 ? 'paid' : 'free',
      publishedAt: item.createdAt, deadline: date(item.startsAt), eventTime: item.startsAt?.replace('T', ' ').slice(0, 16) || '',
      seatsLeft: item.seatsLeft ?? null, venue: item.venue || '', reward: item.price || 0, offer: item.price > 0 ? money(item.price) : 'مجاني'
    };
  }

  // Refusals that come from the server without a message of their own.
  const refusals = {
    400: 'تغيّر الحساب المسجّل بهالمتصفح. حدّث الصفحة وحاول مرة ثانية.',
    404: 'هذا المنشور انحذف أو مش تابع لحسابك الحالي. حدّث الصفحة، وأضفه من جديد إذا بدك ياه.'
  };

  async function request(root, action, options = {}, kind) {
    const url = new URL('Catalog/' + action, root);
    if (kind) url.searchParams.set('kind', kind);
    const response = await fetch(url, { cache: 'no-store', redirect: 'error', ...options }).catch((error) => {
      if (options.method !== 'POST' || !(error instanceof TypeError)) throw error;
      throw new Error('انتهى تسجيل الدخول أو انقطع الاتصال. حدّث الصفحة وحاول مرة ثانية.');
    });
    if (response.status === 204) return;
    const json = response.headers.get('Content-Type')?.includes('application/json');
    const result = json ? await response.json() : null;
    if (!response.ok || !json) throw new Error(result?.message || refusals[response.status] || 'تعذّر إكمال الطلب. حاول مرة ثانية.');
    return result;
  }

  window.SaeiCatalog = {
    row,
    async read(root, kind, mine = false) {
      const result = await request(root, mine ? 'Mine' : 'Index', { signal: AbortSignal.timeout(6000) }, kind);
      return result.map((item) => row(kind, item));
    },
    post(root, action, payload, token, files) {
      if (files && (files.coverImage || files.removeCover || files.publicationPdf || files.removePdf)) {
        const form = new FormData();
        form.set('payload', JSON.stringify(payload));
        if (files.coverImage) form.set('coverImage', files.coverImage);
        if (files.removeCover) form.set('removeCover', 'true');
        if (files.publicationPdf) form.set('publicationPdf', files.publicationPdf);
        if (files.removePdf) form.set('removePdf', 'true');
        return request(root, action, { method: 'POST', headers: { RequestVerificationToken: token || '' }, body: form });
      }
      return request(root, action, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json', RequestVerificationToken: token || '' },
        body: JSON.stringify(payload)
      });
    }
  };
})();
