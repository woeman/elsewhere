// ART: everything about how the Fray looks lives in this file.
// Palettes, skies, host liveries and the mesh builders for horse, rider, soldiers and scenery.
// Mechanics (fields.js, army.js, main.js) only ask for things by name, so an art pass
// (ChatGPT's directions, Meshy CC0 models later) can replace this file without touching gameplay.
import * as THREE from 'three';
import { GLTFLoader } from './vendor/GLTFLoader.js';

// ---------------------------------------------------------------------------
// Palettes per place. Colours are hex strings so they are easy to review.
// ---------------------------------------------------------------------------
export const LOOKS = {
  home: {
    sky: { zenith: '#5d93c9', horizon: '#eadcc0', sun: '#fff1d0', sunDir: [0.45, 0.5, -0.35], sunGlow: 0.6 },
    fog: { color: '#cfd8d6', density: 0.0022 },
    light: { sun: '#fff0d8', sunI: 2.4, sky: '#bcd4ee', ground: '#6b6248', hemiI: 1.1 },
    ground: { grass: '#6c8a45', dry: '#9a9558', rock: '#7a7469', snow: '#f2f2ee', sand: '#d8c79a', mud: '#6a5a40', accent: '#7b6a3a' },
    water: { color: '#3f6f80', deep: '#1e3a4a' },
    grass: { base: '#4f6d2e', tip: '#a3ad5c' },
    trees: 'pine', mist: 0.2, weather: 'none',
  },
  ford: {
    sky: { zenith: '#4a6a8e', horizon: '#dccfb4', sun: '#ffe3b0', sunDir: [-0.55, 0.32, -0.5], sunGlow: 0.8 },
    fog: { color: '#a9b4b8', density: 0.0016 },
    light: { sun: '#ffe2bc', sunI: 2.2, sky: '#a9bed2', ground: '#4b4a36', hemiI: 1.0 },
    ground: { grass: '#5d7739', dry: '#857a45', rock: '#6f6b68', snow: '#eef0f3', sand: '#9b8f6c', mud: '#5b4a36', accent: '#5e4458' }, // accent = heather
    water: { color: '#3b5562', deep: '#1b2a33' },
    grass: { base: '#3c5426', tip: '#7f8a46' },
    trees: 'pine', mist: 0.7, weather: 'drizzle',
  },
  longbow: {
    sky: { zenith: '#6f7f91', horizon: '#dcc69c', sun: '#ffd9a0', sunDir: [0.6, 0.28, 0.4], sunGlow: 0.5 },
    fog: { color: '#b8ab95', density: 0.0021 },
    light: { sun: '#ffd8a8', sunI: 1.9, sky: '#b0b6bb', ground: '#4f4030', hemiI: 1.1 },
    ground: { grass: '#66733b', dry: '#8b7a42', rock: '#77706a', snow: '#eeeeee', sand: '#8e7a58', mud: '#4e3b2a', accent: '#8e5a2a' },
    water: { color: '#4a5550', deep: '#222a26' },
    grass: { base: '#4d5a2a', tip: '#a8954f' },
    trees: 'autumn', mist: 0.4, weather: 'rain',
  },
  steppe: {
    sky: { zenith: '#3569a6', horizon: '#f3c98a', sun: '#ffcf7a', sunDir: [-0.75, 0.14, 0.3], sunGlow: 1.2 },
    fog: { color: '#e2bf90', density: 0.0009 },
    light: { sun: '#ffc985', sunI: 2.6, sky: '#9fb8d6', ground: '#7a6440', hemiI: 0.9 },
    ground: { grass: '#a39a4e', dry: '#c9b064', rock: '#8a7d6c', snow: '#f4f1ec', sand: '#c4ab78', mud: '#7c6648', accent: '#8f9a52' },
    water: { color: '#4f7f99', deep: '#26465a' },
    grass: { base: '#6d6a30', tip: '#b9a65a' },
    trees: 'none', mist: 0.0, weather: 'dust',
  },
  pass: {
    sky: { zenith: '#151b36', horizon: '#b85a36', sun: '#ff8a4a', sunDir: [0.2, 0.06, -0.98], sunGlow: 1.4 },
    fog: { color: '#2d3046', density: 0.0024 },
    light: { sun: '#ff9a62', sunI: 1.8, sky: '#6a78a8', ground: '#4a3a40', hemiI: 1.9 },
    ground: { grass: '#5e6456', dry: '#6e6a5c', rock: '#5c5a66', snow: '#c6cfdf', sand: '#6a645c', mud: '#5a4a40', accent: '#6a7080' },
    water: { color: '#2a3445', deep: '#101520' },
    grass: { base: '#2c302c', tip: '#4f5248' },
    trees: 'pine', mist: 0.5, weather: 'snow',
  },
};

