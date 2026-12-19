// ============================================================================
//  THE WEND — MODELS
//  Every shape in the prototype is built here, in code, from faceted low-poly
//  primitives (no cubes or voxels). Colours come from art.js. Swap any builder
//  for a loaded model later without touching the game rules: each returns a
//  THREE.Group facing +z with its feet / waterline at y = 0.
// ============================================================================
import * as THREE from 'three';
import { mergeGeometries } from 'three/addons/utils/BufferGeometryUtils.js';
import { GLTFLoader } from 'three/addons/loaders/GLTFLoader.js';
import { ART } from './art.js';

const V3 = (x, y, z) => new THREE.Vector3(x, y, z);

// ---------------------------------------------------------------- materials
/** Lets a lit material glow faintly in its own vertex colours, so shapes read in the Wend's dark (ART.look). */
export function selfLit(mat, amount) {
  mat.onBeforeCompile = (sh) => {
    sh.fragmentShader = sh.fragmentShader.replace('#include <emissivemap_fragment>',
      '#include <emissivemap_fragment>\n#ifdef USE_COLOR\ntotalEmissiveRadiance += vColor.rgb * ' + amount.toFixed(3) + ';\n#endif');
  };
  mat.customProgramCacheKey = () => 'self' + amount;
  return mat;
}
export const MAT = {
  lit: selfLit(new THREE.MeshStandardMaterial({ vertexColors: true, flatShading: true, roughness: 0.78, metalness: 0.04 }), ART.look.selfLight),
  litDouble: selfLit(new THREE.MeshStandardMaterial({ vertexColors: true, flatShading: true, roughness: 0.8, metalness: 0.02, side: THREE.DoubleSide }), ART.look.selfLight),
  glow: new THREE.MeshBasicMaterial({ vertexColors: true }),
  glowDouble: new THREE.MeshBasicMaterial({ vertexColors: true, side: THREE.DoubleSide }),
};

let glowTex = null;
export function glowTexture() {
  if (glowTex) return glowTex;
  const c = document.createElement('canvas'); c.width = c.height = 64;
  const g = c.getContext('2d');
  const r = g.createRadialGradient(32, 32, 0, 32, 32, 32);
  r.addColorStop(0, 'rgba(255,255,255,1)'); r.addColorStop(0.25, 'rgba(255,255,255,0.55)');
  r.addColorStop(0.6, 'rgba(255,255,255,0.12)'); r.addColorStop(1, 'rgba(255,255,255,0)');
  g.fillStyle = r; g.fillRect(0, 0, 64, 64);
  glowTex = new THREE.CanvasTexture(c);
  return glowTex;
}
export function glowSprite(color, size, opacity = 1) {
  const m = new THREE.SpriteMaterial({ map: glowTexture(), color, blending: THREE.AdditiveBlending, depthWrite: false, transparent: true, opacity, fog: true });
  const s = new THREE.Sprite(m); s.scale.setScalar(size);
  return s;
}

