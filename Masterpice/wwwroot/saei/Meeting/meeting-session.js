// A one-to-one interview room. The server only introduces the two browsers; sound and video go directly between them.
const appRoot = new URL('../../', import.meta.url);

export function meetingRoom(url) {
  const requested = url.searchParams.get('room');
  if (requested && /^OfoqInterview-[a-f0-9]{32}$/i.test(requested)) return requested;
  return 'OfoqInterview-' + Array.from(crypto.getRandomValues(new Uint8Array(16)), byte => byte.toString(16).padStart(2, '0')).join('');
}

export function initializeMeeting() {
  const get = id => document.getElementById(id);
  const pageUrl = new URL(location.href);
  const room = meetingRoom(pageUrl);
  pageUrl.searchParams.set('room', room);
  history.replaceState(null, '', pageUrl);
  const invite = new URL(pageUrl.pathname, pageUrl);
  invite.searchParams.set('room', room);
  get('inviteLink').value = invite.href;
  const recipient = window.OfoqPublishers.get(pageUrl.searchParams.get('recipient'));
  const endpoint = new URL('meeting-room/' + room, appRoot);
  const join = get('joinMeeting');

  let details = null;
  let media = null;      // This person's sound and video.
  let socket = null;
  let peer = null;       // The connection to the other person.
  let call = 0;
  let offering = false;
  let restarts = 0;
  let joined = false;
  let work = Promise.resolve();
  let retry;

  const status = text => { get('meetingStatus').textContent = text; };
  const dateText = value => new Intl.DateTimeFormat(window.SaeiDateLocale || 'ar-JO', {
    dateStyle: 'medium', timeStyle: 'short', timeZone: 'Asia/Amman'
  }).format(new Date(value));

  async function load() {
    join.disabled = true;
    try {
      const response = await fetch(endpoint, { cache: 'no-store', redirect: 'error' });
      if (response.status === 404) return status('هاي المقابلة مش لحسابك أو انتهت. ادخل بالحساب اللي وصله الموعد.');
      if (!response.ok) throw new Error();
      details = await response.json();
    } catch {
      return status('تعذّر تحميل المقابلة. حدّث الصفحة وحاول مجددًا.');
    }
    const name = details.peer || recipient?.name;
    if (name) {
      get('candidateName').textContent = get('peerName').textContent = name;
      get('peerInitial').textContent = name.trim().charAt(0).toUpperCase();
    }
    if (details.title) get('projectName').textContent = details.title;
    if (details.at) get('meetingDate').textContent = dateText(details.at);
    get('projectDetails').hidden = !details.title;
    get('inviteBox').hidden = !!details.title;
    if (details.company) get('backToProject').href = new URL('saei/company/dashboard.html#messages', appRoot).href;
    if (!navigator.mediaDevices || !window.RTCPeerConnection)
      return status('هالمتصفح ما بيقدر يشغّل المقابلة. افتح الموقع عبر HTTPS من Chrome أو Edge أو Safari.');
    waitForStart(Date.now() + details.waitMs);
  }

  function waitForStart(start) {
    const left = start - Date.now();
    if (left > 0) {
      join.disabled = true;
      status('زر الدخول بيتفعّل وقت المقابلة.');
      setTimeout(() => waitForStart(start), Math.min(left + 200, 30000));
      return;
    }
    join.disabled = false;
    status('جاهز. اضغط الدخول إلى المقابلة.');
  }

  // Another program may hold the camera, so the call goes on with whatever is available.
  async function openMedia() {
    for (const wanted of [{ audio: true, video: true }, { audio: true }, { video: true }]) {
      try { return await navigator.mediaDevices.getUserMedia(wanted); } catch { /* Try with less. */ }
    }
    return new MediaStream();
  }

  function showControls() {
    for (const [id, track, on, off] of [
      ['toggleMic', media.getAudioTracks()[0], 'كتم الصوت', 'تشغيل الصوت'],
      ['toggleCamera', media.getVideoTracks()[0], 'إيقاف الكاميرا', 'تشغيل الكاميرا']
    ]) {
      get(id).disabled = !track;
      // The icon shows the state; the name is for the tooltip and screen readers.
      get(id).title = track?.enabled ? on : off;
      get(id).setAttribute('aria-label', get(id).title);
      get(id).classList.toggle('is-off', !track?.enabled);
    }
    get('selfVideo').hidden = !media.getVideoTracks()[0]?.enabled;
  }

  const send = message => {
    if (socket?.readyState === WebSocket.OPEN) socket.send(JSON.stringify({ call, ...message }));
  };
  const sendState = () => send({
    state: { sound: !!media.getAudioTracks()[0]?.enabled, camera: !!media.getVideoTracks()[0]?.enabled }
  });

  function endCall(text) {
    peer?.close();
    peer = null;
    call = 0;
    get('peerVideo').srcObject = null;
    get('peerCard').hidden = false;
    get('peerMuted').hidden = true;
    if (text) status(text);
  }

  async function offer(options) {
    const current = peer;
    await current.setLocalDescription(await current.createOffer(options));
    if (peer === current) send({ description: current.localDescription });
  }

  async function startCall(message) {
    endCall();
    call = message.call;
    offering = message.offer;
    restarts = 0;
    const current = peer = new RTCPeerConnection({
      iceServers: details.iceServers.map(row => row.username ? row : { urls: row.urls })
    });
    const remote = new MediaStream();
    get('peerVideo').srcObject = remote;
    current.ontrack = event => {
      remote.addTrack(event.track);
      get('peerVideo').play().catch(() => {});
    };
    current.onicecandidate = event => { if (peer === current && event.candidate) send({ candidate: event.candidate }); };
    current.onconnectionstatechange = () => {
      if (peer !== current) return;
      if (current.connectionState === 'connected') {
        restarts = 0;
        status('أنتم الآن داخل المقابلة.');
        sendState();
      } else if (current.connectionState === 'disconnected') status('الاتصال ضعيف، بنحاول نرجّعه…');
      else if (current.connectionState === 'failed') {
        if (++restarts > 3) return status('ما قدرنا نوصل الجهازين ببعض. جرّبوا شبكة إنترنت ثانية ثم ادخلوا من جديد.');
        status('الاتصال ضعيف، بنحاول نرجّعه…');
        if (offering) work = work.then(() => peer === current && offer({ iceRestart: true })).catch(() => {});
      }
    };
    status('الطرف الآخر وصل، جارٍ الاتصال…');
    if (!offering) return;
    for (const kind of ['audio', 'video'])
      current.addTransceiver(media.getTracks().find(track => track.kind === kind) || kind, { direction: 'sendrecv' });
    await offer();
  }

  async function receive(message) {
    if (message.type === 'ready') return startCall(message);
    if (message.type === 'left') return endCall('الطرف الآخر غادر. خليك هون وبيرجع الاتصال لما يدخل.');
    if (message.type === 'full') return leave('الغرفة فيها شخصين. تأكد من الرابط.');
    if (message.type === 'moved') return leave('فتحت المقابلة من مكان ثاني، فتسكّرت هون.');
    // Messages from an earlier attempt are ignored.
    if (!peer || message.call !== call) return;
    const current = peer;
    if (message.description) {
      await current.setRemoteDescription(message.description);
      if (message.description.type !== 'offer') return;
      for (const line of current.getTransceivers()) {
        line.direction = 'sendrecv';
        await line.sender.replaceTrack(media.getTracks().find(track => track.kind === line.receiver.track.kind) || null);
      }
      await current.setLocalDescription();
      send({ description: current.localDescription });
    } else if (message.candidate) await current.addIceCandidate(message.candidate);
    else if (message.state) {
      get('peerCard').hidden = message.state.camera;
      get('peerMuted').hidden = message.state.sound;
    }
  }

  function connect() {
    const address = new URL(endpoint.href + '/live');
    address.protocol = address.protocol === 'https:' ? 'wss:' : 'ws:';
    const current = socket = new WebSocket(address);
    current.onopen = () => { if (!peer) status('أنت داخل الغرفة. بانتظار الطرف الآخر…'); };
    current.onmessage = event => {
      // One at a time, in the order they arrived.
      work = work.then(() => socket === current && receive(JSON.parse(event.data))).catch(() => {});
    };
    current.onclose = () => {
      if (socket !== current || !joined) return;
      if (!peer) status('انقطع الاتصال بالموقع، بنحاول نرجّعه…');
      retry = setTimeout(connect, 2000);
    };
  }

  function leave(text = 'غادرت المقابلة. بتقدر ترجع تدخل من نفس الزر.') {
    joined = false;
    clearTimeout(retry);
    endCall();
    const current = socket;
    socket = null;
    current?.close();
    media?.getTracks().forEach(track => track.stop());
    media = null;
    get('selfVideo').srcObject = null;
    get('meet').hidden = get('callButtons').hidden = true;
    get('welcome').hidden = false;
    join.disabled = false;
    status(text);
  }

  join.addEventListener('click', async () => {
    if (joined || join.disabled) return;
    joined = join.disabled = true;
    status('اسمح للمتصفح باستخدام الكاميرا والميكروفون…');
    const opened = await openMedia();
    if (!joined) return opened.getTracks().forEach(track => track.stop());
    media = opened;
    get('selfVideo').srcObject = media;
    get('welcome').hidden = true;
    get('meet').hidden = get('callButtons').hidden = false;
    get('mediaNote').hidden = media.getTracks().length === 2;
    showControls();
    // The call buttons sit under the video, so the whole stage is brought into view.
    get('callButtons').scrollIntoView({ block: 'end' });
    connect();
  });
  for (const [id, kind] of [['toggleMic', 'audio'], ['toggleCamera', 'video']])
    get(id).addEventListener('click', () => {
      const track = media?.getTracks().find(row => row.kind === kind);
      if (!track) return;
      track.enabled = !track.enabled;
      showControls();
      sendState();
    });
  get('leaveMeeting').addEventListener('click', () => leave());
  get('copyInvite').addEventListener('click', async () => {
    try {
      await navigator.clipboard.writeText(invite.href);
      status('تم نسخ رابط المقابلة. أرسله للطرف الآخر للانضمام.');
    } catch {
      get('inviteLink').select();
      status('انسخ الرابط المحدّد يدويًا وشاركه مع الطرف الآخر.');
    }
  });
  if (recipient) {
    get('backToProject').href = window.OfoqPublishers.url('Messages', recipient.id);
  }
  // Also covers going back to the chat with the browser's own buttons.
  addEventListener('pagehide', () => { if (joined) leave(); });
  load();
}