// Host liveries: [cloth, trim, metal]. Order matches words.js FIELDS[id].hosts.
export const LIVERIES = {
  ford:    [['#2c4d8c', '#d9a42b', '#9aa0a6'], ['#8a2626', '#c9c9c9', '#8d969e']],
  longbow: [['#3c6a36', '#c7b48a', '#8c8f8a'], ['#e6dcc4', '#c99c2e', '#d8d2c0']],
  steppe:  [['#a63a26', '#e0c48a', '#9a7a52'], ['#2a5b5b', '#c28b2c', '#b08a44']],
  pass:    [['#3a5a8c', '#c9cfda', '#c4c9d2'], ['#3a2626', '#d4561f', '#4a4446']],
};

export const FX = {
  fire: '#ff8a2a', fireCore: '#fff0b0', smoke: '#8f877f', thunder: '#cfe4ff', gale: '#d8f0ff',
  hearten: '#ffd76a', portal: '#9fe8ff', portalCore: '#ffffff', aim: '#ffe6a0', torch: '#ff9a3a', dust: '#b8a888',
  spellHand: '#9fe0ff',
};

export const HUD_STYLE = { ink: '#f1e6d2', dim: '#b9a995', panel: 'rgba(18,14,20,0.62)', accent: '#e8c27a' };

// ---------------------------------------------------------------------------
// Geometry kit. Parts carry vertex colours plus two flags the crowd shader reads:
// aPart (0 still, 1 left leg / front-left+back-right, 2 right leg, 3 weapon arm, 4 shield arm)
// aTint (1 = take the host's cloth colour from the instance colour).
// ---------------------------------------------------------------------------
const C = (hex) => new THREE.Color(hex);

class Kit {
  constructor() { this.parts = []; }
  add(geo, color, { part = 0, tint = 0, pos = [0, 0, 0], rot = [0, 0, 0], scale = [1, 1, 1] } = {}) {
    const g = geo.index ? geo.toNonIndexed() : geo.clone();
    const m = new THREE.Matrix4().compose(
      new THREE.Vector3(...pos),
      new THREE.Quaternion().setFromEuler(new THREE.Euler(...rot)),
      new THREE.Vector3(...scale));
    g.applyMatrix4(m);
    const n = g.attributes.position.count;
    const col = new Float32Array(n * 3), pa = new Float32Array(n), ti = new Float32Array(n);
    const c = C(color);
    for (let i = 0; i < n; i++) { col[i * 3] = c.r; col[i * 3 + 1] = c.g; col[i * 3 + 2] = c.b; pa[i] = part; ti[i] = tint; }
    g.setAttribute('color', new THREE.BufferAttribute(col, 3));
    g.setAttribute('aPart', new THREE.BufferAttribute(pa, 1));
    g.setAttribute('aTint', new THREE.BufferAttribute(ti, 1));
    if (g.attributes.uv) g.deleteAttribute('uv');
    this.parts.push(g);
    return this;
  }
  build() {
    let total = 0;
    for (const g of this.parts) total += g.attributes.position.count;
    const out = new THREE.BufferGeometry();
    for (const [name, size] of [['position', 3], ['normal', 3], ['color', 3], ['aPart', 1], ['aTint', 1]]) {
      const arr = new Float32Array(total * size);
      let o = 0;
      for (const g of this.parts) { arr.set(g.attributes[name].array, o); o += g.attributes[name].array.length; }
      out.setAttribute(name, new THREE.BufferAttribute(arr, size));
    }
    out.computeBoundingSphere();
    return out;
  }
}

const box = (w, h, d) => new THREE.BoxGeometry(w, h, d);
const cyl = (rt, rb, h, s = 6) => new THREE.CylinderGeometry(rt, rb, h, s);
const sph = (r, w = 6, h = 4) => new THREE.SphereGeometry(r, w, h);
const cone = (r, h, s = 6) => new THREE.ConeGeometry(r, h, s);

