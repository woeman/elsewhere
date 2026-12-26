// The battle simulation: two hosts of regiments, thousands of soldiers, arrows, morale, reserves and routs.
// Structure-of-arrays so it stays fast with 3000+ soldiers in a browser. Draws nothing itself:
// crowd.js reads the arrays below and renders them with instancing and impostors.
import { rng, angDiff } from './noise.js';

export const KIND = { foot: 0, archer: 1, pike: 2, rider: 3, horsebow: 4 };
export const KIND_NAMES = ['foot', 'archer', 'pike', 'rider', 'horsebow'];
export const ST = { FREE: 0, ALIVE: 1, DEAD: 2, FLY: 3 };
const Z_GROUND = 0, Z_OUTER = 1, Z_WALL = 2, Z_CLIMB = 3;

const HP = [3, 2, 3, 5, 4];
const REACH = [1.35, 1.2, 3.0, 2.2, 1.6];
const SPACING = [[1.15, 1.3], [1.4, 1.5], [1.0, 1.15], [2.4, 3.4], [3.4, 3.8]];
const MARCH = [1.7, 1.8, 1.5, 4.5, 7.5];
const RUN = [3.4, 3.2, 2.6, 11.5, 9.5];
const G = 9.8;

export class Army {
  constructor(field, max, hooks) {
    this.f = field; this.max = max; this.h = hooks;
    const F = (n = max) => new Float32Array(n);
    this.px = F(); this.pz = F(); this.py = F(); this.oy = F(); this.vx = F(); this.vz = F(); this.vy = F();
    this.face = F(); this.hp = F(); this.t = F(); this.phase = F(); this.atk = F(); this.deadT = F(); this.cool = F(); this.stun = F(); this.speed = F();
    this.fall = F(); this.fallDir = F(); this.flyRot = F();
    this.side = new Int8Array(max); this.kind = new Int8Array(max); this.reg = new Int16Array(max); this.state = new Uint8Array(max);
    this.zone = new Uint8Array(max); this.torch = new Uint8Array(max); this.tgt = new Int32Array(max).fill(-1); this.slot = new Int16Array(max); this.ladder = new Int8Array(max).fill(-1);
    // arrows
    this.AMAX = 2600; const A = (n) => new Float32Array(n);
    this.ax = A(this.AMAX); this.ay = A(this.AMAX); this.az = A(this.AMAX); this.avx = A(this.AMAX); this.avy = A(this.AMAX); this.avz = A(this.AMAX);
    this.aLife = A(this.AMAX); this.aDelay = A(this.AMAX); this.aState = new Uint8Array(this.AMAX); this.aSide = new Int8Array(this.AMAX); this.aFire = new Uint8Array(this.AMAX); this.aAtPlayer = new Uint8Array(this.AMAX);
    this.aNext = 0;
    // spatial grid
    this.cell = 4; this.gw = Math.ceil(field.size / this.cell); this.half = field.size / 2;
    this.head = new Int32Array(this.gw * this.gw); this.next = new Int32Array(max);
    this.rand = rng(field.id.length * 1013 + 7);
    this.frame = 0; this.time = 0;
    this.player = { x: 0, z: 0, speed: 0, vx: 0, vz: 0, active: false };
    this.eye = [0, 0]; // seconds that each host's archers will aim at the player
    this.buildSpeedGrid();
    this.setup();
  }

  // Ground speed factor (mud, water) sampled once on a coarse grid.
  buildSpeedGrid() {
    const n = 128, f = this.f; this.sgN = n; this.sg = new Float32Array(n * n);
    for (let j = 0; j < n; j++) for (let i = 0; i < n; i++) {
      const x = (i + 0.5) / n * f.size - this.half, z = (j + 0.5) / n * f.size - this.half;
      const h = f.height(x, z); const g = f.ground(x, z, h, 0);
      let s = 1 - (g.mud || 0) * 0.45;
      if (f.water != null && h < f.water) s *= Math.max(0.35, 1 - (f.water - h) * 0.5);
      this.sg[j * n + i] = s;
    }
  }
  speedAt(x, z) {
    const n = this.sgN, i = Math.min(n - 1, Math.max(0, ((x + this.half) / this.f.size * n) | 0)), j = Math.min(n - 1, Math.max(0, ((z + this.half) / this.f.size * n) | 0));
    return this.sg[j * n + i];
  }

  setup() {
    this.state.fill(0); this.aState.fill(0); this.tgt.fill(-1);
    this.regs = []; this.reserveQ = [[], []]; this.lastReinforce = [0, 0]; this.over = -1; this.overT = 0;
    this.hostMeta = this.f.hosts.map((h) => h);
    this.ladders = this.f.wall ? this.f.wall.ladders.map((x) => ({ x, n: 0 })) : [];
    this.f.hosts.forEach((host, s) => {
      for (const spec of host.regiments) this.spawnRegiment(s, spec, true);
      this.reserveQ[s] = host.reserves.slice();
    });
    this.initialActive = [0, 1].map((s) => this.regs.filter((r) => r.side === s).reduce((a, r) => a + r.n0, 0));
  }

  freeSlots(n) {
    const out = [];
    for (let i = 0; i < this.max && out.length < n; i++) if (this.state[i] === ST.FREE) out.push(i);
    if (out.length < n) {
      // recycle the oldest fallen
      const dead = [];
      for (let i = 0; i < this.max; i++) if (this.state[i] === ST.DEAD) dead.push(i);
      dead.sort((a, b) => this.deadT[b] - this.deadT[a]);
      for (const i of dead) { if (out.length >= n) break; this.state[i] = ST.FREE; out.push(i); }
    }
    return out;
  }