// ---------------------------------------------------------------- geometry helpers
/** Non-indexed, no uvs, painted one colour (or a function of position). */
export function paint(geo, color) {
  let g = geo.index ? geo.toNonIndexed() : geo;
  g.deleteAttribute('uv');
  if (g.attributes.uv1) g.deleteAttribute('uv1');
  const n = g.attributes.position.count, col = new Float32Array(n * 3), c = new THREE.Color();
  const p = g.attributes.position;
  for (let i = 0; i < n; i++) {
    if (typeof color === 'function') c.set(color(p.getX(i), p.getY(i), p.getZ(i), i));
    else c.set(color);
    col[i * 3] = c.r; col[i * 3 + 1] = c.g; col[i * 3 + 2] = c.b;
  }
  g.setAttribute('color', new THREE.BufferAttribute(col, 3));
  g.computeVertexNormals();
  return g;
}
export function at(geo, x, y, z, rx = 0, ry = 0, rz = 0, s = 1) {
  const m = new THREE.Matrix4().compose(V3(x, y, z), new THREE.Quaternion().setFromEuler(new THREE.Euler(rx, ry, rz)),
    typeof s === 'number' ? V3(s, s, s) : s);
  geo.applyMatrix4(m);
  return geo;
}
export function merged(list, mat) {
  const m = new THREE.Mesh(mergeGeometries(list, false), mat);
  return m;
}
/** Jitter every vertex by a hash of where it is, so shared corners move together (no cracks). */
export function jitter(geo, amt, seed = 1) {
  const p = geo.attributes.position;
  for (let i = 0; i < p.count; i++) {
    const x = p.getX(i), y = p.getY(i), z = p.getZ(i);
    const h = hash3(Math.round(x * 50), Math.round(y * 50), Math.round(z * 50) + seed * 977);
    const h2 = hash3(Math.round(z * 50) + 3, Math.round(x * 50), Math.round(y * 50) + seed * 31);
    const h3 = hash3(Math.round(y * 50) + 7, Math.round(z * 50), Math.round(x * 50) + seed * 13);
    p.setXYZ(i, x + (h - 0.5) * amt, y + (h2 - 0.5) * amt, z + (h3 - 0.5) * amt);
  }
  return geo;
}
export function hash3(a, b, c) {
  let h = (a * 374761393 + b * 668265263 + c * 2147483647) | 0;
  h = Math.imul(h ^ (h >>> 13), 1274126177);
  return ((h ^ (h >>> 16)) >>> 0) / 4294967296;
}
function tube(points, r, segs = 12, radial = 6) {
  return new THREE.TubeGeometry(new THREE.CatmullRomCurve3(points), segs, r, radial, false);
}
/** A tube that tapers from r0 to r1 (TubeGeometry can't). */
function taperTube(points, r0, r1, segs = 14, radial = 6) {
  const g = tube(points, 1, segs, radial);
  const curve = new THREE.CatmullRomCurve3(points);
  const p = g.attributes.position, tmp = new THREE.Vector3();
  for (let i = 0; i <= segs; i++) {
    const c = curve.getPointAt(i / segs), r = r0 + (r1 - r0) * (i / segs);
    for (let j = 0; j <= radial; j++) {
      const k = i * (radial + 1) + j;
      tmp.fromBufferAttribute(p, k).sub(c).multiplyScalar(r).add(c);
      p.setXYZ(k, tmp.x, tmp.y, tmp.z);
    }
  }
  return g;
}

