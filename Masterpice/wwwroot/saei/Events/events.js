const pageData = {
  section: 'events',
  noun: 'events',
  action: 'عرض الفعالية',
  types: [
    ['workshop', 'ورشة عمل'],
    ['meetup', 'لقاء'],
    ['talk', 'جلسة حوارية']
  ],
  extras: [
    ['free', 'مجاني'],
    ['paid', 'مدفوع']
  ],
  items: []
};

(async function () {
  // أدوات بسيطة مشتركة لصفحات التدريب والوظائف والفعاليات.
  async function startListings() {
    if (!window.componentsReady) throw new Error('Page initialization is unavailable.');
    await window.componentsReady;
    if (window.OfoqFrontend?.contentFor)
      pageData.items = window.OfoqFrontend.contentFor('events');

    function get(id) {
      return document.getElementById(id);
    }

    function safeText(value) {
      const span = document.createElement('span');
      span.textContent = value;
      return span.innerHTML.replace(/"/g, '&quot;');
    }

    const labels = {
      development: 'التطوير',
      design: 'التصميم',
      marketing: 'التسويق',
      career: 'المسار المهني والمجتمع',
      remote: 'عن بُعد',
      onsite: 'من مقر العمل',
      hybrid: 'هجين'
    };
    for (const [value, label] of [...pageData.types, ...pageData.extras]) {
      labels[value] = label;
    }
    if (pageData.section === 'events') labels.remote = 'عبر الإنترنت';

    function dateLabel(date) {
      if (!date) return 'يُحدّد لاحقًا';
      return new Intl.DateTimeFormat('ar-JO', {
        month: 'short',
        day: 'numeric',
        year: 'numeric',
        timeZone: 'UTC'
      }).format(new Date(date + 'T12:00:00Z'));
    }

    // 1) البحث والفلاتر والترتيب.
    function renderItems() {
      const query = get('searchQuery').value.trim().toLowerCase();
      const filters = ['category', 'location', 'itemType', 'extra'];
      const results = pageData.items.filter((item) => {
        const text = [
          item.title,
          item.company,
          item.description,
          ...item.details,
          ...item.requirements
        ]
          .join(' ')
          .toLowerCase();
        if (query && !text.includes(query)) return false;
        return filters.every((key) => !get(key).value || item[key] === get(key).value);
      });

      const sort = get('sortBy').value;
      if (sort === 'recent') results.sort((a, b) => b.date.localeCompare(a.date));
      if (sort === 'soon') results.sort((a, b) => a.deadline.localeCompare(b.deadline));
      if (sort === 'reward') {
        results.sort((a, b) =>
          pageData.section === 'events' ? a.reward - b.reward : b.reward - a.reward
        );
      }

      get('itemList').innerHTML = results.map(itemCard).join('');
      get('resultCount').textContent = results.length + ' من الفرص المتاحة';
      const emptyState = get('emptyState');
      emptyState.hidden = results.length > 0;
      const hasListings = pageData.items.length > 0;
      emptyState.querySelector('h2').textContent = window.OfoqFrontend.catalogErrors?.has('events') ? 'تعذّر تحميل الفعاليات حاليًا' : hasListings ? 'لا توجد فعاليات مطابقة' : 'لا توجد فعاليات منشورة حاليًا';
      emptyState.querySelector('p').hidden = !hasListings;
      get('resetEmpty').hidden = !hasListings;
    }

    function itemCard(item) {
      const isEvent = pageData.section === 'events';
      const detailFile = {
        jobs: 'Job/job.html',
        internships: 'Internship/internship.html',
        events: 'Event/event.html'
      }[pageData.section];
      const detailUrl = detailFile + '?id=' + encodeURIComponent(item.id);
      const cover =
        { development: 'code', design: 'mobile', marketing: 'marketing', career: 'dashboard' }[
          item.category
        ] || 'dashboard';
      const dateBlock = item.deadline ? `<span class="opportunity-event-date"><strong>${item.deadline.slice(8)}</strong><span>${new Intl.DateTimeFormat('ar-JO', { month: 'short', timeZone: 'UTC' }).format(new Date(item.deadline + 'T12:00:00Z'))} ${item.deadline.slice(0, 4)}</span></span>` : '';
      return `
      <article class="listing-card" data-item="${item.id}" data-card-details="${safeText(JSON.stringify(item))}">
        <div class="opportunity-media"><a class="opportunity-cover" href="${detailUrl}" aria-label="تفاصيل ${safeText(item.title)}"><img src="../assets/project-covers/${cover}.svg" alt="" width="800" height="450" loading="lazy">${dateBlock}</a></div>
        <div class="listing-details">
          <p class="listing-category">${labels[item.category]}</p>
          <h2><a href="${detailUrl}">${safeText(item.title)}</a></h2>
          ${window.OfoqPublishers.card(window.OfoqPublishers.forRecord(pageData.section, item))}
          <p class="listing-description">${safeText(item.description)}</p>
          <div class="listing-tags">
            <span>${labels[item.location]}</span>
            <span>${labels[item.itemType]}</span>
            <span>${labels[item.extra]}</span>
          </div>
          <p class="listing-date">${
            isEvent
              ? `<span>من ${item.eventTime
                  .split(' · ')[0]
                  .split('–')
                  .map((part) => `<bdi>${safeText(part)}</bdi>`)
                  .join(
                    ' إلى '
                  )}</span><span class="event-timezone">${safeText(item.eventTime.split(' · ')[1] || '')}</span>`
              : 'آخر موعد للتقديم: ' + dateLabel(item.deadline)
          }</p>
        </div>
        <div class="listing-offer">
          <strong>${safeText(item.offer)}</strong>
          <button type="button" class="btn btn-orange"
            ${item.reward > 0 ? `data-payment-title="${safeText(item.title)}" data-payment-id="${item.id}" data-payment-kind="تذكرة فعالية"` : ''}
            aria-label="${item.reward > 0 ? 'دفع ثمن تذكرة' : 'عرض'} ${safeText(item.title)}">${item.reward > 0 ? 'دفع ←' : pageData.action + ' ↗'}</button>
          <a class="details-link" href="${detailFile}?id=${encodeURIComponent(item.id)}">التفاصيل الكاملة ←</a>
        </div>
      </article>`;
    }

    function clearFilters() {
      get('filterForm').reset();
      get('searchQuery').value = '';
      renderItems();
    }

    // 2) التفاصيل ومعاينة النموذج. لا تُرسل أي بيانات.
    function resetPreview() {
      get('previewForm').reset();
      get('previewArea').hidden = false;
      get('previewSuccess').hidden = true;
    }

    let selectedItem = null;
    function openDetails(item) {
      selectedItem = item;
      resetPreview();
      get('detailTitle').textContent = item.title;
      get('detailDescription').textContent = item.description;
      const summary = [item.company, labels[item.location], labels[item.itemType], item.offer];
      if (pageData.section === 'events')
        summary.push(dateLabel(item.deadline), item.eventTime, item.venue);
      else summary.push('آخر موعد للتقديم: ' + dateLabel(item.deadline));
      get('detailSummary').textContent = summary.join(' · ');
      get('detailTasks').innerHTML = item.details
        .map((text) => '<li>' + safeText(text) + '</li>')
        .join('');
      get('detailRequirements').innerHTML = item.requirements
        .map((text) => '<li>' + safeText(text) + '</li>')
        .join('');
      bootstrap.Modal.getOrCreateInstance(get('detailModal')).show();
    }

    get('itemList').addEventListener('click', (event) => {
      const button = event.target.closest('button');
      if (!button || button.hasAttribute('data-payment-title')) return;
      const id = button.closest('.listing-card').dataset.item;
      openDetails(pageData.items.find((item) => item.id === id));
    });

    get('filterForm').addEventListener('change', renderItems);
    get('searchQuery').addEventListener('input', renderItems);
    get('filterForm').addEventListener('submit', async (event) => {
      event.preventDefault();
      renderItems();
    });
    get('searchForm').addEventListener('submit', async (event) => {
      event.preventDefault();
      renderItems();
    });
    get('searchQuery').addEventListener('search', renderItems);
    get('sortBy').addEventListener('change', renderItems);
    get('clearFilters').addEventListener('click', clearFilters);
    get('resetEmpty').addEventListener('click', clearFilters);

    get('previewForm').addEventListener('submit', async (event) => {
      event.preventDefault();
      if (!get('previewForm').reportValidity()) return;
      if (!selectedItem || selectedItem.reward > 0) return;
      if (!await window.OfoqFrontend.register(
        selectedItem.id,
        selectedItem.title,
        new URL('Event/event.html?id=' + selectedItem.id, location.href).href
      )) return;
      get('previewSuccess').textContent = 'تم التسجيل في الفعالية خلال هذه الزيارة.';
      get('previewArea').hidden = true;
      get('previewSuccess').hidden = false;
      get('previewSuccess').setAttribute('tabindex', '-1');
      get('previewSuccess').focus();
    });
    get('detailModal').addEventListener('hidden.bs.modal', resetPreview);

    get('year').textContent = new Date().getFullYear();
    renderItems();
  }

  startListings().catch((error) => console.error('SAEI listing page:', error));
})();