  spawnRegiment(side, spec, initial) {
    const k = KIND[spec.role];
    const idx = this.freeSlots(spec.n);
    if (!idx.length) return null;
    const r = {
      id: this.regs.length, side, kind: k, spec, members: idx, n0: idx.length, alive: idx.length,
      cols: spec.cols, ax: spec.x, az: spec.z, face: spec.face, cx: spec.x, cz: spec.z,
      mode: spec.hold ? 'hold' : 'advance', morale: 1, deaths: 0, heartenT: 0, volleyT: 2 + this.rand() * 4,
      target: null, thinkT: this.rand() * 0.4, circleA: Math.atan2(spec.x, spec.z), chargeT: 0, wheelT: 0,
      onWall: !!spec.onWall, siege: !!this.f.hosts[side].siege, heavy: !!spec.heavy, fire: !!spec.fire, inner: !!spec.inner,
      gone: false, wallT: 0, banner: null,
    };
    this.regs.push(r);
    const [sx, sz] = SPACING[k];
    const cos = Math.cos(r.face), sin = Math.sin(r.face);
    idx.forEach((i, n) => {
      const col = n % r.cols, row = (n / r.cols) | 0;
      const lx = (col - (r.cols - 1) / 2) * sx + (this.rand() - 0.5) * 0.4, lz = -row * sz + (this.rand() - 0.5) * 0.4;
      this.px[i] = r.ax + cos * lx + sin * lz; this.pz[i] = r.az - sin * lx + cos * lz;
      if (!initial) { this.px[i] -= sin * 6; this.pz[i] -= cos * 6; }
      this.vx[i] = this.vz[i] = this.vy[i] = this.oy[i] = 0;
      this.face[i] = r.face; this.hp[i] = HP[k] + (r.heavy ? 1 : 0); this.state[i] = ST.ALIVE; this.side[i] = side; this.kind[i] = k; this.reg[i] = r.id;
      this.phase[i] = this.rand() * 6.28; this.atk[i] = 0; this.cool[i] = this.rand(); this.stun[i] = 0; this.deadT[i] = 0; this.tgt[i] = -1; this.slot[i] = n; this.ladder[i] = -1;
      this.zone[i] = r.onWall ? Z_WALL : (this.f.wall ? (this.pz[i] > this.f.wall.z ? Z_OUTER : Z_GROUND) : Z_GROUND);
      this.torch[i] = spec.torches && this.rand() < spec.torches ? 1 : 0;
      this.fall[i] = 0; this.flyRot[i] = 0;
    });
    this.h.onRegiment && this.h.onRegiment(r);
    return r;
  }

  // ---------------------------------------------------------------- grid
  rebuildGrid() {
    this.head.fill(-1);
    const c = this.cell, gw = this.gw, h = this.half;
    for (let i = 0; i < this.max; i++) {
      if (this.state[i] !== ST.ALIVE) continue;
      const gx = Math.min(gw - 1, Math.max(0, ((this.px[i] + h) / c) | 0)), gz = Math.min(gw - 1, Math.max(0, ((this.pz[i] + h) / c) | 0));
      const k = gz * gw + gx; this.next[i] = this.head[k]; this.head[k] = i;
    }
  }
  // Calls fn(j, d2) for alive agents within r of (x,z). Returns early if fn returns true.
  near(x, z, r, fn) {
    const c = this.cell, gw = this.gw, h = this.half;
    const x0 = Math.max(0, ((x - r + h) / c) | 0), x1 = Math.min(gw - 1, ((x + r + h) / c) | 0);
    const z0 = Math.max(0, ((z - r + h) / c) | 0), z1 = Math.min(gw - 1, ((z + r + h) / c) | 0);
    const r2 = r * r;
    for (let gz = z0; gz <= z1; gz++) for (let gx = x0; gx <= x1; gx++) {
      for (let j = this.head[gz * gw + gx]; j !== -1; j = this.next[j]) {
        const dx = this.px[j] - x, dz = this.pz[j] - z, d2 = dx * dx + dz * dz;
        if (d2 < r2 && fn(j, d2)) return;
      }
    }
  }

  canFight(i, j) {
    const a = this.zone[i], b = this.zone[j];
    if (a === b) return a !== Z_CLIMB;
    if (a === Z_WALL && b === Z_CLIMB) return this.oy[j] > this.f.wall.height - 4;
    return false;
  }