// ---------------------------------------------------------------- the longship
/** Norse longship, ~23 m. Stand-in until the Meshy longship (see Unity Longship.cs). */
export function buildLongship() {
  const A = ART.longship, root = new THREE.Group();
  const lit = [], glow = [], dbl = [];

  // Clinker hull lofted through stations; plank rows alternate shade.
  const S = 17, J = 9, L = 11.5;
  const pos = [], col = [], idx = [];
  const ca = new THREE.Color(A.hull), cb = new THREE.Color(A.hullDark), ct = new THREE.Color(A.trim);
  const halfW = (tz) => 2.75 * Math.pow(Math.max(0, 1 - tz * tz), 0.55) + 0.06;
  for (let i = 0; i < S; i++) {
    const tz = -1 + 2 * i / (S - 1), z = tz * L;
    const hw = halfW(tz), top = 1.35 + 1.25 * Math.pow(Math.abs(tz), 4), keel = -1.15 * (1 - 0.55 * tz * tz);
    for (let j = 0; j < J; j++) {
      const a = -1 + 2 * j / (J - 1), s = Math.sign(a), m = Math.abs(a);
      pos.push(hw * s * Math.pow(m, 0.62), keel + (top - keel) * Math.pow(m, 1.9), z);
      const c = j === 0 || j === J - 1 ? ct : (j % 2 ? ca : cb);
      col.push(c.r, c.g, c.b);
    }
  }
  for (let i = 0; i < S - 1; i++) for (let j = 0; j < J - 1; j++) {
    const a = i * J + j, b = a + J;
    idx.push(a, b, a + 1, b, b + 1, a + 1);
  }
  let hull = new THREE.BufferGeometry();
  hull.setAttribute('position', new THREE.Float32BufferAttribute(pos, 3));
  hull.setAttribute('color', new THREE.Float32BufferAttribute(col, 3));
  hull.setIndex(idx);
  hull = hull.toNonIndexed(); hull.computeVertexNormals();
  dbl.push(hull);

  // Deck planks.
  const deckPts = [];
  for (let i = 0; i <= 12; i++) { const tz = -0.86 + 1.72 * i / 12; deckPts.push([tz * L, halfW(tz) * 0.86]); }
  const shape = new THREE.Shape();
  deckPts.forEach(([z, w], i) => i ? shape.lineTo(w, z) : shape.moveTo(w, z));
  for (let i = deckPts.length - 1; i >= 0; i--) shape.lineTo(-deckPts[i][1], deckPts[i][0]);
  lit.push(paint(at(new THREE.ShapeGeometry(shape), 0, 0.35, 0, -Math.PI / 2, 0, 0), A.hullDark));

  // Dragon prow and curled stern.
  lit.push(paint(taperTube([V3(0, 1.9, L - 0.4), V3(0, 3.6, L + 0.8), V3(0, 5.4, L + 1.3), V3(0, 6.3, L + 2.3)], 0.55, 0.36, 14, 6), A.dragon));
  lit.push(paint(at(new THREE.ConeGeometry(0.62, 2.1, 6), 0, 6.35, L + 3.25, Math.PI / 2, 0, 0), A.dragon));
  for (const s of [-1, 1]) {
    lit.push(paint(at(new THREE.ConeGeometry(0.16, 1.1, 5), s * 0.32, 7.0, L + 2.1, -0.7, 0, s * 0.35), A.trim));
    glow.push(paint(at(new THREE.OctahedronGeometry(0.13), s * 0.42, 6.55, L + 2.75), A.dragonEye));
  }
  lit.push(paint(taperTube([V3(0, 1.9, -L + 0.4), V3(0, 3.7, -L - 0.9), V3(0, 5.1, -L - 1.1), V3(0, 5.5, -L - 0.2), V3(0, 4.9, -L + 0.4)], 0.5, 0.2, 16, 6), A.hull));

  // Mast and yard.
  lit.push(paint(at(new THREE.CylinderGeometry(0.17, 0.25, 11.5, 6), 0, 6.0, 1.0), A.hullDark));
  lit.push(paint(at(new THREE.CylinderGeometry(0.12, 0.12, 10.4, 6), 0, 10.6, 1.25, 0, 0, Math.PI / 2), A.hullDark));

  // Shields along both gunwales, and the rune circle the warlock stands in.
  for (let k = 0; k < 8; k++) {
    const tz = -0.62 + 1.24 * k / 7, z = tz * L, hw = halfW(tz) + 0.08, c = A.shield[k % A.shield.length];
    for (const s of [-1, 1]) {
      lit.push(paint(at(new THREE.CylinderGeometry(0.72, 0.72, 0.12, 8), s * hw, 1.28, z, 0, 0, Math.PI / 2), c));
      lit.push(paint(at(new THREE.SphereGeometry(0.18, 6, 3), s * (hw + 0.08), 1.28, z), A.shieldBoss));
    }
  }
  glow.push(paint(at(new THREE.RingGeometry(1.25, 1.55, 24, 1), 0, 0.42, -7.6, -Math.PI / 2, 0, 0), A.runes));

  root.add(merged(dbl, MAT.litDouble), merged(lit, MAT.lit), merged(glow, MAT.glow));

  // Striped square sail (its own mesh so it can billow).
  const sailGeo = new THREE.PlaneGeometry(9.2, 7.6, 10, 6);
  const sp = sailGeo.attributes.position, sc = [], c1 = new THREE.Color(A.sail[0]), c2 = new THREE.Color(A.sail[1]);
  for (let i = 0; i < sp.count; i++) { const c = Math.floor((sp.getX(i) + 4.6) / 9.2 * 6 + 0.001) % 2 ? c2 : c1; sc.push(c.r, c.g, c.b); }
  sailGeo.setAttribute('color', new THREE.Float32BufferAttribute(sc, 3));
  const sail = new THREE.Mesh(sailGeo, MAT.litDouble);
  sail.position.set(0, 6.75, 1.45);
  sail.userData.base = Float32Array.from(sp.array);
  root.add(sail);

  // Self-rowing oars with spectral blades, seven a side.
  const oars = [];
  const oarGeo = mergeGeometries([
    paint(at(new THREE.CylinderGeometry(0.07, 0.07, 6.2, 5), 0, -3.1, 0), A.hull),
  ]);
  const bladeGeo = paint(at(new THREE.OctahedronGeometry(0.5), 0, -6.1, 0, 0, 0, 0, V3(0.35, 1.1, 0.06)), A.oarGlow);
  for (let k = 0; k < 7; k++) {
    const tz = -0.5 + 1.0 * k / 6, z = tz * L;
    for (const s of [-1, 1]) {
      const pivot = new THREE.Group();
      pivot.position.set(s * (halfW(tz) - 0.05), 1.0, z);
      const arm = new THREE.Group();
      arm.rotation.z = s * 1.05;
      arm.add(new THREE.Mesh(oarGeo, MAT.lit), new THREE.Mesh(bladeGeo, MAT.glow));
      pivot.add(arm);
      pivot.userData = { side: s, k };
      root.add(pivot); oars.push(pivot);
    }
  }
  const lamp = new THREE.PointLight(ART.longship.runes, 6, 18, 1.6);
  lamp.position.set(0, 2.2, -7.6);
  root.add(lamp);
  root.userData = { sail, oars, lamp, length: 2 * L };
  return root;
}

