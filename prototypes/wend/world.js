// ============================================================================
//  THE WEND — THE ENDLESS WORLD
//  The sea is cut into square chunks that are made as the ship nears them and
//  thrown away behind it, so it never ends. Each chunk is seeded from its
//  grid square, so the same water always holds the same archipelago.
// ============================================================================
import * as THREE from 'three';
import { mergeGeometries } from 'three/addons/utils/BufferGeometryUtils.js';
import { ART } from './art.js';
import { MAT, paint, at, jitter, glowSprite } from './models.js';

export const CHUNK = 380;
const KEEP = 2;           // chunks kept each side of the one you're in

export function rng(seed) {
  let a = seed >>> 0;
  return () => {
    a = (a + 0x6D2B79F5) | 0;
    let t = Math.imul(a ^ (a >>> 15), 1 | a);
    t = (t + Math.imul(t ^ (t >>> 7), 61 | t)) ^ t;
    return ((t ^ (t >>> 14)) >>> 0) / 4294967296;
  };
}

export class World {
  constructor(scene) {
    this.scene = scene;
    this.chunks = new Map();
    this.seed = 1;
    this.rocks = [];    // {x, z, r}
    this.whirls = [];   // {x, z, r, fx: group}
    this.isles = [];    // {x, z, r} archipelago centres for the map and the seafarer
    this.bottles = [];  // {x, z, obj, taken} messages in bottles, bobbing
  }

  reset(seed) {
    for (const c of this.chunks.values()) this.drop(c);
    this.chunks.clear();
    this.seed = seed;
  }

  update(px, pz, t) {
    const cx = Math.floor(px / CHUNK), cz = Math.floor(pz / CHUNK);
    const want = new Set();
    let made = 0;
    for (let i = -KEEP; i <= KEEP; i++) for (let j = -KEEP; j <= KEEP; j++) {
      const k = (cx + i) + ',' + (cz + j);
      want.add(k);
      if (!this.chunks.has(k) && window.Watch && this.chunks.size > 12 && made++ > 0) continue;   // on the TV: one a frame, so nothing stutters
      if (!this.chunks.has(k)) this.chunks.set(k, this.make(cx + i, cz + j));
    }
    for (const [k, c] of this.chunks) if (!want.has(k)) { this.drop(c); this.chunks.delete(k); }
    this.rocks.length = 0; this.whirls.length = 0; this.isles.length = 0; this.bottles.length = 0;
    for (const c of this.chunks.values()) {
      for (const r of c.rocks) this.rocks.push(r);
      for (const w of c.whirls) this.whirls.push(w);
      for (const a of c.isles) this.isles.push(a);
      for (const b of c.bottles) if (!b.taken) this.bottles.push(b);
    }
    // Spin the whirlpool foam and mist.
    for (const w of this.whirls) if (w.fx) {
      w.fx.rotation.y = t * 1.4;
      const pts = w.fx.userData.pts;
      if (pts) pts.rotation.y = t * 2.3;
    }
  }

  drop(c) {
    this.scene.remove(c.group);
    c.group.traverse(o => { if (o.geometry && !o.isSprite) o.geometry.dispose(); });
  }