  // ---------------------------------------------------------------- regiments
  think(r, dt) {
    const enemies = this.regs.filter((o) => o.side !== r.side && !o.gone && o.mode !== 'rout');
    if (r.alive <= 0) { r.gone = true; return; }
    r.morale = Math.min(1, r.morale + dt * 0.012 - r.deaths * (1.3 / r.n0));
    r.deaths = 0;
    if (r.heartenT > 0) r.morale = Math.max(r.morale, 0.95);
    const broken = r.onWall ? r.morale < 0.05 : r.morale < 0.22 && r.alive < r.n0 * 0.55;
    if (r.mode !== 'rout' && broken) {
      r.mode = 'rout';
      const host = this.f.hosts[r.side];
      const dx = host.rear.x - r.cx, dz = host.rear.z - r.cz, d = Math.hypot(dx, dz) || 1;
      r.fleeX = dx / d; r.fleeZ = dz / d;
      if (Math.abs(dx) + Math.abs(dz) < 20) { r.fleeX = Math.sin(r.cx + 1); r.fleeZ = Math.cos(r.cx + 1); }
      this.h.onEvent('rout', { side: r.side, reg: r });
      return;
    }
    if (r.mode === 'rout') return;
    // nearest enemy regiment
    let best = null, bd = 1e9;
    for (const o of enemies) {
      let d = Math.hypot(o.cx - r.cx, o.cz - r.cz);
      if (r.onWall || r.inner) { if (r.inner && !this.anyInnerEnemy(r.side)) continue; }
      if (r.siege && o.inner) d += 400;
      if (d < bd) { bd = d; best = o; }
    }
    r.target = best; r.tDist = bd;
    if (!best) { r.mode = r.spec.hold ? 'hold' : 'idle'; return; }
    const dx = best.cx - r.cx, dz = best.cz - r.cz, d = Math.hypot(dx, dz) || 1, ux = dx / d, uz = dz / d;
    const k = r.kind;
    r.engageR = 5;
    if (r.onWall) { r.mode = 'wall'; r.engageR = 7; return; }
    if (r.spec.hold) { r.mode = 'hold'; r.engageR = bd < 30 ? 12 : 6; if (k === KIND.archer && bd < 22) r.engageR = 14; return; }
    if (k === KIND.horsebow && r.spec.circle) {
      r.mode = 'circle'; r.circleR = r.spec.circle; r.circleCx = best.cx * 0.3; r.circleCz = best.cz * 0.3;
      const hostC = this.hostCentre(best.side); r.circleCx = hostC.x; r.circleCz = hostC.z;
      return;
    }
    if (k === KIND.rider) {
      if (r.mode === 'charge') { r.chargeT += dt; if (r.chargeT > 9) { r.mode = 'wheel'; r.wheelT = 7; r.ax = r.cx - ux * 70; r.az = r.cz - uz * 70; } return; }
      if (r.mode === 'wheel') { r.wheelT -= dt; if (r.wheelT > 0) return; }
      if (bd < 95) { r.mode = 'charge'; r.chargeT = 0; r.ax = best.cx + ux * 45; r.az = best.cz + uz * 45; r.face = Math.atan2(ux, uz); this.h.onEvent('charge', { side: r.side, reg: r }); return; }
      r.mode = 'advance'; r.tx = best.cx - ux * 60; r.tz = best.cz - uz * 60; return;
    }
    if (k === KIND.archer && bd > 30) { r.mode = bd < 150 ? 'shoot' : 'advance'; r.tx = best.cx - ux * 130; r.tz = best.cz - uz * 130; return; }
    if (r.siege && this.f.wall) { r.mode = 'assault'; return; }
    r.mode = bd > 42 ? 'advance' : 'melee';
    r.tx = best.cx; r.tz = best.cz;
  }

  anyInnerEnemy(side) {
    for (const r of this.regs) if (r.side !== side && !r.gone && r.innerCount > 0) return true;
    return false;
  }

  hostCentre(side) {
    let x = 0, z = 0, n = 0;
    for (const r of this.regs) if (r.side === side && !r.gone && r.mode !== 'rout') { x += r.cx * r.alive; z += r.cz * r.alive; n += r.alive; }
    return n ? { x: x / n, z: z / n } : { x: 0, z: 0 };
  }

  moveAnchor(r, dt) {
    const k = r.kind;
    if (r.mode === 'advance' || r.mode === 'shoot' || r.mode === 'melee') {
      const tx = r.tx ?? r.ax, tz = r.tz ?? r.az;
      let dx = tx - r.ax, dz = tz - r.az; const d = Math.hypot(dx, dz);
      const slow = r.mode === 'melee' ? 0.9 : MARCH[k] * this.speedAt(r.ax, r.az);
      // in melee, stop the anchor short so the lines press rather than merge
      const stop = r.mode === 'melee' ? 7 : r.mode === 'shoot' ? 0 : 2;
      if (d > stop + 0.5) { r.ax += dx / d * slow * dt; r.az += dz / d * slow * dt; }
      if (d > 1) r.face += angDiff(r.face, Math.atan2(dx, dz)) * Math.min(1, dt * 0.8);
      // keep the anchor near its men so the formation never stretches into a string
      const lag = Math.hypot(r.ax - r.cx, r.az - r.cz);
      if (lag > 14) { r.ax = r.cx + (r.ax - r.cx) * 14 / lag; r.az = r.cz + (r.az - r.cz) * 14 / lag; }
      if (r.target && r.kind !== KIND.archer) r.face += angDiff(r.face, Math.atan2(r.target.cx - r.cx, r.target.cz - r.cz)) * Math.min(1, dt * 0.6);
    } else if (r.mode === 'charge') {
      const dx = r.ax - r.cx, dz = r.az - r.cz; r.face = Math.atan2(dx, dz);
      if (Math.hypot(dx, dz) < 8) { r.mode = 'wheel'; r.wheelT = 6; const a = r.face + Math.PI * (this.rand() > 0.5 ? 0.6 : -0.6); r.ax = r.cx + Math.sin(a) * 60; r.az = r.cz + Math.cos(a) * 60; }
    } else if (r.mode === 'wheel') {
      const dx = r.ax - r.cx, dz = r.az - r.cz; if (Math.hypot(dx, dz) > 3) r.face += angDiff(r.face, Math.atan2(dx, dz)) * Math.min(1, dt * 1.5);
    } else if (r.mode === 'circle') {
      r.circleA += (r.spec.dir || 1) * (RUN[k] * 0.75 / r.circleR) * dt;
      r.ax = r.circleCx + Math.sin(r.circleA) * r.circleR; r.az = r.circleCz + Math.cos(r.circleA) * r.circleR;
      r.face = r.circleA + (r.spec.dir || 1) * Math.PI / 2;
    } else if (r.mode === 'assault') {
      const W = this.f.wall; const tz = W.z + W.thick / 2 + 5;
      const dz = tz - r.az;
      if (Math.abs(dz) > 1) r.az += Math.sign(dz) * MARCH[k] * dt;
      r.face += angDiff(r.face, Math.PI) * Math.min(1, dt);
    } else if (r.mode === 'idle') {
      r.face += 0;
    }
  }