export function billowSail(sail, wind, t) {
  const p = sail.geometry.attributes.position, b = sail.userData.base;
  for (let i = 0; i < p.count; i++) {
    const x = b[i * 3], y = b[i * 3 + 1];
    const u = x / 4.6, v = (y + 3.8) / 7.6;
    const bulge = (1 - u * u) * Math.sin(Math.PI * Math.min(1, v * 0.9 + 0.1)) * (0.4 + 1.9 * wind);
    p.setZ(i, bulge + Math.sin(t * 3 + x * 0.7 + y * 0.5) * 0.07 * (0.3 + wind));
  }
  p.needsUpdate = true;
  sail.geometry.computeVertexNormals();
}

// ---------------------------------------------------------------- the warlock
export function buildWarlock(renderer) {
  const A = ART.warlock, g = new THREE.Group(), lit = [], glow = [];
  lit.push(paint(at(new THREE.ConeGeometry(0.62, 1.75, 7), 0, 0.875, 0), A.robe));
  glow.push(paint(at(new THREE.TorusGeometry(0.56, 0.05, 4, 14), 0, 0.12, 0, Math.PI / 2, 0, 0), A.robeTrim));
  lit.push(paint(at(new THREE.IcosahedronGeometry(0.27, 0), 0, 1.86, 0.02), A.skin));
  lit.push(paint(at(new THREE.CylinderGeometry(0.55, 0.55, 0.05, 9), 0, 2.03, 0), A.hat));
  lit.push(paint(at(new THREE.ConeGeometry(0.33, 1.05, 7), 0.0, 2.52, -0.08, -0.22, 0, 0.1), A.hat));
  glow.push(paint(at(new THREE.TorusGeometry(0.33, 0.035, 4, 12), 0, 2.08, 0, Math.PI / 2, 0, 0), A.robeTrim));
  for (const s of [-1, 1]) lit.push(paint(at(new THREE.ConeGeometry(0.13, 0.85, 5), s * 0.42, 1.25, 0.25, 1.1, 0, s * 0.5), A.robe));
  glow.push(paint(at(new THREE.OctahedronGeometry(0.035), -0.09, 1.9, 0.25), A.orb), paint(at(new THREE.OctahedronGeometry(0.035), 0.09, 1.9, 0.25), A.orb));
  const standIn = [merged(lit, MAT.lit), merged(glow, MAT.glow)];
  g.add(...standIn);
  // The Commuter (the same warlock as the Unity game: nightcap, newspaper, detached feet) takes
  // the stand-in's place once his model loads. See preview/shared/commuter.js.
  const commuter = window.ElsewhereCommuter
    ? window.ElsewhereCommuter.create(THREE, GLTFLoader, { height: 2.2, renderer, onReady: () => { for (const o of standIn) o.visible = false; } })
    : null;
  if (commuter) { commuter.root.visible = false; commuter.whenReady.then((c) => { c.root.visible = c.ready; }); g.add(commuter.root); }
  const orb = new THREE.Mesh(paint(new THREE.IcosahedronGeometry(0.17, 1), A.orb), MAT.glow);
  orb.position.set(0, 1.2, 0.62);
  orb.add(glowSprite(A.orb, 1.6, 0.9));
  g.add(orb);
  const light = new THREE.PointLight(A.orb, 3, 9, 1.5);
  light.position.copy(orb.position);
  g.add(light);
  g.userData = { orb, light, commuter };
  return g;
}