  make(cx, cz) {
    const r = rng((cx * 73856093) ^ (cz * 19349663) ^ (this.seed * 83492791));
    const group = new THREE.Group();
    const c = { group, rocks: [], whirls: [], isles: [], bottles: [] };
    const ox = cx * CHUNK, oz = cz * CHUNK;
    const nearStart = Math.hypot(ox + CHUNK / 2, oz + CHUNK / 2) < CHUNK * 0.9;
    const lit = [], glow = [];

    // An archipelago in about four chunks out of ten.
    if (r() < 0.42 && !nearStart) {
      const ax = ox + 70 + r() * (CHUNK - 140), az = oz + 70 + r() * (CHUNK - 140);
      const n = 3 + Math.floor(r() * 6);
      c.isles.push({ x: ax, z: az, r: 120 });
      for (let i = 0; i < n; i++) {
        const a = r() * Math.PI * 2, d = i === 0 ? 0 : 30 + r() * 95;
        const x = ax + Math.cos(a) * d, z = az + Math.sin(a) * d, rad = (i === 0 ? 26 : 8) + r() * (i === 0 ? 20 : 20);
        if (c.rocks.some(k => Math.hypot(k.x - x, k.z - z) < k.r + rad + 6)) continue;
        this.island(lit, glow, x, z, rad, r);
        c.rocks.push({ x, z, r: rad * 0.92 });
      }
      // Sea stacks round the edge.
      for (let i = 0; i < 4 + r() * 6; i++) {
        const a = r() * Math.PI * 2, d = 90 + r() * 60, x = ax + Math.cos(a) * d, z = az + Math.sin(a) * d, rad = 2 + r() * 4;
        if (c.rocks.some(k => Math.hypot(k.x - x, k.z - z) < k.r + rad + 4)) continue;
        lit.push(paint(jitter(at(new THREE.CylinderGeometry(rad * 0.55, rad, 8 + r() * 14, 6, 2), x, 2, z, 0, r() * 6, 0), 1.2, 7), (px, py) => (py > 9 ? ART.isles.moss : ART.isles.rock)));
        c.rocks.push({ x, z, r: rad + 0.5 });
      }
    } else if (r() < 0.35) {
      // A lone skerry.
      const x = ox + 60 + r() * (CHUNK - 120), z = oz + 60 + r() * (CHUNK - 120), rad = 6 + r() * 10;
      if (!nearStart) { this.island(lit, glow, x, z, rad, r); c.rocks.push({ x, z, r: rad * 0.92 }); }
    }

    // Whirlpools, Will: "Make sure there are some whirlpools."
    if (r() < 0.38) {
      for (let tries = 0; tries < 6; tries++) {
        const x = ox + 50 + r() * (CHUNK - 100), z = oz + 50 + r() * (CHUNK - 100), rad = 22 + r() * 14;
        if (c.rocks.some(k => Math.hypot(k.x - x, k.z - z) < k.r + rad * 1.8)) continue;
        if (Math.hypot(x, z) < 160) continue;
        const w = { x, z, r: rad, fx: this.whirlFx(x, z, rad) };
        group.add(w.fx);
        c.whirls.push(w);
        break;
      }
    }

    // Messages in bottles: about one chunk in two has one adrift.
    if (r() < 0.5) {
      const x = ox + 30 + r() * (CHUNK - 60), z = oz + 30 + r() * (CHUNK - 60);
      if (!this.hit(x, z, 8) && !c.rocks.some(k => Math.hypot(k.x - x, k.z - z) < k.r + 8)) {
        const obj = bottleMesh();
        obj.position.set(x, 0, z); obj.rotation.y = r() * 6;
        group.add(obj);
        c.bottles.push({ x, z, obj, taken: false, bob: r() * 6 });
      }
    }

    if (lit.length) group.add(new THREE.Mesh(mergeGeometries(lit), MAT.lit));
    if (glow.length) group.add(new THREE.Mesh(mergeGeometries(glow), MAT.glow));
    this.scene.add(group);
    return c;
  }