  // ---------------------------------------------------------------- volleys
  volley(r) {
    const tg = r.target; if (!tg) return;
    let aimPlayer = this.eye[r.side] > 0 && this.player.active && Math.hypot(this.player.x - r.cx, this.player.z - r.cz) < 170;
    const range = r.kind === KIND.horsebow ? 120 : 190;
    if (!aimPlayer && r.tDist > range) return;
    let n = 0; const W = this.f.wall;
    for (const i of r.members) {
      if (this.state[i] !== ST.ALIVE || this.tgt[i] >= 0 && this.atk[i] > 0) continue;
      const toPlayer = aimPlayer && this.rand() < 0.35;
      let tx, tz, ty;
      if (toPlayer) {
        const lead = 1.6;
        tx = this.player.x + this.player.vx * lead + (this.rand() - 0.5) * 8; tz = this.player.z + this.player.vz * lead + (this.rand() - 0.5) * 8; ty = this.h.groundY(tx, tz);
      } else {
        const m = tg.members[(this.rand() * tg.members.length) | 0];
        if (this.state[m] !== ST.ALIVE) continue;
        tx = this.px[m] + (this.rand() - 0.5) * 5; tz = this.pz[m] + (this.rand() - 0.5) * 5; ty = this.py[m];
      }
      const ox = this.px[i], oz = this.pz[i], oy = this.py[i] + 1.6;
      const d = Math.hypot(tx - ox, tz - oz); if (d > (toPlayer ? 200 : range + 20)) continue;
      const T = Math.min(3.4, Math.max(1.0, d / 34));
      const a = this.aNext; this.aNext = (this.aNext + 1) % this.AMAX;
      this.ax[a] = ox; this.ay[a] = oy; this.az[a] = oz;
      this.avx[a] = (tx - ox) / T; this.avz[a] = (tz - oz) / T; this.avy[a] = (ty - oy + 0.5 * G * T * T) / T;
      this.aState[a] = 1; this.aLife[a] = 0; this.aDelay[a] = this.rand() * 0.9; this.aSide[a] = r.side; this.aFire[a] = r.fire ? 1 : 0; this.aAtPlayer[a] = toPlayer ? 1 : 0;
      this.atk[i] = 1;
      if (++n > 140) break;
    }
    if (n > 20) this.h.onEvent('volley', { side: r.side, n, x: r.cx, z: r.cz });
  }

  surfaceY(x, z) {
    const W = this.f.wall;
    if (W && x > W.x0 && x < W.x1 && Math.abs(z - W.z) < W.thick / 2) return W.top;
    return this.h.groundY(x, z);
  }

  updateArrows(dt) {
    for (let a = 0; a < this.AMAX; a++) {
      const s = this.aState[a]; if (!s) continue;
      if (s === 2) { this.aLife[a] += dt; if (this.aLife[a] > 5) this.aState[a] = 0; continue; }
      if (this.aDelay[a] > 0) { this.aDelay[a] -= dt; continue; }
      this.avy[a] -= G * dt;
      this.ax[a] += this.avx[a] * dt; this.ay[a] += this.avy[a] * dt; this.az[a] += this.avz[a] * dt;
      this.aLife[a] += dt;
      const gy = this.surfaceY(this.ax[a], this.az[a]);
      if (this.ay[a] <= gy + 0.05 || this.aLife[a] > 6) {
        this.ay[a] = gy + 0.05; this.aState[a] = 2; this.aLife[a] = 0;
        const side = this.aSide[a], fire = this.aFire[a];
        let hit = false;
        this.near(this.ax[a], this.az[a], 0.75, (j) => {
          if (this.side[j] === side || Math.abs(this.py[j] - this.ay[a]) > 2.5) return false;
          const armour = this.kind[j] === KIND.rider || this.regs[this.reg[j]].heavy ? 0.35 : 0.6;
          if (this.rand() < armour * (fire ? 1.3 : 1)) { this.damage(j, 2, this.avx[a], this.avz[a]); hit = true; return true; }
          return false;
        });
        if (this.aAtPlayer[a] && this.player.active) {
          const d = Math.hypot(this.ax[a] - this.player.x, this.az[a] - this.player.z);
          if (d < 1.6) this.h.onEvent('playerHit', { side, fire });
        }
      }
    }
  }

