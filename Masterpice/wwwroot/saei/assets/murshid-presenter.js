import * as T from '../Freelance/Owner/murshid-engine.js';
import { addFace, createExpressions } from '../Freelance/Owner/murshid-face.js?v=5';

export async function present(panel, { onSuccessPose, fullBody = false, bust = false } = {}) {
 const standing=fullBody || panel.classList.contains('saei-standing');
 const stage=panel.querySelector('.guide-stage'), caption=panel.querySelector('.guide-caption');
 const model=await new T.GLTFLoader().loadAsync(new URL('../3D/business-male-4.glb',import.meta.url).href);
 const renderer=new T.WebGLRenderer({antialias:true,alpha:true});
 const scene=new T.Scene(),cam=new T.OrthographicCamera(-.6,.6,.5,-.5,.1,10);
 cam.position.set(0,1.37,4);cam.lookAt(0,1.375,0);
 if(standing){cam.position.y=.91;cam.lookAt(0,.91,0)}
 if(bust){cam.position.y=1.28;cam.lookAt(0,1.28,0)}
 const key=new T.DirectionalLight(0xfff4e8,2.2),rim=new T.DirectionalLight(0x83c7ff,2.7);
 key.position.set(-3,5,4);rim.position.set(2,3,-3);
 scene.add(model.scene,key,rim,new T.HemisphereLight(0xffffff,0xd4defb,1.9));
 stage.replaceChildren(renderer.domElement);
 const mix=new T.AnimationMixer(model.scene);mix.clipAction(model.animations[0]).play();mix.setTime(.35);
 const Q=T.Quaternion,V=T.Vector3,joints={};
 model.scene.traverse(n=>{if(n.isSkinnedMesh)n.frustumCulled=false;if(n.isBone)joints[n.name.replace(/_0\d*$/,'')]={n,q:n.getWorldQuaternion(new Q()),p:n.getWorldPosition(new V())}});
 const parent=new Q(),delta=new Q(),angle=new T.Euler();
 function rotate(name,x=0,y=0,z=0){
  const {n,q}=joints[name];n.parent.getWorldQuaternion(parent);
  delta.setFromEuler(angle.set(x,y,z,'ZYX'));n.quaternion.copy(parent.invert()).multiply(delta).multiply(q);
 }
 // Turn a bone to an absolute direction, measured from its resting direction.
 function aim(name,rest,direction){
  const {n,q}=joints[name];n.parent.getWorldQuaternion(parent);
  delta.setFromUnitVectors(rest,direction);n.quaternion.copy(parent.invert()).multiply(delta).multiply(q);
 }
 const reach={};
 for(const side of ['R','L']){
  const shoulder=joints['upArm_'+side].p,elbow=joints['LowArm_'+side].p,wrist=joints['Wrist_'+side].p;
  const line=wrist.clone().sub(shoulder).normalize(),bend=elbow.clone().sub(shoulder);
  reach[side]={upper:elbow.distanceTo(shoulder),lower:wrist.distanceTo(elbow),
   upperRest:bend.clone().normalize(),lowerRest:wrist.clone().sub(elbow).normalize(),
   offset:wrist.clone().sub(shoulder),pole:bend.addScaledVector(line,-bend.dot(line)).normalize()};
 }
 const eyes=joints.Head.p.clone();
 let state='',since=0,previous=0,until=0,hand=0,look=0,hide=0,wave=0,no=0,typing=0,talk=0,listen=0,think=0;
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
 // Speech: each word moves the mouth, and the meaning of a word picks the gesture of the hands.
 // Positions are for the arm on the +x side; roll turns the palm upwards.
 const gestures={
  open:{x:.27,y:1.13,z:.27,roll:1.15},low:{x:.17,y:1.06,z:.27,roll:.7},stress:{x:.13,y:1.23,z:.31,roll:.35},
  point:{x:.37,y:1.25,z:.22,roll:1},shrug:{x:.33,y:1.19,z:.21,roll:1.45},down:null
 };
 const flow=[['stress','low'],['open','open'],['low','stress'],['open','low'],['low','open']];
 const arms={R:{w:0,to:0,now:new V(.17,1.06,.27),roll:.7,goal:gestures.low},L:{w:0,to:0,now:new V(.17,1.06,.27),roll:.7,goal:gestures.low}};
 let speech=null,beat=0,mouth=0,turn=0,toward=0,denying=false;
 function gesture(right,left){
  for(const [side,name] of [['R',right],['L',left]]){arms[side].to=gestures[name]?1:0;if(gestures[name])arms[side].goal=gestures[name]}
 }
 function startWord(index,now){
  const word=speech.words[index];if(!word)return;
  speech.index=index;speech.at=now;speech.length=70+58*word.text.length;speech.beats=Math.max(1,Math.round(word.text.length/2.7));
  speech.size=.55+.45*Math.random();speech.held++;
  const points=/اضغط|اختر|اختار|افتح|راجع|شوف|هاي|هذا|زر|open|choose/i.test(word.text),refuses=/^(ليس|لم|لا|ما|تعذّر|not|no)$/i.test(word.text);
  if(refuses){denying=true;gesture('shrug','shrug');speech.held=0}
  else if(points&&speech.held>1){denying=false;gesture(toward<0?'point':'low',toward<0?'low':'point');speech.held=0}
  else if(speech.held>=4||speech.words[index-1]?.ends){denying=false;gesture(...flow[turn++%flow.length]);speech.held=0}
  if(index%3===0||points||refuses)beat=1;
 }
 function say(text){
  let from=0;
  const words=(text.match(/\S+/g)||[]).map(item=>{const start=text.indexOf(item,from);from=start+item.length;return {text:item.replace(/[^\p{L}\p{N}]/gu,''),start,ends:/[،,.؛:!؟?]$/.test(item)}});
  speech={words,index:-1,at:0,length:0,beats:1,size:1,held:9,synced:false};turn=0;denying=false;
  play('talk');startWord(0,performance.now());
 }
 // The voice reports the character it reached, which keeps the mouth and hands on the spoken word.
 function word(position){
  if(!speech)return;
  speech.synced=true;
  let index=speech.words.findIndex(item=>item.start+item.text.length>=position);
  if(index>=0&&index!==speech.index)startWord(index,performance.now());
 }
 function hush(){if(!speech)return;speech=null;denying=false;arms.R.to=arms.L.to=0;if(state==='talk')play('')}
 const updateFace=await addFace(model.scene).catch(()=>null);
 const form=document.querySelector('.auth-form-panel form');
 const fieldMode=el=>el?.closest('.password-field')?'hide':'look';
 if(form){
   form.addEventListener('focusin',e=>{if(e.target.matches('input:not([type=checkbox]),[data-toggle-password]'))play(fieldMode(e.target))});
   form.addEventListener('input',e=>{if(e.target.matches('input:not([type=checkbox])')){play(fieldMode(e.target));typing=1}});
   form.addEventListener('focusout',()=>{if(['look','hide'].includes(state))play('')});
 }
 // Wrist targets in metres, for the arm on the +x side. The elbow follows from them, so no joint can break.
 const poses={
  hide:{x:.060,y:1.487,z:.150,pole:[.62,-1,-.46]},
  wave:{x:.275,y:1.425,z:.17,pole:[.12,-1,-.35]},
  yes:{x:.135,y:1.262,z:.30,pole:[.75,-1,-.1]}
 };
 const target=new V(),pole=new V(),point=new V(),upper=new V(),lower=new V(),shoulderNow=new V();
 function arm(side,s){
  const a=side==='R'?hand:0,w=side==='R'?wave:0,sign=side==='R'?-1:1,rest=reach[side];
  const sway=reduce?0:w*Math.sin((performance.now()-since)*.0095);
  joints['upArm_'+side].n.getWorldPosition(shoulderNow);
  target.copy(shoulderNow).add(rest.offset);pole.copy(rest.pole);
  for(const [amount,pose] of [[a,poses.yes],[hide,poses.hide],[w,poses.wave]]){
   if(amount<.001)continue;
   point.set(sign*pose.x,pose.y,pose.z);
   if(pose===poses.wave)point.x+=.035*sway;
   target.lerp(point,amount);
   // Lift the hand in front of the body instead of through it.
   target.z+=.13*Math.sin(Math.PI*Math.min(1,amount));
   point.set(sign*pose.pole[0],pose.pole[1],pose.pole[2]).normalize();
   pole.lerp(point,amount);
  }
  const g=arms[side],lift=reduce?0:g.w;
  if(lift>.001){
   point.set(sign*g.now.x,g.now.y+.022*beat,g.now.z);target.lerp(point,lift);target.z+=.08*Math.sin(Math.PI*Math.min(1,lift));
   point.set(sign*.5,-1,-.35).normalize();pole.lerp(point,lift);
  }
  upper.copy(target).sub(shoulderNow);
  const distance=Math.min(rest.upper+rest.lower-.001,Math.max(.06,upper.length()));upper.normalize();
  const along=(rest.upper**2-rest.lower**2+distance**2)/(2*distance);
  const out=Math.sqrt(Math.max(0,rest.upper**2-along**2));
  pole.addScaledVector(upper,-pole.dot(upper)).normalize();
  target.copy(upper).multiplyScalar(distance);
  point.copy(upper).multiplyScalar(along).addScaledVector(pole,out);
  upper.copy(point).normalize();lower.copy(target).sub(point).normalize();
  aim('upArm_'+side,rest.upperRest,upper);aim('LowArm_'+side,rest.lowerRest,lower);
  // Thumbs up points along the forearm; the other poses hold the palm flat to the face or the visitor.
  rotate('Wrist_'+side,-1.50*a-3.02*hide-3.06*w,s*1.45*hide-s*1.45*w+.42*a,sign*.10*hide+w*(-.10+sway*.30));
  if(lift>.001){
   // While talking the hand follows the forearm, with the palm turned up.
   const {n,q}=joints['Wrist_'+side];
   delta.setFromEuler(angle);
   const follow=new Q().setFromUnitVectors(rest.lowerRest,lower).premultiply(new Q().setFromAxisAngle(lower,-sign*g.roll));
   delta.slerp(follow,lift);n.parent.getWorldQuaternion(parent);n.quaternion.copy(parent.invert()).multiply(delta).multiply(q);
  }
  for(const f of ['Index','Second','Ring','Pinky']){

   const name=f+'_Base_'+side;
   const end=(f==='Pinky'?'Pink':f)+'_MidEnd_'+side;
   for(const k of [name,end]){
    const {n,q}=joints[k];n.parent.getWorldQuaternion(parent);
    const wrist=joints['Wrist_'+side];
    delta.copy(wrist.n.getWorldQuaternion(new Q())).multiply(wrist.q.clone().invert());
    delta.multiply(new Q().setFromAxisAngle(new V(0,0,1),a*(k===name?1.39:3.02)-sign*lift*(k===name?.16:.34)));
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
 const express=updateFace&&createExpressions(updateFace,reduce);
 // What the face does in each pose. Eye offsets are in portrait pixels.
 const moods={
  '':{smile:.12},look:{smile:.22,brow:.30},wave:{smile:.85,brow:.55,x:0,y:0},
  listen:{smile:.2,brow:.45,x:0,y:0},think:{smile:.02,brow:.35,x:9,y:-7},
  hide:{blink:1,brow:.25,smile:.35,x:0,y:0},yes:{smile:1,brow:.7,x:0,y:0},no:{frown:1,smile:-.75,x:0,y:1}
 };
 let towardForm = 0;
 const observer=new ResizeObserver(()=>{
  const width=stage.clientWidth,height=stage.clientHeight;if(!width||!height)return;
  if (form) {
    const bounds = form.getBoundingClientRect();
    const stageBounds = stage.getBoundingClientRect();
    towardForm = bounds.right <= stageBounds.left ? -1 : bounds.left >= stageBounds.right ? 1 : 0;
  }
  const half=bust?Math.max(.46,.45*height/width):standing?Math.max(1,.48*height/width):Math.max(.414,.49*height/width);
  cam.top=half;cam.bottom=-half;
  // The bust ends above the hem of the jacket, and the free space stays over the head.
  if(bust){cam.bottom=-.335;cam.top=2*half-.335}
  cam.right=half*width/height;cam.left=-cam.right;cam.updateProjectionMatrix();
  renderer.setPixelRatio(Math.min(2,Math.max(1.6,devicePixelRatio)));renderer.setSize(width,height,false);
 });observer.observe(stage);
 function draw(now){
  if(!panel.isConnected){observer.disconnect();renderer.dispose();return}
  requestAnimationFrame(draw);if(document.hidden || !stage.clientWidth || now-previous<(standing?65:30))return;
  const dt=Math.min(.08,(now-previous)/1000);previous=now;
  if(until&&now>until)play('');
  const t=(now-since)*.001,blend=1-Math.exp(-dt*9);
  function ease(value,mode){return value+((state===mode?1:0)-value)*blend}
  hand=ease(hand,'yes');wave=ease(wave,'wave');hide=ease(hide,'hide');no=ease(no,'no');look=ease(look,'look');
  talk=ease(talk,'talk');listen=ease(listen,'listen');think=ease(think,'think');
  beat*=Math.exp(-dt*6);
  const glide=1-Math.exp(-dt*6.5);
  for(const g of [arms.R,arms.L]){
   g.w+=((state==='talk'?g.to:0)-g.w)*glide;
   point.set(g.goal.x,g.goal.y,g.goal.z);g.now.lerp(point,glide);g.roll+=(g.goal.roll-g.roll)*glide;
  }
  mouth=0;
  if(speech){
   const part=(now-speech.at)/speech.length;
   if(part<1)mouth=speech.size*Math.abs(Math.sin(Math.PI*part*speech.beats));
   else if(!speech.synced&&now-speech.at>speech.length+(speech.words[speech.index]?.ends?300:35)){
    if(speech.index<speech.words.length-1)startWord(speech.index+1,now);else if(speech.silent)hush();
   }
  }
  typing*=Math.exp(-dt*9);
  const motion=reduce?0:1;
  // Breathing and a slow shift of weight keep the figure alive between gestures.
  const breath=motion*Math.sin(now*.0017),drift=motion*(1-Math.max(hide,hand,no));
  const listening=motion*listen*(.5+.5*Math.sin(now*.0021)),sideTalk=motion*talk*Math.sin(now*.0011),denial=denying?motion*talk*.13*Math.sin(now*.0075):0;
  rotate('Chest',.02*look+.012*breath+.03*hide+.035*listen+.012*talk*beat,-.06*hand+.05*sideTalk+.10*talk*(arms.L.w-arms.R.w)*.5+drift*.018*Math.sin(now*.00053),.02*wave+drift*.008*Math.sin(now*.00071));
  const nod=motion*hand*.15*Math.sin(t*7)*Math.exp(-t*1.6);
  const shake=motion*no*.34*Math.sin(8.5*t)*Math.max(0,1-t/1.95);
  rotate('Head',.08*look+.13*hide+.05*no+motion*.05*typing+nod+.05*listening+motion*.075*talk*beat-.09*think+drift*.014*Math.sin(now*.00093+1),
   .27*towardForm*look+.05*wave+shake+denial+.07*sideTalk+.16*think+drift*.035*Math.sin(now*.00061),.07*wave-.06*hand+.03*hide+.075*listen-.06*think+.03*sideTalk+drift*.014*Math.sin(now*.00047+2));
  arm('R',1);arm('L',-1);
  const mood=state==='look'&&!reduce?{...moods.look,x:12*towardForm,y:3+3*typing}:moods[state]||moods[''];
  express?.(now,state==='talk'?{smile:denying?.02:.22,brow:denying?.4:.15+.45*beat,mouth}:mood,hand);
  renderer.render(scene,cam);
  if (onSuccessPose && state === 'yes' && hand >= .90) {
   onSuccessPose();
   onSuccessPose = undefined;
  }
 }
 const selected=form?.contains(document.activeElement);
 play(panel.dataset.result || (selected?fieldMode(document.activeElement):reduce?'':'wave'));
 requestAnimationFrame(draw);
 play.say=(text,{silent=false}={})=>{say(text);speech.silent=silent};
 play.word=word;play.hush=hush;
 // -1 when the answer is on the left of the figure on screen, 1 when it is on the right.
 play.face=side=>{toward=side};
 return play;
}