  /** One faceted island: beach, dark rock, glowing moss, and its props. */
  island(lit, glow, x, z, rad, r) {
    const I = ART.isles;
    const height = rad * (0.35 + r() * 0.55);
    const geo = new THREE.IcosahedronGeometry(1, window.Watch ? (rad > 20 ? 13 : 8) : rad > 20 ? 3 : 2);
    const p = geo.attributes.position, seed = Math.floor(r() * 1000);
    for (let i = 0; i < p.count; i++) {
      let vx = p.getX(i), vy = p.getY(i), vz = p.getZ(i);
      const n = 0.72 + 0.5 * hashDir(vx, vy, vz, seed);
      if (window.Watch) { vy = crag(vx, vy, vz, seed, rad); }
      const top = vy > 0 ? Math.pow(vy, 0.8) : vy * 0.25;
      p.setXYZ(i, x + vx * rad * n, top * height * n - 2.5, z + vz * rad * n);
    }
    lit.push(paint(geo, (px, py) => {
      if (py < 0.6) return I.sand;
      if (py > height * 0.62) return I.moss;
      return py > height * 0.35 ? I.rockLight : I.rock;
    }));
    // Props on the top.
    const props = Math.floor(rad / 5);
    for (let k = 0; k < props; k++) {
      const a = r() * Math.PI * 2, d = r() * rad * 0.55, px = x + Math.cos(a) * d, pz = z + Math.sin(a) * d;
      const py = Math.max(0.5, height * (1 - (d / rad) * 0.9) * 0.85 - 2.5);
      const roll = r();
      if (roll < I.mushroomChance * 0.6) {
        const s = 1 + r() * 2.6, cap = I.mushroomCap[Math.floor(r() * I.mushroomCap.length)];
        lit.push(paint(at(new THREE.CylinderGeometry(0.25 * s, 0.4 * s, 2.6 * s, 6), px, py + 1.3 * s, pz, (r() - 0.5) * 0.3, 0, (r() - 0.5) * 0.3), I.mushroomStem));
        glow.push(paint(at(new THREE.SphereGeometry(1.25 * s, 7, 3, 0, Math.PI * 2, 0, Math.PI / 2), px, py + 2.5 * s, pz, 0, 0, 0, new THREE.Vector3(1, 0.55, 1)), cap));
      } else if (roll < 0.8) {
        const s = 1 + r() * 1.6;
        lit.push(paint(at(new THREE.CylinderGeometry(0.12 * s, 0.2 * s, 2 * s, 5), px, py + s, pz), I.rock));
        for (let t = 0; t < 3; t++) lit.push(paint(at(new THREE.ConeGeometry((1.5 - t * 0.38) * s, 2.2 * s, 6), px + (r() - 0.5) * 0.3, py + (1.8 + t * 1.25) * s, pz, 0, r() * 3, (r() - 0.5) * 0.25), I.pine));
      } else if (r() < I.crystalChance * 2) {
        const s = 1 + r() * 2;
        glow.push(paint(at(new THREE.OctahedronGeometry(1), px, py + 1.6 * s, pz, r() * 0.5, r() * 3, r() * 0.5, new THREE.Vector3(0.5 * s, 2 * s, 0.5 * s)), I.crystal));
      }
    }
    // A ruined gothic spire on bigger islands.
    if (rad > 18 && r() < I.spireChance + 0.25) {
      const sx = x + (r() - 0.5) * rad * 0.4, sz = z + (r() - 0.5) * rad * 0.4, sy = height * 0.8 - 2.5, h = 14 + r() * 16;
      lit.push(paint(jitter(at(new THREE.CylinderGeometry(2.2, 3.2, h, 8, 3), sx, sy + h / 2, sz), 0.5, 3), I.ruin));
      lit.push(paint(at(new THREE.ConeGeometry(2.6, h * 0.55, 8), sx, sy + h + h * 0.27, sz, 0.12, 0, 0.08), I.rock));
      for (let w = 0; w < 4; w++) {
        const a = w * Math.PI / 2;
        glow.push(paint(at(new THREE.CircleGeometry(0.7, 3), sx + Math.cos(a) * 2.45, sy + h * 0.72, sz + Math.sin(a) * 2.45, 0, -a + Math.PI / 2, Math.PI / 2, new THREE.Vector3(1, 2.2, 1)), I.ruinGlow));
      }
    } else if (rad > 14 && r() < I.arch) {
      const a = r() * Math.PI;
      lit.push(paint(jitter(at(new THREE.TorusGeometry(rad * 0.45, 2.2, 5, 10, Math.PI), x + Math.cos(a) * rad * 0.9, -1, z + Math.sin(a) * rad * 0.9, 0, a, 0), 0.6, 9), I.rockLight));
    }
  }

