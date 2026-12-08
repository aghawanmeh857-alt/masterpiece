(() => {
  const checkoutUrl = new URL('../../checkout/', document.currentScript.src);
  const dialog = document.createElement('dialog');
  dialog.className = 'payment-dialog';
  dialog.id = 'paymentDialog';
  dialog.setAttribute('aria-labelledby', 'paymentTitle');
  dialog.setAttribute('aria-describedby', 'paymentNotice');
  dialog.innerHTML = `
    <div class="payment-heading">
      <h2 id="paymentTitle">إتمام الدفع التجريبي عبر Stripe</h2>
      <button class="payment-close" type="button" aria-label="إغلاق نافذة الدفع">×</button>
    </div>
    <div class="payment-summary">
      <div><span id="paymentKind"></span><h3 id="paymentItem"></h3></div>
      <div class="payment-total"><span>إجمالي الطلب</span><strong id="paymentAmount">—</strong></div>
    </div>
    <p id="paymentNotice" class="payment-notice">بتفتح صفحة Stripe في تبويب منفصل. استخدم بطاقة الاختبار بدون خصم أي مبلغ.</p>
    <p id="paymentStatus" class="payment-status" role="status" hidden></p>
    <div class="payment-actions">
      <a class="payment-continue" id="stripeCheckoutLink" target="_blank" rel="noopener noreferrer" hidden>افتح Stripe</a>
      <button class="payment-continue" type="button" disabled>جهّز صفحة Stripe</button>
      <button class="payment-cancel" type="button">إغلاق</button>
    </div>`;
  document.body.append(dialog);

  const get = (id) => dialog.querySelector('#' + id);
  const submit = dialog.querySelector('button.payment-continue');
  const stripeLink = get('stripeCheckoutLink');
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

  async function request(action, body) {
    const options = { cache: 'no-store', headers: { Accept: 'application/json' } };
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
    stripeLink.hidden = true;
    stripeLink.removeAttribute('href');
    get('paymentAmount').textContent = '—';
    submit.textContent = 'جهّز صفحة Stripe';
    submit.disabled = true;
    showStatus('جارٍ التأكد من السعر…');
    try {
      const totals = await request('stripe/quote', { items: current.items });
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
    access: (kind, id) => request("access/" + encodeURIComponent(kind) + "/" + encodeURIComponent(id)),
    applyForTraining: (id, details) => request("training/" + encodeURIComponent(id) + "/apply", details)
  };

  submit.addEventListener('click', async () => {
    const current = active;
    if (!current?.totals || submit.disabled) return;
    submit.disabled = true;
    showStatus(current.submitted ? 'جارٍ الاستعلام…' : 'جارٍ إرسال الطلب…');

    try {
      const result = current.submitted
        ? await request('stripe/verify/' + current.orderId, {})
        : await request('stripe/start', { items: current.items, ...current.totals });
      if (active !== current || !dialog.open) return;
      current.orderId = result.orderId;
      current.submitted = true;
      if (result.checkoutUrl) {
        stripeLink.href = result.checkoutUrl;
        stripeLink.hidden = false;
      }
      if (result.confirmed) {
        showStatus('تم تأكيد الطلب التجريبي رقم ' + result.orderId + '.');
        submit.textContent = 'تم تأكيد الدفع التجريبي';
        stripeLink.hidden = true;
        console.info('Stripe sandbox confirmed. Order:', result.orderId);
        window.dispatchEvent(new Event('saei:checkout-confirmed'));
        current.onConfirmed?.();
        return;
      }
      showStatus('الطلب رقم ' + result.orderId + ' بانتظار التأكيد. بعد الدفع ارجع واضغط التحقق.');
    } catch (error) {
      if (active !== current || !dialog.open) return;
      showStatus(error.message + (current.orderId ? ' رقم الطلب ' + current.orderId + '.' : ''));
    }

    submit.textContent = current.submitted ? 'التحقق من الدفع' : 'إعادة المحاولة';
    submit.disabled = false;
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
    const opener = active?.opener;
    active = null;
    if (opener?.isConnected && opener.getClientRects().length) opener.focus();
  });
})();
