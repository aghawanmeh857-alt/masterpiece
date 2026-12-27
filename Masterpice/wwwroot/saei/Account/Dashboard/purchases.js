(() => {
  const purchases = document.createElement('section');
  purchases.id = 'profile-purchases';
  purchases.dataset.profileSection = 'purchases';
  purchases.className = 'account-panel';
  purchases.innerHTML = '<h2>مشترياتي</h2><p role="status"></p><div class="profile-activity-list"></div>';
  document.getElementById('activityTitle').closest('section').after(purchases);

  async function loadPurchases() {
    const status = purchases.querySelector('p');
    const list = purchases.querySelector('.profile-activity-list');
    list.replaceChildren();
    status.textContent = 'جارٍ تحميل المشتريات…';
    try {
      const response = await fetch(new URL('../../../checkout/purchases', location.href), {
        cache: 'no-store', redirect: 'error'
      });
      if (!response.ok) throw new Error();
      const rows = await response.json();
      const price = new Intl.NumberFormat('en-US', { style: 'currency', currency: 'USD' });
      const date = new Intl.DateTimeFormat(document.documentElement.lang === 'en' ? 'en' : 'ar-JO', { dateStyle: 'medium' });
      const types = [
        ['courseId', 'دورة', 'Academy/Course/course.html'],
        ['eventId', 'فعالية', 'Events/Event/event.html'],
        ['internshipId', 'رسوم تدريب', 'Internships/Internship/internship.html']
      ];
      for (const row of rows) {
        const type = types.find(([key]) => row[key] != null);
        const card = document.createElement('article');
        card.className = 'profile-activity-card';
        const info = document.createElement('small');
        info.textContent = [type?.[1], 'طلب رقم ' + row.orderId,
          row.createdAt && date.format(new Date(row.createdAt))].filter(Boolean).join(' · ');
        const title = document.createElement('h3');
        title.dataset.userContent = '';
        title.textContent = row.title;
        const amount = document.createElement('p');
        amount.className = 'profile-activity-state';
        amount.textContent = 'تم الدفع · ' + price.format(row.price);
        card.append(info, title, amount);
        if (type && row.available) {
          const link = document.createElement('a');
          const url = new URL('../../' + type[2], location.href);
          url.searchParams.set('id', row[type[0]]);
          url.searchParams.set('theme', document.documentElement.dataset.theme || 'light');
          link.href = url.href;
          link.className = 'details-link';
          link.textContent = row.courseId ? 'متابعة التعلّم ←' : row.eventId ? 'عرض الفعالية ←' : 'عرض التدريب ←';
          card.append(link);
        } else {
          card.append('غير متاح حاليًا');
        }
        list.append(card);
      }
      status.textContent = rows.length ? 'مشترياتك المؤكدة، من الأحدث إلى الأقدم.' : 'لا توجد مشتريات مدفوعة بعد.';
    } catch {
      status.textContent = 'تعذّر تحميل المشتريات. أعد فتح التبويب للمحاولة مجددًا.';
    }
  }

  loadPurchases();
})();