// Soldier kinds the battle sim asks for: 'foot', 'archer', 'pike', 'rider', 'horsebow'.
// Local frame: +Z is forward, feet at y=0. Hips at 0.9, shoulders at 1.42.
export function soldierGeometry(kind) {
  const k = new Kit();
  const skin = '#c9a184', dark = '#3a3330', leather = '#5b4330', wood = '#6b4f33', steel = '#b9bec4';
  if (kind === 'rider' || kind === 'horsebow') {
    // Horse body with a caparison in host colours, rider on top.
    const coat = kind === 'horsebow' ? '#7a5a3c' : '#4a3a30';
    k.add(cyl(0.38, 0.42, 1.5, 7), coat, { pos: [0, 1.3, 0], rot: [Math.PI / 2, 0, 0] });
    k.add(cyl(0.44, 0.46, 1.1, 7), '#ffffff', { tint: 1, pos: [0, 1.25, -0.1], rot: [Math.PI / 2, 0, 0] });
    k.add(cyl(0.16, 0.24, 0.8, 6), coat, { pos: [0, 1.75, 0.82], rot: [-0.7, 0, 0] });
    k.add(box(0.2, 0.22, 0.55), coat, { pos: [0, 2.0, 1.12], rot: [0.5, 0, 0] });
    k.add(box(0.06, 0.5, 0.08), dark, { pos: [0, 1.65, -0.85], rot: [0.5, 0, 0] });
    for (const [x, z, p] of [[-0.22, 0.55, 1], [0.22, 0.55, 2], [-0.22, -0.55, 2], [0.22, -0.55, 1]])
      k.add(cyl(0.07, 0.06, 1.05, 5), coat, { part: p, pos: [x, 0.55, z] });
    // rider
    k.add(cyl(0.2, 0.24, 0.7, 6), '#ffffff', { tint: 1, pos: [0, 2.1, -0.05] });
    k.add(sph(0.14), skin, { pos: [0, 2.6, -0.05] });
    k.add(cone(0.17, 0.3, 6), steel, { pos: [0, 2.78, -0.05] });
    if (kind === 'rider') k.add(cyl(0.03, 0.03, 3.0, 4), wood, { part: 3, pos: [0.3, 2.3, 0.6], rot: [1.25, 0, 0] });
    else k.add(new THREE.TorusGeometry(0.42, 0.025, 3, 8, Math.PI), wood, { part: 4, pos: [-0.3, 2.25, 0.2], rot: [0, Math.PI / 2, Math.PI / 2] });
    return k.build();
  }
  // Foot soldiers
  k.add(cyl(0.085, 0.07, 0.9, 5), dark, { part: 1, pos: [-0.12, 0.45, 0] });
  k.add(cyl(0.085, 0.07, 0.9, 5), dark, { part: 2, pos: [0.12, 0.45, 0] });
  k.add(cyl(0.2, 0.27, 0.62, 7), '#ffffff', { tint: 1, pos: [0, 1.15, 0] });         // tunic
  k.add(cyl(0.29, 0.31, 0.22, 7), '#ffffff', { tint: 1, pos: [0, 0.85, 0] });        // skirt / kilt
  k.add(sph(0.14, 7, 5), skin, { pos: [0, 1.6, 0] });
  if (kind === 'archer') {
    k.add(sph(0.16, 7, 4), leather, { pos: [0, 1.66, 0], scale: [1, 0.7, 1] });
    k.add(new THREE.TorusGeometry(0.55, 0.02, 3, 10, Math.PI), wood, { part: 4, pos: [-0.28, 1.3, 0.2], rot: [0, Math.PI / 2, Math.PI / 2] });
    k.add(cyl(0.07, 0.07, 0.55, 5), leather, { pos: [0.1, 1.3, -0.22], rot: [0.3, 0, 0] });
  } else {
    k.add(cone(0.17, 0.26, 7), steel, { pos: [0, 1.79, 0] });
    if (kind === 'pike') k.add(cyl(0.025, 0.025, 4.2, 4), wood, { part: 3, pos: [0.25, 1.6, 0.9], rot: [1.15, 0, 0] });
    else {
      k.add(cyl(0.025, 0.025, 2.2, 4), wood, { part: 3, pos: [0.28, 1.45, 0.25], rot: [0.25, 0, 0] });
      k.add(cone(0.05, 0.22, 4), steel, { part: 3, pos: [0.28, 2.54, 0.52], rot: [0.25, 0, 0] });
      k.add(cyl(0.34, 0.34, 0.06, 8), '#ffffff', { part: 4, tint: 1, pos: [-0.3, 1.2, 0.12], rot: [0, 0, Math.PI / 2] });
    }
  }
  return k.build();
}