  // ---------------------------------------------------------------- damage
  damage(i, amount, dx = 0, dz = 0) {
    if (this.state[i] !== ST.ALIVE) return;
    const r = this.regs[this.reg[i]];
    this.hp[i] -= amount * (r.heartenT > 0 ? 0.6 : 1);
    if (this.hp[i] <= 0) this.kill(i, dx, dz);
  }
  kill(i, dx, dz) {
    if (this.state[i] !== ST.ALIVE && this.state[i] !== ST.FLY) return;
    const r = this.regs[this.reg[i]];
    this.state[i] = ST.DEAD; this.deadT[i] = 0; this.fall[i] = 0;
    this.fallDir[i] = (dx || dz) ? Math.atan2(dx, dz) : this.face[i] + Math.PI + (this.rand() - 0.5);
    r.alive--; r.deaths++;
    if (this.ladder[i] >= 0) { this.ladders[this.ladder[i]].n--; this.ladder[i] = -1; }
    if (this.zone[i] === Z_CLIMB) { this.zone[i] = Z_OUTER; this.state[i] = ST.FLY; this.vy[i] = 1; this.vx[i] = 0; this.vz[i] = 2.5; this.t[i] = 1; }
  }
  // knock an agent into the air (spells, trampling). lethal = dies on landing.
  knock(i, vx, vy, vz, lethal) {
    if (this.state[i] !== ST.ALIVE) return false;
    const r = this.regs[this.reg[i]];
    if (this.ladder[i] >= 0) { this.ladders[this.ladder[i]].n--; this.ladder[i] = -1; }
    if (window.Watch && this.zone[i] === Z_CLIMB) this.zone[i] = Z_OUTER; // watched rides: a man thrown off a ladder lands on the ground
    this.state[i] = ST.FLY; this.vx[i] = vx; this.vy[i] = vy; this.vz[i] = vz; this.flyRot[i] = 0;
    this.fallDir[i] = Math.atan2(vx, vz);
    this.t[i] = lethal ? 1 : 0;
    if (lethal) { r.alive--; r.deaths += 1.5; }
    else { r.deaths += 0.3; }
    return true;
  }

  // ---------------------------------------------------------------- the player's hand in it
  explode(x, z, radius, power, lethalChance) {
    const hit = [0, 0];
    this.near(x, z, radius, (j, d2) => {
      const d = Math.sqrt(d2) || 0.1, f = 1 - d / radius;
      const ux = (this.px[j] - x) / d, uz = (this.pz[j] - z) / d;
      const lethal = this.rand() < lethalChance * (0.4 + f);
      if (this.knock(j, ux * power * f * 1.2, power * (0.5 + f * 0.6), uz * power * f * 1.2, lethal)) hit[this.side[j]]++;
      return false;
    });
    this.anger(hit);
    return hit;
  }
  gale(x, z, dx, dz, len, width, power) {
    const hit = [0, 0];
    const cx = x + dx * len / 2, cz = z + dz * len / 2;
    this.near(cx, cz, Math.hypot(len / 2, width / 2), (j) => {
      const rx = this.px[j] - x, rz = this.pz[j] - z;
      const along = rx * dx + rz * dz, across = Math.abs(-rx * dz + rz * dx);
      if (along < 0 || along > len || across > width / 2 * (0.4 + along / len)) return false;
      const f = 1 - along / len * 0.6;
      if (this.knock(j, dx * power * f + (this.rand() - 0.5) * 2, power * 0.35 * f + 1, dz * power * f + (this.rand() - 0.5) * 2, this.rand() < 0.18)) hit[this.side[j]]++;
      return false;
    });
    this.anger(hit);
    return hit;
  }
  hearten(x, z) {
    let best = null, bd = 1e9;
    for (const r of this.regs) { if (r.gone) continue; const d = Math.hypot(r.cx - x, r.cz - z); if (d < bd) { bd = d; best = r; } }
    if (!best) return -1;
    const side = best.side;
    for (const r of this.regs) if (r.side === side && !r.gone) {
      r.heartenT = 45; r.morale = 1;
      if (r.mode === 'rout') { r.mode = r.spec.hold ? 'hold' : 'advance'; }
    }
    return side;
  }
  // The horse: slow riding brushes soldiers aside, a gallop bowls them over.
  trample(x, z, vx, vz, speed) {
    const hit = [0, 0];
    this.near(x, z, speed > 7 ? 1.9 : 2.6, (j, d2) => {
      const d = Math.sqrt(d2) || 0.1, ux = (this.px[j] - x) / d, uz = (this.pz[j] - z) / d;
      if (speed > 8.5) {
        if (this.knock(j, ux * speed * 0.5 + vx * 0.4, 3 + speed * 0.2, uz * speed * 0.5 + vz * 0.4, this.rand() < 0.25)) hit[this.side[j]]++;
      } else { this.px[j] += ux * (2.6 - d) * 0.3; this.pz[j] += uz * (2.6 - d) * 0.3; }
      return false;
    });
    if (hit[0] + hit[1]) this.anger(hit, 0.5);
    return hit;
  }
  anger(hit, scale = 1) {
    for (const s of [0, 1]) if (hit[s] > 0) {
      const was = this.eye[s] > 0;
      this.eye[s] = Math.max(this.eye[s], 30 * scale);
      if (!was && hit[s] > 2) this.h.onEvent('eye', { side: s });
    }
  }
  // Soft-lock aim: the densest enemy-of-anyone regiment centre in front of (x,z) along (dx,dz).
  aimAssist(x, z, dx, dz, maxD) {
    let best = null, bs = -1e9;
    for (const r of this.regs) {
      if (r.gone || r.alive < 5) continue;
      const rx = r.cx - x, rz = r.cz - z, d = Math.hypot(rx, rz);
      if (d < 12 || d > maxD) continue;
      const cos = (rx * dx + rz * dz) / d; if (cos < 0.9) continue;
      const s = cos * 3 - d / maxD + Math.min(1, r.alive / 80) * 0.3;
      if (s > bs) { bs = s; best = r; }
    }
    return best;
  }

