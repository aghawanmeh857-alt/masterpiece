(() => {
  const purchases = document.createElement('section');
  purchases.id = 'profile-purchases';
  purchases.dataset.profileSection = 'purchases';
  purchases.className = 'account-panel';
  purchases.innerHTML = '<h2>مشترياتي</h2><p role="status"></p><div class="record-list"></div>';
  document.getElementById('activityTitle').closest('section').after(purchases);

  async function loadPurchases() {
    const status = purchases.querySelector('p');
    const list = purchases.querySelector('.record-list');
    list.replaceChildren();
    status.textContent = 'جارٍ تحميل المشتريات…';
    try {
      const response = await fetch(new URL('../../../checkout/purchases', location.href), {
        cache: 'no-store', redirect: 'error'
      });
      if (!response.ok) throw new Error();
      const rows = await response.json();
      const price = new Intl.NumberFormat('en-US', { style: 'currency', currency: 'USD' });
      const types = [
        ['courseId', 'دورة', 'Academy/Course/course.html'],
        ['eventId', 'فعالية', 'Events/Event/event.html'],
        ['internshipId', 'رسوم تدريب', 'Internships/Internship/internship.html']
      ];
      for (const row of rows) {
        const type = types.find(([key]) => row[key] != null);
        const { card, actions } = window.SaeiRecordCard.build({
          kind: 'purchase', title: row.title, date: row.createdAt, status: 'تم الدفع · ' + price.format(row.price),
          label: [type?.[1], 'طلب رقم ' + row.orderId].filter(Boolean).join(' · ')
        });
        if (type && row.available) {
          const link = document.createElement('a');
          const url = new URL('../../' + type[2], location.href);
          url.searchParams.set('id', row[type[0]]);
          url.searchParams.set('theme', document.documentElement.dataset.theme || 'light');
          link.href = url.href;
          link.className = 'record-action';
          link.textContent = row.courseId ? 'متابعة التعلّم ←' : row.eventId ? 'عرض الفعالية ←' : 'عرض التدريب ←';
          actions.append(link);
        } else {
          card.append(window.SaeiRecordCard.note('غير متاح حاليًا'));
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
