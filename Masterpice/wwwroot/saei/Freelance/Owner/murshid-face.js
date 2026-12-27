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
  for (let i = 0; i < indices.length; i += 3) {
    const triangle = indices.subarray(i, i + 3);
    if (triangle.every(j => base.getVertexPosition(j, point).applyMatrix4(base.matrixWorld).y < waistbandHeight)) {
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
  return smile => {
    portrait.morphTargetInfluences[0] = smile;
    for (const finger of grip) finger.morphTargetInfluences[0] = smile;
  };
}
