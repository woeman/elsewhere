// Watch me play: the Pale plays itself for the TV channel (see ../shared/watch.js).
// A skier's brain drives the game's own controller input; the game's rules do the rest.
import * as L from './world.js';

if (window.Watch) {
  const W = window.Watch;
  const start = () => { run(W, W.g); };
  if (window.__watchReady) start(); else addEventListener('pale:ready', start, { once: true });
}

function run(W, g) {
  const { THREE, S, ART, rider, riderModel, saucer, saucerModel, quarters, terrain, walker } = g;
  const B = W.B, V = (x = 0, y = 0, z = 0) => new THREE.Vector3(x, y, z), clamp = W.clamp, smooth = W.smooth;
  W.css('.hud,#feed,#warn,#flipmsg,.panel,.vignette,#paused{display:none!important}');
  const UP = V(0, 1, 0), hAt = L.height;
  g.slow = 1; let slowTo = 1, slowRate = 4;

  // ---- Where things are along a valley ----------------------------------------------------
  const vx = L.valleyX, frame = (p) => L.valleyFrame(p.x, p.z);
  const bend = (k, l, z) => (vx(k, l, z + 2) - vx(k, l, z - 2)) / 4;
  const at = (k, l, z, up = 0) => { const x = vx(k, l, z); return V(x, hAt(x, z) + up, z); };
  const side = (f) => f.type === 'tunnel' ? f.side * 0.6 : f.side;

  // ---- The skier's brain ----------------------------------------------------------------------
  const brain = {
    on: false, style: {}, sx: 0, target: null, done: new Set(), phase: 0, wander: 0, trick: null, trickLog: [], last: '', idle: 0, stuck: 0, hop: 6, hopAt: null, loop: 0,
    set(style) { this.style = { speed: 27, amp: 11, wave: 104, tricks: 1, hops: 9, loops: true, falls: 0, center: 0, ...style }; this.done.clear(); this.trick = null; this.target = null; this.phase = W.rnd() * 6; this.hop = 4 + W.rnd() * 3; this.on = true; this.stuck = 0; this.fallAt = this.style.falls ? this.style.falls : 0; this.air = false; this.loop = 0; },
    // The next thing worth riding.
    pick(k, l, z, s) {
      let best = null;
      const j0 = Math.floor(z / L.P.SLOT) - 1;
      for (let j = j0; j < j0 + 4; j++) {
        const f = L.featureAt(k, j); if (f.type === 'none' || f.type === 'seracs' || f.type === 'frozen' || this.done.has(f.id)) continue;
        const z0 = f.type === 'kicker' ? f.zk : f.type === 'tunnel' ? f.a[2] : f.type === 'falls' ? f.rail.a[2] : f.zc, d = z0 - z;
        if (d < 6 || d > 150) continue;
        if (f.type !== 'crevasse' && Math.abs(side(f) - l) > d * 0.55 + 2) continue;            // can't make it: let it go
        if (this.style.skip && this.style.skip.includes(f.type)) continue;
        if (!best || d < best.d) best = { f, d, z: z0 };
      }
      return best;
    },
    // Where he'd like to be, this far down.
    line(k, z) {
      const T = this.target; let l = this.style.center + this.style.amp * Math.sin(this.phase + (z - this.z0) * 6.283 / this.style.wave) + 6 * Math.sin(z / 140 + this.phase);
      if (T) {
        const f = T.f, settle = f.type === 'crevasse' ? 26 : 44, u = smooth(1 - (T.z - z) / settle);
        let tl = side(f);
        if (f.type === 'crevasse') { tl = l; if (rider.speed < 13 && f.bridges.length) tl = f.bridges.reduce((a, b) => Math.abs(b.l - l) < Math.abs(a.l - l) ? b : a).l; else for (const b of f.bridges) if (Math.abs(tl - b.l) < b.half + 3) tl = b.l + (tl >= b.l ? 1 : -1) * (b.half + 4); }
        l += (tl - l) * u;
      }
      const fr = L.valleyFrame(vx(k, 0, z), z), m = fr.floor - 6; l = clamp(l, -m, m);
      // Round the ice.
      for (const f of L.featuresNear(k, z)) {
        const push = (pl, z1, z2, r) => { const far = z < z1 ? z1 - z : z > z2 ? z - z2 : 0; if (far > 22) return; const need = r * (1 - far / 26), d = l - pl; if (Math.abs(d) < need) l = pl + (d >= 0 ? 1 : -1) * need; };
        if (f.type === 'seracs') push(f.side, f.shards.reduce((m, s) => Math.min(m, s.z), 1e9), f.shards.reduce((m, s) => Math.max(m, s.z), -1e9), 14);
        else if (f.type === 'frozen') push(L.valleyFrame(f.block.x, f.block.z).l, f.block.z, f.block.z, f.block.r + 4);
        else if (f.type === 'tunnel' && (!T || T.f !== f) && !rider.inTube) push(side(f), f.a[2], f.b[2], f.R + 4);
      }
      return l;
    },
    step(dt) {
      if (!this.on || S.mode !== 'ride' || g.slow <= 0) return;
      const sgn = g.flipSign(), p = rider.pos, v = rider.vel, s = Math.hypot(v.x, v.z), { k, l } = frame(p); this.z0 = this.z0 === undefined || Math.abs(this.z0 - p.z) > 400 ? p.z : this.z0;
      let lx = 0, ly = 0, tuck = 0, brake = 0, grab = 0;
      if (rider.mode === 'air') { [lx, ly, grab] = this.fly(dt); this.air = true; }
      else {
        if (this.air) { this.air = false; this.trick = null; this.landT = 0; }
        this.landT = (this.landT || 0) + dt;
        if (rider.mode === 'ground') {
          const inTube = rider.c.kind === 'tunnel';
          if (this.target && p.z > this.target.z + 2) { this.done.add(this.target.f.id); if (this.target.f.type !== 'tunnel') this.target = null; else if (!inTube && p.z > this.target.f.b[2]) this.target = null; }
          if (!this.target || this.target.z - p.z > 40) this.target = this.pick(k, l, p.z, s) || (this.target && p.z < this.target.z ? null : this.target);
          const T = this.target;
          if (inTube) {
            // Up the wall, over the roof and down again.
            const f = rider.c.tunnel; if (!this.loop) this.loop = (side(f) > l ? 1 : -1) * (W.rnd() < .5 ? 1 : -1);
            const left = f.b[2] - p.z, round = new THREE.Vector3().crossVectors(rider.fwd, rider.n).normalize().dot(v); if (Math.abs(rider.tubeAngle) > 5.0 || left < s * .5) this.loopDone = true;
            lx = !this.style.loops ? Math.sin(S.t * 2.2) * .8 : this.loopDone ? clamp(-round / 7, -1, 1) : this.loop * smooth((p.z - f.a[2]) / 4); tuck = .4;
            this.sx = lx; W.stick(lx * sgn, 0); W.press(B.RT, 0); W.press(B.LT, 0); return;
          }
          this.loop = 0; this.loopDone = false;
          const ahead = clamp(s * .62, 9, 22), zt = p.z + ahead, lt = this.line(k, zt), tx = vx(k, lt, zt);
          const want = Math.atan2(tx - p.x, ahead), head = s > 2 ? Math.atan2(v.x, v.z) : Math.atan2(rider.fwd.x, rider.fwd.z), nose = Math.atan2(rider.fwd.x, rider.fwd.z);
          const err = W.wrap(want - head), over = W.wrap(nose - head);
          this.sx = W.ease(this.sx, clamp(-(err * 2.7 - over * .9), -1, 1), 11, dt); lx = Math.abs(this.sx) < .04 ? 0 : this.sx; if (lx) lx = Math.sign(lx) * (.15 + .85 * Math.abs(lx));
          const goal = S.av ? clamp(S.av.speed + (this.gap(dt) - (p.z - S.av.front)) * .6, 18, 46) : T && T.f.type === 'crevasse' ? Math.max(24, this.style.speed) : this.style.speed;
          tuck = s < goal ? clamp((goal - s) / 5, .2, 1) * (1 - Math.abs(lx) * .6) : 0; brake = s > goal + 4 ? clamp((s - goal - 4) / 8, 0, .8) : 0;
          // Pops: off a lip, over a gap, onto the ice, or just because.
          let pop = false;
          if (T) { const d = T.z - p.z, f = T.f;
            if (f.type === 'kicker' && Math.abs(l - f.side) < f.halfWidth + 1) { const lip = f.zk + f.len - p.z; if (lip < s * .055 && lip > -1) { pop = this.style.tricks > 0; } }
            if (f.type === 'falls' && Math.abs(l - f.side) < 1.7 && d < s * .23 + .6 && d > 0) pop = true; }
          if (T && T.f.type === 'crevasse') { const f = T.f, zl = p.z - (f.zc + f.skew * (l - f.side)); if (zl > -f.width / 2 - s * .05 - .3 && zl < 0) pop = true; }
          const kf = L.featuresNear(k, p.z).find((f) => f.type === 'kicker' && p.z > f.zk && p.z < f.zk + f.len && Math.abs(l - f.side) < f.halfWidth + 1);
          if (kf && kf.zk + kf.len - p.z < s * .05 && this.style.tricks > 0) pop = true;
          if ((this.hop -= dt) < 0 && !kf && (!T || T.z - p.z > 65) && s > 15 && this.landT > 1.5 && Math.abs(lx) < .5 && this.clear(k, l, p.z, s)) { pop = true; this.hop = this.style.hops * (.7 + W.rnd() * .7); }
          if (pop && S.t - (this.popT || 0) > .4) { W.tap(B.A, .06); this.popT = S.t; }
          this.stuck = s < 2.6 ? this.stuck + dt * (rider.c.kind === 'ice' ? 2.2 : 1) : 0; if (this.stuck > 3.5) { this.stuck = 0; tuck = 1; g.reset(); }
        } else if (rider.mode === 'rail') { if (rider.railT > .93 && S.t - (this.popT || 0) > .4) { W.tap(B.A, .06); this.popT = S.t; } }
      }
      W.stick(lx * sgn, ly); W.press(B.RT, tuck); W.press(B.LT, brake); W.press(B.RB, grab);
    },
    gap(dt) { return Math.max(50, 175 - 3.4 * (S.av.t || 0)); },             // builds a lead early, then has to spend it
    clear(k, l, z, s) { const d = s * 1.7 + 8; for (const f of [...L.featuresNear(k, z), L.featureAt(k, Math.floor(z / L.P.SLOT) + 2)]) { if (f.type === 'none') continue; const z0 = f.type === 'tunnel' ? f.a[2] - 4 : f.type === 'crevasse' ? f.zc - 8 : f.z0, z1 = f.type === 'tunnel' ? f.b[2] : f.type === 'crevasse' ? f.zc + 6 : f.z0 + 80; if (z0 < z + d && z1 > z) return false; } return true; },
    // Read the flight: how long until the snow comes up.
    timeLeft() { let x = rider.pos.x, y = rider.pos.y, z = rider.pos.z, vy = rider.vel.y; const h = .05; for (let t = 0; t < 7; t += h) { vy -= 12 * h; x += rider.vel.x * h; z += rider.vel.z * h; y += vy * h; if (y < hAt(x, z)) return t; } return 7; },
    fly(dt) {
      const T = this.trick;
      if (!T) {
        const left = this.timeLeft(), board = rider.gearKey === 'board', sr = board ? 9.6 : 8.6, fr = board ? 6.4 : 7; this.trick = { spin: 0, flip: 0, grab: 0, t: 0, left, name: 'air' };
        const slowSpin = rider.dropping ? .6 : 1;
        if (left > .6 && this.style.tricks > 0 && !rider.inTube) {
          const opts = []; const add = (h, f, gr, w) => { const need = Math.max(h * Math.PI / (sr * .82), Math.abs(f) * 6.283 / (fr * .86)) + .34; if (need < left) opts.push({ h, f, gr, need, w: w * (this.trickLog.includes(h + '/' + f + '/' + gr) ? .12 : 1) * (.35 + need / left) }); };
          add(0, 0, 1, .5); add(1, 0, 0, .7); add(1, 0, 1, .7); add(2, 0, 0, 1.2); add(2, 0, 1, 1.4); add(3, 0, 1, 1.3); add(4, 0, 1, 1.4); add(6, 0, 1, 1.3);
          add(0, 1, 0, 1.2); add(0, -1, 0, .9); add(0, 1, 1, 1.5); add(2, 1, 0, 1.3); add(2, 1, 1, 1.2); add(0, 2, 1, 1.4); add(4, 1, 1, 1.2); add(2, 2, 0, 1);
          let sum = opts.reduce((n, o) => n + o.w, 0) * W.rnd(); const o = opts.find((q) => (sum -= q.w) <= 0) || opts[0];
          if (o) { const dir = W.rnd() < .5 ? -1 : 1; Object.assign(this.trick, { spin: o.h * Math.PI * dir, flip: o.f * 6.283, grab: o.gr, need: o.need }); this.trickLog.push(o.h + '/' + o.f + '/' + o.gr); if (this.trickLog.length > 5) this.trickLog.shift(); this.lastTrick = { h: o.h, f: o.f, gr: o.gr, left };
            // Now and then he asks for a little too much.
            if (this.fallAt && S.t - (this.fallFrom || 0) > this.fallAt && left > 1.1 && o.f === 0) { this.trick.spin += dir * 1.5; this.trick.bad = true; this.fallFrom = S.t; } }
        }
        return [0, 0, 0];
      }
      T.t += dt; if (T.t < .09 || !(T.spin || T.flip || T.grab)) return [0, 0, 0];
      const ramp = smooth((T.t - .06) / .16), ys = T.spin - rider.airYaw, ps = T.flip - rider.airPitch; let a = 0, b = 0;
      if (Math.abs(ys) > (T.bad ? .02 : .1)) a = Math.sign(ys) * Math.max(.17, Math.min(1, Math.abs(ys) * 1.5)) * ramp;
      if (Math.abs(ps) > .1) b = Math.sign(ps) * Math.max(.17, Math.min(1, Math.abs(ps) * 1.6)) * ramp;
      const gr = T.grab && T.t > .22 && T.t < T.left - .3 ? 1 : 0;
      return [a * 1, b, gr];
    },
  };
  // Falls: he tumbles, slides, and gets up where he stopped (the game would jump him back uphill).
  const goHome = rider.respawn.bind(rider);
  rider.respawn = function () {
    const p = this.pos, { l, floor, k } = frame(p), inHole = p.y < L.baseHeight(p.x, p.z) - 2 || L.crevasseUnder(p.x, p.z, 2);
    if (inHole || Math.abs(l) > floor + 40) { if (!this.lost) { this.lost = true; W.cut(() => { this.lost = false; const f = L.crevasseUnder(p.x, p.z, 4); place(k, f ? clamp(l, -20, 20) : 0, (f ? f.zc : p.z) + 22, 15); cut(); director.next(); }); } this.crashT = 1.2; this.vel.set(0, 0, 0); return; }
    p.y = hAt(p.x, p.z) + .05; this.fwd.set(bend(k, l, p.z), 0, 1).normalize(); const n = L.normalAt(p.x, p.z); this.n.set(...n); this.fwd.addScaledVector(this.n, -this.fwd.dot(this.n)).normalize();
    this.vel.copy(this.fwd).multiplyScalar(2.5); this.mode = 'ground'; this.airYaw = this.airPitch = 0; this.up.set(0, 1, 0); this.crashT = 0; this.switchStance = false; this.events.push({ type: 'respawn' });
  };
  g.reset = () => W.cut(() => { const { k } = frame(rider.pos); place(k, 0, rider.pos.z + 12, 12); cut(); });

  // ---- Putting him somewhere (only ever in the dark) --------------------------------------------------
  function place(k, l, z, v = 14, gear) {
    if (gear) g.gear(gear);
    const x = vx(k, l, z); rider.pos.set(x, hAt(x, z) + .05, z); rider.fwd.set(bend(k, l, z), 0, 1).normalize(); const n = L.normalAt(x, z); rider.n.set(...n); rider.fwd.addScaledVector(rider.n, -rider.fwd.dot(rider.n)).normalize();
    rider.vel.copy(rider.fwd).multiplyScalar(v); rider.mode = 'ground'; rider.up.copy(rider.n); rider.airYaw = rider.airPitch = 0; rider.inTube = false; rider.tubePrev = null; rider.tubeAngle = 0; rider.lost = false; rider.lean = 0; rider.dropping = false; rider.events.length = 0; rider.safe.pos.copy(rider.pos); rider.safe.fwd.copy(rider.fwd); rider.safe.t = 0;
    riderModel.visible = true; riderModel.scale.setScalar(1); saucerModel.userData.pilot.visible = false; S.lastZ = z; S.av = null; S.avClock = 0; S.avNext = 1e9; S.combo = 1; walker.on = false; walker.t = 0; walker.next = 1e9;
    saucer.pos.set(x, rider.pos.y + 40, z - 30); saucer.vel.set(0, 0, 0); g.setMode('ride'); brain.z0 = z; settle(rider.pos);
  }
  function settle(p) { terrain.rush = true; terrain.update(p); g.atmos.base = undefined; }
  const upright = () => { S.flipAngle = 0; S.flipTarget = 0; };

  // ---- Cameras ---------------------------------------------------------------------------------------------
  const C = { was: V(), p: V(), l: V(), up: V(0, 1, 0), fov: 60, fresh: true, roll: 0, dir: V(0, 0, 1) };
  const cut = () => { C.fresh = true; };
  // Never inside a block of ice, or a cave he isn't in.
  function shove(p) {
    const { k } = frame(p); for (let n1 = 0; n1 < 3; n1++) for (const q of L.pillarsNear(p.x, p.z)) { const dx = p.x - q.x, dz = p.z - q.z, e = Math.hypot(dx, dz) || 1, n = q.r * 1.25 + 1.6; if (e < n && p.y < q.y + q.h + 1.5) { if (n1 === 2) p.y = q.y + q.h + 1.6; p.x = q.x + dx / e * n; p.z = q.z + dz / e * n; } }
    for (const q of L.featuresNear(k, p.z)) if (q.type === 'tunnel' && p.z > q.a[2] - 1 && p.z < q.b[2] + 1) { const T = L.tunnelLocal(q, [p.x, p.y, p.z]), n = q.R + 2; if (T.d < n) { if (T.ry > -1 || p.y > T.cy) p.y = T.cy + Math.sqrt(Math.max(0, n * n - T.rx * T.rx - T.rz * T.rz * .3)); else { const e = T.d || 1; p.x = T.cx + T.rx / e * n; p.z = T.cz + T.rz / e * n; } } }
  }
  function aim(cam, dt, want, look, o = {}) {
    // Keep the lens out of the snow and the view of him clear.
    if (!o.tube) {
      shove(want);
      const low = o.low === undefined ? .55 : o.low; want.y = Math.max(want.y, hAt(want.x, want.z) + low);
      for (let i = 1; i < 7; i++) { const u = i / 7, x = want.x + (look.x - want.x) * u, z = want.z + (look.z - want.z) * u, need = hAt(x, z) + .45 * (1 - u) + .1; const y = want.y + (look.y - want.y) * u; if (y < need) want.y += (need - y) / (1 - u); }
    }
    { const q = rider.pos.clone().addScaledVector(rider.mode === 'ground' ? rider.n : UP, 1), e = want.clone().sub(q), n = e.length(); if (n < 2.9 && !o.tube) want.copy(q).addScaledVector(e.multiplyScalar(1 / (n || 1)), 2.9); }
    // The lens rides along with him; only its own moves are eased.
    const sub = S.mode === 'ufo' || S.mode === 'intro' ? saucer.pos : rider.pos; if (!C.fresh && !o.still) { const m = sub.clone().sub(C.was); if (m.lengthSq() < 900) { C.p.add(m); C.l.add(m); } } C.was.copy(sub);
    const a = C.fresh ? 1 : 1 - Math.exp(-(o.rate || 6) * dt), b = C.fresh ? 1 : 1 - Math.exp(-(o.lookRate || 9) * dt);
    C.p.lerp(want, a); C.l.lerp(look, b); C.fov = C.fresh ? (o.fov || 55) : C.fov + ((o.fov || 55) - C.fov) * (1 - Math.exp(-3 * dt)); C.up.lerp(o.up || UP, C.fresh ? 1 : 1 - Math.exp(-5 * dt)).normalize(); C.fresh = false;
    if (!o.tube) { shove(C.p); C.p.y = Math.max(C.p.y, hAt(C.p.x, C.p.z) + .4); }
    cam.position.copy(C.p); const f = C.l.clone().sub(C.p).normalize(), u = C.up.clone(); if (S.flipAngle > 1e-4) u.applyAxisAngle(f, S.flipAngle); cam.up.copy(u); cam.lookAt(C.l);
    const portrait = cam.aspect < 1, fov = portrait ? Math.min(96, C.fov * 1.45) : C.fov; if (Math.abs(cam.fov - fov) > .01) { cam.fov = fov; cam.updateProjectionMatrix(); }
  }
  const body = (up = 1) => rider.pos.clone().addScaledVector(rider.mode === 'ground' ? rider.n : UP, up);
  // His way of going, smoothed so his turns swing across the picture instead of swinging the picture.
  function way(dt, rate = 1.4) { const v = rider.vel.clone().setY(0); if (v.lengthSq() < 4) v.copy(rider.fwd).setY(0); v.normalize(); if (C.fresh) { const { k, l } = frame(rider.pos); C.dir.set(bend(k, l, rider.pos.z), 0, 1).normalize().lerp(v, .3).normalize(); } else C.dir.lerp(v, 1 - Math.exp(-rate * dt)).normalize(); return C.dir.clone(); }
  const rightOf = (d) => V(-d.z, 0, d.x);
  const shots = {
    chase: (o = {}) => (cam, dt) => { const d = way(dt, 2.2), r = rightOf(d), s = rider.speed; aim(cam, dt, body(1.5 + s * .02).addScaledVector(d, -(o.back || 4.4) - s * .05).addScaledVector(r, o.off || 0), body(1.05).addScaledVector(d, 5), { fov: 58 + s * .35, rate: 8 }); },
    low: (o = {}) => (cam, dt) => { const d = way(dt, 1.6), r = rightOf(d); aim(cam, dt, body(.35).addScaledVector(d, -3.6).addScaledVector(r, (o.side || 1) * 1.6), body(1.0).addScaledVector(d, 2.2), { fov: 66, rate: 9, low: .3 }); },
    lead: (o = {}) => (cam, dt, t) => { const d = way(dt, 1.1), r = rightOf(d); aim(cam, dt, body(o.up || .6).addScaledVector(d, o.dist || 5.6).addScaledVector(r, (o.off || 2) * Math.cos(t * .25)), body(o.look || 1.75), { fov: o.fov || 50, rate: 7, low: .45 }); },
    side: (o = {}) => (cam, dt, t) => { const d = way(dt, 1.1), r = rightOf(d), q = o.side || 1; aim(cam, dt, body(o.up || 1.3).addScaledVector(r, q * (o.dist || 6.5)).addScaledVector(d, (o.lead || 2.5) - t * .25), body(1).addScaledVector(d, .8), { fov: o.fov || 42, rate: 6 }); },
    crane: (o = {}) => (cam, dt, t) => { const d = way(dt, .9), r = rightOf(d); const u = smooth(t / 8); aim(cam, dt, body((o.up || 7) + 5 * u).addScaledVector(d, -(o.back || 9) - 5 * u).addScaledVector(r, (o.off || 3)), body(0).addScaledVector(d, 17), { fov: o.fov || 54, rate: 3.4 }); },
    orbit: (o = {}) => (cam, dt, t) => { const d = way(dt, 1), a = (o.from || 0) + t * (o.spin || .22), R = o.dist || 10, r = rightOf(d); aim(cam, dt, body(o.up || 2.6).addScaledVector(d, Math.cos(a) * R).addScaledVector(r, Math.sin(a) * R), body(1), { fov: o.fov || 48, rate: 6 }); },
    wide: (o = {}) => (cam, dt, t) => { const d = way(dt, .5), r = rightOf(d), q = o.side || 1; aim(cam, dt, body((o.up || 9) + t * .5).addScaledVector(r, q * (o.out || 13)).addScaledVector(d, o.lead === undefined ? -16 : o.lead), body(0).addScaledVector(d, o.aim === undefined ? 20 : o.aim), { fov: o.fov || 46, rate: 2.4, lookRate: 3 }); },
    // A tripod in the snow down the line: he comes, he goes by.
    stand: (o = {}) => { let P = null, z0 = 0; return (cam, dt) => { if (!P) { const { k, l } = frame(rider.pos), far = o.far || clamp(rider.speed * 2.3, 34, 75), z = rider.pos.z + far, tl = brain.line(k, z) + (o.side || 1) * (o.off || 5); P = at(k, tl, z, o.up || .9); z0 = z; C.fresh = true; } const d = rider.pos.distanceTo(P); aim(cam, dt, P.clone(), body(1 + Math.min(2.2, d * .05)), { fov: clamp(58 - d * .42, 24, 62), rate: 40, lookRate: 14, still: true }); return rider.pos.z > z0 + 34; }; },
    tube: (o = {}) => (cam, dt) => { const f = director.tf, ax = V(...f.dir), a = V(...f.a), s0 = rider.pos.clone().sub(a).dot(ax), back = o.front ? 5.4 : -4.4, s = s0 + back, on = a.clone().addScaledVector(ax, s), rad = rider.pos.clone().sub(a.clone().addScaledVector(ax, s0)); if (rad.length() > f.R - .2) rad.setLength(f.R - .2); aim(cam, dt, on.addScaledVector(rad, .38), rider.pos.clone().addScaledVector(rider.n, 1.1).addScaledVector(ax, o.front ? 0 : 2), { tube: true, fov: 68, rate: 10, up: UP.clone().lerp(rider.n, o.level ? .12 : .5).normalize() }); },
    nose: () => (cam, dt) => { const d = way(dt, 5); aim(cam, dt, body(.55).addScaledVector(d, 2.1).addScaledVector(rightOf(d), .5), body(1.25), { fov: 72, rate: 22, lookRate: 18, low: .25 }); },
  };
  // The director: changes angle with purpose, stays long enough to enjoy it.
  const director = {
    set(list, o = {}) { this.list = list; this.i = -1; this.o = o; this.t = 0; this.hold = 0; this.cur = null; this.tubeOn = false; this.airShot = 0; this.next(); },
    next() { this.i = (this.i + 1) % this.list.length; const x = this.list[this.i]; this.cur = x[0](); this.hold = x[1]; this.t = 0; cut(); slowTo = 1; },
    shot(cam, dt, real) {
      this.t += dt;
      // Stay in the cave with him till he's properly out of it, even if he leaves the wall early.
      const pa = [rider.pos.x, rider.pos.y + .5, rider.pos.z], hole = L.tunnelsNear(rider.pos.x, rider.pos.z).find((f) => { const q = L.tunnelLocal(f, pa); return q.s > .5 && q.s < f.len && q.d < f.R + .2; });
      let inTube = !!hole; if (inTube) this.tf = hole; else if (this.tubeOn && this.tf) { const q = L.tunnelLocal(this.tf, [rider.pos.x, rider.pos.y, rider.pos.z]); inTube = q.s > -3 && q.s < this.tf.len + (this.tubeN % 3 === 2 ? 0 : 7) && q.d < (q.s > this.tf.len ? this.tf.R + 6 : this.tf.R + .3); }
      if (inTube) { if (!this.tubeOn) { this.tubeOn = true; this.tubeN = (this.tubeN || 0) + 1; this.tube = shots.tube({ front: this.tubeN % 3 === 2, level: this.tubeN % 3 === 0 }); cut(); slowTo = this.o.tubeSlow || .55; } this.tube(cam, dt, this.t); return; }
      if (this.tubeOn) { this.tubeOn = false; slowTo = 1; this.next(); }
      if (g.jumped) { g.jumped = false; cut(); }
      // A big one coming: drop the clock at the top of it.
      const T = brain.trick; if (rider.mode === 'air' && T && T.left > 1.05 && (T.spin || T.flip) && this.o.slowmo !== 0) { const u = T.t / T.left; slowTo = u > .12 && u < .72 ? (this.o.slowmo || .5) : 1; } else slowTo = 1;
      const over = this.cur(cam, dt, this.t); if (over === true || (this.t > this.hold && rider.mode !== 'air' && rider.mode !== 'crash')) this.next();
    },
  };

  // ---- How he holds himself ---------------------------------------------------------------------------------
  let roll = 0, dip = 0; riderModel.traverse((o) => { if (o.isMesh) { o.castShadow = true; } }); saucerModel.traverse((o) => { if (o.isMesh && !o.material.transparent) o.castShadow = true; }); riderModel.userData.shadow.material.visible = false;
  Object.assign(g, {
    pose(m, r, inp, dt) {
      const want = r.mode === 'ground' ? r.lean * Math.min(1, r.speed / 16) * .62 : 0; roll += (want - roll) * Math.min(1, dt * 7); if (r.surfaceKind === 'tunnel') roll *= .9;
      m.rotateZ(roll);
    },
  });

  const loop = () => { if (g.slow !== slowTo) g.slow += clamp(slowTo - g.slow, -slowRate * W.dt, slowRate * W.dt); };
  const ride = (o) => ({
    title: o.title, say: o.say, secs: o.secs,
    enter() { slowTo = g.slow = 1; ART.mood(...(o.mood || ['dawn'])); if (!o.keepFlip) upright(); brain.set(o.style || {}); place(o.at[0], o.at[2] || 0, o.at[1], o.v || 16, o.gear || 'ski'); director.set(o.shots, o.dir || {}); if (o.enter) o.enter(); },
    step(dt, t) { loop(); brain.step(dt * g.slow); return o.step ? o.step(dt, t) : false; },
    shot(cam, dt, t) { director.shot(cam, dt, t); }, leave() { slowTo = g.slow = 1; if (o.leave) o.leave(); },
  });
  // ---- The saucer's brain: a lazy pilot who likes ridges ----------------------------------------------------------
  const pilot = {
    on: false, tx: 0, set(o) { this.o = { k: 0, weave: 0.5, len: 900, th: .8, boost: 0, alt: 46, phase: 0, ...o }; this.on = true; this.tx = 0; this.z0 = saucer.pos.z; },
    put(k, l, z, alt = 46) { const x = vx(k, l, z); saucer.pos.set(x, hAt(x, z) + alt, z); saucer.hoverAlt = alt; saucer.yaw = Math.atan2(bend(k, l, z), 1); saucer.vel.set(0, 0, 34); saucer.bank = 0; riderModel.visible = false; saucerModel.userData.pilot.visible = true; riderModel.scale.setScalar(1); walker.on = false; walker.next = 1e9; walker.t = 0; S.av = null; brain.on = false; g.setMode('ufo'); this.z0 = z; settle(saucer.pos); },
    step(dt, t) {
      if (!this.on || S.mode !== 'ufo') return; const o = this.o, p = saucer.pos, a = 85, z = p.z + a;
      const l = 700 * o.weave * Math.sin((z - this.z0) / o.len * 6.283 + o.phase) + (o.l || 0), x = vx(o.k, l, z), err = W.wrap(Math.atan2(x - p.x, a) - saucer.yaw);
      this.tx = W.ease(this.tx, clamp(-err * 1.5, -1, 1), 2.2, dt); const alt = o.alt + 12 * Math.sin(t * .21), up = clamp((alt - saucer.hoverAlt) / 9, -1, 1);
      W.stick((Math.abs(this.tx) < .02 ? 0 : Math.sign(this.tx) * (.15 + .85 * Math.abs(this.tx))) * g.flipSign(), -o.th); W.press(B.RB, up > .1 ? up : 0); W.press(B.LB, up < -.1 ? -up : 0); W.press(B.RT, o.boost && Math.sin(t * .33) > .2 ? 1 : 0);
    },
  };
  const sway = (dt, rate = 1.2) => { const v = saucer.vel.clone().setY(0); if (v.lengthSq() < 9) v.copy(saucer.forward); v.normalize(); if (C.fresh) C.dir.copy(v); else C.dir.lerp(v, 1 - Math.exp(-rate * dt)).normalize(); return C.dir.clone(); };
  const sky = {
    chase: (o = {}) => (cam, dt, t) => { const d = sway(dt); aim(cam, dt, saucer.pos.clone().addScaledVector(d, -(o.back || 15)).addScaledVector(rightOf(d), 5 * Math.sin(t * .2)).add(V(0, o.up || 4.2, 0)), saucer.pos.clone().addScaledVector(d, 14), { fov: 60, rate: 5 }); },
    lead: (o = {}) => (cam, dt, t) => { const d = sway(dt); aim(cam, dt, saucer.pos.clone().addScaledVector(d, o.dist || 14).addScaledVector(rightOf(d), 6 * Math.cos(t * .16)).add(V(0, o.up || 1.5, 0)), saucer.pos.clone(), { fov: 52, rate: 5.5 }); },
    side: (o = {}) => (cam, dt, t) => { const d = sway(dt), q = o.side || 1; aim(cam, dt, saucer.pos.clone().addScaledVector(rightOf(d), q * (o.dist || 17)).addScaledVector(d, 5 - t * .7).add(V(0, o.up || 2, 0)), saucer.pos.clone().addScaledVector(d, 2), { fov: 46, rate: 5 }); },
    far: (o = {}) => (cam, dt, t) => { const d = sway(dt, .4), q = o.side || 1; aim(cam, dt, saucer.pos.clone().addScaledVector(d, -32).addScaledVector(rightOf(d), q * 20).add(V(0, (o.up || 11) + t * .7, 0)), saucer.pos.clone().addScaledVector(d, 26), { fov: 44, rate: 1.8, lookRate: 3 }); },
    under: () => (cam, dt) => { const d = sway(dt); aim(cam, dt, saucer.pos.clone().addScaledVector(d, 9).add(V(0, -7, 0)), saucer.pos.clone().addScaledVector(d, -1), { fov: 70, rate: 8 }); },
    stand: (o = {}) => { let P = null; return (cam, dt) => { if (!P) { const d = saucer.vel.clone().setY(0); const n = d.clone().normalize(); P = saucer.pos.clone().addScaledVector(d, 2.6).addScaledVector(rightOf(n), (o.side || 1) * 16); P.y = Math.max(hAt(P.x, P.z) + 2, saucer.pos.y - (o.below || 8)); C.fresh = true; } const D = saucer.pos.distanceTo(P); aim(cam, dt, P.clone(), saucer.pos.clone(), { fov: clamp(58 - D * .2, 26, 60), rate: 40, lookRate: 12, still: true }); return saucer.pos.clone().sub(P).dot(saucer.vel) > 0 && D > 90; }; },
  };
  const fly = (o) => ({
    title: o.title, say: o.say, secs: o.secs, join: o.join,
    enter() { slowTo = g.slow = 1; if (o.mood) ART.mood(...o.mood); if (o.join && S.mode !== 'ufo' && o.mood) ART.mood(o.mood[0], 0, o.mood[2]); if (!o.join || S.mode !== 'ufo') { upright(); pilot.put(o.at[0], o.at[2] || 0, o.at[1], (o.fly || {}).alt); } brain.on = false; pilot.set({ k: o.at ? o.at[0] : 0, ...(o.fly || {}) }); if (o.gear) g.gear(o.gear); director.set(o.shots, {}); this.dropped = false; if (o.enter) o.enter(); },
    step(dt, t) {
      loop(); if (o.drop && t > o.drop && S.mode === 'ufo') { W.stick(0, 0); W.tap(B.A, .08); return false; }
      if (S.mode === 'ride' && !this.dropped) { this.dropped = true; pilot.on = false; brain.set(o.style || {}); W.release(); director.set([[() => fallShot(), 30]], { slowmo: .6 }); }
      if (S.mode === 'ride') { if (rider.mode === 'ground') this.landed = (this.landed || 0) + dt; brain.step(dt * g.slow); if (this.landed > .5) return true; } else pilot.step(dt, t);
      return o.step ? o.step(dt, t) : false;
    },
    shot(cam, dt, t) { director.shot(cam, dt, t); }, leave() { slowTo = g.slow = 1; pilot.on = false; this.landed = 0; },
  });
  // Falling from the saucer: beside him, then under him as the snow comes up.
  const fallShot = () => (cam, dt, t) => { const d = way(dt, .8), r = rightOf(d), a = -.6 + t * .3; aim(cam, dt, rider.pos.clone().add(V(0, 1.4 + t * .5, 0)).addScaledVector(r, Math.cos(a) * 6.5).addScaledVector(d, Math.sin(a) * 6.5), rider.pos.clone().add(V(0, .8, 0)), { fov: 54, rate: 9, lookRate: 16 }); };

  // Weather that turns while you watch.
  const turnTo = (list) => { let i = 0; return (dt, t) => { if (i < list.length && t > list[i][0]) { ART.mood(list[i][1], list[i][2], list[i][3]); i++; } return false; }; };
  const later = (fn) => { let f = null; return { enter() { f = fn(); }, step: (dt, t) => f && f(dt, t) }; };
  const s = shots, slot = (n, j) => (n * 30 + j) * 80;

  // ---- The places --------------------------------------------------------------------------------------------------
  const mix = (a, b) => ({ ...a, ...b, enter() { a.enter && a.enter(); b.enter && b.enter(); }, step(dt, t) { const x = a.step && a.step(dt, t); return (b.step && b.step(dt, t)) || x; } });
  const quartersCh = {
    title: 'The quarters', say: 'a drop on the Pale', secs: 27,
    enter() { upright(); ART.mood('dawn', 0, { gd: .0055, bank: 16 }); brain.on = pilot.on = false; slowTo = g.slow = 1; walker.next = 1e9; saucer.pos.copy(g.pad.parked); saucer.yaw = 0; saucer.bank = saucer.pitch = 0; rider.pos.copy(g.pad.door); g.gear('ski'); riderModel.visible = true; riderModel.scale.setScalar(1); saucerModel.userData.pilot.visible = false; S.mode = 'title'; this.go = false; settle(g.Q); cut(); },
    step(dt, t) { if (t > 10 && !this.go) { this.go = true; g.begin(); cut(); } if (S.mode === 'ufo') { if (!pilot.on) { pilot.set({ k: 0, weave: .35, alt: 60, th: .75 }); pilot.z0 = saucer.pos.z; } pilot.step(dt, t); } return false; },
    shot(cam, dt, t) {
      const Q = g.Q, q = V(Q.x, Q.y, Q.z);
      if (t < 10) { const a = -.95 + t * .035, R = 78 - t * 2.4; aim(cam, dt, q.clone().add(V(Math.cos(a) * R, 7 + t * .7, Math.sin(a) * R)), q.clone().add(V(0, 4 - t * .1, 0)), { fov: 40, rate: 60, lookRate: 60, still: true }); riderModel.visible = false; return; }
      const m = S.modeT;
      if (S.mode === 'intro' && m < 4.2) aim(cam, dt, q.clone().add(V(9.5 - m * .3, 3.0, -8.5)), (m < 2.6 ? rider.pos.clone() : g.pad.parked.clone()).add(V(0, 1.2, 0)), { fov: 46, rate: 5, still: true });
      else if (S.mode === 'intro') { if (!this.up) { this.up = true; cut(); } aim(cam, dt, q.clone().add(V(-16, 9, -26)), saucer.pos.clone(), { fov: 52, rate: 30, lookRate: 5, still: true }); }
      else { if (this.up) { this.up = false; cut(); } sky.chase({ back: 17 })(cam, dt, m); }
    },
  };
  const rideAll = [[() => s.chase(), 7], [() => s.lead(), 7], [() => s.stand(), 9], [() => s.side(), 7], [() => s.crane(), 9], [() => s.low(), 6], [() => s.orbit(), 8], [() => s.wide(), 9], [() => s.side({ side: -1, up: .7 }), 7]];
  const P = {
    seaOfFog: () => fly({ title: 'A sea of fog', secs: 62, at: [2, slot(0, 3)], mood: ['dawn', 0, { gd: .0075, H: 40, bank: 18 }], gear: 'ski', fly: { weave: .42, len: 1500, alt: 64, th: .85, boost: 1 }, shots: [[() => sky.far(), 11], [() => sky.lead(), 9], [() => sky.stand(), 9], [() => sky.side(), 9], [() => sky.chase(), 10], [() => sky.far({ side: -1 }), 10], [() => sky.under(), 6]] }),
    dropIn: () => fly({ title: 'Dropping out', say: 'out he goes', secs: 40, at: [2, slot(1, 0)], mood: ['dawn'], gear: 'ski', drop: 9, fly: { weave: .02, alt: 62, th: .7 }, style: { amp: 12 }, shots: [[() => sky.side({ side: -1 }), 5], [() => sky.under(), 6]] }),
    firstDescent: () => ride({ title: 'First tracks', secs: 84, at: [2, slot(1, 3), 0], v: 14, mood: ['dawn'], style: { amp: 12, wave: 100 }, shots: [[() => s.lead(), 8], [() => s.crane(), 9], [() => s.chase(), 8], [() => s.stand(), 9], [() => s.side(), 8], [() => s.wide(), 9], [() => s.low(), 7], [() => s.orbit(), 8]], ...later(() => turnTo([[40, 'clear', 30]])) }),
    quiet: () => ride({ title: 'Long slow turns', secs: 72, at: [3, slot(1, 1), 0], v: 14, mood: ['gold'], style: { amp: 17, wave: 124, hops: 60, tricks: 0, skip: ['falls', 'kicker'] }, shots: [[() => s.wide({ up: 9, out: 7, lead: -15 }), 11], [() => s.lead({ dist: 7 }), 9], [() => s.side({ dist: 8 }), 9], [() => s.crane(), 11], [() => s.low(), 8], [() => s.stand({ off: 3 }), 9], [() => s.orbit({ dist: 8, up: 1.4 }), 10]] }),
    kickers: (o = {}) => ride({ title: 'The kicker line', secs: 74, gear: 'board', at: [1, slot(1, 9), 0], v: 20, mood: ['clear'], style: { amp: 4, wave: 150, speed: 28, hops: 8, falls: 30 }, shots: [[() => s.chase(), 7], [() => s.side(), 8], [() => s.stand({ off: 7, up: 1.6 }), 10], [() => s.low(), 7], [() => s.lead({ dist: 7, up: .5 }), 7], [() => s.orbit({ dist: 9 }), 8], [() => s.side({ side: -1, dist: 9, up: .4 }), 8]], ...o }),
    caves: (o = {}) => ride({ title: 'The ice caves', say: 'up the wall and over', secs: 44, at: [-14, slot(2, 9), 0], v: 18, mood: ['storm', 0, { gd: .0035 }], style: { amp: 5, wave: 140, speed: 26, skip: ['kicker', 'falls'] }, dir: { tubeSlow: .5 }, shots: [[() => s.chase(), 7], [() => s.stand(), 8], [() => s.low(), 6], [() => s.side(), 7]], ...o }),
    caves2: (o = {}) => ride({ title: 'Deeper ice', secs: 42, gear: 'board', at: [13, slot(3, 11), 0], v: 19, mood: ['rose'], style: { amp: 4, wave: 150, speed: 26, skip: ['falls'] }, dir: { tubeSlow: .5 }, shots: [[() => s.lead(), 7], [() => s.chase(), 7], [() => s.stand(), 8], [() => s.side(), 7]], ...o }),
    falls: (o = {}) => ride({ title: 'Frozen falls', secs: 50, at: [7, slot(2, 8), 0], v: 18, mood: ['rose'], style: { amp: 5, wave: 140, speed: 22, hops: 14 }, shots: [[() => s.side({ dist: 7 }), 8], [() => s.stand({ off: 6 }), 9], [() => s.lead(), 7], [() => s.chase(), 7], [() => s.side({ side: -1 }), 7]], ...o }),
    gaps: (o = {}) => ride({ title: 'Over the blue', secs: 48, gear: 'ski', at: [-12, slot(4, 6), 0], v: 20, mood: ['clear', 0, { sun: [-14, 20] }], style: { amp: 4, wave: 160, speed: 27, hops: 12, falls: 26 }, shots: [[() => s.stand({ off: 8, up: 1.4 }), 9], [() => s.chase(), 7], [() => s.side({ up: .6 }), 8], [() => s.crane(), 8], [() => s.low(), 6]], ...o }),
    avalanche: (o = {}) => ride({ title: 'The mountain lets go', secs: 42, at: [0, 6290, 0], v: 26, mood: ['clear', 0, { sun: [22, 19], gd: .0026, flakes: .5 }], style: { amp: 2, wave: 220, speed: 44, hops: 90, tricks: 0, skip: ['kicker', 'falls', 'tunnel'] }, shots: [[() => s.chase(), 4], [() => s.lead({ dist: 6, up: .5, fov: 64, off: 1, look: 3.4 }), 11], [() => s.side({ dist: 8, up: 1, lead: 6, fov: 66 }), 7], [() => s.lead({ dist: 9, up: 1.2, fov: 60, look: 5 }), 9], [() => s.stand({ far: 70, up: 1.6 }), 8], [() => s.lead({ dist: 5, up: .4, fov: 70, look: 3 }), 8], [() => s.side({ side: -1, dist: 9, lead: 7, up: 1.6, fov: 64 }), 7]],
      leave() { S.flipSecs = 7; }, ...later(() => { let sent = false, c = turnTo([]); S.flipSecs = 0; return (dt, t) => { if (!sent && t > 3 && rider.mode === 'ground') { sent = true; S.avNext = 0; S.avClock = 1; } c(dt, t); }; }), ...o }),
    walker: (o = {}) => ride({ title: 'Something in the fog', say: 'something walks with him', secs: 40, at: [5, slot(2, 3), 0], v: 15, mood: ['whiteout', 0, { gd: .0085, sun: [40, 20] }], style: { amp: 9, wave: 120, hops: 60, tricks: 0, speed: 20, skip: ['tunnel'] }, dir: { slowmo: 0 },
      shots: [[() => s.chase(), 7], [() => giant({}), 13], [() => giant({ close: 1 }), 11], [() => giant({ up: 3.2 }), 9], [() => s.lead({ dist: 8, up: 1.4, fov: 62 }), 9]], ...later(() => { const c = turnTo([[14, 'rose', 22, { gd: .0034 }]]); let on = false; return (dt, t) => { if (!on && t > 3) { on = true; walker.on = true; walker.t = 0; walker.side = 1; walker.off = 66; walker.z = rider.pos.z + 40; } c(dt, t); }; }), ...o }),
    turn: (o = {}) => ride({ title: 'The Turn', say: 'the world rolls over', secs: 86, at: [4, 2400 * 3 - 120 - 210, 0], v: 18, mood: ['gold'], style: { amp: 12, wave: 110, hops: 10 }, dir: { slowmo: .5 }, shots: [[() => s.wide({ up: 8, out: 10, lead: -16, aim: 22 }), 9], [() => s.crane(), 16], [() => s.chase(), 9], [() => s.wide({ up: 12, out: 10, lead: -18 }), 10], [() => s.lead(), 8], [() => s.stand(), 9], [() => s.side(), 8], [() => s.crane(), 9]], ...later(() => turnTo([[8, 'rose', 16]])), leave: upright, ...o }),
    aurora: (o = {}) => ride({ title: 'Under the lights', secs: 96, gear: 'board', at: [8, slot(4, 9), 0], v: 15, mood: ['aurora'], style: { amp: 12, wave: 112, hops: 12, speed: 22 }, dir: { tubeSlow: .5 }, shots: [[() => s.wide({ up: 6, out: 5, lead: -13, aim: 14, fov: 58 }), 11], [() => s.lead({ up: .5, fov: 62 }), 9], [() => s.side({ up: .4, fov: 54 }), 9], [() => s.chase(), 8], [() => s.stand({ up: .6 }), 9], [() => s.low(), 8], [() => s.crane(), 9], [() => s.orbit({ up: .8, dist: 7, fov: 60 }), 10]], ...o }),
    pickup: () => ({ ...ride({ title: 'Home', secs: 26, gear: 'board', at: [8, slot(4, 20), 0], v: 14, mood: ['aurora'], style: { amp: 9, hops: 60, tricks: 0, speed: 16, skip: ['tunnel', 'falls', 'kicker'] }, shots: [[() => s.lead({ up: .6, fov: 58 }), 60]] }),
      step(dt, t) { loop(); if (S.mode === 'ride') { brain.step(dt); if (t > 6 && rider.mode === 'ground') { W.release(); W.tap(B.B, .1); } } else if (S.mode === 'ufo') { this.gone = (this.gone || 0) + dt; return this.gone > .4; } return false; },
      shot(cam, dt, t) { if (S.mode === 'ride') { director.shot(cam, dt, t); this.c = false; return; } if (!this.c) { this.c = true; cut(); this.d = C.dir.clone(); this.a = 0; } this.a += dt; const d = this.d, r = rightOf(d), a = .5 + this.a * .12; aim(cam, dt, rider.pos.clone().add(V(0, 1.1, 0)).addScaledVector(d, Math.cos(a) * 15).addScaledVector(r, Math.sin(a) * 15), rider.pos.clone().add(V(0, 4.6, 0)), { fov: 56, rate: 5 }); }, leave() { this.gone = 0; } }),
    away: () => fly({ title: 'Away', join: true, secs: 48, at: [8, slot(4, 22)], mood: ['aurora', 10, { gd: .005, H: 36, bank: 16 }], fly: { k: 8, weave: .5, len: 1700, alt: 90, th: .8, boost: 1 }, shots: [[() => sky.chase({ back: 13, up: 2 }), 9], [() => sky.lead({ up: -2 }), 10], [() => sky.far({ up: 10 }), 14], [() => sky.side({ side: -1, up: -3 }), 10], [() => sky.far({ side: -1, up: 6 }), 14]] }),
  };
  // Looking past him at the thing in the fog.
  const giant = (o = {}) => (cam, dt, t) => { const d = way(dt, .8), r = rightOf(d), m = V(vx(5, 66, walker.z), 0, walker.z); m.y = hAt(m.x, m.z) + 36; const to = m.clone().sub(rider.pos).setY(0).normalize(); aim(cam, dt, body(o.up || 1.6).addScaledVector(to, -(o.close ? 6 : 9)).addScaledVector(d, -2 + t * .2), body(1).lerp(m, o.close ? .34 : .26), { fov: o.close ? 72 : 64, rate: 3, lookRate: 4 }); };
  const drift = (o) => fly({ secs: 52, fly: { weave: .45, len: 1500, alt: 60, th: .62, ...(o.fly || {}) }, shots: W.shuffle([[() => sky.far(), 13], [() => sky.lead(), 11], [() => sky.side(), 11], [() => sky.stand(), 12], [() => sky.chase(), 11], [() => sky.far({ side: -1 }), 13]]), ...o });
  const quick = [[() => s.chase({ back: 3.6 }), 5], [() => s.low(), 5], [() => s.side({ dist: 5.5, up: .5 }), 5], [() => s.stand({ off: 4 }), 7], [() => s.lead({ dist: 4.6, up: .5 }), 5], [() => s.low({ side: -1 }), 5], [() => s.side({ side: -1, dist: 6 }), 5]];

  W.plays('pale-ski', { styles: {
    long: { title: 'The whole mountain', chapters: () => [quartersCh, P.seaOfFog(), P.dropIn(), P.firstDescent(), P.quiet(), P.kickers(), P.caves(), P.caves2(), P.falls(), P.gaps(), P.avalanche(), P.walker(), P.turn(), P.aurora(), P.pickup(), P.away()] },
    freeride: { title: 'Fast and loose', chapters: () => [
      P.kickers({ secs: 48, shots: quick, at: [14, slot(2, 2.2), 0], mood: ['gold'], say: 'fast and loose', gear: 'ski', style: { amp: 2.5, wave: 170, speed: 38, hops: 5 } }),
      P.gaps({ secs: 44, shots: quick, gear: 'board', at: [-4, slot(2, 0), 0], mood: ['clear'], style: { amp: 2.5, wave: 170, speed: 38, hops: 5, falls: 20 } }),
      P.caves({ secs: 40, say: '', shots: quick, at: [6, slot(4, 13), 0], mood: ['rose'], style: { amp: 3, speed: 34, hops: 6 } }),
      P.avalanche({ secs: 44 }) ] },
    drift: { title: 'A slow drift', chapters: () => [
      drift({ title: 'Fog, first light', at: [-3, slot(1, 4)], mood: ['dawn', 0, { gd: .0085, H: 46, bank: 20 }], ...{} }),
      drift({ title: 'It clears', at: [6, slot(3, 2)], mood: ['whiteout'], fly: { alt: 40 }, step: null, secs: 60, enter() { ART.mood('clear', 26, { gd: .0035, H: 34 }); } }),
      drift({ title: 'Gold', at: [-8, slot(5, 5)], mood: ['gold', 0, { gd: .006, H: 38, bank: 16 }], fly: { alt: 80 } }),
      drift({ title: 'Lights', at: [11, slot(2, 6)], mood: ['rose', 0, { gd: .005 }], secs: 70, enter() { ART.mood('aurora', 34, { gd: .0045, H: 36 }); } }) ] },
    carve: { title: 'Long slow turns', chapters: () => [
      P.quiet(),
      ride({ title: 'Rose light', secs: 64, gear: 'board', at: [-6, slot(2, 2), 0], v: 14, mood: ['rose'], style: { amp: 16, wave: 120, hops: 26, tricks: 1, skip: ['falls'] }, shots: rideAll }),
      ride({ title: 'Moonlight', secs: 70, gear: 'ski', at: [9, slot(2, 1), 0], v: 14, mood: ['aurora'], style: { amp: 15, wave: 118, hops: 40, tricks: 0, skip: ['falls', 'kicker'] }, shots: W.shuffle(rideAll) }) ] },
  } });
  g.probe = () => S.mode !== 'ride' ? [S.mode, 'alt', saucer.hoverAlt.toFixed(0), 'z', saucer.pos.z.toFixed(0), 'v', saucer.vel.length().toFixed(0)].join(' ') : [rider.mode, rider.c.kind, 'v', rider.speed.toFixed(0), 'l', frame(rider.pos).l.toFixed(0), 'z', rider.pos.z.toFixed(0), brain.target && brain.target.f.type, JSON.stringify(brain.lastTrick || 0), 'slow', g.slow.toFixed(2), rider.crashWhy, 'tube', (rider.tubeAngle||0).toFixed(1), S.av ? 'AV ' + (rider.pos.z - S.av.front).toFixed(0) : '', walker.on ? 'WALK ' + walker.z.toFixed(0) : ''].join(' ');
  W.begin();
}
