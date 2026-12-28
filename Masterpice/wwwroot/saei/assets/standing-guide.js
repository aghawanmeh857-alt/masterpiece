import { avoidContent } from './guide-avoid.js';
export function mount(language, assets) {
  if(document.querySelector('.saei-assistant-launcher,.saei-standing,.login-guide,#rankApplicantsForm'))return;
  const en=language==='en';
  const host=document.createElement('aside');
  host.className='saei-standing';
  host.innerHTML=`<style>
    .saei-standing{position:fixed;inset-inline-end:6px;bottom:22px;z-index:980;font:600 14px/1.5 system-ui}
    .saei-standing button{display:block;border:0;background:transparent;padding:0;cursor:pointer;color:white}
    .saei-standing .guide-stage{display:block;position:relative;width:76px;height:148px;min-height:0;mask-image:none;filter:drop-shadow(0 3px 6px #10263f40)}
    .saei-standing{transition:opacity .2s}.saei-standing.is-tucked .guide-stage{display:none}.saei-standing.is-away{opacity:0;pointer-events:none}
    .saei-standing canvas{display:block;width:100%;height:100%}
    .saei-standing strong{display:block;background:#10263f;color:white;padding:3px 9px;border-radius:16px;border-bottom:3px solid #ff7a30}
    .saei-standing nav{position:absolute;inset-inline-end:0;bottom:100%;background:#10263f;color:white;box-shadow:0 6px 20px #0003;border-radius:16px;padding:12px;width:188px;max-height:50vh;overflow:auto}
    body:has(.saei-standing) .saei-guide-trigger,.saei-standing [hidden]{display:none!important}
    .saei-standing a{display:block;padding:8px 10px;color:white;text-decoration:none;border-radius:9px}
    .saei-standing a:is(:hover,:focus-visible){color:#10263f;background:#ff7a30}
    body:has(dialog[open],.modal.show,.saei-assistant-launcher) .saei-standing{display:none}
    @media(max-width:720px){.saei-standing .guide-stage{height:80px;width:44px}.saei-standing strong{font-size:12px;padding:3px 7px}.saei-standing{bottom:calc(10px + env(safe-area-inset-bottom));inset-inline-end:6px}}
  </style><button type="button" aria-expanded="false" aria-controls="guide-links"><span class="guide-stage"></span><span class="guide-caption" hidden></span><strong></strong></button><nav hidden id="guide-links"></nav>`;
  const button=host.querySelector('button'), menu=host.querySelector('nav');
  host.querySelector('strong').textContent=en?'Guide':'مُرشد';
  button.setAttribute('aria-label',en?'Explore Saei with Murshid':'استكشف سعي مع مُرشد');
  for(const [ar,label,path] of [
    ['استكشف الخدمات','Explore services','hero/userHero.html#lobby'],
    ['ابحث عن مشروع','Find a project','Freelance/freelance.html'],
    ['تعلّم مهارة','Learn a skill','Academy/academy.html'],
    ['ابدأ تدريباً','Find training','Internships/internships.html'],
    ['ابحث عن وظيفة','Find a job','Jobs/jobs.html'],
    ['احضر فعالية','Attend an event','Events/events.html']
  ]){
    const link=document.createElement('a');
    link.textContent=en?label:ar;
    link.href=new URL('../'+path,assets).href;
    menu.append(link);
  }
  function toggle(open){
    menu.hidden=!open;
    button.setAttribute('aria-expanded',String(open));
  }
  const status = document.createElement('p');
  status.setAttribute('role', 'status');
  menu.prepend(status);
  let loadingScript;
  button.onclick = async () => {
    if (menu.hidden === false) { toggle(false); return; }
    if (window.openSaeiGuide) { window.openSaeiGuide(); return; }
    button.disabled = true;
    try {
      if (!window.SaeiAccountToolsReady) {
        loadingScript ??= new Promise((resolve, reject) => {
          const script = document.createElement('script');
          script.src = new URL('notifications.js?v=4', assets).href;
          script.onload = resolve;
          script.onerror = () => { loadingScript = undefined; script.remove(); reject(new Error()); };
          document.head.append(script);
        });
        await loadingScript;
      }
      await window.SaeiAccountToolsReady;
      if (window.openSaeiGuide) { window.openSaeiGuide(); return; }
      const signIn = document.createElement('a');
      signIn.href = new URL('../../Identity/Account/Login', assets).href;
      signIn.textContent = en ? 'Sign in to chat with Murshid' : 'سجّل دخولك لتحكي مع مُرشد';
      status.replaceChildren(signIn);
      toggle(true);
    } catch {
      status.textContent = en ? 'Could not open Murshid. Try again.' : 'تعذّر فتح مرشد. حاول مرة ثانية.';
      toggle(true);
    } finally { button.disabled = false; }
  };
  document.addEventListener('pointerdown',event=>{if(!host.contains(event.target))toggle(false)});
  host.addEventListener('keydown',event=>{if(event.key==='Escape'){toggle(false);button.focus()}});
  document.body.append(host);
  avoidContent(host);
  import('./murshid-presenter.js?v=5').then(async ({present})=>{
    const play=await present(host);
    button.onpointerenter=()=>play('wave');
  }).catch(()=>{host.querySelector('.guide-stage').hidden=true});
}