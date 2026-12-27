// A playback belongs to one reply. Typing, closing or replacing it cancels both fetch and audio.
export function createVoicePlayer(token, presenter, fallback) {
  const endpoint = new URL('../../Assistant/Voice', import.meta.url);
  let active;
  function stop() {
    if (!active) return;
    const current = active;
    active = null;
    current.request.abort();
    if (current.audio) {
      current.audio.pause();
      URL.revokeObjectURL(current.url);
    }
    presenter.stop();
  }
  async function play(text, ticket) {
    stop();
    if (!ticket || !navigator.onLine) return fallback(text);
    const current = active = { request: new AbortController() };
    const timer = setTimeout(() => current.request.abort(), 5500);
    function useBrowser() {
      if (active !== current) return;
      stop();
      fallback(text);
    }
    try {
      const response = await fetch(endpoint, {
        method: 'POST', redirect: 'error', signal: current.request.signal,
        headers: { 'Content-Type': 'application/json', RequestVerificationToken: token },
        body: JSON.stringify(ticket)
      });
      if (!response.ok || !response.headers.get('content-type')?.startsWith('audio/')) return useBrowser();
      const blob = await response.blob();
      if (active !== current) return;
      current.url = URL.createObjectURL(blob);
      const audio = current.audio = new Audio(current.url);
      audio.onplaying = () => { if (active === current) presenter.start(text); };
      audio.onended = () => {
        if (active !== current) return;
        active = null;
        URL.revokeObjectURL(current.url);
        presenter.stop(true);
      };
      audio.onerror = useBrowser;
      await audio.play();
    } catch {
      useBrowser();
    } finally {
      clearTimeout(timer);
    }
  }
  return { play, stop };
}
