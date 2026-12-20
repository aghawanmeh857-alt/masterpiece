(() => {
  const checkoutUrl = new URL('../../checkout/', document.currentScript.src);
  const dialog = document.createElement('dialog');
  dialog.className = 'payment-dialog';
  dialog.id = 'paymentDialog';
  dialog.setAttribute('aria-labelledby', 'paymentTitle');
  dialog.setAttribute('aria-describedby', 'paymentNotice');
  dialog.innerHTML = `
    <div class="payment-heading">
      <h2 id="paymentTitle">إتمام الدفع عبر PayPal</h2>
      <button class="payment-close" type="button" aria-label="إغلاق نافذة الدفع">×</button>
    </div>
    <div class="payment-summary">
      <div><span id="paymentKind"></span><h3 id="paymentItem"></h3></div>
      <div class="payment-total"><span>إجمالي الطلب</span><strong id="paymentAmount">—</strong></div>
    </div>
    <p id="paymentNotice" class="payment-notice">الدفع عبر PayPal Sandbox تجريبي. لن يُخصم مبلغ حقيقي.</p>
    <p id="paymentStatus" class="payment-status" role="status" hidden></p>
    <div class="payment-actions">
      <a class="payment-continue" id="paypalCheckoutLink" target="_blank" rel="noopener noreferrer" hidden>افتح PayPal</a>
      <button class="payment-continue" type="button" disabled>PayPal</button>
      <button class="payment-cancel" type="button">إغلاق</button>
    </div>`;
  document.body.append(dialog);

  const get = (id) => dialog.querySelector('#' + id);
  const submit = dialog.querySelector('button.payment-continue');
  const paypalLink = get('paypalCheckoutLink');
  let active;

  function showStatus(message) {
    get('paymentStatus').hidden = !message;
    get('paymentStatus').textContent = message;
  }

  function showTotals(totals) {
    get('paymentAmount').textContent = formatCurrency(totals.amountUsd);
  }

  function formatCurrency(value) {
    return new Intl.NumberFormat('ar-JO', {
      style: 'currency', currency: 'USD', minimumFractionDigits: 2, maximumFractionDigits: 2
    }).format(value);
  }

  async function request(action, body, keepalive = false) {
    const options = { cache: 'no-store', keepalive, headers: { Accept: 'application/json' } };
    if (body) {
      options.method = 'POST';
      options.headers['Content-Type'] = 'application/json';
      options.headers.RequestVerificationToken = window.OfoqFrontend.user.requestToken;
      options.body = JSON.stringify(body);
    }

    const response = await fetch(new URL(action, checkoutUrl), options);
    const data = await response.json().catch(() => ({}));
    if (!response.ok || response.redirected) {
      throw Object.assign(new Error(data.error || 'تعذّر الاتصال بالدفع. حدّث الصفحة وحاول مجددًا.'), { data });
    }
    return data;
  }

  async function quote(current) {
    current.totals = null;
    current.submitted = false;
    current.orderId = null;
    paypalLink.hidden = true;
    paypalLink.removeAttribute('href');
    get('paymentAmount').textContent = '—';
    submit.textContent = 'PayPal';
    submit.disabled = true;
    showStatus('جارٍ التأكد من السعر…');
    try {
      const totals = await request('paypal/quote', { items: current.items });
      if (active !== current || !dialog.open) return;
      current.totals = totals;
      showTotals(totals);
      showStatus('');
      submit.disabled = false;
    } catch (error) {
      if (active === current && dialog.open) showStatus(error.message);
    }
  }

  async function open({ title, kind, items, onConfirmed, opener = document.activeElement }) {
    if (!window.OfoqFrontend.requireLogin() || dialog.open) return;
    const current = { opener, onConfirmed, items: items.map((item) => ({ kind: item.kind, id: Number(item.id) })) };
    active = current;
    get('paymentKind').textContent = kind || '';
    get('paymentItem').textContent = title;
    dialog.showModal();
    await quote(current);
  }


  window.OfoqPayment = {
    open,
    courseContent: (id) => request("course/" + encodeURIComponent(id)),
    courseProgress: id => request("course/" + encodeURIComponent(id) + "/progress"),
    saveCourseProgress: (id, lessonId, change) =>
      request("course/" + encodeURIComponent(id) + "/progress/" + encodeURIComponent(lessonId), change, true),
    access: (kind, id) => request("access/" + encodeURIComponent(kind) + "/" + encodeURIComponent(id)),
    applyForTraining: (id, details) => request("training/" + encodeURIComponent(id) + "/apply", details)
  };

  // A browser returning from PayPal only triggers a check. The server verifies the capture.
  function checkOnReturn() {
    if (active?.submitted && dialog.open && !document.hidden && !submit.disabled) submit.click();
  }
  window.addEventListener('focus', checkOnReturn);
  document.addEventListener('visibilitychange', checkOnReturn);

  function scheduleCheck(current) {
    clearTimeout(current.timer);
    if (Date.now() >= current.deadline) return;
    current.timer = setTimeout(() => {
      if (active === current && dialog.open && !submit.disabled) submit.click();
    }, current.delay);
    current.delay = Math.min(current.delay * 1.5, 30000);
  }

  submit.addEventListener('click', async () => {
    const current = active;
    if (!current?.totals || submit.disabled) return;
    clearTimeout(current.timer);
    const checkoutTab = current.submitted ? null : window.open('about:blank', '_blank');
    if (checkoutTab) checkoutTab.opener = null;
    submit.disabled = true;
    showStatus(current.submitted ? 'جارٍ الاستعلام…' : 'جارٍ إرسال الطلب…');

    try {
      const result = current.submitted
        ? await request('paypal/verify/' + current.orderId, {})
        : await request('paypal/start', { items: current.items, ...current.totals });
      if (active !== current || !dialog.open) {
        checkoutTab?.close();
        return;
      }
      if (!current.submitted) {
        current.deadline = Date.now() + 15 * 60 * 1000;
        current.delay = 4000;
      }
      current.orderId = result.orderId;
      current.submitted = true;
      if (result.checkoutUrl) {
        paypalLink.href = result.checkoutUrl;
        paypalLink.hidden = false;
        if (checkoutTab && !checkoutTab.closed) checkoutTab.location.replace(result.checkoutUrl);
      } else {
        checkoutTab?.close();
      }
      if (result.confirmed) {
        showStatus('تم تأكيد الطلب رقم ' + result.orderId + '.');
        submit.textContent = 'تم تأكيد الدفع';
        paypalLink.hidden = true;
        console.info('PayPal Sandbox confirmed. Order:', result.orderId);
        current.submitted = false;
        dialog.close();
        window.dispatchEvent(new CustomEvent('saei:checkout-confirmed', { detail: current.items }));
        current.onConfirmed?.('PayPal');
        if (!current.onConfirmed && current.items.length === 1) {
          const { kind, id } = current.items[0];
          const routes = {
            courses: 'Academy/Course/course.html',
            events: 'Events/Event/event.html',
            internships: 'Internships/Internship/internship.html'
          };
          const target = new URL('../saei/' + routes[kind], checkoutUrl);
          target.searchParams.set('id', id);
          if (location.pathname !== target.pathname || new URLSearchParams(location.search).get('id') !== String(id))
            location.assign(target.href);
        }
        return;
      }
      showStatus('الطلب رقم ' + result.orderId + ' بانتظار التأكيد. سيفتح المحتوى تلقائيًا بعد تأكيد الدفع.');
    } catch (error) {
      checkoutTab?.close();
      if (active !== current || !dialog.open) return;
      showStatus(error.message + (current.orderId ? ' رقم الطلب ' + current.orderId + '.' : ''));
    }

    submit.textContent = current.submitted ? 'التحقق من الدفع' : 'إعادة المحاولة';
    submit.disabled = false;
    if (current.submitted) scheduleCheck(current);
  });

  document.addEventListener('click', (event) => {
    const button = event.target.closest('button[data-payment-title]');
    if (!button) return;
    event.preventDefault();
    const options = {
      title: button.dataset.paymentTitle,
      kind: button.dataset.paymentKind,
      items: [{
        kind: button.dataset.paymentType || 'events',
        id: button.dataset.paymentId || button.closest('[data-item]')?.dataset.item
      }],
      opener: button
    };
    const modal = button.closest('.modal.show');
    if (modal && window.bootstrap) {
      modal.addEventListener('hidden.bs.modal', () => open(options), { once: true });
      window.bootstrap.Modal.getInstance(modal).hide();
    } else open(options);
  });

  for (const button of dialog.querySelectorAll('.payment-close, .payment-cancel')) {
    button.addEventListener('click', () => dialog.close());
  }
  dialog.addEventListener('close', () => {
    clearTimeout(active?.timer);
    const opener = active?.opener;
    active = null;
    if (opener?.isConnected && opener.getClientRects().length) opener.focus();
  });
})();