// ---------------------------------------------------------------- the seafarer (PLACEHOLDER)
/** Stand-in for the Meshy seafarer Will hearted. Drunk, Norse, cheerful. */
export function buildSeafarer() {
  const A = ART.seafarer, g = new THREE.Group(), lit = [], glow = [];
  const belly = new THREE.LatheGeometry([V3(0.0, 0), V3(0.42, 0.05), V3(0.6, 0.45), V3(0.62, 0.8), V3(0.5, 1.2), V3(0.3, 1.38), V3(0, 1.42)].map(v => new THREE.Vector2(v.x, v.y)), 8);
  lit.push(paint(belly, A.coat));
  lit.push(paint(at(new THREE.IcosahedronGeometry(0.3, 0), 0, 1.66, 0.02), A.skin));
  lit.push(paint(at(new THREE.ConeGeometry(0.3, 0.75, 6), 0, 1.25, 0.18, Math.PI + 0.25, 0, 0), A.beard));
  lit.push(paint(at(new THREE.SphereGeometry(0.33, 8, 4, 0, Math.PI * 2, 0, Math.PI / 2), 0, 1.74, 0), A.helm));
  for (const s of [-1, 1]) {
    lit.push(paint(taperTube([V3(s * 0.28, 1.86, 0), V3(s * 0.55, 2.0, 0), V3(s * 0.66, 2.32, -0.05)], 0.09, 0.02, 6, 5), 0xf0e6d0));
    lit.push(paint(at(new THREE.CylinderGeometry(0.11, 0.09, 0.6, 5), s * 0.2, 0.1, 0), A.coat));
  }
  lit.push(paint(at(new THREE.SphereGeometry(0.08, 5, 4), 0, 1.62, 0.3), A.nose));
  const arm = new THREE.Group(); arm.position.set(0.55, 1.05, 0.05);
  arm.add(new THREE.Mesh(mergeGeometries([
    paint(at(new THREE.ConeGeometry(0.13, 0.75, 5), 0, 0.3, 0, 0, 0, 0), A.coat),
    paint(at(new THREE.CylinderGeometry(0.14, 0.12, 0.3, 7), 0, 0.72, 0.05), A.tankard),
    paint(at(new THREE.CylinderGeometry(0.13, 0.13, 0.04, 7), 0, 0.88, 0.05), 0xfff4d0)
  ]), MAT.lit));
  g.add(merged(lit, MAT.lit), arm);
  g.userData = { arm };
  return g;
}

// ---------------------------------------------------------------- the surfboard
export function buildSurfboard() {
  const A = ART.surfboard, g = new THREE.Group();
  const deck = at(new THREE.SphereGeometry(1, 12, 5), 0, 0, 0, 0, 0, 0, V3(0.34, 0.07, 1.1));
  const parts = [paint(deck, (x, y, z) => (y > 0.03 ? A.deck : A.rail))];
  parts.push(paint(at(new THREE.ConeGeometry(0.1, 0.3, 4), 0, -0.13, -0.8, Math.PI, 0, 0), A.rail));
  const glow = [paint(at(new THREE.CylinderGeometry(0.03, 0.03, 1.8, 4), 0, 0.075, 0, Math.PI / 2, 0, 0), A.stripe)];
  g.add(merged(parts, MAT.lit), merged(glow, MAT.glow));
  const s = glowSprite(A.glow, 3.2, 0.35); s.position.y = -0.1; g.add(s);
  return g;
}