// The warlock's own horse: a proper rig with leg pivots the ride code animates.
export function buildHorse() {
  const coat = new THREE.MeshStandardMaterial({ color: '#6a4128', roughness: 0.7 });
  const mane = new THREE.MeshStandardMaterial({ color: '#0e0b0a', roughness: 1 });
  const tack = new THREE.MeshStandardMaterial({ color: '#4a2f22', roughness: 0.8 });
  const cloth = new THREE.MeshStandardMaterial({ color: '#3b2650', roughness: 0.9 });
  const glow = new THREE.MeshStandardMaterial({ color: '#9fe0ff', emissive: '#4fb6ff', emissiveIntensity: 1.6 });
  const g = new THREE.Group();
  const body = new THREE.Group(); body.position.y = 1.45; g.add(body);
  const torso = new THREE.Mesh(new THREE.CapsuleGeometry(0.42, 1.25, 6, 12), coat);
  torso.rotation.x = Math.PI / 2; torso.scale.set(1, 1, 1.08); body.add(torso);
  const rump = new THREE.Mesh(new THREE.SphereGeometry(0.47, 14, 10), coat); rump.position.set(0, 0.05, -0.62); rump.scale.set(0.82, 0.95, 1.05); body.add(rump);
  const chest = new THREE.Mesh(new THREE.SphereGeometry(0.45, 14, 10), coat); chest.position.set(0, 0.02, 0.6); body.add(chest);
  const neckPivot = new THREE.Group(); neckPivot.position.set(0, 0.25, 0.75); body.add(neckPivot);
  const neck = new THREE.Mesh(new THREE.CapsuleGeometry(0.2, 0.75, 6, 10), coat);
  neck.position.set(0, 0.42, 0.22); neck.rotation.x = 0.62; neckPivot.add(neck);
  const maneM = new THREE.Mesh(new THREE.BoxGeometry(0.07, 0.95, 0.22), mane);
  maneM.position.set(0, 0.5, 0.06); maneM.rotation.x = 0.62; neckPivot.add(maneM);
  const head = new THREE.Group(); head.position.set(0, 0.86, 0.5); neckPivot.add(head);
  const skull = new THREE.Mesh(new THREE.CapsuleGeometry(0.15, 0.42, 6, 10), coat);
  skull.rotation.x = 1.9; skull.position.set(0, -0.05, 0.16); head.add(skull);
  for (const s of [-1, 1]) {
    const ear = new THREE.Mesh(new THREE.ConeGeometry(0.05, 0.16, 5), coat); ear.position.set(0.08 * s, 0.17, -0.02); head.add(ear);
    const eye = new THREE.Mesh(new THREE.SphereGeometry(0.03, 6, 4), glow); eye.position.set(0.13 * s, 0.03, 0.12); head.add(eye);
  }
  const bridle = new THREE.Mesh(new THREE.TorusGeometry(0.15, 0.015, 4, 12), tack); bridle.position.set(0, -0.08, 0.26); bridle.rotation.x = 0.3; head.add(bridle);
  const tail = new THREE.Group(); tail.position.set(0, 0.25, -1.02); body.add(tail);
  const tailM = new THREE.Mesh(new THREE.ConeGeometry(0.12, 0.95, 6), mane); tailM.position.set(0, -0.42, -0.1); tailM.rotation.x = Math.PI + 0.3; tail.add(tailM);
  const saddle = new THREE.Mesh(new THREE.CylinderGeometry(0.46, 0.46, 0.5, 12, 1, true, -1.2, 2.4), cloth);
  saddle.rotation.z = Math.PI / 2; saddle.rotation.y = Math.PI / 2; saddle.position.set(0, 0.08, -0.05); body.add(saddle);
  const legs = [];
  for (const [x, z, front] of [[-0.24, 0.6, 1], [0.24, 0.6, 1], [-0.24, -0.62, 0], [0.24, -0.62, 0]]) {
    const hip = new THREE.Group(); hip.position.set(x, -0.15, z); body.add(hip);
    const upper = new THREE.Mesh(new THREE.CapsuleGeometry(0.1, 0.5, 4, 8), coat); upper.position.y = -0.32; hip.add(upper);
    const knee = new THREE.Group(); knee.position.y = -0.65; hip.add(knee);
    const lower = new THREE.Mesh(new THREE.CapsuleGeometry(0.06, 0.5, 4, 8), coat); lower.position.y = -0.3; knee.add(lower);
    const hoof = new THREE.Mesh(new THREE.CylinderGeometry(0.08, 0.1, 0.1, 8), mane); hoof.position.y = -0.62; knee.add(hoof);
    legs.push({ hip, knee, front });
  }
  g.traverse((o) => { if (o.isMesh) { o.castShadow = true; } });
  return { group: g, body, neckPivot, head, tail, legs, seatY: 1.95 };
}

