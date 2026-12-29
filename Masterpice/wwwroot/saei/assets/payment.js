(() => {
  const checkoutUrl = new URL('../../checkout/', document.currentScript.src);
  const dialog = document.createElement('dialog');
  dialog.id = 'paymentDialog';
  dialog.className = 'payment-dialog';
  dialog.setAttribute('aria-labelledby', 'paymentTitle');
  dialog.innerHTML = `
    <div class="payment-heading"><h2 id="paymentTitle">ملخّص الطلب</h2>
      <button class="payment-close" type="button" aria-label="إغلاق">×</button></div>
    <div class="payment-summary"><h3 id="paymentItem"></h3>
      <div class="payment-total"><span>الإجمالي</span><strong dir="ltr" id="paymentAmount"></strong></div>
    </div><div class="paypal-host"></div>`;
  document.body.append(dialog);
  dialog.querySelector('.payment-close').onclick = () => dialog.close();

  const terms = document.createElement('dialog');
  terms.className = 'payment-dialog payment-terms';
  terms.setAttribute('aria-labelledby', 'termsTitle');
  terms.innerHTML = `<form method="dialog"><div class="payment-heading">
    <h2 id="termsTitle">الشروط والأحكام</h2><button class="payment-close" aria-label="إغلاق">×</button></div>
    <p id="termsMessage"></p></form>`;
  document.body.append(terms);
  const conditions = 'الدفع تجريبي عبر PayPal Sandbox بالدولار الأمريكي. لن تُخصم أموال حقيقية. يتفعّل الطلب بعد تأكيد الدفع من PayPal.';
  function showTerms(message) {
    terms.querySelector('p').textContent = message;
    if (!terms.open) terms.showModal();
  }

  let sdk;
  function loadPayPal(clientId) {
    if (sdk) return sdk;
    sdk = new Promise((resolve, reject) => {
      const script = document.createElement('script');
      script.src = 'https://www.paypal.com/sdk/js?' + new URLSearchParams({
        'client-id': clientId, currency: 'USD', intent: 'capture', components: 'buttons',
        'disable-funding': 'paylater,venmo,credit', locale: 'en_US'
      });
      script.onload = () => window.paypal?.Buttons ? resolve(window.paypal) : reject();
      script.onerror = () => reject();
      document.head.append(script);
    }).catch(() => {
      sdk = null;
      throw new Error('تعذّر تحميل الأزرار. يمكنك المتابعة من زر الدفع.');
    });
    return sdk;
  }

  const sessions = new WeakMap();
  function cleanup(host) {
    const old = sessions.get(host);
    sessions.delete(host);
    clearTimeout(old?.timer);
    old?.buttons?.close().catch(() => {});
    host.replaceChildren();
  }

  async function mount(host, options) {
    cleanup(host);
    const items = options.items.map(item => ({ kind: item.kind, id: Number(item.id) }));
    const session = {};
    sessions.set(host, session);
    const live = () => sessions.get(host) === session;
    host.innerHTML = `
      <div class="payment-consent"><label><input type="checkbox"> أوافق على شروط الدفع</label>
        <button type="button" class="read-terms">(قراءة)</button></div>
      <button class="pay-now" type="button" disabled>الدفع</button>
      <div class="paypal-buttons" dir="ltr"></div>
      <p class="payment-status" role="status">جارٍ التحقق من السعر…</p>
      <small>PayPal Sandbox · دفع تجريبي فقط</small>`;
    const consent = host.querySelector('input');
    const pay = host.querySelector('.pay-now');
    const status = host.querySelector('.payment-status');
    const buttons = host.querySelector('.paypal-buttons');
    host.querySelector('.read-terms').onclick = () => showTerms(conditions);
    let busy = false;
    let order;
    let amountUsd;
    let lastError;
    function allowed() {
      if (busy || !live()) return false;
      if (consent.checked) return true;
      showTerms('يرجى قبول شروط الدفع قبل المتابعة.');
      return false;
    }
    function lock(value) {
      busy = value;
      pay.disabled = consent.disabled = value;
      options.onBusy?.(value);
    }
    function reset(message) {
      if (!live()) return;
      clearTimeout(session.timer);
      lock(false);
      status.textContent = message;
    }
    async function start() {
      if (!live() || busy || !consent.checked) throw new Error('تعذّر بدء الدفع.');
      lock(true);
      lastError = '';
      status.textContent = 'جارٍ فتح PayPal…';
      try {
        order = await request('paypal/start', { items, amountUsd });
        if (!live()) throw new Error('تغيّر الطلب.');
        return order.paypalOrderId;
      } catch (error) {
        lastError = error.message;
        reset(lastError);
        throw error;
      }
    }
    async function verify(attempt = 0) {
      if (!live() || !order || session.finished) return;
      status.textContent = 'جارٍ تأكيد الدفع مع PayPal…';
      let result;
      try {
        result = await request('paypal/verify/' + order.orderId, {});
      } catch (error) {
        if (attempt >= 5) return reset(error.message);
      }
      if (!live() || session.finished) return;
      if (!result?.confirmed) {
        if (attempt >= 5) return reset('لم يتأكد الدفع بعد. يمكنك إعادة المحاولة.');
        session.timer = setTimeout(() => verify(attempt + 1), 2500);
        return;
      }
      session.finished = true;
      lock(false);
      status.textContent = 'تم تأكيد الدفع.';
      if (dialog.contains(host)) dialog.close();
      // Reload the shared session so every section sees the confirmed order and updated cart.
      const profile = new URL('../saei/Account/Profile/profile.html?section=purchases#purchases', checkoutUrl);
      window.top.location.replace(profile.href);
    }
    // Hosted checkout remains available if the SDK is blocked.
    pay.onclick = async () => {
      if (!allowed()) return;
      const popup = window.open('about:blank', '_blank', 'popup,width=500,height=700,left=' +
        Math.round(window.screenX + (window.outerWidth - 500) / 2) + ',top=' +
        Math.max(0, Math.round(window.screenY + (window.outerHeight - 700) / 2)));
      if (!popup) return reset('اسمح بالنوافذ المنبثقة ثم أعد المحاولة.');
      popup.opener = null;
      try {
        await start();
        if (!order.checkoutUrl) {
          popup.close();
          return verify();
        }
        popup.location.replace(order.checkoutUrl);
        status.textContent = 'أكمل الدفع في نافذة PayPal.';
        const poll = async () => {
          if (!live()) return;
          if (popup.closed) return verify();
          try {
            const result = await request('paypal/verify/' + order.orderId, {});
            if (result.confirmed) {
              popup.close();
              return verify();
            }
          } catch { /* The server also rechecks pending payments. */ }
          if (live()) session.timer = setTimeout(poll, 5000);
        };
        session.timer = setTimeout(poll, 4000);
      } catch (error) {
        popup.close();
        reset(error.message);
      }
    };

    try {
      const quote = await request('paypal/quote', { items });
      if (!live()) return;
      amountUsd = quote.amountUsd;
      if (options.amount != null && Math.round(options.amount * 100) !== Math.round(amountUsd * 100))
        throw new Error('تغيّر سعر الطلب. حدّث الصفحة قبل الدفع.');
      if (dialog.contains(host)) dialog.querySelector('#paymentAmount').textContent = '$' + amountUsd.toFixed(2);
      pay.disabled = false;
      status.textContent = '';
      const paypal = await loadPayPal(quote.clientId);
      if (!live()) return;
      session.buttons = paypal.Buttons({
        style: { layout: 'vertical', color: 'gold', shape: 'rect', label: 'paypal', height: 44 },
        onClick: (_, actions) => allowed() ? actions.resolve() : actions.reject(),
        createOrder: start,
        onApprove: data => {
          if (!order || data.orderID !== order.paypalOrderId) return reset('تعذّر مطابقة طلب الدفع.');
          return verify();
        },
        onCancel: () => reset('أُلغيت عملية الدفع. بإمكانك المحاولة مجددًا.'),
        onError: () => reset(lastError || 'تعذّر فتح PayPal. أعد المحاولة من زر الدفع.')
      });
      await session.buttons.render(buttons);
    } catch (error) {
      if (live()) status.textContent = error.message || 'تعذّر تحميل PayPal.';
    }
  }

  function open(options) {
    if (!window.OfoqFrontend.requireLogin() || dialog.open) return;
    dialog.querySelector('#paymentItem').textContent = options.title;
    dialog.querySelector('#paymentAmount').textContent = '—';
    dialog.showModal();
    return mount(dialog.querySelector('.paypal-host'), options);
  }
  dialog.addEventListener('close', () => cleanup(dialog.querySelector('.paypal-host')));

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
      throw Object.assign(new Error(data.error || window.SaeiRefusal(response.status) || 'تعذّر الاتصال بالدفع. حدّث الصفحة وحاول مجددًا.'), { data });
    }
    return data;
  }

  window.OfoqPayment = {
    open, mount, cleanup,
    courseContent: (id) => request("course/" + encodeURIComponent(id)),
    courseProgress: id => request("course/" + encodeURIComponent(id) + "/progress"),
    saveCourseProgress: (id, lessonId, change) =>
      request("course/" + encodeURIComponent(id) + "/progress/" + encodeURIComponent(lessonId), change, true),
    access: (kind, id) => request("access/" + encodeURIComponent(kind) + "/" + encodeURIComponent(id)),
    applyForTraining: (id, details) => request("training/" + encodeURIComponent(id) + "/apply", details)
  };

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

})();
