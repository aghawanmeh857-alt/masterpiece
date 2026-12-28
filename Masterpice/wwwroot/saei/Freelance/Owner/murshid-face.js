import { GLTFLoader } from './murshid-engine.js';

function fitSleeve(part, base, bones, model) {
  const side = part.name.slice(-1);
  const sleeve = base.clone(false);
  sleeve.name = part.name;
  sleeve.material = part.material;
  sleeve.geometry = part.geometry.scale(.001, .001, .001);
  const positions = sleeve.geometry.attributes.position;
  const Attribute = positions.constructor;
  const indices = new Attribute(new Uint16Array(positions.count * 4), 4);
  const weights = new Attribute(new Float32Array(positions.count * 4), 4);
  const elbow = bones.get('LowArm_' + side);
  const upper = bones.get('upArm_' + side);
  for (let i = 0; i < positions.count; i++) {
    const t = Math.min(1, Math.max(0, (1.097 - positions.getY(i)) / .104));
    const bend = t * t * (3 - 2 * t);
    indices.setXYZW(i, 0, 1, 0, 0);
    weights.setXYZW(i, 1 - bend, bend, 0, 0);
  }
  sleeve.geometry.setAttribute('skinIndex', indices);
  sleeve.geometry.setAttribute('skinWeight', weights);
  sleeve.position.set(0, 0, 0);
  sleeve.quaternion.identity();
  sleeve.scale.setScalar(1);
  model.add(sleeve);
  sleeve.bind(new base.skeleton.constructor([upper, elbow]));
  sleeve.frustumCulled = false;
}

function keepTrousers(base) {
  const point = base.position.clone();
  const { geometry } = base;
  const indices = geometry.index.array;
  // Keep the waistband tucked inside the jacket so the animated meshes overlap.
  const waistbandHeight = 1.01;
  const kept = [];
  // The hanging sleeves also end below the waistband. The detailed sleeves replace them.
  const { skinIndex, skinWeight } = geometry.attributes;
  const onArm = vertex => [0, 1, 2, 3].some(slot => skinWeight.getComponent(vertex, slot) > .2 &&
    /^(Clav|upArm|LowArm|Wrist|thumb|Ring|Index|Second|Pink)/.test(base.skeleton.bones[skinIndex.getComponent(vertex, slot)].name));
  for (let i = 0; i < indices.length; i += 3) {
    const triangle = indices.subarray(i, i + 3);
    if (!triangle.some(onArm) && triangle.every(j => base.getVertexPosition(j, point).applyMatrix4(base.matrixWorld).y < waistbandHeight)) {
      kept.push(...triangle);
    }
  }
  geometry.setIndex(kept);
}


function trimSkin(mesh) {
  const { geometry, skeleton } = mesh;
  const { skinIndex, skinWeight } = geometry.attributes;
  const replaced = new Set();
  for (let i = 0; i < skinIndex.count; i++) {
    for (let slot = 0; slot < 4; slot++) {
      const bone = skeleton.bones[skinIndex.getComponent(i, slot)];
      if (skinWeight.getComponent(i, slot) > .45 &&
          /^(Head|Neck|Wrist|LowArm|thumb|Ring|Index|Second|Pink)/.test(bone.name)) {
        replaced.add(i);
        break;
      }
    }
  }
  const indices = geometry.index.array;
  const kept = [];
  for (let i = 0; i < indices.length; i += 3) {
    const a = indices[i], b = indices[i + 1], c = indices[i + 2];
    if (!replaced.has(a) && !replaced.has(b) && !replaced.has(c)) kept.push(a, b, c);
  }
  geometry.setIndex(kept);
}

