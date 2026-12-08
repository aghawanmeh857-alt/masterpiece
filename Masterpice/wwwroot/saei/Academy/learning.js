// Local learning prototype. No payments, credentials or server calls.
(() => {
  const base = new URL('./', document.currentScript.src);
  const key = 'ofoq-learning-v1';
  window.OfoqLearning = {
    cover(id) {
      return new URL(
        '../assets/project-covers/' +
          ({
            web: 'code',
            ux: 'mobile',
            portfolio: 'dashboard',
            react: 'dashboard',
            brand: 'marketing',
            marketing: 'marketing'
          }[id] || 'code') +
          '.svg',
        base
      ).href;
    },
    url(id) {
      const url = new URL('Course/course.html', base);
      url.searchParams.set('id', id);
      url.searchParams.set('theme', document.documentElement.dataset.theme || 'light');
      return url.href;
    },
    create(courses) {
      const catalog = new Map(courses.map((course) => [course.id, course]));
      let saved = {};
      let persistent = true;
      try {
        saved = JSON.parse(window.OfoqFrontend.memory.getItem(key) || '{}') || {};
      } catch {
        persistent = false;
      }
      const validIds = (value) =>
        Array.isArray(value) ? [...new Set(value.filter((id) => catalog.has(id)))] : [];
      const state = {
        enrolled: validIds([...(saved.enrolled || []), ...(window.OfoqFrontend.enrollments || []).map(row => row.courseId)]),
        cart: validIds(saved.cart),
        wishlist: validIds(saved.wishlist),
        progress: {},
        current: {},
        notes: {}
      };
      state.cart = state.cart.filter((id) => !state.enrolled.includes(id));
      for (const course of courses) {
        const valid = (index) =>
          Number.isInteger(index) && index >= 0 && index < course.syllabus.length;
        state.progress[course.id] = Array.isArray(saved.progress?.[course.id])
          ? [...new Set(saved.progress[course.id].filter(valid))]
          : [];
        state.current[course.id] = valid(saved.current?.[course.id]) ? saved.current[course.id] : 0;
        for (let i = 0; i < course.syllabus.length; i++) {
          const note = saved.notes?.[course.id + ':' + i];
          if (typeof note === 'string') state.notes[course.id + ':' + i] = note.slice(0, 3000);
        }
      }
      function save() {
        try {
          window.OfoqFrontend.memory.setItem(key, JSON.stringify(state));
          persistent = true;
        } catch {
          persistent = false;
        }
        const notice = document.getElementById('storageNotice');
        if (notice) {
          notice.hidden = persistent;
          notice.textContent =
            'تعذّر ربط الحالة بين الصفحات؛ التغييرات الحالية متاحة في هذه الصفحة.';
        }
        window.OfoqFrontend.learning = state;
        window.OfoqFrontend.courses = courses;
        return persistent;
      }
      const store = {
        state,
        save,
        has(id) {
          return state.enrolled.includes(id);
        },
        cartSummary(selectedIds) {
          const items = state.cart.map((id) => catalog.get(id));
          const selected = new Set(validIds(selectedIds));
          const chosen = items.filter((course) => selected.has(course.id));
          const total = items.reduce((sum, course) => sum + course.price, 0);
          const selectedTotal = chosen.reduce((sum, course) => sum + course.price, 0);
          return { items, chosen, total, selectedTotal, unselectedTotal: total - selectedTotal };
        },
        toggle(list, id) {
          if (
            !['cart', 'wishlist'].includes(list) ||
            !catalog.has(id) ||
            (list === 'cart' && this.has(id))
          )
            return;
          const removing = state[list].includes(id);
          state[list] = removing
            ? state[list].filter((value) => value !== id)
            : [...state[list], id];
          save();
          window.OfoqFrontend.log?.(
            list === 'cart' ? 'cart' : 'favorite',
            (removing ? 'إزالة من ' : 'إضافة إلى ') +
              (list === 'cart' ? 'السلة: ' : 'المفضلة: ') +
              catalog.get(id).title
          );
        },
        async enroll(ids) {
          for (const id of validIds(ids)) {
            if (!await window.OfoqFrontend.persistParticipation("course", id)) return false;
          }
          for (const id of validIds(ids)) window.OfoqFrontend.enrollCourse?.(catalog.get(id));
          state.enrolled = [...new Set([...state.enrolled, ...validIds(ids)])];
          state.cart = state.cart.filter((id) => !state.enrolled.includes(id));
          save();
          return true;
        },
        complete(id, index, done = true) {
          const course = catalog.get(id);
          if (
            !course ||
            !this.has(id) ||
            !Number.isInteger(index) ||
            index < 0 ||
            index >= course.syllabus.length
          )
            return;
          const values = new Set(state.progress[id]);
          done ? values.add(index) : values.delete(index);
          state.progress[id] = [...values];
          save();
          window.OfoqFrontend.log?.(
            'progress',
            (done ? 'إكمال درس: ' : 'إلغاء إكمال درس: ') + course.title,
            String(index + 1)
          );
          const enrollment = window.OfoqFrontend.enrollments?.find(
            (row) =>
              String(row.courseId) === String(id) &&
              row.userKey === window.OfoqFrontend.person?.().userKey
          );
          if (enrollment) {
            enrollment.status = values.size === course.syllabus.length ? 'مكتملة' : 'مسجّل';
            enrollment.progress = Math.round((values.size / course.syllabus.length) * 100);
          }
        },
        percent(id) {
          const course = catalog.get(id);
          return course?.syllabus.length && this.has(id)
            ? Math.round((state.progress[id].length / course.syllabus.length) * 100)
            : 0;
        },
        remember(id, index) {
          const course = catalog.get(id);
          if (
            course &&
            this.has(id) &&
            Number.isInteger(index) &&
            index >= 0 &&
            index < course.syllabus.length
          ) {
            state.current[id] = index;
            save();
          }
        },
        note(id, index, text) {
          if (this.has(id)) {
            state.notes[id + ':' + index] = String(text).slice(0, 3000);
            return save();
          }
          return false;
        },
        async checkout(ids, onComplete) {
          const items = validIds(ids)
            .filter((id) => !this.has(id))
            .map((id) => catalog.get(id));
          if (!items.length) return;
          const amount = items.reduce((sum, item) => sum + item.price, 0);
          if (amount > 0) {
            if (!window.OfoqPayment) {
              window.alert('تعذّر فتح الدفع. حدّث الصفحة وحاول مجددًا.');
              return;
            }

            window.OfoqPayment.open({
              title: items.map((item) => item.title).join('، '),
              items: items.map((item) => ({ kind: 'courses', id: item.id })),
              kind: 'الدورات التعليمية'
            });
            return;
          }

          if (!await this.enroll(items.map((item) => item.id))) return;
          onComplete?.();
        }
      };
      save();
      return store;
    }
  };
})();