  strength(side) {
    let a = 0;
    for (const r of this.regs) if (r.side === side && !r.gone && r.mode !== 'rout') a += r.alive;
    for (const s of this.reserveQ[side]) a += s.n;
    return a;
  }

  // ---------------------------------------------------------------- main step
  step(dt) {
    this.time += dt; this.frame++;
    for (const s of [0, 1]) this.eye[s] = Math.max(0, this.eye[s] - dt);
    this.rebuildGrid();
    const W = this.f.wall;
    // centroids
    for (const r of this.regs) { r._x = 0; r._z = 0; r._n = 0; r.innerCount = 0; }
    for (let i = 0; i < this.max; i++) {
      if (this.state[i] !== ST.ALIVE) continue;
      const r = this.regs[this.reg[i]]; r._x += this.px[i]; r._z += this.pz[i]; r._n++;
      if (W && this.zone[i] === Z_GROUND && this.pz[i] < W.z && r.siege) r.innerCount++;
    }
    for (const r of this.regs) {
      if (r._n) { r.cx = r._x / r._n; r.cz = r._z / r._n; }
      r.alive = r._n;
      if (r.gone) continue;
      r.heartenT = Math.max(0, r.heartenT - dt);
      r.thinkT -= dt; if (r.thinkT <= 0) { r.thinkT = 0.5; this.think(r, 0.5); }
      this.moveAnchor(r, dt);
      if (r.kind === KIND.archer || r.kind === KIND.horsebow) {
        r.volleyT -= dt;
        if (r.volleyT <= 0 && r.mode !== 'rout' && r.mode !== 'melee') { r.volleyT = (r.kind === KIND.horsebow ? 4.5 : 7) + this.rand() * 2; this.volley(r); }
      }
      if (r.siege) r.wallT += dt;
    }
    // agents
    for (let i = 0; i < this.max; i++) {
      const st = this.state[i];
      if (st === ST.FREE) continue;
      if (st === ST.DEAD) { this.deadT[i] += dt; this.fall[i] = Math.min(1, this.fall[i] + dt * 2.2); continue; }
      if (st === ST.FLY) { this.updateFly(i, dt); continue; }
      this.updateAgent(i, dt);
    }
    this.updateArrows(dt);
    this.updateHosts(dt);
  }

  updateFly(i, dt) {
    this.vy[i] -= G * dt;
    this.px[i] += this.vx[i] * dt; this.pz[i] += this.vz[i] * dt; this.oy[i] += this.vy[i] * dt;
    this.flyRot[i] += dt * 6;
    const base = this.zone[i] === Z_WALL ? this.f.wall.top : this.h.groundY(this.px[i], this.pz[i]);
    if (this.zone[i] === Z_WALL && this.f.wall && Math.abs(this.pz[i] - this.f.wall.z) > this.f.wall.thick / 2) {
      this.zone[i] = this.pz[i] > this.f.wall.z ? Z_OUTER : Z_GROUND; this.oy[i] += this.f.wall.top - this.h.groundY(this.px[i], this.pz[i]);
    }
    this.py[i] = (this.zone[i] === Z_WALL ? this.f.wall.top : this.h.groundY(this.px[i], this.pz[i]));
    if (this.oy[i] <= 0 && this.vy[i] < 0) {
      this.oy[i] = 0;
      if (this.t[i] > 0 || this.lethalFall(i)) {
        this.state[i] = ST.DEAD; this.deadT[i] = 0; this.fall[i] = 1;
      } else {
        this.state[i] = ST.ALIVE; this.stun[i] = 1.8 + this.rand() * 1.5; this.vx[i] = this.vz[i] = 0;
      }
    }
  }
  lethalFall(i) { return this.vy[i] < -14; }