// The rider: a hooded warlock with a crooked hat and a glowing casting hand.
export function buildRider(renderer) {
  const robe = new THREE.MeshStandardMaterial({ color: '#45335c', roughness: 0.85 });
  const trim = new THREE.MeshStandardMaterial({ color: '#b08a4a', roughness: 0.6, metalness: 0.4 });
  const skin = new THREE.MeshStandardMaterial({ color: '#b8957a', roughness: 0.8 });
  const glowM = new THREE.MeshStandardMaterial({ color: '#bfefff', emissive: '#5fc8ff', emissiveIntensity: 2.2 });
  const g = new THREE.Group();
  const torso = new THREE.Mesh(new THREE.CylinderGeometry(0.2, 0.3, 0.75, 10), robe); torso.position.y = 0.38; g.add(torso);
  const cloak = new THREE.Mesh(new THREE.ConeGeometry(0.42, 1.0, 10, 1, true), robe); cloak.position.set(0, 0.3, -0.08); g.add(cloak);
  const head = new THREE.Mesh(new THREE.SphereGeometry(0.15, 10, 8), skin); head.position.y = 0.92; g.add(head);
  const brim = new THREE.Mesh(new THREE.CylinderGeometry(0.36, 0.36, 0.03, 16), robe); brim.position.y = 1.03; g.add(brim);
  const hat = new THREE.Mesh(new THREE.ConeGeometry(0.2, 0.62, 10), robe); hat.position.set(0, 1.32, -0.06); hat.rotation.x = -0.35; g.add(hat);
  const band = new THREE.Mesh(new THREE.CylinderGeometry(0.205, 0.205, 0.06, 12), trim); band.position.y = 1.08; g.add(band);
  const armR = new THREE.Group(); armR.position.set(0.26, 0.68, 0); g.add(armR);
  const sleeve = new THREE.Mesh(new THREE.CylinderGeometry(0.06, 0.09, 0.55, 6), robe); sleeve.position.y = -0.26; armR.add(sleeve);
  const hand = new THREE.Mesh(new THREE.SphereGeometry(0.07, 8, 6), glowM); hand.position.y = -0.56; armR.add(hand);
  const armL = new THREE.Group(); armL.position.set(-0.26, 0.68, 0); g.add(armL);
  const sleeveL = sleeve.clone(); armL.add(sleeveL);
  g.traverse((o) => { if (o.isMesh) o.castShadow = true; });
  // The Commuter (Elsewhere's warlock, the same model as the Unity game) stands in the stirrups in
  // place of the stand-in once his model loads; the glowing casting hand stays at his right hand.
  // See preview/shared/commuter.js.
  const standIn = [torso, cloak, head, brim, hat, band, sleeve, sleeveL];
  const commuter = window.ElsewhereCommuter
    ? window.ElsewhereCommuter.create(THREE, GLTFLoader, { height: 1.35, renderer, onReady: () => {
      for (const o of standIn) o.visible = false;
      armR.position.set(0.3, 0.95, 0.12); hand.position.y = -0.22; hand.scale.setScalar(0.7);
    } })
    : null;
  if (commuter) { commuter.root.visible = false; commuter.whenReady.then((c) => { c.root.visible = c.ready; }); g.add(commuter.root); }
  return { group: g, armR, armL, hand, commuter };
}

// Banner for each regiment: pole and a cloth that the main loop waves.
export function buildBanner(colors) {
  const g = new THREE.Group();
  const pole = new THREE.Mesh(new THREE.CylinderGeometry(0.04, 0.05, 5.2, 5), new THREE.MeshLambertMaterial({ color: '#4a3826' }));
  pole.position.y = 2.6; g.add(pole);
  const geo = new THREE.PlaneGeometry(1.5, 1.9, 8, 4); geo.translate(0.75, 0, 0);
  const mat = new THREE.MeshLambertMaterial({ color: colors[0], side: THREE.DoubleSide });
  const cloth = new THREE.Mesh(geo, mat); cloth.position.set(0.05, 4.2, 0); g.add(cloth);
  const stripe = new THREE.Mesh(new THREE.PlaneGeometry(1.5, 0.25).translate(0.75, 0, 0), new THREE.MeshLambertMaterial({ color: colors[1], side: THREE.DoubleSide }));
  stripe.position.set(0.05, 4.6, 0.01); g.add(stripe);
  const finial = new THREE.Mesh(new THREE.ConeGeometry(0.08, 0.3, 5), new THREE.MeshLambertMaterial({ color: colors[1] }));
  finial.position.y = 5.35; g.add(finial);
  return { group: g, cloth, base: geo.attributes.position.array.slice() };
}

