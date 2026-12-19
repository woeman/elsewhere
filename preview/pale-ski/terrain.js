// Streams the endless Pale around the camera: terrain chunks, plus the ice features near the rider.
// Meshes come from the art pack; shapes come from world.js.

import * as THREE from './vendor/three.module.min.js';
import {
  height, baseHeight, valleyFrame, valleyX, featureAt, P, nextTurnZ, crevasseUnder,
} from './world.js';
import { hash2 } from './noise.js';

const CHUNK = 96;
const CELL = 2;
const N = CHUNK / CELL;
const RADIUS = 3;            // chunks in each direction

export class Terrain {
  constructor(scene, art) {
    this.scene = scene;
    this.art = art;
    this.chunks = new Map();
    this.features = new Map();
    this.turns = new Map();
    this.root = new THREE.Group();
    scene.add(this.root);
    this.queue = [];
    this.wisps = new Map();        // id -> { mesh, pos, chain, i }
    this.collected = new Set();
  }

  key(i, j) { return i + ',' + j; }

  buildChunk(ci, cj) {
    const x0 = ci * CHUNK, z0 = cj * CHUNK;
    // Heights on a (N+1)^2 grid.
    const H = new Float32Array((N + 1) * (N + 1));
    const D = new Float32Array((N + 1) * (N + 1)); // depth below base (crevasses)
    for (let j = 0; j <= N; j++) for (let i = 0; i <= N; i++) {
      const x = x0 + i * CELL, z = z0 + j * CELL;
      const h = height(x, z);
      H[j * (N + 1) + i] = h;
      D[j * (N + 1) + i] = Math.max(0, baseHeight(x, z) - h);
    }
    const tris = N * N * 2;
    const pos = new Float32Array(tris * 9);
    const col = new Float32Array(tris * 9);
    const c = [0, 0, 0];
    let p = 0;
    const a = new THREE.Vector3(), b = new THREE.Vector3(), d = new THREE.Vector3(), e1 = new THREE.Vector3(), e2 = new THREE.Vector3();
    const tri = (ax, ay, az, bx, by, bz, cx, cy, cz, depth) => {
      a.set(ax, ay, az); b.set(bx, by, bz); d.set(cx, cy, cz);
      e1.subVectors(b, a); e2.subVectors(d, a);
      const n = e1.cross(e2).normalize();
      this.art.terrainColor((ax + bx + cx) / 3, (ay + by + cy) / 3, (az + bz + cz) / 3, Math.abs(n.y), depth, c);
      for (const v of [a, b, d]) {
        pos[p] = v.x; pos[p + 1] = v.y; pos[p + 2] = v.z;
        col[p] = c[0]; col[p + 1] = c[1]; col[p + 2] = c[2];
        p += 3;
      }
    };
    for (let j = 0; j < N; j++) for (let i = 0; i < N; i++) {
      const i00 = j * (N + 1) + i, i10 = i00 + 1, i01 = i00 + N + 1, i11 = i01 + 1;
      const xa = x0 + i * CELL, xb = xa + CELL, za = z0 + j * CELL, zb = za + CELL;
      const flip = ((i + j) & 1) === 0;
      const dep = (D[i00] + D[i10] + D[i01] + D[i11]) / 4;
      if (flip) {
        tri(xa, H[i00], za, xa, H[i01], zb, xb, H[i10], za, dep);
        tri(xb, H[i10], za, xa, H[i01], zb, xb, H[i11], zb, dep);
      } else {
        tri(xa, H[i00], za, xb, H[i11], zb, xb, H[i10], za, dep);
        tri(xa, H[i00], za, xa, H[i01], zb, xb, H[i11], zb, dep);
      }
    }
    const geo = new THREE.BufferGeometry();
    geo.setAttribute('position', new THREE.BufferAttribute(pos, 3));
    geo.setAttribute('color', new THREE.BufferAttribute(col, 3));
    geo.computeVertexNormals();
    geo.computeBoundingSphere();
    const mesh = new THREE.Mesh(geo, this.art.terrainMaterial);
    const group = new THREE.Group();
    group.add(mesh);
    // Scenery shards up the steeper walls.
    const seed = (ci * 73856093) ^ (cj * 19349663);
    for (let s = 0; s < 7; s++) {
      const x = x0 + hash2(seed, s, 1) * CHUNK, z = z0 + hash2(seed, s, 2) * CHUNK;
      const { l, floor } = valleyFrame(x, z);
      if (Math.abs(l) < floor + 25) continue;
      const r = 2 + hash2(seed, s, 3) * 5;
      group.add(this.art.makeWallShard(x, height(x, z) - 1.5, z, r, r * (2 + hash2(seed, s, 4) * 3), (seed + s) >>> 0));
    }
    return group;
  }

