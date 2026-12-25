// Groups of creatures that move as one: flocks, shoals, packs and herds. No drawing in here.
// Swarm.cs in Unity is the same code line for line; tools/living-data/test.sh checks they agree.
(function (root) {
  "use strict";
  // near: how many neighbours each one watches. see: how far it notices them. space: metres it keeps clear.
  // fear: how close a threat gets before it bolts. flat: walks on the ground instead of flying or swimming.
  const KINDS = {
    flock: { near: 7, see: 4.5, space: 1.6, slow: 5, fast: 13, turn: 16, fear: 14, align: 1.1, join: .8, part: 2.2, home: .5, flat: 0 },
    shoal: { near: 6, see: 1.8, space: .7, slow: 1.2, fast: 7, turn: 14, fear: 9, align: 1.3, join: 1.2, part: 2.4, home: .6, flat: 0 },
    pack: { near: 4, see: 16, space: 2.4, slow: .6, fast: 9, turn: 10, fear: 4, align: .5, join: .5, part: 3, home: .7, flat: 1 },
    herd: { near: 5, see: 18, space: 3, slow: .7, fast: 13, turn: 11, fear: 30, align: .7, join: .5, part: 3, home: .5, flat: 1 },
  };

  function random(seed) {
    let s = seed >>> 0;
    return () => { s = (Math.imul(s, 1664525) + 1013904223) >>> 0; return s / 4294967296; };
  }

  class Swarm {
    /** kind, count, seed, home [x,y,z], range (metres it strays), low and high (above the ground), ground(x,z), tune (changes to the kind's numbers) */
    constructor(kind, count, seed, home, range, low, high, ground, tune) {
      this.rule = Object.assign({}, KINDS[kind], tune || {});
      const n = this.count = count, R = this.rule;
      this.range = range; this.low = low; this.high = high; this.ground = ground;
      this.time = 0; this.tick = 0; this.quarry = null; this.threats = [];
      this.home = [0, 0, 0];
      this.pos = new Float64Array(n * 3); this.vel = new Float64Array(n * 3); this.next = new Float64Array(n * 3);
      this.alarm = new Float64Array(n); this.nextAlarm = new Float64Array(n); this.own = new Float64Array(n);
      this.cell = new Int32Array(n * 3); this.link = new Int32Array(n);
      let m = 16; while (m < n * 2) m *= 2;
      this.head = new Int32Array(m); this.near = new Int32Array(R.near); this.dist = new Float64Array(R.near);
      this.settle(home, seed);
    }

    /** Put everyone down round a new home, calm. */
    settle(home, seed) {
      const rnd = random(seed), R = this.rule, n = this.count, P = this.pos, V = this.vel;
      this.home[0] = home[0]; this.home[1] = home[1]; this.home[2] = home[2];
      this.quarry = null; this.time = rnd() * 200;
      for (let i = 0; i < n; i++) {
        let a = rnd() * Math.PI * 2; const r = Math.sqrt(rnd()) * Math.min(this.range * .4, R.space * Math.sqrt(n));
        const x = home[0] + Math.cos(a) * r, z = home[2] + Math.sin(a) * r;
        P[i * 3] = x; P[i * 3 + 1] = this.ground(x, z) + this.low + (R.flat ? 0 : rnd() * (this.high - this.low)); P[i * 3 + 2] = z;
        a = rnd() * Math.PI * 2;
        V[i * 3] = Math.cos(a) * R.slow; V[i * 3 + 1] = 0; V[i * 3 + 2] = Math.sin(a) * R.slow;
        this.own[i] = rnd(); this.alarm[i] = 0;
      }
    }

    /** Shift the whole group, home and all: how an escort keeps up with a ship or a dragon. */
    carry(dx, dy, dz) {
      const P = this.pos;
      this.home[0] += dx; this.home[1] += dy; this.home[2] += dz;
      for (let i = 0; i < this.count; i++) { P[i * 3] += dx; if (!this.rule.flat) P[i * 3 + 1] += dy; P[i * 3 + 2] += dz; }
    }

    /** One moment. threats: [x, y, z, reach] each (reach multiplies fear). quarry: [x, z, ring] for a pack to circle, or null. */
    step(dt) {
      if (dt <= 0) return;
      if (dt > .05) dt = .05;
      this.time += dt; this.tick++;
      const R = this.rule, n = this.count, P = this.pos, V = this.vel, N = this.next, cell = this.cell, head = this.head, link = this.link;
      const near = this.near, dist = this.dist, mask = head.length - 1, flat = R.flat > 0, T = this.time;
      // Big groups think on alternate moments, half of them each time; everyone moves every time.
      const turns = n > 60 ? 2 : 1, st = dt * turns;
      head.fill(-1);
      for (let i = n - 1; i >= 0; i--) {
        const cx = Math.floor(P[i * 3] / R.see), cy = Math.floor(P[i * 3 + 1] / R.see), cz = Math.floor(P[i * 3 + 2] / R.see);
        cell[i * 3] = cx; cell[i * 3 + 1] = cy; cell[i * 3 + 2] = cz;
        const h = (Math.imul(cx, 73856093) ^ Math.imul(cy, 19349663) ^ Math.imul(cz, 83492791)) & mask;
        link[i] = head[h]; head[h] = i;
      }
      // The group follows a slow loop round home, so it travels instead of milling about.
      const wa = T * R.slow * 1.2 / Math.max(this.range, 1);
      const wx = this.home[0] + Math.cos(wa) * this.range * .55, wz = this.home[2] + Math.sin(wa * 1.7) * this.range * .55;
      for (let i = 0; i < n; i++) {
        let vx = V[i * 3], vy = V[i * 3 + 1], vz = V[i * 3 + 2];
        if ((i + this.tick) % turns !== 0) { N[i * 3] = vx; N[i * 3 + 1] = vy; N[i * 3 + 2] = vz; this.nextAlarm[i] = this.alarm[i]; continue; }
        const px = P[i * 3], py = P[i * 3 + 1], pz = P[i * 3 + 2], cx = cell[i * 3], cy = cell[i * 3 + 1], cz = cell[i * 3 + 2];
        let m = 0;
        for (let a = -1; a <= 1; a++) for (let b = -1; b <= 1; b++) for (let c = -1; c <= 1; c++) {
          const h = (Math.imul(cx + a, 73856093) ^ Math.imul(cy + b, 19349663) ^ Math.imul(cz + c, 83492791)) & mask;
          for (let j = head[h]; j >= 0; j = link[j]) {
            if (j === i || cell[j * 3] !== cx + a || cell[j * 3 + 1] !== cy + b || cell[j * 3 + 2] !== cz + c) continue;
            const ox = P[j * 3] - px, oy = P[j * 3 + 1] - py, oz = P[j * 3 + 2] - pz, d2 = ox * ox + oy * oy + oz * oz;
            if (d2 > R.see * R.see || (m === R.near && d2 >= dist[m - 1])) continue;
            let q = m < R.near ? m++ : m - 1;
            for (; q > 0 && dist[q - 1] > d2; q--) { near[q] = near[q - 1]; dist[q] = dist[q - 1]; }
            near[q] = j; dist[q] = d2;
          }
        }
        let ax = 0, ay = 0, az = 0, heard = 0;
        if (m > 0) {
          let sx = 0, sy = 0, sz = 0, hx = 0, hy = 0, hz = 0;
          for (let k = 0; k < m; k++) {
            const j = near[k], dx = P[j * 3] - px, dy = P[j * 3 + 1] - py, dz = P[j * 3 + 2] - pz, d = Math.max(.001, Math.sqrt(dist[k]));
            sx += dx; sy += dy; sz += dz; hx += V[j * 3]; hy += V[j * 3 + 1]; hz += V[j * 3 + 2];
            if (d < R.space) { const push = R.part * R.fast * (1 - d / R.space) / d; ax -= dx * push; ay -= dy * push; az -= dz * push; }
            if (this.alarm[j] > heard) heard = this.alarm[j];
          }
          ax += sx / m * R.join + (hx / m - vx) * R.align;
          ay += sy / m * R.join + (hy / m - vy) * R.align;
          az += sz / m * R.join + (hz / m - vz) * R.align;
        }
        // Fear starts with whoever is close, then runs through the group a little weaker each time.
        let fright = Math.max(this.alarm[i] - st * .6, heard * .92 - st);
        for (let k = 0; k < this.threats.length; k++) {
          const t = this.threats[k], reach = R.fear * t[3], tx = px - t[0], ty = flat ? 0 : py - t[1], tz = pz - t[2];
          const td = Math.max(.001, Math.sqrt(tx * tx + ty * ty + tz * tz));
          if (td >= reach) continue;
          const f = 1 - td / reach, g = R.fast * 5 * f / td;
          fright = Math.max(fright, .4 + f * .6);
          ax += tx * g; ay += ty * g; az += tz * g;
        }
        fright = Math.min(1, Math.max(0, fright));
        this.nextAlarm[i] = fright;
        let top = R.slow + (R.fast - R.slow) * (flat ? .12 + .88 * fright : .35 + .65 * fright);
        if (this.quarry && flat) {
          // Each has its own place on a ring that turns slowly, so a pack closes in from every side.
          const g = i / n * Math.PI * 2 + T * .25, gx = this.quarry[0] + Math.cos(g) * this.quarry[2] - px, gz = this.quarry[1] + Math.sin(g) * this.quarry[2] - pz;
          const gd = Math.max(.001, Math.sqrt(gx * gx + gz * gz)), want = Math.min(R.fast, gd * 1.5);
          ax += (gx / gd * want - vx) * 3; az += (gz / gd * want - vz) * 3; top = R.fast;
        } else {
          const lx = wx - px, lz = wz - pz, ld = Math.max(.001, Math.sqrt(lx * lx + lz * lz)), pull = R.home * R.slow * Math.min(1, ld / (this.range * .5));
          ax += lx / ld * pull; az += lz / ld * pull;
          const bx = this.home[0] - px, bz = this.home[2] - pz, bd = Math.max(.001, Math.sqrt(bx * bx + bz * bz));
          if (bd > this.range) { ax += bx / bd * (bd - this.range) * 2; az += bz / bd * (bd - this.range) * 2; top = Math.min(R.fast, top + (bd - this.range) * .5); }
        }
        // A private wobble keeps any two from moving in step.
        const w = this.own[i] * 40;
        ax += Math.sin(T * 1.3 + w) * R.slow * .4; az += Math.cos(T * 1.1 + w * 1.7) * R.slow * .4;
        if (flat) ay = 0;
        else {
          const h = py - this.ground(px, pz), mid = this.low + (this.high - this.low) * (.3 + .4 * this.own[i]);
          ay += (mid - h) * .25;
          if (h < this.low) ay += (this.low - h) * 12;
          if (h > this.high) ay -= (h - this.high) * 12;
        }
        const al = Math.sqrt(ax * ax + ay * ay + az * az), cap = R.turn * (1 + fright), lim = al > cap ? cap / al : 1;
        vx += ax * lim * st; vz += az * lim * st; vy = flat ? 0 : (vy + ay * lim * st) * (1 - .6 * st);
        const sp = Math.max(.001, Math.sqrt(vx * vx + vy * vy + vz * vz));
        let to = sp;
        if (sp > top) to = Math.max(top, sp - R.turn * 2 * st); else if (!flat && sp < R.slow) to = R.slow;
        N[i * 3] = vx * to / sp; N[i * 3 + 1] = vy * to / sp; N[i * 3 + 2] = vz * to / sp;
      }
      for (let i = 0; i < n; i++) {
        V[i * 3] = N[i * 3]; V[i * 3 + 1] = N[i * 3 + 1]; V[i * 3 + 2] = N[i * 3 + 2];
        P[i * 3] += V[i * 3] * dt; P[i * 3 + 1] += V[i * 3 + 1] * dt; P[i * 3 + 2] += V[i * 3 + 2] * dt;
        const g = this.ground(P[i * 3], P[i * 3 + 2]) + this.low;
        if (flat) P[i * 3 + 1] = g;
        else if (P[i * 3 + 1] < g - 1) { P[i * 3 + 1] = g - 1; if (V[i * 3 + 1] < 0) V[i * 3 + 1] = 0; }
        this.alarm[i] = this.nextAlarm[i];
      }
    }
  }
  const api = { KINDS, Swarm, random };
  if (typeof module !== "undefined" && module.exports) module.exports = api; else root.ElsewhereSwarm = api;
})(typeof window !== "undefined" ? window : globalThis);
