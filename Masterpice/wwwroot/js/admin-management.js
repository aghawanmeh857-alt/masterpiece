(() => {
  const sidebar = document.getElementById('sidebar');
  const menu = document.getElementById('menuButton');
  const narrow = matchMedia('(max-width: 800px)');
  const activeLink = sidebar.querySelector('a[aria-current="page"]');

  function setMenu(open) {
    sidebar.classList.toggle('open', open);
    sidebar.inert = narrow.matches && !open;
    menu.setAttribute('aria-expanded', String(open));
    menu.setAttribute('aria-label', open ? 'إغلاق قائمة الإدارة' : 'فتح قائمة الإدارة');
  }

  setMenu(false);
  if (!narrow.matches) activeLink?.scrollIntoView({ block: 'nearest' });
  narrow.addEventListener('change', () => setMenu(false));
  menu.addEventListener('click', () => {
    const open = menu.getAttribute('aria-expanded') !== 'true';
    setMenu(open);
    if (open) sidebar.querySelector('a').focus();
  });
  document.addEventListener('keydown', (event) => {
    if (event.key === 'Escape' && menu.getAttribute('aria-expanded') === 'true') {
      setMenu(false);
      menu.focus();
    }
  });

  function updateTheme() {
    const theme = document.documentElement.dataset.theme;
    document.documentElement.setAttribute('data-bs-theme', theme);
    document.querySelectorAll('a[href]').forEach((link) => {
      if (link.getAttribute('href').startsWith('#')) return;
      const url = new URL(link.href);
      if (url.origin !== location.origin) return;
      url.searchParams.set('theme', theme);
      link.href = url.href;
    });
  }
  updateTheme();
  new MutationObserver(updateTheme).observe(document.documentElement, {
    attributes: true,
    attributeFilter: ['data-theme']
  });

  const records = document.querySelector('[data-records]');
  if (records) {
    const search = records.querySelector('[data-record-search]');
    const status = records.querySelector('[data-record-status]');
    const table = records.querySelector('[data-record-table]');
    const empty = records.querySelector('[data-record-empty]');
    const count = records.querySelector('[data-record-count]');
    const pagination = records.querySelector('[data-record-pages]');
    const previous = records.querySelector('[data-record-previous]');
    const next = records.querySelector('[data-record-next]');
    const pageNumber = records.querySelector('[data-record-page-number]');
    const rows = Array.from(table.querySelectorAll('tbody tr')).map((row) => ({
      row,
      text: Array.from(row.cells).slice(0, 3).map((cell) => cell.textContent.trim())
        .join(' ').toLocaleLowerCase('ar')
    }));
    const pageSize = 7;
    let page = 1;

    function showRecords() {
      const query = search.value.trim().toLocaleLowerCase('ar');
      const selected = status?.value.toLowerCase();
      const matching = rows.filter(({row, text}) =>
        text.includes(query) && (!selected || row.dataset.status?.toLowerCase() === selected));
      const pages = Math.max(1, Math.ceil(matching.length / pageSize));
      page = Math.max(1, Math.min(page, pages));
      const visible = new Set(matching.slice((page - 1) * pageSize, page * pageSize));
      rows.forEach((entry) => { entry.row.hidden = !visible.has(entry); });
      count.textContent = matching.length + ' سجل';
      table.hidden = matching.length === 0;
      empty.hidden = matching.length !== 0;
      pagination.hidden = pages === 1;
      pageNumber.textContent = 'صفحة ' + page + ' من ' + pages;
      previous.disabled = page === 1;
      next.disabled = page === pages;
    }

    function applyFilters() {
      page = 1;
      showRecords();
    }
    search.addEventListener('input', applyFilters);
    status?.addEventListener('change', applyFilters);
    previous.addEventListener('click', () => { page--; showRecords(); });
    next.addEventListener('click', () => { page++; showRecords(); });
    showRecords();
  }
})();

