import * as T from '../Freelance/Owner/murshid-engine.js';
import { addFace } from '../Freelance/Owner/murshid-face.js';

export async function present(panel, { onSuccessPose, fullBody = false } = {}) {
 const standing=fullBody || panel.classList.contains('saei-standing');
 const stage=panel.querySelector('.guide-stage'), caption=panel.querySelector('.guide-caption');
 const model=await new T.GLTFLoader().loadAsync(new URL('../3D/business-male-4.glb',import.meta.url).href);
 const renderer=new T.WebGLRenderer({antialias:true,alpha:true});
 const scene=new T.Scene(),cam=new T.OrthographicCamera(-.6,.6,.5,-.5,.1,10);
 cam.position.set(0,1.37,4);cam.lookAt(0,1.375,0);
 if(standing){cam.position.y=.91;cam.lookAt(0,.91,0)}
 const key=new T.DirectionalLight(0xfff4e8,2.2),rim=new T.DirectionalLight(0x83c7ff,2.7);
 key.position.set(-3,5,4);rim.position.set(2,3,-3);
 scene.add(model.scene,key,rim,new T.HemisphereLight(0xffffff,0xd4defb,1.9));
 stage.replaceChildren(renderer.domElement);
 const mix=new T.AnimationMixer(model.scene);mix.clipAction(model.animations[0]).play();mix.setTime(.35);
 const Q=T.Quaternion,V=T.Vector3,joints={};
 model.scene.traverse(n=>{if(n.isSkinnedMesh)n.frustumCulled=false;if(n.isBone)joints[n.name.replace(/_0\d*$/,'')]={n,q:n.getWorldQuaternion(new Q())}});
 const parent=new Q(),delta=new Q(),angle=new T.Euler();
 function rotate(name,x=0,y=0,z=0){
  const {n,q}=joints[name];n.parent.getWorldQuaternion(parent);
  delta.setFromEuler(angle.set(x,y,z,'ZYX'));n.quaternion.copy(parent.invert()).multiply(delta).multiply(q);
 }
 let state='',since=0,previous=0,until=0,hand=0,look=0,hide=0,wave=0,no=0,typing=0;
 const reduce=matchMedia('(prefers-reduced-motion: reduce)').matches;
 function play(mode){
  state = mode;
  since = performance.now();
  const duration = { wave: 1850, yes: 3600, no: 2600 }[mode];
  // Keep the privacy pose for the entire time the password field has focus.
  until = duration ? since + duration : 0;
  panel.dataset.pose=mode;
  if (document.documentElement.lang === 'en' && mode !== 'yes') {
    if (caption) caption.textContent = ({wave:'Welcome to Saei!',no:'Check your details and try again.',hide:'Your privacy is protected.',look:'I will guide you step by step.'})[mode] || "I'm Murshid. Welcome!";
    return;
  }
  if (caption) caption.textContent=({wave:'أهلًا فيك بسعي!',yes:panel.dataset.message||'تمّ الدخول بنجاح',no:'راجع البيانات وحاول مرّة ثانية',hide:'خصوصيتك محفوظة',look:'معك خطوة بخطوة'})[mode]||'أنا مُرشد، أهلًا فيك!';
 }
 const updateFace=await addFace(model.scene).catch(()=>null);
 const form=document.querySelector('.auth-form-panel form');
 const fieldMode=el=>el?.closest('.password-field')?'hide':'look';
 if(form){
   form.addEventListener('focusin',e=>{if(e.target.matches('input:not([type=checkbox]),[data-toggle-password]'))play(fieldMode(e.target))});
   form.addEventListener('input',e=>{if(e.target.matches('input:not([type=checkbox])')){play(fieldMode(e.target));typing=1}});
   form.addEventListener('focusout',()=>{if(['look','hide'].includes(state))play('')});
 }
 function arm(side,s){
  const a=side==='R'?hand:0,w=side==='R'?wave:0;
  const sway=reduce?0:w*Math.sin((performance.now()-since)*.011);
  rotate('upArm_'+side,-.96*a-(1.34+s*.055)*hide-1.08*w,s*.42*hide,-s*.35*w);
  rotate('LowArm_'+side,-2.30*a-3.30*hide-2.83*w,s*(.23*a+.22*hide),-s*.36*hide-.20*w);
  // Keep the palms facing the eyes and fan the fingertips away from the center.
  const wristSpread = Math.sign(joints['Wrist_'+side].n.getWorldPosition(new V()).x - joints.Head.n.getWorldPosition(new V()).x);
  rotate('Wrist_'+side,-1.42*a-3.06*(hide+w),s*1.38*hide-s*1.45*w+.54*a,-wristSpread*.26*hide+w*(-.18+sway*.36));
  for(const f of ['Index','Second','Ring','Pinky']){

   const name=f+'_Base_'+side;
   const end=(f==='Pinky'?'Pink':f)+'_MidEnd_'+side;
   for(const k of [name,end]){
    const {n,q}=joints[k];n.parent.getWorldQuaternion(parent);
    const wrist=joints['Wrist_'+side];
    delta.copy(wrist.n.getWorldQuaternion(new Q())).multiply(wrist.q.clone().invert());
    delta.multiply(new Q().setFromAxisAngle(new V(0,0,1),a*(k===name?1.39:3.02)));
    n.quaternion.copy(parent.invert()).multiply(delta).multiply(q);
   }
  }
  if(side==='R'){
   const wrist=joints.Wrist_R;
   for(const k of ['thumb_base_R','thumb_midEnd_R']){
    const {n,q}=joints[k];n.parent.getWorldQuaternion(parent);
    delta.copy(wrist.n.getWorldQuaternion(new Q())).multiply(wrist.q.clone().invert());
    delta.multiply(new Q().setFromAxisAngle(new V(1,0,0),-a*(k==='thumb_base_R'?.93:.65)));
    n.quaternion.copy(parent.invert()).multiply(delta).multiply(q);
   }
  }
 }
 let towardForm = 0;
 const observer=new ResizeObserver(()=>{
  const width=stage.clientWidth,height=stage.clientHeight;if(!width||!height)return;
  if (form) {
    const bounds = form.getBoundingClientRect();
    const stageBounds = stage.getBoundingClientRect();
    towardForm = bounds.right <= stageBounds.left ? -1 : bounds.left >= stageBounds.right ? 1 : 0;
  }
  const half=standing?Math.max(1,.48*height/width):Math.max(.414,.49*height/width);
  cam.top=half;cam.bottom=-half;cam.right=half*width/height;cam.left=-cam.right;cam.updateProjectionMatrix();
  renderer.setPixelRatio(Math.min(2,Math.max(1.6,devicePixelRatio)));renderer.setSize(width,height,false);
 });observer.observe(stage);
 function draw(now){
  if(!panel.isConnected){observer.disconnect();renderer.dispose();return}
  requestAnimationFrame(draw);if(document.hidden || now-previous<(standing?65:30))return;
  const dt=Math.min(.08,(now-previous)/1000);previous=now;
  if(until&&now>until)play('');
  const t=(now-since)*.001,blend=1-Math.exp(-dt*9);
  function ease(value,mode){return value+((state===mode?1:0)-value)*blend}
  hand=ease(hand,'yes');wave=ease(wave,'wave');hide=ease(hide,'hide');no=ease(no,'no');look=ease(look,'look');
  typing*=Math.exp(-dt*9);
  const motion=reduce?0:1;
  rotate('Chest',.028*look+.014*Math.sin(now*.002)*motion,-.075*hand,.02*wave);
  rotate('Head',.1*look+.09*hide+motion*(.05*typing+.16*hand*Math.sin(t*7)*Math.exp(-t*1.6)),.31*towardForm*look+.05*wave+motion*no*.44*Math.sin(10*t)*Math.max(0,1-t/1.95),.06*wave-.05*hand);
  arm('R',1);arm('L',-1);
  updateFace?.(hand);
  renderer.render(scene,cam);
  if (onSuccessPose && state === 'yes' && hand >= .90) {
   onSuccessPose();
   onSuccessPose = undefined;
  }
 }
 const selected=form?.contains(document.activeElement);
 play(panel.dataset.result || (selected?fieldMode(document.activeElement):reduce?'':'wave'));
 requestAnimationFrame(draw);
 return play;
}