// Scenery pieces (instanced by the scenery code). Each returns a vertex-coloured geometry.
export function treeGeometry(kind, variant = 0) {
  const k = new Kit();
  if (kind === 'pine') {
    k.add(cyl(0.18, 0.28, 2.4, 5), '#4a3828', { pos: [0, 1.2, 0] });
    const greens = ['#2f4a33', '#34503a', '#2a4030'];
    for (let i = 0; i < 4; i++) k.add(cone(2.1 - i * 0.42, 2.6, 7), greens[(i + variant) % 3], { pos: [0, 2.6 + i * 1.55, 0] });
  } else if (kind === 'autumn') {
    k.add(cyl(0.22, 0.34, 3.2, 6), '#4b3a2c', { pos: [0, 1.6, 0] });
    const fol = [['#b5642a', '#c98a35', '#8f3f1f'], ['#c9a03a', '#a87a2a', '#d0b050'], ['#7d5a2a', '#9a4a24', '#b87a3a']][variant % 3];
    k.add(new THREE.IcosahedronGeometry(2.3, 1), fol[0], { pos: [0, 4.6, 0], scale: [1, 0.85, 1] });
    k.add(new THREE.IcosahedronGeometry(1.6, 1), fol[1], { pos: [1.2, 4.0, 0.4] });
    k.add(new THREE.IcosahedronGeometry(1.5, 1), fol[2], { pos: [-1.0, 4.2, -0.6] });
  } else { // birch / sparse
    k.add(cyl(0.12, 0.16, 4, 5), '#d8d2c4', { pos: [0, 2, 0] });
    k.add(new THREE.IcosahedronGeometry(1.4, 1), '#7c8a3a', { pos: [0, 4.4, 0], scale: [0.8, 1.3, 0.8] });
  }
  return k.build();
}

export function rockGeometry(seed = 1) {
  const g = new THREE.IcosahedronGeometry(1, 1);
  const p = g.attributes.position;
  let s = seed * 77.7;
  for (let i = 0; i < p.count; i++) {
    s = (s * 16807) % 2147483647;
    const f = 0.75 + ((s % 1000) / 1000) * 0.5;
    p.setXYZ(i, p.getX(i) * f * 1.3, p.getY(i) * f * 0.8, p.getZ(i) * f);
  }
  g.computeVertexNormals();
  return new Kit().add(g, '#8a847a').build();
}

export function bushGeometry(color) {
  return new Kit().add(new THREE.IcosahedronGeometry(0.7, 0), color, { pos: [0, 0.35, 0], scale: [1.2, 0.6, 1.1] }).build();
}

export function stakeGeometry() {
  return new Kit().add(cyl(0.02, 0.08, 1.8, 4), '#7a5a3a', { pos: [0, 0.6, 0.35], rot: [0.75, 0, 0] }).build();
}

export function wagonGeometry() {
  const k = new Kit();
  k.add(box(1.8, 0.7, 4.0), '#6b4a2c', { pos: [0, 1.1, 0] });
  k.add(new THREE.CylinderGeometry(1.0, 1.0, 3.6, 10, 1, true, 0, Math.PI), '#d8ccb0', { pos: [0, 1.45, 0], rot: [Math.PI / 2, 0, 0], scale: [0.95, 1, 1] });
  for (const [x, z] of [[-0.95, 1.3], [0.95, 1.3], [-0.95, -1.3], [0.95, -1.3]])
    k.add(new THREE.TorusGeometry(0.55, 0.06, 4, 12), '#3a2a1a', { pos: [x, 0.55, z], rot: [0, Math.PI / 2, 0] });
  return k.build();
}

export function yurtGeometry() {
  const k = new Kit();
  k.add(cyl(3.2, 3.2, 2.2, 14), '#e8dcc4', { pos: [0, 1.1, 0] });
  k.add(cone(3.5, 1.8, 14), '#d6c7a8', { pos: [0, 3.1, 0] });
  k.add(box(1.0, 1.6, 0.2), '#a63a26', { pos: [0, 0.8, 3.15] });
  return k.build();
}

// The Hoofstone: two standing stones and a lintel, with a glowing veil between them.
export function buildPortal() {
  const g = new THREE.Group();
  const stone = new THREE.MeshStandardMaterial({ color: '#6e6a66', roughness: 0.95 });
  const rune = new THREE.MeshStandardMaterial({ color: '#9fe8ff', emissive: '#4fc8ff', emissiveIntensity: 1.8 });
  for (const s of [-1, 1]) {
    const st = new THREE.Mesh(new THREE.BoxGeometry(1.4, 7.5, 1.3, 2, 6, 2), stone);
    const p = st.geometry.attributes.position;
    for (let i = 0; i < p.count; i++) p.setX(i, p.getX(i) * (1 - (p.getY(i) + 3.75) * 0.03));
    st.geometry.computeVertexNormals();
    st.position.set(3.2 * s, 3.75, 0); st.rotation.z = -0.04 * s; st.castShadow = true; g.add(st);
    for (let r = 0; r < 3; r++) {
      const m = new THREE.Mesh(new THREE.BoxGeometry(0.12, 0.5, 0.05), rune);
      m.position.set(3.2 * s, 2 + r * 1.4, 0.68); g.add(m);
    }
  }
  const lintel = new THREE.Mesh(new THREE.BoxGeometry(8.6, 1.2, 1.5), stone); lintel.position.y = 8.0; lintel.castShadow = true; g.add(lintel);
  const veilMat = new THREE.ShaderMaterial({
    transparent: true, depthWrite: false, side: THREE.DoubleSide, blending: THREE.AdditiveBlending,
    uniforms: { uTime: { value: 0 }, uColor: { value: C(FX.portal) } },
    vertexShader: 'varying vec2 vUv; void main(){ vUv=uv; gl_Position=projectionMatrix*modelViewMatrix*vec4(position,1.0); }',
    fragmentShader: `uniform float uTime; uniform vec3 uColor; varying vec2 vUv;
      void main(){ vec2 c=vUv-0.5; float r=length(c*vec2(1.0,0.8)); float a=atan(c.y,c.x);
        float swirl=0.5+0.5*sin(a*5.0+r*22.0-uTime*2.5);
        float edge=smoothstep(0.5,0.18,r); float core=smoothstep(0.25,0.0,r);
        gl_FragColor=vec4(uColor*(0.6+swirl*0.8)+vec3(core), edge*(0.35+0.4*swirl)); }`,
  });
  const veil = new THREE.Mesh(new THREE.PlaneGeometry(5.4, 7.2), veilMat); veil.position.y = 3.9; g.add(veil);
  return { group: g, veil };
}