  update(focus) {
    const ci = Math.floor(focus.x / CHUNK), cj = Math.floor(focus.z / CHUNK);
    const want = new Set();
    const todo = [];
    for (let dj = -RADIUS; dj <= RADIUS; dj++) for (let di = -RADIUS; di <= RADIUS; di++) {
      if (di * di + dj * dj > (RADIUS + 0.5) ** 2) continue;
      const k = this.key(ci + di, cj + dj);
      want.add(k);
      if (!this.chunks.has(k)) todo.push([di * di + dj * dj, ci + di, cj + dj, k]);
    }
    todo.sort((x, y) => x[0] - y[0]);
    // Build nearest first, a couple per frame.
    let budget = this.chunks.size < 4 ? 40 : 2;
    for (const [, i, j, k] of todo) {
      if (budget-- <= 0) break;
      const g = this.buildChunk(i, j);
      this.root.add(g);
      this.chunks.set(k, g);
    }
    for (const [k, g] of this.chunks) {
      if (!want.has(k)) {
        this.root.remove(g);
        g.traverse((o) => { if (o.geometry) o.geometry.dispose(); });
        this.chunks.delete(k);
      }
    }
    this.updateFeatures(focus);
    this.updateTurns(focus);
  }

  updateFeatures(focus) {
    const { k } = valleyFrame(focus.x, focus.z);
    const j0 = Math.floor(focus.z / P.SLOT);
    const want = new Set();
    for (let kk = k - 1; kk <= k + 1; kk++) {
      for (let j = j0 - 3; j <= j0 + 5; j++) {
        const f = featureAt(kk, j);
        if (f.type === 'none' && (j & 1)) continue;
        // Only the neighbour valleys' features if they're close in x.
        if (kk !== k && Math.abs(valleyX(kk, f.side, f.z0) - focus.x) > 380) continue;
        want.add(f.id);
        if (!this.features.has(f.id)) {
          const g = this.makeFeature(f);
          if (g) { this.root.add(g); this.features.set(f.id, g); }
        }
      }
    }
    for (const [id, g] of this.features) if (!want.has(id)) {
      this.root.remove(g); this.features.delete(id);
      for (const [wid, w] of this.wisps) if (w.chain === id) this.wisps.delete(wid);
    }
  }

  // Rime wisps: a chain of seven along a weaving line (or arcing over a kicker's lip).
  addWisps(f, g) {
    const n = 7;
    for (let i = 0; i < n; i++) {
      let z, l, lift;
      if (f.type === 'kicker') {
        z = f.zk + f.len + 3 + i * 3.2; l = f.side; lift = 1.6 + 5.5 * Math.sin(Math.PI * (i + 0.5) / n);
      } else {
        z = f.z0 + 12 + i * 8; l = f.side * 0.6 + 7 * Math.sin(i * 0.9 + f.j); lift = 1.3;
      }
      const x = valleyX(f.k, l, z);
      const id = `${f.id}#${i}`;
      if (this.collected.has(id)) continue;
      const m = this.art.makeWisp();
      m.position.set(x, height(x, z) + lift, z);
      g.add(m);
      this.wisps.set(id, { mesh: m, pos: m.position, chain: f.id, i, n });
    }
  }

  makeFeature(f) {
    const A = this.art;
    const g = new THREE.Group();
    if ((f.type === 'none' || f.type === 'kicker') && A.makeWisp) this.addWisps(f, g);
    if (f.type === 'none') return g;
    if (f.type === 'tunnel') g.add(A.makeTunnel(f));
    else if (f.type === 'seracs') for (const s of f.shards) g.add(A.makeSerac(s));
    else if (f.type === 'frozen') g.add(A.makeFrozen(f.block));
    else if (f.type === 'falls') g.add(A.makeFalls(f.rail, height));
    else if (f.type === 'crevasse') {
      for (const b of f.bridges) {
        const z = f.zc + f.skew * (b.l - f.side);
        const x = valleyX(f.k, b.l, z);
        g.add(A.makeBridge(x, baseHeight(x, z), z, b.half, [0, 1], f.width));
      }
    } else if (f.type === 'kicker') {
      const z = f.zk + f.len;
      const xl = valleyX(f.k, f.side - f.halfWidth - 1, z), xr = valleyX(f.k, f.side + f.halfWidth + 1, z);
      g.add(A.makeKickerFlags([xl, height(xl, z), z], [xr, height(xr, z), z]));
    }
    return g;
  }

  updateTurns(focus) {
    const zt = nextTurnZ(focus.z - 400);
    const want = new Set();
    for (const z of [zt, zt + P.BOTTOM_EVERY]) {
      if (Math.abs(z - focus.z) > 700) continue;
      const { k } = valleyFrame(focus.x, z);
      const id = k + ':' + z;
      want.add(id);
      if (!this.turns.has(id)) {
        const x = valleyX(k, 0, z);
        const g = this.art.makeTurnMarker(x, height(x, z), z);
        this.root.add(g);
        this.turns.set(id, g);
      }
    }
    for (const [id, g] of this.turns) if (!want.has(id)) { this.root.remove(g); this.turns.delete(id); }
  }
}

export { crevasseUnder };
