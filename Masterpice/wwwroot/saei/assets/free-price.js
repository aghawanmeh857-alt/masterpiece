// A free / paid choice for a price field: the amount can be typed only when it is paid.
(() => {
  // Turns the amount on or off, and gives back what was typed when it is turned on again.
  function set(input, paid) {
    if (!paid && !input.disabled) {
      input.dataset.amount = input.value;
      input.value = '';
    }
    if (paid && input.disabled) input.value = input.dataset.amount || '';
    input.disabled = !paid;
    input.required = paid;
  }

  const kinds = {
    price: { label: 'نوع السعر', free: 'مجاني', paid: 'مدفوع' },
    fee: { label: 'نوع رسوم التدريب', free: 'بدون رسوم', paid: 'برسوم' },
    stipend: { label: 'مقابل التدريب', free: 'دون مقابل مالي', paid: 'بمقابل مالي' }
  };

  // The management forms mark their price fields with data-free-price.
  function mount(input) {
    const text = kinds[input.dataset.freePrice];
    const field = document.createElement('div');
    field.className = 'mb-3';
    const label = document.createElement('label');
    label.className = 'form-label';
    label.textContent = text.label;
    const choice = document.createElement('select');
    choice.className = 'form-select';
    choice.id = label.htmlFor = input.id + 'Choice';
    choice.append(new Option(text.free, 'free'), new Option(text.paid, 'paid'));
    field.append(label, choice);
    input.parentElement.before(field);

    // A disabled field is not sent, so the free price is sent as zero.
    const zero = document.createElement('input');
    zero.type = 'hidden';
    zero.name = input.name;
    zero.value = '0';
    const update = () => {
      const paid = choice.value === 'paid';
      set(input, paid);
      if (paid || input.dataset.freePrice === 'stipend') zero.remove();
      else input.after(zero);
    };
    choice.value = Number(input.value) > 0 ? 'paid' : 'free';
    input.min = '0.01';
    if (choice.value === 'free') input.value = '';
    update();
    choice.addEventListener('change', update);
  }

  window.SaeiFreePrice = { set };
  document.querySelectorAll('input[data-free-price]').forEach(mount);
})();