// Home sketch: the shared waterside start (boat shed, skate annex, car garage belong to sibling worlds;
// they are drawn here only as plain massing so the stable sits in context).
export function buildHomeMassing() {
  const g = new THREE.Group();
  const wood = new THREE.MeshStandardMaterial({ color: '#6b5440', roughness: 0.9 });
  const roof = new THREE.MeshStandardMaterial({ color: '#3a3236', roughness: 0.8 });
  const stoneM = new THREE.MeshStandardMaterial({ color: '#8a857c', roughness: 0.95 });
  const ghost = new THREE.MeshStandardMaterial({ color: '#9a948a', roughness: 1, transparent: true, opacity: 0.55 });
  const building = (x0, x1, z0, z1, h, mat, roofMat) => {
    const w = x1 - x0, d = z1 - z0;
    const b = new THREE.Mesh(new THREE.BoxGeometry(w, h, d), mat); b.position.set((x0 + x1) / 2, h / 2, (z0 + z1) / 2); b.castShadow = b.receiveShadow = true; g.add(b);
    const r = new THREE.Mesh(new THREE.CylinderGeometry(0.01, Math.max(w, d) * 0.72, 3, 4, 1), roofMat);
    r.rotation.y = Math.PI / 4; r.scale.set(w / Math.max(w, d), 1, d / Math.max(w, d)); r.position.set((x0 + x1) / 2, h + 1.5, (z0 + z1) / 2); r.castShadow = true; g.add(r);
    return b;
  };
  building(-14, -2, -10, 0, 6, ghost, roof);      // boat shed (skate thread)
  building(-14, -2, -22, -10, 5, ghost, roof);    // skate room annex (skate thread)
  building(-36, -14, -10, -2, 5.5, ghost, roof);  // car garage (car thread)
  // The stable (this world): open-fronted, three stalls, facing the paddock.
  building(15, 20, -22, -9, 4.2, wood, roof);
  // jetty: stone pier out along +Z
  const pier = new THREE.Mesh(new THREE.BoxGeometry(3.4, 1.3, 72), stoneM); pier.position.set(0, 0.2, 36); pier.receiveShadow = true; g.add(pier);
  // paddock fence X 4..20, Z -26..-6, gap at the landward side for the Hoofstone
  const rail = new THREE.MeshStandardMaterial({ color: '#7a6247', roughness: 0.9 });
  const post = (x, z) => { const p = new THREE.Mesh(new THREE.CylinderGeometry(0.08, 0.1, 1.5, 5), rail); p.position.set(x, 0.75, z); p.castShadow = true; g.add(p); };
  const railSeg = (x0, z0, x1, z1) => {
    const len = Math.hypot(x1 - x0, z1 - z0);
    for (const y of [0.6, 1.2]) {
      const r = new THREE.Mesh(new THREE.BoxGeometry(0.08, 0.1, len), rail);
      r.position.set((x0 + x1) / 2, y, (z0 + z1) / 2); r.rotation.y = Math.atan2(x1 - x0, z1 - z0); g.add(r);
    }
    const n = Math.ceil(len / 2.5); for (let i = 0; i <= n; i++) post(x0 + (x1 - x0) * i / n, z0 + (z1 - z0) * i / n);
  };
  railSeg(4, -6, 4, -26); railSeg(20, -6, 20, -26); railSeg(4, -26, 9, -26); railSeg(15, -26, 20, -26); railSeg(4, -6, 6, -6); railSeg(18, -6, 20, -6);
  return g;
}

