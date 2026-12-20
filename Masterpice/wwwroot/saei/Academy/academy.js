document.querySelectorAll('form').forEach((form) => (form.autocomplete = 'off'));
// Fixed examples for this screen.
const courses = window.OfoqCourses;

(function () {
  let store = OfoqLearning.create(courses);
  const get = (id) => document.getElementById(id);
  const labels = {
    development: 'التطوير',
    design: 'التصميم',
    marketing: 'التسويق',
    career: 'المهارات المهنية',
    beginner: 'مبتدئ',
    intermediate: 'متوسط',
    path: 'مسار تعلّم'
  };
  const requestedLibrary = new URLSearchParams(location.search).get('library');
  let library = ['overview', 'enrolled', 'wishlist'].includes(requestedLibrary)
    ? requestedLibrary
    : 'all';
  function node(tag, text, className) {
    const element = document.createElement(tag);
    if (text !== undefined) element.textContent = text;
    if (className) element.className = className;
    return element;
  }
  function button(text, action, className = 'learn-primary') {
    const element = node('button', text, className);
    element.type = 'button';
    element.addEventListener('click', action);
    return element;
  }
  function card(course) {
    const owned = store.has(course.id),
      article = node('article', undefined, 'course-card'),
      cover = node('a', undefined, 'course-cover');
    article.ofoqDetails = course;
    article.dataset.course = course.id;
    cover.href = OfoqLearning.url(course.id);
    cover.setAttribute('aria-label', 'تفاصيل ' + course.title);
    const image = node('img');
    image.src = course.coverImage?.url || OfoqLearning.cover(course.id);
    image.alt = '';
    image.width = 800;
    image.height = 450;
    image.loading = 'lazy';
    cover.append(image);
    const body = node('div', undefined, 'course-body'),
      title = node('h2'),
      link = node('a', course.title);
    link.href = cover.href;
    title.append(link);
    const owner = node('a', course.instructor, 'course-instructor');
    const publisher = OfoqPublishers.forRecord('course', course);
    if (publisher.id) owner.href = OfoqPublishers.url('Profile', publisher.id);
    const badge = node('span', course.price ? 'تعلّم عملي' : 'دورة مجانية', 'learning-badge');
    const meta = node(
      'p',
      course.hours +
        ' ساعة · ' +
        course.syllabus.length +
        ' دروس تفاعلية · ' +
        labels[course.level],
      'course-meta'
    );
    const price = node('strong', course.price ? '$' + course.price : 'مجاني', 'course-price');
    const actions = node('div', undefined, 'course-actions');
    actions.append(price);
    actions.append(
      button(owned ? 'متابعة التعلّم ←' : course.price ? 'اشترِ الآن' : 'التحق مجانًا', async () => {
        if (owned) location.assign(cover.href);
        else if (course.price) store.checkout([course.id], () => location.assign(cover.href));
        else {
          if (!await store.enroll([course.id])) return;
          location.assign(cover.href);
        }
      })
    );
    const wish = button(
      store.state.wishlist.includes(course.id) ? '♥' : '♡',
      () => {
        store.toggle('wishlist', course.id);
        render();
      },
      'learn-wish'
    );
    wish.setAttribute('aria-label', 'المفضلة: ' + course.title);
    wish.setAttribute('aria-pressed', String(store.state.wishlist.includes(course.id)));
    actions.append(wish);
    if (!owned && course.price) {
      const inCart = store.state.cart.includes(course.id);
      const cartButton = button(
        inCart ? '✓ في السلة · إزالة' : 'إضافة إلى السلة',
        () => {
          store.toggle('cart', course.id);
          render();
          document
            .querySelector('[data-course="' + course.id + '"] .course-add-cart')
            ?.focus({ preventScroll: true });
        },
        'learn-secondary course-add-cart'
      );
      cartButton.setAttribute(
        'aria-label',
        (inCart ? 'إزالة من السلة: ' : 'إضافة إلى السلة: ') + course.title
      );
      cartButton.setAttribute('aria-pressed', String(inCart));
      actions.append(cartButton);
    }
    const summary = node('p', course.description, 'course-summary');
    body.append(title, badge, summary, owner, meta);
    if (owned) {
      const progress = node('progress');
      progress.max = 100;
      progress.value = store.percent(course.id);
      progress.setAttribute('aria-label', 'تقدّمك في ' + course.title);
      body.append(progress, node('small', store.percent(course.id) + '% مكتمل'));
    }
    article.append(cover, body, actions);
    return article;
  }
  function renderOverview() {
    const enrolled = courses.filter((course) => store.has(course.id));
    const completed = enrolled.filter((course) => store.percent(course.id) === 100);
    const lessonTotal = enrolled.reduce((sum, course) => sum + course.syllabus.length, 0);
    const finished = enrolled.reduce(
      (sum, course) => sum + store.state.progress[course.id].length,
      0
    );
    const percent = lessonTotal ? Math.round((finished / lessonTotal) * 100) : 0;
    const summary = store.cartSummary(store.state.cart);
    const metrics = [
      ['دوراتي', enrolled.length, 'دورات التحقت بها'],
      ['التقدّم العام', percent + '%', finished + ' من ' + lessonTotal + ' دروس'],
      ['دورات مكتملة', completed.length, 'إنجازاتك حتى الآن'],
      ['في السلة', summary.items.length, '$' + summary.total.toFixed(2) + ' إجمالي السلة']
    ];
    get('overviewMetrics').replaceChildren(
      ...metrics.map(([label, value, hint]) => {
        const item = node('article', undefined, 'overview-metric');
        item.append(node('span', label), node('strong', value), node('small', hint));
        return item;
      })
    );
    const inProgress = [...enrolled].sort(
      (a, b) => Number(store.percent(a.id) === 100) - Number(store.percent(b.id) === 100)
    );
    get('overviewCourses').replaceChildren(...inProgress.map(card));
    get('overviewEmpty').hidden = enrolled.length > 0;
    function miniCard(course) {
      const link = node('a', undefined, 'overview-mini-course');
      link.href = OfoqLearning.url(course.id);
      const image = node('img');
      image.src = course.coverImage?.url || OfoqLearning.cover(course.id);
      image.alt = '';
      image.width = 80;
      image.height = 45;
      const info = node('span');
      info.append(
        node('strong', course.title),
        node('small', course.price ? '$' + course.price : 'مجاني')
      );
      link.append(image, info);
      return link;
    }
    get('overviewCartItems').replaceChildren(...summary.items.map(miniCard));
    if (!summary.items.length)
      get('overviewCartItems').append(node('p', 'ما في دورات بالسلة حاليًا.', 'overview-hint'));
    get('overviewCartTotal').textContent = '$' + summary.total.toFixed(2);
    const wishlist = courses.filter((course) => store.state.wishlist.includes(course.id));
    get('overviewWishlist').replaceChildren(...wishlist.slice(0, 3).map(miniCard));
    if (!wishlist.length)
      get('overviewWishlist').append(
        node('p', 'احفظ الدورات اللي تهمّك لتعود لها لاحقًا.', 'overview-hint')
      );
  }
  function render() {
    get('academyOverview').hidden = library !== 'overview';
    get('catalogWorkspace').hidden = library === 'overview';
    if (library === 'overview') renderOverview();
    const query = get('searchQuery').value.trim().toLowerCase(),
      category = get('category').value,
      level = get('level').value,
      format = get('format').value,
      price = get('price').value;
    const items = courses.filter((course) => {
      if (library === 'enrolled' && !store.has(course.id)) return false;
      if (library === 'wishlist' && !store.state.wishlist.includes(course.id)) return false;
      return (
        (!query ||
          [course.title, course.description, course.instructor, ...course.syllabus]
            .join(' ')
            .toLowerCase()
            .includes(query)) &&
        (!category || course.category === category) &&
        (!level || course.level === level) &&
        (!format || course.format === format) &&
        (price !== 'free' || course.price === 0) &&
        (price !== 'paid' || course.price > 0)
      );
    });
    if (get('sortBy').value === 'duration') items.sort((a, b) => a.hours - b.hours);
    if (get('sortBy').value === 'price') items.sort((a, b) => a.price - b.price);
    get('courseList').replaceChildren(...items.map(card));
    const emptyState = get('emptyState');
    emptyState.hidden = items.length > 0;
    const hasCourses = courses.length > 0;
    emptyState.querySelector('h2').textContent = window.OfoqFrontend.catalogErrors?.has('courses') ? 'تعذّر تحميل الدورات حاليًا' : hasCourses ? 'لا توجد مسارات مطابقة' : 'لا توجد دورات منشورة حاليًا';
    emptyState.querySelector('p').hidden = !hasCourses;
    get('resetEmpty').hidden = !hasCourses;
    get('resultCount').textContent = items.length + ' دورات';
    get('learningCount').textContent = store.state.enrolled.length;
    get('wishCount').textContent = store.state.wishlist.length;
    get('cartCount').textContent = store.state.cart.length;
    get('academyCartCount').textContent = store.state.cart.length;
    get('featuredWishCount').textContent = store.state.wishlist.length;
    get('academyCartButton').setAttribute(
      'aria-label',
      'فتح سلة مشتريات الأكاديمية، ' + store.state.cart.length + ' دورات'
    );
    get('featuredWishlist').setAttribute(
      'aria-label',
      'عرض المفضلة، ' + store.state.wishlist.length + ' دورات'
    );
    document
      .querySelectorAll('[data-library]')
      .forEach((element) =>
        element.setAttribute('aria-pressed', String(element.dataset.library === library))
      );
  }
  function clear() {
    get('filterForm').reset();
    get('searchForm').reset();
    render();
  }
  for (const id of ['filterForm', 'searchForm'])
    get(id).addEventListener('submit', (event) => {
      event.preventDefault();
      render();
    });
  for (const id of ['category', 'level', 'format', 'price', 'sortBy'])
    get(id).addEventListener('change', render);
  get('searchQuery').addEventListener('input', render);
  get('clearFilters').addEventListener('click', clear);
  get('resetEmpty').addEventListener('click', clear);
  document.querySelectorAll('[data-library]').forEach((element) =>
    element.addEventListener('click', () => {
      library = element.dataset.library;
      render();
    })
  );
  get('overviewDiscover').addEventListener('click', () => {
    library = 'all';
    clear();
  });
  get('overviewViewWishlist').addEventListener('click', () => {
    library = 'wishlist';
    clear();
  });
  get('featuredWishlist').addEventListener('click', () => {
    library = 'wishlist';
    clear();
    get('trainingCourses').scrollIntoView({
      behavior: matchMedia('(prefers-reduced-motion: reduce)').matches ? 'instant' : 'smooth'
    });
  });
  get('year').textContent = new Date().getFullYear();
  const refresh = () => {
    store = OfoqLearning.create(courses);
    render();
  };
  addEventListener('pageshow', refresh);
  addEventListener('storage', (event) => {
    if (event.key === 'ofoq-learning-v1') refresh();
  });
  render();
})();