// ---------------------------------------------------------------- a pixie
const pixieWing = paint(new THREE.CircleGeometry(0.2, 5), 0xffffff);
export function buildPixie(color) {
  const g = new THREE.Group();
  const body = new THREE.Mesh(paint(new THREE.OctahedronGeometry(0.11), color), MAT.glow);
  const wm = new THREE.MeshBasicMaterial({ color, transparent: true, opacity: 0.55, blending: THREE.AdditiveBlending, side: THREE.DoubleSide, depthWrite: false });
  const wl = new THREE.Mesh(pixieWing, wm), wr = new THREE.Mesh(pixieWing, wm);
  wl.position.x = -0.16; wr.position.x = 0.16; wl.scale.set(1, 1.5, 1); wr.scale.set(1, 1.5, 1);
  const wings = new THREE.Group(); wings.add(wl, wr);
  g.add(body, wings, glowSprite(color, ART.pixies.size * 2.6, 0.85));
  g.userData = { wl, wr };
  return g;
}

// ---------------------------------------------------------------- creatures
export function buildSerpent(n = 30) {
  const A = ART.creatures.serpent, g = new THREE.Group(), segs = [];
  const segGeo = mergeGeometries([
    paint(at(new THREE.IcosahedronGeometry(1, 1), 0, 0, 0, 0, 0, 0, V3(1, 1, 1.35)), (x, y) => (y < -0.35 ? A.belly : A.body)),
    paint(at(new THREE.ConeGeometry(0.35, 1.5, 4), 0, 1.15, 0, -0.5, 0, 0), A.fin)
  ]);
  for (let i = 0; i < n; i++) {
    const m = new THREE.Mesh(segGeo, MAT.lit);
    const s = 3.6 * (1 - Math.pow(i / n, 1.6) * 0.82);
    m.scale.setScalar(s);
    g.add(m); segs.push(m);
  }
  const head = new THREE.Group();
  head.add(new THREE.Mesh(mergeGeometries([
    paint(at(new THREE.ConeGeometry(1.0, 3.6, 6), 0, 0, 1.6, Math.PI / 2, 0, 0, V3(1.1, 1, 0.7)), A.body),
    paint(at(new THREE.ConeGeometry(0.25, 2.2, 4), 0.55, 0.9, -0.6, -0.9, 0, 0.3), A.fin),
    paint(at(new THREE.ConeGeometry(0.25, 2.2, 4), -0.55, 0.9, -0.6, -0.9, 0, -0.3), A.fin)
  ]), MAT.lit));
  for (const s of [-1, 1]) {
    const e = new THREE.Mesh(paint(new THREE.OctahedronGeometry(0.28), A.eye), MAT.glow);
    e.position.set(s * 0.62, 0.35, 0.9); e.add(glowSprite(A.eye, 2.5, 0.8)); head.add(e);
  }
  head.scale.setScalar(3.6);
  g.add(head);
  g.userData = { segs, head };
  return g;
}

export function buildWhale() {
  const A = ART.creatures.whale, g = new THREE.Group();
  const prof = [[0, -17], [2.2, -15], [4.4, -9], [5.2, -2], [4.8, 5], [3.0, 11], [1.1, 15], [0.5, 17]].map(([r, y]) => new THREE.Vector2(r, y));
  const body = paint(at(new THREE.LatheGeometry(prof, 9), 0, 0, 0, Math.PI / 2, 0, 0), (x, y) => (y < -1.8 ? A.belly : A.body));
  const parts = [body];
  parts.push(paint(at(new THREE.ConeGeometry(2.8, 7, 4), 4.2, 0, 17.5, Math.PI / 2, 0, -0.6, V3(1, 1, 0.22)), A.body));
  parts.push(paint(at(new THREE.ConeGeometry(2.8, 7, 4), -4.2, 0, 17.5, Math.PI / 2, 0, 0.6, V3(1, 1, 0.22)), A.body));
  for (const s of [-1, 1]) parts.push(paint(at(new THREE.ConeGeometry(1.4, 7, 4), s * 6, -2, -6, 0.4, 0, s * 1.2, V3(1, 1, 0.25)), A.body));
  const glow = [];
  for (let k = 0; k < 6; k++) glow.push(paint(at(new THREE.TorusGeometry(4.6 - Math.abs(k - 2) * 0.5, 0.12, 3, 16, Math.PI), 0, -0.4, -10 + k * 3.2, 0, 0, Math.PI), A.glow));
  glow.push(paint(at(new THREE.OctahedronGeometry(0.5), 4.3, 0.8, -11), A.glow), paint(at(new THREE.OctahedronGeometry(0.5), -4.3, 0.8, -11), A.glow));
  g.add(merged(parts, MAT.lit), merged(glow, MAT.glow));
  // Model's head is at -z; turn it so it faces +z like everything else.
  g.children.forEach(c => c.rotation.y = Math.PI);
  return g;
}

