// Keeps the floating guide from covering page content: it shrinks to its label over text
// and fades out over controls, then comes back as soon as the space is clear.
const CONTROLS = 'a,button,input,select,textarea,summary,label,[role=button],[contenteditable=true]';
export function avoidContent(host) {
  let queued = false;
  const covers = (wide) => {
    const box = host.getBoundingClientRect();
    if (!box.width || !box.height) return false;
    const stepX = Math.max(8, box.width / 6), stepY = Math.max(8, box.height / 9);
    for (let x = box.left + 1; x < box.right; x += stepX) for (let y = box.top + 1; y < box.bottom; y += stepY) {
      const under = document.elementsFromPoint(x, y).find((node) => !host.contains(node));
      if (!under || under === document.body || under === document.documentElement) continue;
      if (under.closest(CONTROLS)) return true;
      if (wide && [...under.childNodes].some((node) => {
        if (node.nodeType !== Node.TEXT_NODE || !node.data.trim()) return false;
        const range = document.createRange();
        range.selectNodeContents(node);
        return [...range.getClientRects()].some((rect) => rect.right > box.left && rect.left < box.right &&
          rect.bottom > box.top && rect.top < box.bottom);
      })) return true;
    }
    return false;
  };
  const check = () => {
    queued = false;
    if (host.querySelector('nav:not([hidden])') || host.contains(document.activeElement) && host.matches(':focus-within:has(:focus-visible)')) {
      host.classList.remove('is-away');
      return;
    }
    host.classList.remove('is-tucked');
    if (covers(true)) host.classList.add('is-tucked');
    host.classList.toggle('is-away', host.classList.contains('is-tucked') && covers(false));
  };
  const queue = () => {
    if (queued) return;
    queued = true;
    setTimeout(() => requestAnimationFrame(check), 120);
  };
  addEventListener('scroll', queue, { passive: true, capture: true });
  addEventListener('resize', queue);
  new ResizeObserver(queue).observe(document.body);
  host.addEventListener('focusin', queue);
  host.addEventListener('focusout', queue);
  document.addEventListener('click', queue);
  queue();
  setTimeout(queue, 1500);
}
