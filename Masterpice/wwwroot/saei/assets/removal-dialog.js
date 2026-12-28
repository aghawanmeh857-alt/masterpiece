// The member and company version of Views/Shared/_ContentRemoval.cshtml.
(() => {
  const labels = {
    'سجل النشاط': 'Activity entries', 'طلبات المشاريع': 'Project applications', 'طلبات الوظائف': 'Job applications',
    'طلبات التدريب': 'Internship applications', 'المفضلة': 'Favorites', 'عناصر السلة': 'Cart items',
    'التعليقات': 'Comments', 'الملفات الخاصة': 'Own files', 'الملفات المشتركة': 'Shared files',
    'بنود الطلبات المحفوظة': 'Order items kept', 'المحادثات المحفوظة': 'Conversations kept'
  };
  const copy = {
    ar: {
      heading: 'ما الذي سيُحذف؟', intro: 'سيُحذف هذا المحتوى نهائيًا مع السجلات التالية. لا يمكن التراجع عن الحذف.',
      kept: 'السجلات المحفوظة', keptIntro: 'ستبقى حسابات المستخدمين والشركات والمحادثات والسجلات المالية محفوظة.',
      confirm: 'أفهم أثر الحذف وأؤكد المتابعة.', remove: 'حذف نهائي', cancel: 'إلغاء',
      failed: 'تعذّر إتمام الحذف. راجع الأعداد وحاول مرة ثانية.'
    },
    en: {
      heading: 'What will be deleted?', intro: 'This content will be permanently deleted along with the following records. This cannot be undone.',
      kept: 'Records that will be kept', keptIntro: 'User and company accounts, conversations and financial records will be kept.',
      confirm: 'I understand the effect of deletion and confirm.', remove: 'Delete permanently', cancel: 'Cancel',
      failed: 'Deletion was not completed. Review the counts and try again.'
    }
  };

  function element(tag, text) {
    const node = document.createElement(tag);
    if (text != null) node.textContent = text;
    return node;
  }

  // Resolves true once the server confirms the deletion and false when the user cancels.
  async function open({ english, dark, load, remove }) {
    let info = await load();
    const words = copy[english ? 'en' : 'ar'];
    const dialog = element('dialog');
    dialog.className = 'removal-dialog';
    dialog.lang = english ? 'en' : 'ar';
    dialog.dir = english ? 'ltr' : 'rtl';
    dialog.dataset.theme = dark ? 'dark' : 'light';
    dialog.setAttribute('translate', 'no');
    dialog.setAttribute('aria-labelledby', 'removalDialogTitle');

    const title = element('h2');
    title.dir = 'auto';
    const heading = element('h3', words.heading);
    heading.id = 'removalDialogTitle';
    const details = element('ul'), kept = element('ul');
    const impact = element('section');
    impact.append(heading, element('p', words.intro), details, element('h4', words.kept), element('p', words.keptIntro), kept);
    const alert = element('p');
    alert.setAttribute('role', 'alert');
    const form = element('form');
    const check = element('input');
    check.type = 'checkbox';
    check.required = true;
    const agreement = element('label');
    agreement.append(check, element('span', words.confirm));
    const submit = element('button', words.remove);
    submit.type = 'submit';
    const cancel = element('button', words.cancel);
    cancel.type = 'button';
    const actions = element('footer');
    actions.append(submit, cancel);
    form.append(agreement, actions);
    dialog.append(title, impact, alert, form);

    const rows = (list, values) => list.replaceChildren(...values.map((row) => {
      const item = element('li');
      item.append(element('span', english ? labels[row.label] || row.label : row.label), element('strong', row.count));
      return item;
    }));
    const show = () => {
      title.textContent = info.title;
      rows(details, info.details);
      rows(kept, info.kept);
      check.checked = false;
      submit.disabled = true;
    };
    show();
    check.addEventListener('change', () => { submit.disabled = !check.checked; });

    return new Promise((resolve) => {
      let busy = false, removed = false;
      cancel.addEventListener('click', () => dialog.close());
      dialog.addEventListener('cancel', (event) => { if (busy) event.preventDefault(); });
      dialog.addEventListener('close', () => { dialog.remove(); resolve(removed); });
      form.addEventListener('submit', async (event) => {
        event.preventDefault();
        if (busy || !check.checked) return;
        busy = submit.disabled = cancel.disabled = check.disabled = true;
        alert.textContent = '';
        try {
          await remove(info.stamp);
          removed = true;
          dialog.close();
        } catch (error) {
          alert.textContent = english ? words.failed : error.message || words.failed;
          try { info = await load(); } catch {}
          show();
        } finally {
          busy = cancel.disabled = check.disabled = false;
        }
      });
      document.body.append(dialog);
      dialog.showModal();
    });
  }

  window.SaeiRemovalDialog = { open };
})();