// The face is a front portrait, so expressions move the sampled point of that portrait.
// Coordinates are pixels of the 1254 px square texture, with y pointing down.
const faceWarp = `
uniform vec2 uGaze;
uniform float uBlink, uBrow, uFrown, uSmile, uMouth;
float mouthInside = 0.0, mouthDepth = 0.0;
float spot(vec2 p, vec2 center, vec2 size) { vec2 q = (p - center) / size; return exp(-dot(q, q)); }
vec2 warpEye(vec2 p, float middle) {
  float t = (p.x - middle) / 77.0;
  float arch = 1.0 - t * t;
  if (arch <= 0.0) return p;
  float upper = 634.0 - 33.0 * arch, lower = 634.0 + 7.0 * arch;
  float drop = uBlink * (lower - upper);
  float lid = upper + drop;
  if (p.y < lid) {
    float top = 566.0, foot = max(lid - 12.0, top + 1.0);
    p.y -= drop * clamp((p.y - top) / (foot - top), 0.0, 1.0);
  } else if (p.y < lower) {
    p.y = upper + (p.y - lid) * (lower - upper) / max(lower - lid, 0.001);
    float open = smoothstep(upper + 2.0, upper + 9.0, p.y) * (1.0 - smoothstep(lower - 8.0, lower - 1.0, p.y));
    p -= uGaze * open * arch * arch;
  }
  return p;
}
// The lower lip and chin drop below the line between the lips. The gap shows the teeth and a dark mouth.
vec2 openMouth(vec2 p) {
  float t = (p.x - 640.0) / 128.0;
  float arch = 1.0 - t * t;
  if (uMouth < 0.01 || arch <= 0.0) return p;
  float line = 937.0 + 14.0 * arch, gap = 46.0 * uMouth * sqrt(arch) * arch;
  if (p.y > line + gap) {
    p.y -= gap * (1.0 - smoothstep(line + gap, 1170.0, p.y));
  } else if (p.y > line) {
    mouthInside = smoothstep(0.0, 4.0, p.y - line) * smoothstep(0.0, 4.0, line + gap - p.y);
    mouthDepth = (p.y - line) / 46.0;
    p.y = p.y - line < gap * 0.5 ? line : line + 1.0;
  } else {
    p.y += gap * 0.12 * smoothstep(880.0, line, p.y);
  }
  return p;
}
vec2 warpFace(vec2 uv) {
  vec2 p = uv * 1254.0;
  p.y += uBrow * 20.0 * (spot(p, vec2(462.0, 545.0), vec2(105.0, 42.0)) + spot(p, vec2(792.0, 545.0), vec2(105.0, 42.0)));
  float left = spot(p, vec2(560.0, 558.0), vec2(58.0, 40.0)), right = spot(p, vec2(694.0, 558.0), vec2(58.0, 40.0));
  p.y -= uFrown * 15.0 * (left + right);
  p.x -= uFrown * 9.0 * (left - right);
  float mouthLeft = spot(p, vec2(500.0, 940.0), vec2(62.0, 50.0)), mouthRight = spot(p, vec2(778.0, 940.0), vec2(62.0, 50.0));
  p.y += uSmile * 17.0 * (mouthLeft + mouthRight);
  p.x += uSmile * 11.0 * (mouthLeft - mouthRight);
  p = openMouth(p);
  p = warpEye(p, 474.0);
  p = warpEye(p, 780.0);
  return p / 1254.0;
}
`;

function expressive(material) {
  const uniforms = {
    uGaze: { value: { x: 0, y: 0 } }, uBlink: { value: 0 }, uBrow: { value: 0 },
    uFrown: { value: 0 }, uSmile: { value: 0 }, uMouth: { value: 0 }
  };
  material.onBeforeCompile = shader => {
    Object.assign(shader.uniforms, uniforms);
    shader.fragmentShader = shader.fragmentShader
      .replace('#include <common>', '#include <common>' + faceWarp)
      .replace('#include <map_fragment>', `diffuseColor *= texture2D(map, warpFace(vMapUv));
        vec3 mouthColor = mix(vec3(0.50, 0.45, 0.40), vec3(0.035, 0.010, 0.010), smoothstep(0.24, 0.36, mouthDepth));
        diffuseColor.rgb = mix(diffuseColor.rgb, mouthColor, mouthInside);`);
  };
  return uniforms;
}

// Blinks, small eye movements and eased expressions shared by every Murshid view.
export function createExpressions(updateFace, still = false) {
  const now = { blink: 0, brow: 0, frown: 0, smile: 0, mouth: 0, x: 0, y: 0 };
  let nextBlink = 1200, blinkStart = -1e9, nextGlance = 900, glanceX = 0, glanceY = 0, previous = 0;
  return (time, target = {}, grip = 0) => {
    const step = 1 - Math.exp(-Math.min(80, time - previous) * .011);
    const quick = 1 - Math.exp(-Math.min(80, time - previous) * .03);
    previous = time;
    if (!still && time > nextBlink) {
      blinkStart = time;
      nextBlink = time + (Math.random() < .16 ? 260 : 2300 + Math.random() * 3200);
    }
    if (!still && time > nextGlance) {
      const away = Math.random() < .45;
      glanceX = away ? (Math.random() - .5) * 13 : 0;
      glanceY = away ? (Math.random() - .5) * 4 : 0;
      nextGlance = time + 700 + Math.random() * 2200;
    }
    // Lids close faster than they open.
    const age = time - blinkStart;
    const reflex = age < 75 ? age / 75 : Math.max(0, 1 - (age - 75) / 150);
    now.blink += ((target.blink || 0) - now.blink) * step;
    for (const key of ['brow', 'frown', 'smile']) now[key] += ((target[key] || 0) - now[key]) * step;
    now.mouth += ((target.mouth || 0) - now.mouth) * quick;
    now.x += ((target.x ?? glanceX) - now.x) * quick;
    now.y += ((target.y ?? glanceY) - now.y) * quick;
    updateFace(grip, { ...now, blink: Math.max(now.blink, reflex) });
  };
}

