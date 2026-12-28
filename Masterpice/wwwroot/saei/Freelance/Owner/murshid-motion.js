import * as THREE from './murshid-engine.js';

export async function createPresenter(host, data) {
  const canvas = document.createElement('canvas');
  const context = canvas.getContext('webgl2', { alpha: true, antialias: true });
  if (!context) return null;
  const model = await new THREE.GLTFLoader().parseAsync(data, '');
  const scene = new THREE.Scene();
  const light = new THREE.DirectionalLight(0xfff4e8, 2.05);
  light.position.set(-3, 5, 4);
  scene.add(model.scene, light, new THREE.HemisphereLight(0xffffff, 0xe1e8ff, 2));
  const camera = new THREE.OrthographicCamera(-.60, .60, .9, -.9, .1, 10);
  camera.position.set(0, 1.05, 4);
  camera.lookAt(0, .835, 0);
  const renderer = new THREE.WebGLRenderer({ canvas, context, alpha: true });
  renderer.setSize(288, 432, false);
  const mixer = new THREE.AnimationMixer(model.scene);
  mixer.clipAction(model.animations[0]).play();
  mixer.setTime(.35);
  const { addFace, createExpressions } = await import('./murshid-face.js?v=5');
  const updateFace = await addFace(model.scene).catch(() => null);
  const express = updateFace && createExpressions(updateFace, matchMedia('(prefers-reduced-motion: reduce)').matches);
  const joints = new Map();
  model.scene.traverse(node => {
    if (node.isBone) joints.set(node.name.replace(/_0\d*$/, ''), { node, rest: node.quaternion.clone() });
    if (node.isSkinnedMesh) node.frustumCulled = false;
  });

  // Apply rotations in viewer coordinates even though each bone has its own local axes.
  const parent = new THREE.Quaternion(), rotation = new THREE.Quaternion(), angles = new THREE.Euler();
  function bend(name, x, y, z) {
    const { node, rest } = joints.get(name);
    node.parent.getWorldQuaternion(parent);
    rotation.setFromEuler(angles.set(x, y, z, 'YZX')).multiply(parent);
    node.quaternion.copy(parent.invert()).multiply(rotation).multiply(rest);
  }
  function arm(side, amount, spread) {
    const sign = side === 'R' ? -1 : 1;
    bend('upArm_' + side, -.48 * amount, 0, sign * .27 * amount);
    bend('LowArm_' + side, -1.55 * amount, sign * spread * amount, 0);
    bend('Wrist_' + side, -.22 * amount, -sign * .42 * amount, sign * .16 * amount);
  }
  let current, mouth = 0;
  function pose(right, left, nod, spread) {
    current = { right, left, nod, spread };
    bend('Chest', .038 * (left + right), .14 * (left - right), .025 * (right - left));
    bend('Head', .13 * nod, .11 * (right - left), .045 * (left - right));
    arm('R', right, spread);
    arm('L', left, spread);
    express?.(performance.now(), { smile: .25 + .2 * nod, brow: .55 * nod, mouth });
    renderer.render(scene, camera);
  }

  const frameInterval = navigator.hardwareConcurrency <= 4 ? 32 : 16;
  let frame, started, last, emphasis, phrase, word;
  const pulse = (t, center, width) => .5 + .5 * Math.cos(Math.PI * Math.min(1, Math.abs(t - center) / width));
  function animate(now) {
    frame = requestAnimationFrame(animate);
    if (now - last < frameInterval) return;
    last = now;
    const time = (now - started) / 1000;
    const beat = pulse((now - emphasis) / 1000, .2, .24);
    mouth = (.45 + .4 * Math.sin(now * .0043)) * Math.abs(Math.sin(now * .0135));
    const t = time % 4.8;
    const rise = Math.min(1, time / .48);
    const listing = /[0-9٠-٩]|أول|ثاني|ثالث/.test(word);
    const explain = /كيف|يمكن|تقدر|اضغط|اختر|خطوة/.test(phrase);
    const accent = listing ? .28 : .14;
    const a = pulse(t, .88, .88) + .76 * pulse(t, 2, .62) + .65 * pulse(t, 3.85, .92);
    const b = .52 * pulse(t, 1.4, .85) + pulse(t, 2.95, 1.12) + .68 * pulse(t, 4.15, .64);
    const strength = rise * (.91 + beat * accent);
    const nod = Math.min(1, beat * .55 + pulse(t, 1.28, .4) + pulse(t, 3.65, .48));
    const spread = .43 * Math.cos(time * 3) + (explain ? .14 : -.08);
    pose(Math.min(1, a * strength), Math.min(1, b * strength), nod, spread);
  }
  function stop(settle = false) {
    cancelAnimationFrame(frame);
    mouth = 0;
    if (!settle || !current) return pose(0, 0, 0, 0);
    const { right, left, nod, spread } = current;
    const end = performance.now();
    function relax(now) {
      const t = Math.max(0, Math.min(1, (now - end) / 340));
      const weight = .5 + .5 * Math.cos(Math.PI * t);
      pose(right * weight, left * weight, nod * weight, spread);
      if (t < 1) frame = requestAnimationFrame(relax);
    }
    frame = requestAnimationFrame(relax);
  }
  stop();
  host.append(canvas);
  host.classList.add('has-model');
  canvas.addEventListener('webglcontextlost', () => {
    cancelAnimationFrame(frame);
    host.classList.remove('has-model');
  });
  canvas.addEventListener('webglcontextrestored', () => {
    stop();
    host.classList.add('has-model');
  });
  return {
    start(text) {
      cancelAnimationFrame(frame);
      phrase = word = text;
      last = 0;
      started = emphasis = performance.now();
      if (!context.isContextLost()) frame = requestAnimationFrame(animate);
    },
    boundary(index) {
      word = phrase.slice(index).split(/\s/, 1)[0];
      if (performance.now() - emphasis > 520) emphasis = performance.now();
    },
    stop
  };
}