// Siege wall across the pass: curtain wall, towers, gatehouse, braziers. Returns group + brazier points.
export function buildWall(spec) {
  const g = new THREE.Group();
  const stone = new THREE.MeshStandardMaterial({ color: '#5d5a62', roughness: 0.95 });
  const dark = new THREE.MeshStandardMaterial({ color: '#2c2a30', roughness: 1 });
  const fire = new THREE.MeshStandardMaterial({ color: '#ffb060', emissive: '#ff7a2a', emissiveIntensity: 3 });
  const w = spec.x1 - spec.x0;
  const curtain = new THREE.Mesh(new THREE.BoxGeometry(w, spec.height, spec.thick, 24, 4, 2), stone);
  const p = curtain.geometry.attributes.position;
  for (let i = 0; i < p.count; i++) { if (p.getY(i) < 0) p.setZ(i, p.getZ(i) * 1.25); }
  curtain.geometry.computeVertexNormals();
  curtain.position.set((spec.x0 + spec.x1) / 2, spec.base + spec.height / 2, spec.z); curtain.castShadow = curtain.receiveShadow = true; g.add(curtain);
  // crenellations on the outer edge
  const merlon = new THREE.BoxGeometry(1.1, 1.2, 0.6);
  const n = Math.floor(w / 2.2);
  const merlons = new THREE.InstancedMesh(merlon, stone, n);
  const m4 = new THREE.Matrix4();
  for (let i = 0; i < n; i++) { m4.makeTranslation(spec.x0 + 1.1 + i * 2.2, spec.base + spec.height + 0.6, spec.z + spec.thick / 2 - 0.3); merlons.setMatrixAt(i, m4); }
  merlons.castShadow = true; g.add(merlons);
  const braziers = [];
  for (const tx of spec.towers) {
    const t = new THREE.Mesh(new THREE.CylinderGeometry(4.2, 5, spec.height + 8, 10), stone);
    t.position.set(tx, spec.base + (spec.height + 8) / 2, spec.z); t.castShadow = true; g.add(t);
    const r = new THREE.Mesh(new THREE.ConeGeometry(5, 6, 10), dark); r.position.set(tx, spec.base + spec.height + 11, spec.z); g.add(r);
    const b = new THREE.Mesh(new THREE.SphereGeometry(0.5, 8, 6), fire); b.position.set(tx, spec.base + spec.height + 8.6, spec.z + 4.6); g.add(b);
    braziers.push(b.position.clone());
  }
  const gate = new THREE.Mesh(new THREE.BoxGeometry(14, spec.height + 4, spec.thick + 4), stone);
  gate.position.set(spec.gateX, spec.base + (spec.height + 4) / 2, spec.z); gate.castShadow = true; g.add(gate);
  const doors = new THREE.Mesh(new THREE.BoxGeometry(6, 8, 0.4), new THREE.MeshStandardMaterial({ color: '#3a2a1e', roughness: 1 }));
  doors.position.set(spec.gateX, spec.base + 4, spec.z + spec.thick / 2 + 2.1); g.add(doors);
  for (const x of spec.ladders) {
    const lad = new THREE.Group();
    for (const s of [-0.35, 0.35]) { const rl = new THREE.Mesh(new THREE.BoxGeometry(0.1, spec.height + 2, 0.1), dark); rl.position.set(s, (spec.height + 2) / 2, 0); lad.add(rl); }
    for (let r = 0; r < 10; r++) { const rung = new THREE.Mesh(new THREE.BoxGeometry(0.7, 0.06, 0.06), dark); rung.position.y = 0.8 + r * 1.4; lad.add(rung); }
    lad.position.set(x, spec.base, spec.z + spec.thick / 2 + 1.6); lad.rotation.x = -0.12; g.add(lad);
  }
  return { group: g, braziers };
}

// Far castle silhouette for the home sketch (Haven Isle's gothic castle, distant).
export function buildDistantCastle() {
  const g = new THREE.Group();
  const m = new THREE.MeshStandardMaterial({ color: '#6a6470', roughness: 1 });
  const add = (geo, x, y, z) => { const o = new THREE.Mesh(geo, m); o.position.set(x, y, z); g.add(o); };
  add(new THREE.BoxGeometry(30, 18, 16), 0, 9, 0);
  for (const [x, h] of [[-15, 34], [15, 30], [-4, 44], [7, 26]]) { add(new THREE.CylinderGeometry(3, 3.4, h, 8), x, h / 2, 0); add(new THREE.ConeGeometry(3.8, 12, 8), x, h + 6, 0); }
  return g;
}

// Impostor colours: the crowd renderer bakes far sprites from the same geometry, so nothing else to set here.
export const IMPOSTOR = { cellW: 64, cellH: 128, frames: 4, viewPitch: 0.18 };