export async function addFace(model) {
  const bones = new Map();
  model.traverse(node => {
    if (node.isBone) bones.set(node.name.replace(/_0\d*$/, ''), node);
  });
  const skin = model.getObjectByName('Object_9');
  if (!skin?.isSkinnedMesh || !['Head','Neck','Wrist_R','Wrist_L'].every(key => bones.has(key))) return;
  const url = new URL('./murshid-face.glb?v=tie7', import.meta.url);
  const { scene } = await new GLTFLoader().loadAsync(url.href);
  const portrait = scene.getObjectByName('Portrait');
  if (!portrait || !scene.getObjectByName('Palm_R')) return;
  const suit = model.getObjectByName('Object_7');
  model.updateMatrixWorld(true);
  const grip = [];
  const materials = new Map();
  let expression;
  for (const part of [...scene.children]) {
    if (part.name.startsWith('Suit')) {
      part.geometry.computeVertexNormals();
      part.material.flatShading = false;
      if (!part.name.startsWith('SuitArm')) {
        part.scale.setScalar(.001);
        bones.get('Chest').attach(part);
      } else {
        fitSleeve(part, suit, bones, model);
      }
      continue;
    }
    const hand = /_(R|L)$/.exec(part.name);
    const neck = part.name === 'Neck';
    const joint = bones.get(hand ? 'Wrist_' + hand[1] : neck ? 'Neck' : 'Head');
    const kind = neck ? 'neck' : !hand ? 'face' : part.name.startsWith('Nail') ? 'nail' : 'skin';
    if (!materials.has(kind)) {
      const mat = part.material.clone();
      mat.flatShading = false;
      mat.color.setScalar({ face: .90, neck: .81, skin: .97, nail: .95 }[kind]);
      if (kind === 'face') expression = expressive(mat);
      if (kind === 'nail') {
        mat.roughness = .5;
      }
      materials.set(kind, mat);
    }
    part.material = materials.get(kind);
    if (neck) {
      // Soft occlusion from the jaw and collar, following the surface around the throat.
      const position = part.geometry.getAttribute('position');
      const colors = position.clone();
      for (let i = 0; i < position.count; i++) {
        const y = position.getY(i);
        const depth = (.31 + .65 * Math.exp(-(((y - 1447) / 23) ** 2))) * (1 - .25 * (position.getX(i) / 56) ** 2);
        colors.setXYZ(i, depth, depth * .94, depth * .91);
      }
      part.geometry.setAttribute('color', colors);
      part.material.vertexColors = true;
    }
    if (part.name.startsWith('Palm')) {
      // The last millimetres of the palm sample the photo's background and show as a pale rim on a fist.
      const points = part.geometry.getAttribute('position'), uv = part.geometry.getAttribute('uv');
      const skinRows = [];
      for (let k = 0; k < points.count; k++) if (points.getY(k) > -94 && points.getY(k) < -82) skinRows.push(k);
      for (let k = 0; k < points.count; k++) {
        if (points.getY(k) > -94 || !skinRows.length) continue;
        const gap = row => Math.hypot(points.getX(row) - points.getX(k), points.getZ(row) - points.getZ(k));
        const nearest = skinRows.reduce((best, row) => gap(row) < gap(best) ? row : best);
        uv.setXY(k, uv.getX(nearest), uv.getY(nearest));
        // Tuck the rim inside the finger roots.
        const tuck = 1 - .85 * Math.min(1, (-94 - points.getY(k)) / 9);
        points.setX(k, points.getX(k) * tuck);
        points.setZ(k, points.getZ(k) * (.25 + .75 * tuck));
      }
    }
    part.geometry.computeVertexNormals();
    part.scale.setScalar(.001);
    if (hand) {
      joint.getWorldPosition(part.position);
      if (hand[1] === 'R' && part.morphTargetInfluences) grip.push(part);
    } else if (!neck) {
      part.position.set(-.002, 1.589, 0);
    }
    joint.attach(part);
  }
  keepTrousers(suit);
  trimSkin(skin);
  return (closed, face = {}) => {
    portrait.morphTargetInfluences[0] = Math.max(0, face.smile ?? closed);
    for (const finger of grip) finger.morphTargetInfluences[0] = closed;
    if (!expression) return;
    expression.uBlink.value = Math.min(1, face.blink || 0);
    expression.uBrow.value = face.brow || 0;
    expression.uFrown.value = face.frown || 0;
    expression.uSmile.value = face.smile || 0;
    expression.uMouth.value = Math.min(1, face.mouth || 0);
    expression.uGaze.value.x = face.x || 0;
    expression.uGaze.value.y = face.y || 0;
  };
}