export function buildTentacle(len = 12) {
  const A = ART.creatures.kraken, root = new THREE.Group(), joints = [];
  let parent = root;
  const n = 11;
  for (let i = 0; i < n; i++) {
    const r0 = 1.25 * (1 - i / n) + 0.12, r1 = 1.25 * (1 - (i + 1) / n) + 0.1, h = len / n * 1.6;
    const j = new THREE.Group();
    j.position.y = i === 0 ? 0 : len / n * 1.6;
    const parts = [paint(at(new THREE.CylinderGeometry(r1, r0, h, 7), 0, h / 2, 0), A.body)];
    const mesh = new THREE.Mesh(mergeGeometries(parts), MAT.lit);
    const suck = new THREE.Mesh(paint(at(new THREE.SphereGeometry(Math.max(0.12, r0 * 0.35), 5, 3), 0, h * 0.5, r0 * 0.85), A.sucker), MAT.glow);
    j.add(mesh, suck);
    parent.add(j); joints.push(j); parent = j;
  }
  root.userData = { joints };
  return root;
}

export function buildAlbatross() {
  const A = ART.creatures.albatross, g = new THREE.Group();
  g.add(new THREE.Mesh(mergeGeometries([
    paint(at(new THREE.SphereGeometry(1, 7, 5), 0, 0, 0, 0, 0, 0, V3(0.24, 0.22, 0.62)), A.body),
    paint(at(new THREE.IcosahedronGeometry(0.16, 0), 0, 0.08, 0.62), A.body),
    paint(at(new THREE.ConeGeometry(0.05, 0.32, 4), 0, 0.05, 0.86, Math.PI / 2, 0, 0), A.beak),
    paint(at(new THREE.ConeGeometry(0.16, 0.5, 4), 0, 0, -0.75, -Math.PI / 2, 0, 0, V3(1, 1, 0.3)), A.body)
  ]), MAT.lit));
  const wings = [];
  for (const s of [-1, 1]) {
    const inner = new THREE.Group(); inner.position.set(s * 0.18, 0.05, 0.08);
    const ig = new THREE.BufferGeometry();
    ig.setAttribute('position', new THREE.Float32BufferAttribute([0, 0, 0.18, s * 1.0, 0, 0.1, s * 1.0, 0, -0.22, 0, 0, 0.18, s * 1.0, 0, -0.22, 0, 0, -0.28], 3));
    inner.add(new THREE.Mesh(paint(ig, A.body), MAT.litDouble));
    const outer = new THREE.Group(); outer.position.x = s * 1.0;
    const og = new THREE.BufferGeometry();
    og.setAttribute('position', new THREE.Float32BufferAttribute([0, 0, 0.1, s * 0.75, 0, 0.0, s * 0.62, 0, -0.18, 0, 0, 0.1, s * 0.62, 0, -0.18, 0, 0, -0.22], 3));
    outer.add(new THREE.Mesh(paint(og, (x) => (Math.abs(x) > 0.45 ? A.wingTip : A.body)), MAT.litDouble));
    inner.add(outer);
    g.add(inner); wings.push({ inner, outer, s });
  }
  g.userData = { wings };
  return g;
}