  updateAgent(i, dt) {
    const r = this.regs[this.reg[i]], k = this.kind[i], W = this.f.wall;
    let x = this.px[i], z = this.pz[i];
    this.atk[i] = Math.max(0, this.atk[i] - dt * 2.2);
    this.cool[i] -= dt;
    if (this.stun[i] > 0) { this.stun[i] -= dt; this.speed[i] = 0; this.py[i] = this.zone[i] === Z_WALL ? W.top : this.h.groundY(x, z); return; }

    // climbing a ladder
    if (this.zone[i] === Z_CLIMB) {
      const L = this.ladders[this.ladder[i]];
      if (window.Watch && !L) { this.zone[i] = Z_OUTER; this.oy[i] = 0; return; }
      this.oy[i] += 1.5 * dt; this.px[i] = L.x; this.pz[i] = W.z + W.thick / 2 + 1.3;
      this.py[i] = this.h.groundY(this.px[i], this.pz[i]);
      this.phase[i] += dt * 5; this.speed[i] = 1;
      if (this.py[i] + this.oy[i] >= W.top) { this.zone[i] = Z_WALL; this.oy[i] = 0; this.pz[i] = W.z + W.thick / 2 - 1.4; L.n--; this.ladder[i] = -1; }
      return;
    }

    let gx, gz, spd = MARCH[k], engaged = false, faceTo = null;
    const rout = r.mode === 'rout';
    if (rout) {
      gx = x + r.fleeX * 20; gz = z + r.fleeZ * 20; spd = RUN[k] * 1.1;
      if (Math.abs(x) > this.half * 0.92 || Math.abs(z) > this.half * 0.92) { this.state[i] = ST.FREE; r.alive--; return; }
    } else {
      // target acquisition, staggered
      const R = r.engageR || 5;
      if (((this.frame + i) & 7) === 0) {
        let best = -1, bd = R * R;
        this.near(x, z, R, (j, d2) => { if (this.side[j] !== this.side[i] && d2 < bd && this.canFight(i, j)) { bd = d2; best = j; } return false; });
        this.tgt[i] = best;
      }
      const t = this.tgt[i];
      if (t >= 0 && this.state[t] === ST.ALIVE && (k !== KIND.archer || r.mode !== 'shoot' || r.engageR > 10)) {
        let tx = this.px[t], tz = this.pz[t];
        if (this.zone[t] === Z_CLIMB) tz = W.z + W.thick / 2;
        const dx = tx - x, dz = tz - z, d = Math.hypot(dx, dz);
        if (d < R * 1.3) {
          engaged = true; faceTo = Math.atan2(dx, dz);
          const reach = REACH[k];
          if (d > reach) { gx = tx - dx / d * reach * 0.8; gz = tz - dz / d * reach * 0.8; spd = RUN[k] * (k >= 3 ? 0.4 : 0.7); }
          else {
            gx = x; gz = z; spd = 0;
            if (this.cool[i] <= 0) {
              this.atk[i] = 1; this.cool[i] = 1.1 + this.rand() * 0.9;
              let p = [0.27, 0.22, 0.3, 0.42, 0.3][k];
              if (this.kind[t] === KIND.rider && k === KIND.pike) p *= 1.9;
              if (this.regs[this.reg[t]].heavy) p *= 0.7;
              if (r.heartenT > 0) p *= 1.35;
              if (this.zone[t] === Z_CLIMB) p *= 1.6;
              if (this.rand() < p) this.damage(t, 1, dx, dz);
            }
          }
        } else this.tgt[i] = -1;
      }
      if (!engaged) {
        if (r.mode === 'assault' && this.zone[i] === Z_OUTER) {
          // head for a ladder once the regiment is at the wall
          const nearWall = z - (W.z + W.thick / 2) < 14;
          if (nearWall) {
            let li = -1, ld = 1e9;
            this.ladders.forEach((L, n) => { const d = Math.abs(L.x - x) + L.n * 3; if (d < ld) { ld = d; li = n; } });
            const L = this.ladders[li];
            gx = L.x + (this.rand() - 0.5) * 0.5; gz = W.z + W.thick / 2 + 1.6; spd = RUN[k] * 0.7;
            if (Math.hypot(gx - x, gz - z) < 1.6 && L.n < 2) { this.zone[i] = Z_CLIMB; this.ladder[i] = li; L.n++; this.oy[i] = 0; return; }
          } else { const s = this.slotPos(r, i); gx = s[0]; gz = s[1]; }
        } else if (this.zone[i] === Z_WALL && r.siege) {
          // on the wall: hunt the nearest defender along the walk, else go down the stairs at the wall's end
          let best = -1, bd = 60 * 60;
          if (((this.frame + i) & 15) === 0 || this.tgt[i] < 0) {
            this.near(x, z, 60, (j, d2) => { if (this.side[j] !== this.side[i] && this.zone[j] === Z_WALL && d2 < bd) { bd = d2; best = j; } return false; });
          }
          if (best >= 0) { gx = this.px[best]; gz = this.pz[best]; spd = RUN[k] * 0.6; this.tgt[i] = best; }
          else {
            const sx = x < 0 ? W.x0 + 4 : W.x1 - 4; gx = sx; gz = W.z; spd = RUN[k] * 0.6;
            if (Math.abs(x - sx) < 2) { this.zone[i] = Z_GROUND; this.pz[i] = W.z - W.thick / 2 - 2; this.oy[i] = 0; }
          }
        } else {
          const s = this.slotPos(r, i); gx = s[0]; gz = s[1];
          if (r.mode === 'charge') spd = RUN[k];
          else if (r.mode === 'circle') spd = RUN[k] * 0.9;
          else if (r.mode === 'melee') spd = RUN[k] * 0.6;
          else if (r.mode === 'wheel') spd = MARCH[k] * 1.4;
        }
      }
    }
    // steering
    let dx = gx - x, dz = gz - z; const d = Math.hypot(dx, dz);
    const sf = this.speedAt(x, z);
    let want = d > 0.05 ? Math.min(spd * sf, d * 1.8) : 0;
    let tvx = d > 0.05 ? dx / d * want : 0, tvz = d > 0.05 ? dz / d * want : 0;
    // separation
    const sep = k >= 3 ? 1.7 : 0.85;
    let sx = 0, sz = 0;
    this.near(x, z, sep, (j, d2) => {
      if (j === i || this.zone[j] !== this.zone[i]) return false;
      const dd = Math.sqrt(d2) || 0.01, push = (sep - dd) / sep;
      sx += (x - this.px[j]) / dd * push; sz += (z - this.pz[j]) / dd * push; return false;
    });
    // player avoidance when the horse is slow
    const P = this.player;
    if (P.active) {
      const pdx = x - P.x, pdz = z - P.z, pd = Math.hypot(pdx, pdz);
      if (pd < 3.2 && pd > 0.01) { sx += pdx / pd * (3.2 - pd) * 1.5; sz += pdz / pd * (3.2 - pd) * 1.5; }
    }
    tvx += sx * 2.2; tvz += sz * 2.2;
    // charge impact: riders bowling over foot soldiers
    if (k === KIND.rider && r.mode === 'charge' && this.speed[i] > 6) {
      this.near(x, z, 1.4, (j) => {
        if (this.side[j] === this.side[i] || this.kind[j] >= 3) return false;
        const pike = this.kind[j] === KIND.pike;
        if (pike && this.rand() < 0.5) { this.damage(i, 3, -this.vx[i], -this.vz[i]); }
        else if (this.rand() < 0.6) this.knock(j, this.vx[i] * 0.4, 3, this.vz[i] * 0.4, this.rand() < 0.55);
        this.vx[i] *= 0.85; this.vz[i] *= 0.85; return false;
      });
    }
    const acc = Math.min(1, dt * (k >= 3 ? 2.2 : 5));
    this.vx[i] += (tvx - this.vx[i]) * acc; this.vz[i] += (tvz - this.vz[i]) * acc;
    x += this.vx[i] * dt; z += this.vz[i] * dt;
    // constraints: wall, stakes, wagon ring
    if (W) {
      const zone = this.zone[i];
      if (zone === Z_OUTER) z = Math.max(z, W.z + W.thick / 2 + 0.6);
      else if (zone === Z_WALL) { z = Math.min(Math.max(z, W.z - W.thick / 2 + 0.8), W.z + W.thick / 2 - 0.8); x = Math.min(Math.max(x, W.x0 + 2), W.x1 - 2); }
      else if (zone === Z_GROUND) z = Math.min(z, W.z - W.thick / 2 - 0.6);
    }
    const S = this.f.stakes;
    if (S && k === KIND.rider && Math.abs(z - S.z) < 1.2 && x > S.x0 && x < S.x1 && this.side[i] === 1 && this.speed[i] > 4) {
      if (this.rand() < 0.08) this.knock(i, 0, 2, -3, true);
      z = S.z + 1.2; this.vz[i] = Math.abs(this.vz[i]) * 0.3;
    }
    const Wg = this.f.wagons;
    if (Wg) {
      const rr = Math.hypot(x, z);
      if (Math.abs(rr - Wg.r) < 2.5 && rr > 0.1) { const out = rr > Wg.r ? 1 : -1, nr = Wg.r + out * 2.5; x *= nr / rr; z *= nr / rr; }
    }
    this.px[i] = x; this.pz[i] = z;
    this.py[i] = this.zone[i] === Z_WALL ? W.top : this.h.groundY(x, z);
    const sp = Math.hypot(this.vx[i], this.vz[i]); this.speed[i] = sp;
    this.phase[i] += sp * dt * (k >= 3 ? 1.1 : 2.7);
    const fTarget = faceTo != null ? faceTo : sp > 0.4 ? Math.atan2(this.vx[i], this.vz[i]) : r.face;
    this.face[i] += angDiff(this.face[i], fTarget) * Math.min(1, dt * 6);
  }