  whirlFx(x, z, rad) {
    const g = new THREE.Group();
    g.position.set(x, 0, z);
    const n = 260, pos = new Float32Array(n * 3), col = new Float32Array(n * 3), c = new THREE.Color();
    for (let i = 0; i < n; i++) {
      const k = i / n, a = k * Math.PI * 12, r = rad * (1 - k * 0.92);
      pos[i * 3] = Math.cos(a) * r; pos[i * 3 + 2] = Math.sin(a) * r;
      pos[i * 3 + 1] = -5.5 * Math.pow(1 - r / rad, 2) + 0.4;
      c.set(i % 3 ? ART.seas[0].foam : ART.magic.whirl); col.set([c.r, c.g, c.b], i * 3);
    }
    const geo = new THREE.BufferGeometry();
    geo.setAttribute('position', new THREE.BufferAttribute(pos, 3));
    geo.setAttribute('color', new THREE.BufferAttribute(col, 3));
    const pts = new THREE.Points(geo, new THREE.PointsMaterial({ size: 0.9, vertexColors: true, transparent: true, opacity: 0.85, depthWrite: false, blending: THREE.AdditiveBlending }));
    g.add(pts);
    g.userData.pts = pts;
    const eye = glowSprite(ART.magic.whirl, rad * 0.9, 0.55);
    eye.position.y = -3.5;
    g.add(eye);
    return g;
  }

  /** Is (x, z) inside rock or island, with a margin? Returns the rock or null. */
  hit(x, z, pad = 0) {
    for (const k of this.rocks) {
      const dx = x - k.x, dz = z - k.z, R = k.r + pad;
      if (dx * dx + dz * dz < R * R) return k;
    }
    return null;
  }
}

function bottleMesh() {
  const B = ART.bottle, g = new THREE.Group();
  g.add(new THREE.Mesh(mergeGeometries([
    paint(at(new THREE.CylinderGeometry(0.28, 0.32, 1.0, 7), 0, 0, 0), B.glass),
    paint(at(new THREE.CylinderGeometry(0.1, 0.22, 0.45, 7), 0, 0.7, 0), B.glass),
    paint(at(new THREE.CylinderGeometry(0.1, 0.1, 0.18, 6), 0, 1.0, 0), B.cork)
  ]), MAT.glow));
  g.children[0].rotation.z = 1.25;
  const s = glowSprite(B.glow, 4.5, 0.7); g.add(s);
  return g;
}

// Cliffs and gullies for the big screen: only the height changes, so the rock you can hit is the same.
function crag(x, y, z, seed, rad) {
  if (y <= 0) return y;
  const q = (f, o) => 1 - Math.abs(Math.sin(x * f + o + 1.7 * Math.sin(z * f * 0.8 + o * 2)) * Math.cos(z * f * 1.1 - o + 1.3 * Math.sin(x * f * 0.7)));
  const r = q(3.2, seed) * 0.55 + q(7.1, seed * 1.3) * 0.3 + q(15, seed * 0.7) * 0.15;
  const s = y * (0.62 + 0.62 * r * r), step = 0.16, t = s / step, k = Math.floor(t), u = t - k;
  return (k + u * u * (3 - 2 * u)) * step * 0.6 + s * 0.4;
}

function hashDir(x, y, z, seed) {
  // Smooth-ish lumpy noise on the unit sphere.
  return 0.5 + 0.25 * Math.sin(x * 3.1 + seed) * Math.cos(z * 2.7 - seed * 0.3)
             + 0.15 * Math.sin(y * 5.3 + x * 2.1 + seed * 1.7) + 0.1 * Math.cos(z * 7.1 - y * 3.3 + seed);
}