  slotPos(r, i) {
    const k = r.kind, [sx, sz] = SPACING[k];
    const n = this.slot[i], col = n % r.cols, row = (n / r.cols) | 0;
    const lx = (col - (r.cols - 1) / 2) * sx, lz = -row * sz;
    const c = Math.cos(r.face), s = Math.sin(r.face);
    if (r.onWall) { return [r.ax + lx, this.f.wall.z + 1.6 - row * 2.4]; }
    return [r.ax + c * lx + s * lz, r.az - s * lx + c * lz];
  }

  // Let ranks close up as men fall.
  compact(r) {
    let n = 0;
    for (const i of r.members) if (this.state[i] === ST.ALIVE && this.reg[i] === r.id) this.slot[i] = n++;
  }

  updateHosts(dt) {
    if ((this.frame % 30) === 0) for (const r of this.regs) if (!r.gone) this.compact(r);
    if (this.frame % 15) return;
    if (this.over >= 0) {
      this.overT += dt * 15;
      if (this.overT > 40) { this.setup(); this.h.onEvent('renew', {}); }
      return;
    }
    for (const s of [0, 1]) {
      let active = 0;
      for (const r of this.regs) if (r.side === s && !r.gone && r.mode !== 'rout') active += r.alive;
      const q = this.reserveQ[s];
      if (q.length && active < this.initialActive[s] * 0.75 && this.time - this.lastReinforce[s] > 10) {
        const spec = q.shift(); this.lastReinforce[s] = this.time;
        const r = this.spawnRegiment(s, spec, false);
        if (r) this.h.onEvent('reinforce', { side: s, reg: r });
      }
      if (active === 0 && !q.length) {
        this.over = 1 - s; this.overT = 0;
        for (const r of this.regs) if (r.side === this.over) { r.mode = 'hold'; r.spec = { ...r.spec, hold: true }; }
        this.h.onEvent('victory', { side: 1 - s });
      }
    }
  }

  // Runs the battle forward before the player arrives, so they ride into it already raging.
  warmup(seconds) {
    const quiet = this.h.onEvent; this.h.onEvent = () => {};
    const p = this.player.active; this.player.active = false;
    for (let t = 0; t < seconds; t += 0.1) this.step(0.1);
    this.h.onEvent = quiet; this.player.active = p;
  }
}
