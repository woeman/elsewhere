// Watch me play: the Wend sails and surfs itself for the TV channel (see preview/shared/watch.js).
// A helmsman and a surfer press the game's own keys; the sea, the rocks and the tricks are the game's.
if (window.Watch) {
  const go = () => run(window.Watch, window.Watch.g);
  if (window.__watchReady) go(); else addEventListener('wend:ready', go, { once: true });
}

function run(W, g) {
  const { THREE, TV, ship, surfer, shipObj, sea, world, encounter, birds, SCULPT } = g;
  const V = (x = 0, y = 0, z = 0) => new THREE.Vector3(x, y, z), clamp = W.clamp, smooth = W.smooth, UP = V(0, 1, 0), hyp = Math.hypot;
  W.css('.hud,#help,#touch,#title,#fade{display:none!important}');
  g.slow = 1; let slowTo = 1;
  const hold = (c, on) => W.key(c, !!on);
  const MOON = () => { const a = TV.MOODS[mood].sun[0] * Math.PI / 180; return V(Math.sin(a), 0, Math.cos(a)); }; let mood = 'wend';
  const setMood = (m, secs = 0, tweak) => { mood = m; TV.mood(m, secs, tweak); };

  // ---- Reading the water: which way is clear --------------------------------------------------------------
  function clearest(x, z, want, pad, far, whirls = 1.5) {
    let best = want, cost = 1e9;
    for (let i = 0; i <= 22; i++) for (const s of i ? [-1, 1] : [1]) {
      const a = want + s * i * .11, dx = Math.sin(a), dz = Math.cos(a); let c = i * .11 * .55 + (s === clearest.was ? 0 : .02);
      const look = (kx, kz, r, w) => { const ex = kx - x, ez = kz - z, u = ex * dx + ez * dz; if (u < -r || u > far) return; const v = Math.abs(ex * dz - ez * dx); if (v < r && hyp(ex, ez) > r * .4) c += w * (1.25 - u / far) * (1.2 - v / r); };
      for (const k of world.rocks) look(k.x, k.z, k.r + pad, 6); if (whirls) for (const k of world.whirls) look(k.x, k.z, k.r * whirls, 4);
      if (c < cost) { cost = c; best = a; clearest.was = s; }
    }
    return best;
  }

  // ---- The helmsman ---------------------------------------------------------------------------------------------
  const helm = {
    on: false, set(o) { this.o = { speed: 16, ...o }; this.on = true; this.k = 0; this.t = 0; this.dir = o.dir || 1; },
    want() {
      const o = this.o, p = ship; let a;
      if (o.round) { const c = typeof o.round === 'function' ? o.round() : o.round, dx = p.x - c.x, dz = p.z - c.z, d = hyp(dx, dz) || 1, R = o.radius + (o.breathe || 0) * Math.sin(this.t * .13); const tx = dz / d * this.dir, tz = -dx / d * this.dir, in_ = clamp((d - R) / 45, -1.1, 1.3); a = Math.atan2(tx - dx / d * in_, tz - dz / d * in_); }
      else if (o.to) { const c = typeof o.to === 'function' ? o.to() : o.to; a = Math.atan2(c.x - p.x, c.z - p.z); }
      else a = (o.course || 0) + .32 * Math.sin(this.t * .11 + 1);
      return a;
    },
    step(dt) {
      if (!this.on || g.mode !== 'ship') return; this.t += dt; const o = this.o;
      const a = clearest(ship.x, ship.z, this.want(), 13, 60 + ship.speed * 4.5, o.whirls === undefined ? 1.6 : o.whirls), err = W.wrap(a - ship.yaw), now = err - ship.turn * 1.1;    // eases off before he's there
      if (this.k) { if (now * this.k < .03) this.k = 0; } else if (Math.abs(now) > .10) this.k = Math.sign(now);
      hold('KeyA', this.k > 0); hold('KeyD', this.k < 0); const fast = o.speed > 17; hold('KeyW', ship.speed < o.speed - .3); hold('ShiftLeft', fast && ship.speed < o.speed - .3);
      // Nose against a rock: back her off, turn, go on.
      if (Math.abs(ship.speed) < 1 && o.speed > 5) { this.stuck = (this.stuck || 0) + dt; } else if (ship.speed > 4) this.stuck = 0; if (this.stuck > 6) { hold('KeyW', false); hold('KeyS', true); if (this.stuck > 9) { hold('KeyS', false); this.stuck = 0; } }
    },
  };

  // ---- The surfer --------------------------------------------------------------------------------------------------
  const rider = {
    on: false, log: [], set(o) { this.o = { plan: ['ramp', 'carve', 'bowl', 'carve', 'ramp', 'roller'], falls: 0, course: ship.yaw, ...o }; this.on = true; this.i = 0; this.t = 0; this.act = null; this.k = 0; this.air = null; this.course = this.o.course; this.n = 0; this.space = false; },
    head: () => hyp(surfer.vx, surfer.vz) > 2 ? Math.atan2(surfer.vx, surfer.vz) : surfer.yaw,
    next() { const kind = this.o.plan[this.i++ % this.o.plan.length]; this.act = { kind, t: 0, s: null }; },
    steer(want, dt, tight = .05) { const err = W.wrap(want - surfer.yaw); if (this.k) { if (err * this.k < tight * .3) this.k = 0; } else if (Math.abs(err) > tight) this.k = Math.sign(err); hold('KeyA', this.k > 0); hold('KeyD', this.k < 0); return err; },
    crouch(on) { if (on !== this.space) { this.space = on; W.key('Space', on); } },
    step(dt) {
      if (!this.on || g.mode !== 'surf') return; this.t += dt; const s = surfer, sp = hyp(s.vx, s.vz);
      if (s.bail > 0) { for (const k of ['KeyA', 'KeyD', 'KeyW', 'KeyS', 'ShiftLeft']) hold(k, false); this.crouch(false); this.air = null; this.act = null; return; }
      if (s.air) { this.fly(dt); return; }
      if (this.air) { this.air = null; hold('KeyA', false); hold('KeyD', false); this.k = 0; this.since = 0; if (this.act && this.act.kind !== 'bowl' && this.act.kind !== 'roller') this.act = null; }
      this.since = (this.since || 0) + dt; if (!this.act) { if (this.since < .6) { hold('KeyW', true); return; } this.next(); }
      const A = this.act; A.t += dt; const free = clearest(s.x, s.z, this.course, 5, 95, 1.5); if (Math.abs(W.wrap(free - this.course)) > .5) this.course += W.wrap(free - this.course) * dt * .4;
      let want = free, go = true, boost = false, slow = false, crouch = false;
      if (A.kind === 'ramp' || A.kind === 'bowl') {
        if (!A.s) { const err = this.steer(free, dt, .04); hold('KeyW', true); hold('ShiftLeft', true); if ((Math.abs(err) < .10 && sp > 17) || A.t > 5) { if (this.wet(free, 78)) { this.course = free; W.tapKey(A.kind === 'ramp' ? 'Digit1' : 'Digit2'); A.wait = .12; A.s = 'soon'; } else if (A.t > 5) this.act = { kind: 'carve', t: 0 }; } return; }
        if (A.s === 'soon') { if ((A.wait -= dt) < 0) A.s = sea.sculpts[sea.sculpts.length - 1] || null; return; }
        const S = A.s, dx = S.x - s.x, dz = S.z - s.z, u = dx * S.dx + dz * S.dz; boost = true;
        if (A.kind === 'ramp') { want = Math.atan2(dx + S.dx * 8, dz + S.dz * 8); if (u < 3) want = this.head(); crouch = u < 17 && u > sp * .035 + .2; if (u < sp * .035 + .2 && u > -4) crouch = false; if (u < -10 || A.t > 12) this.act = null; }
        else { const d = hyp(dx, dz), R = 18.5; if (A.t < 7 && d < 27 || A.in) { A.in = true; if (A.t < 7) { A.side = A.side || ((s.vx * dz - s.vz * dx) > 0 ? 1 : -1); const tx = -dz / (d || 1) * -A.side, tz = dx / (d || 1) * -A.side, k = clamp((R - d) / 8, -1, 1); want = Math.atan2(tx - dx / (d || 1) * k, tz - dz / (d || 1) * k); } else { want = Math.atan2(-dx, -dz); crouch = d < 22; if (d > 24) crouch = false; if (A.t > 11 || d > 34) this.act = null; } } else { want = Math.atan2(dx, dz); if (A.t > 9) this.act = null; } }
      } else if (A.kind === 'roller') {
        if (!A.s) { this.steer(free, dt, .06); hold('KeyW', sp < 11); hold('ShiftLeft', false); if ((sp < 14.5 && A.t > .5) || A.t > 5) { this.course = free; W.tapKey('Digit3'); A.s = 'soon'; A.wait = .12; } return; }
        if (A.s === 'soon') { if ((A.wait -= dt) < 0) A.s = sea.sculpts[sea.sculpts.length - 1] || null; return; }
        const S = A.s, age = sea.t - S.born, cx = S.x + S.dx * SCULPT.roller.speed * age, cz = S.z + S.dz * SCULPT.roller.speed * age, u = (s.x - cx) * S.dx + (s.z - cz) * S.dz, v = -(s.x - cx) * S.dz + (s.z - cz) * S.dx, base = Math.atan2(S.dx, S.dz);
        if (age > SCULPT.roller.life - 2.2 || u < -12) { this.act = null; return; }
        A.way = A.way || 1; if (v * A.way > 22) A.way = -A.way; want = base - A.way * clamp(.85 - (4 - u) * .06, .25, 1.05); go = u < 5.5; slow = u > 11; const hop = (A.hop = (A.hop || 3.2) - dt); crouch = hop < .34 && hop > 0 && u > 0; if (hop < 0) A.hop = 3.4;
      } else { // carve: big lazy arcs, a pop off the swell between them
        want = free + .82 * Math.sin(A.t * 1.55 + 1.2); boost = sp < 16; const hop = (A.hop = (A.hop === undefined ? 2.1 : A.hop) - dt); crouch = hop < .42 && hop > 0; if (hop < 0) A.hop = 3; if (A.t > (this.o.carve || 6)) this.act = null;
      }
      this.steer(want, dt, A.kind === 'carve' ? .10 : .045); if (sp > 32) { go = boost = false; slow = true; } hold('KeyW', go && !slow); hold('KeyS', slow); hold('ShiftLeft', boost); this.crouch(crouch);
    },
    wet(a, far) { for (let d = 10; d < far; d += 6) if (world.hit(surfer.x + Math.sin(a) * d, surfer.z + Math.cos(a) * d, 11)) return false; return true; },
    left() { const s = surfer; let x = s.x, y = s.y, z = s.z, vy = s.vy; for (let t = 0; t < 6; t += .04) { vy -= 17 * .04; x += s.vx * .04; z += s.vz * .04; y += vy * .04; if (y <= sea.sample(x, z, sea.t + t)) return t; } return 6; },
    fly(dt) {
      if (this.space) this.crouch(false); for (const k of ['KeyW', 'KeyS', 'ShiftLeft']) hold(k, false);
      if (!this.air) {
        const left = this.left(); this.air = { left, t: 0, q: [], spin: 0, wait: .10 }; hold('KeyA', false); hold('KeyD', false); this.k = 0; if (left < .62) return;
        const all = [['KeyZ', .5], ['KeyX', .5], ['KeyR', .68], ['KeyU', .62], ['KeyO', .58], ['KeyG', .8], ['KeyP', .62], ['KeyN', .45]]; let room = left - .30;
        for (const [k, t] of W.shuffle(all).sort((a, b) => this.log.filter((x) => x === a[0]).length - this.log.filter((x) => x === b[0]).length)) { if (t + .06 < room && this.air.q.length < 3) { this.air.q.push([k, t]); room -= t + .07; this.log.push(k); } } if (this.log.length > 12) this.log.splice(0, this.log.length - 12);
        const half = Math.floor((left - .28) * 6.5 / Math.PI); this.air.spin = half > 0 ? Math.PI * (W.rnd() < .25 ? Math.max(1, half - 1) : half) * (W.rnd() < .5 ? 1 : -1) : 0;
        if (this.o.falls && this.t - (this.fell || 0) > this.o.falls && left > 1) { this.fell = this.t; this.air.spin += Math.sign(this.air.spin || 1) * 1.5; }
        this.big = left > 1.5;
      }
      const A = this.air; A.t += dt; if ((A.wait -= dt) < 0 && !surfer.trick && A.q.length) { const [k, t] = A.q[0]; if (A.left - A.t > t * .84 + .05) { W.tapKey(k, .05); A.wait = .08; } A.q.shift(); }
      const e = A.spin - surfer.spin; hold('KeyA', A.t > .05 && e > .13); hold('KeyD', A.t > .05 && e < -.13);
    },
  };

  // ---- Cameras -------------------------------------------------------------------------------------------------------
  const C = { was: V(), p: V(), l: V(), fov: 50, fresh: true, d: V(0, 0, 1) }; const cut = () => { C.fresh = true; };
  const me = () => g.mode === 'ship' ? ship : surfer, at = (o, up = 0) => V(o.x, o.y + up, o.z);
  function shove(p) { for (let i = 0; i < 2; i++) { const k = world.hit(p.x, p.z, 4); if (!k) break; const dx = p.x - k.x, dz = p.z - k.z, d = hyp(dx, dz) || 1; p.x = k.x + dx / d * (k.r + 4.2); p.z = k.z + dz / d * (k.r + 4.2); } p.y = Math.max(p.y, sea.sample(p.x, p.z) + (p.low || .8)); }
  function aim(cam, dt, want, look, o = {}) {
    const m = me(); if (!C.fresh && !o.still) { const v = at(m).sub(C.was); if (o.flat !== false) v.y = 0; if (v.lengthSq() < 200) { C.p.add(v); C.l.add(v); } } C.was.copy(at(m)); want.low = o.low; shove(want);
    C.p.lerp(want, C.fresh ? 1 : 1 - Math.exp(-(o.rate || 4) * dt)); C.l.lerp(look, C.fresh ? 1 : 1 - Math.exp(-(o.look || 7) * dt)); C.fov = C.fresh ? o.fov || 50 : C.fov + ((o.fov || 50) - C.fov) * (1 - Math.exp(-2.5 * dt)); C.fresh = false; C.p.low = o.low ? o.low * .7 : .6; shove(C.p);
    cam.position.copy(C.p); cam.up.copy(UP); cam.lookAt(C.l); const fov = cam.aspect < 1 ? Math.min(98, C.fov * 1.5) : C.fov; if (Math.abs(cam.fov - fov) > .01) { cam.fov = fov; cam.updateProjectionMatrix(); }
  }
  function way(dt, rate) { const s = g.mode === 'ship' ? ship.yaw : rider.head(), v = V(Math.sin(s), 0, Math.cos(s)); if (C.fresh) C.d.copy(v); else C.d.lerp(v, 1 - Math.exp(-rate * dt)).normalize(); return C.d.clone(); }
  const right = (d) => V(-d.z, 0, d.x);
  const S = { // aboard
    chase: (o = {}) => (c, dt, t) => { const d = way(dt, .8), r = right(d); aim(c, dt, at(ship, o.up || 6.5).addScaledVector(d, -(o.back || 27)).addScaledVector(r, 7 * Math.sin(t * .12 + (o.ph || 0))), at(ship, 4.6).addScaledVector(d, 12), { fov: o.fov || 50, rate: 3 }); },
    bow: (o = {}) => (c, dt, t) => { const d = way(dt, .8), r = right(d); aim(c, dt, at(ship, o.up || 1.6).addScaledVector(d, (o.dist || 27) - t * .35).addScaledVector(r, (o.off || 9)), at(ship, 4.6), { fov: o.fov || 44, rate: 3, low: 1 }); },
    beam: (o = {}) => (c, dt, t) => { const d = way(dt, .7), r = right(d), q = o.side || 1; aim(c, dt, at(ship, o.up || 1.8).addScaledVector(r, q * (o.dist || 25)).addScaledVector(d, 8 - t * 1.3), at(ship, 4.4).addScaledVector(d, 1), { fov: o.fov || 46, rate: 3, low: .9 }); },
    // The moon behind her, the light lying down the water toward us.
    moon: (o = {}) => (c, dt, t) => { const m = MOON(), r = right(m); aim(c, dt, at(ship, o.up || 2.2).addScaledVector(m, -(o.dist || 44)).addScaledVector(r, (o.off || 0) + (t - 5) * .9), at(ship, o.look || 5.2).addScaledVector(m, 30).addScaledVector(r, (o.off || 0) * .5), { fov: o.fov || 40, rate: 2.5, low: 1 }); },
    high: (o = {}) => (c, dt, t) => { const d = way(dt, .4), r = right(d), u = smooth(t / 14); aim(c, dt, at(ship, (o.up || 15) + 14 * u).addScaledVector(d, -(o.back || 30) - 16 * u).addScaledVector(r, o.off || 16), at(ship, 2).addScaledVector(d, 30), { fov: o.fov || 50, rate: 2 }); },
    round: (o = {}) => (c, dt, t) => { const a = (o.from || 0) + t * (o.spin || .13), R = o.dist || 27; aim(c, dt, at(ship, o.up || 4).add(V(Math.sin(a) * R, 0, Math.cos(a) * R)), at(ship, 4.4), { fov: o.fov || 46, rate: 4 }); },
    // Standing on her: past the warlock to the prow, or back along the deck at him.
    deck: (o = {}) => (c, dt, t) => { const M = shipObj.matrixWorld, p = (o.back ? V(1.7 - t * .05, 2.7, -2.2) : V(1.35, 3.5, -11.6 + t * .05)).applyMatrix4(M), l = (o.back ? V(-.2, 1.75, -7.6) : V(-.3, 3.1, 10)).applyMatrix4(M); aim(c, dt, p, l, { fov: o.fov || (o.back ? 46 : 58), rate: 30, look: 14, flat: false }); },
    prow: (o = {}) => (c, dt, t) => { const M = shipObj.matrixWorld, q = o.side || 1; aim(c, dt, V(q * (5.4 - t * .06), 5.4 + t * .05, 19.5).applyMatrix4(M), V(0, 5.4, 9).applyMatrix4(M), { fov: 48, rate: 12, look: 12, flat: false }); },
    bird: (o = {}) => (c, dt, t) => { const b = birds[o.i || 0], f = V(0, 0, 1).applyQuaternion(b.quaternion).setY(0).normalize(); if (C.fresh) C.bf = f.clone(); C.bf.lerp(f, 1 - Math.exp(-1.5 * dt)).normalize(); const p = b.position.clone().addScaledVector(C.bf, 1.6 - t * .32).addScaledVector(right(C.bf), (o.side || 1) * 6.4).add(V(0, 2.2, 0)); const l = b.position.clone().addScaledVector(C.bf, .4); if (C.fresh) { C.p.copy(p); C.l.copy(l); } C.p.copy(p); aim(c, dt, p, l, { fov: 58, rate: 20, look: 6, still: true }); },
    // Her small against the islands.
    isle: (o = {}) => (c, dt, t) => { const k = o.at && o.at(); if (!k) return S.high()(c, dt, t); const a = at(ship), out = a.clone().sub(V(k.x, 0, k.z)).setY(0).normalize(), r = right(out); aim(c, dt, at(ship, (o.up || 5) + t * .3).addScaledVector(out, o.dist || 38).addScaledVector(r, (o.side || 1) * (16 - t)), at(ship, 6).lerp(V(k.x, 12, k.z), .30), { fov: o.fov || 48, rate: 2.2 }); },
  };
  S.pit = (o = {}) => (c, dt, t) => { if (!pit) return S.high()(c, dt, t); const to = at(ship).sub(V(pit.x, 0, pit.z)).setY(0).normalize(), r = right(to); aim(c, dt, V(pit.x, o.up || 7, pit.z).addScaledVector(to, -pit.r * (o.out || 1.05)).addScaledVector(r, pit.r * (o.side || .3)), V(pit.x, -2, pit.z).lerp(at(ship, 2), .55), { fov: o.fov || 58, rate: 1.6, look: 2.4, still: true, low: 2 }); };
  const beast = () => { const e = encounter.live; if (!e) return null; if (e.kind === 'serpent') return e.obj.userData.head.position.clone(); if (e.kind === 'whale') return e.obj.position.clone(); return V(e.cx, 8, e.cz); };
  const M = { // company
    over: (o = {}) => (c, dt, t) => { const b = beast(); if (!b) return S.chase()(c, dt, t); const to = b.clone().sub(at(ship)).setY(0), D = to.length(); to.normalize(); b.y = clamp(b.y, 2, 16); aim(c, dt, at(ship, o.up || 5.5).addScaledVector(to, -(o.back || 24)).addScaledVector(right(to), o.off === undefined ? 12 : o.off), at(ship, 4).lerp(b, .5), { fov: o.fov || (D > 90 ? 40 : 52), rate: 2, look: 3 }); },
    near: (o = {}) => (c, dt, t) => { const b = beast(); if (!b) return S.chase()(c, dt, t); if (C.fresh || !C.bw) C.bw = b.clone(); C.bw.lerp(b, 1 - Math.exp(-2.4 * dt)); const to = at(ship).sub(C.bw).setY(0).normalize(), r = right(to), dist = o.dist || 34; const p = V(C.bw.x, 0, C.bw.z).addScaledVector(to, dist).addScaledVector(r, (o.side || 1) * dist * .55).add(V(0, o.up || 3, 0)); aim(c, dt, p, V(b.x, clamp(b.y, 1.5, 15), b.z), { fov: o.fov || 50, rate: 3, look: 5, still: true, low: 1.2 }); },
    from: (o = {}) => (c, dt, t) => { const b = beast(); if (!b) return S.chase()(c, dt, t); const to = at(ship).sub(b).setY(0).normalize(); aim(c, dt, V(b.x, 0, b.z).addScaledVector(to, -(o.back || 30)).addScaledVector(right(to), 14).add(V(0, o.up || 9, 0)), at(ship, 3).lerp(b, .35), { fov: 48, rate: 1.6, look: 3, still: true }); },
  };
  const bd = (up = 1) => at(surfer, up), F = { // on the board
    chase: (o = {}) => (c, dt) => { const d = way(dt, 2), v = hyp(surfer.vx, surfer.vz); aim(c, dt, bd(1.9).addScaledVector(d, -(o.back || 5.8)).addScaledVector(right(d), o.off || .8), bd(1.2).addScaledVector(d, 4), { fov: 56 + v * .5, rate: 6, look: 9 }); },
    front: (o = {}) => (c, dt, t) => { const d = way(dt, 1.4); aim(c, dt, bd(o.up || .9).addScaledVector(d, o.dist || 6.4).addScaledVector(right(d), 2.4 * Math.cos(t * .3)), bd(1.5), { fov: o.fov || 50, rate: 5, look: 9, low: .5 }); },
    side: (o = {}) => (c, dt, t) => { const d = way(dt, 1.4), q = o.side || 1; aim(c, dt, bd(o.up || 1).addScaledVector(right(d), q * (o.dist || 6.6)).addScaledVector(d, 2 - t * .2), bd(1.2).addScaledVector(d, .6), { fov: o.fov || 48, rate: 5, look: 9, low: .5 }); },
    moon: (o = {}) => (c, dt, t) => { const m = MOON(); aim(c, dt, bd(o.up || 1).addScaledVector(m, -(o.dist || 9)).addScaledVector(right(m), 1.5 + t * .2), bd(1.8).addScaledVector(m, 8), { fov: o.fov || 46, rate: 4.5, look: 8, low: .6 }); },
    high: () => (c, dt, t) => { const d = way(dt, 1); aim(c, dt, bd(5.5 + t * .3).addScaledVector(d, -8).addScaledVector(right(d), 3), bd(0).addScaledVector(d, 12), { fov: 52, rate: 3 }); },
    // Waiting in the water past the lip.
    lip: (o = {}) => (c, dt, t) => { const A = rider.act, s = A && A.s && A.s.kind === 'ramp' ? A.s : null; if (!this_lip.p) { if (!s) { const d = way(dt, 2); return aim(c, dt, bd(1.4).addScaledVector(d, -5.6), bd(1.4).addScaledVector(d, 6), { fov: 62, rate: 6 }), false; } const r = V(-s.dz, 0, s.dx); this_lip.p = V(s.x + s.dx * 64, 0, s.z + s.dz * 64).addScaledVector(r, (o.side || 1) * 36).setY(2.2); cut(); this_lip.t = 0; } this_lip.t += dt; const p = this_lip.p.clone(); p.y = Math.max(3, sea.sample(p.x, p.z) + 2); aim(c, dt, p, bd(1).setY(1 + surfer.y * .88), { fov: clamp(62 - hyp(p.x - surfer.x, p.z - surfer.z) * .62, 20, 58), rate: 30, look: 12, still: true }); if (this_lip.t > 9 || (this_lip.t > 3 && hyp(p.x - surfer.x, p.z - surfer.z) > 85)) { this_lip.p = null; return true; } return false; },
  }; const this_lip = { p: null, t: 0 };
  const director = {
    set(list, o = {}) { this.list = list; this.o = o; this.i = -1; this_lip.p = null; this.next(); },
    next() { this.i = (this.i + 1) % this.list.length; this.cur = this.list[this.i][0](); this.hold = this.list[this.i][1]; this.t = 0; cut(); },
    shot(c, dt) {
      this.t += dt; slowTo = 1; const A = rider.air, e = encounter.live; if (g.mode === 'surf' && surfer.air && A && A.left > 1.15) { const u = A.t / A.left; slowTo = u > .10 && u < .74 ? .48 : 1; } if (e && e.kind === 'whale' && this.o.breach && e.obj.position.y > 1) slowTo = .5;
      const over = this.cur(c, dt, this.t); if (over === true || (this.t > this.hold && !(g.mode === 'surf' && (surfer.air || surfer.bail > 0)))) this.next();
    },
  };

  // ---- Going somewhere (in the dark) --------------------------------------------------------------------------------------
  const seas = { wend: 0, hush: 1, brine: 2 };
  function go(sea_, seed, find) {
    g.hush(); if (g.mode !== 'ship') g.hopAboard(true); rider.on = helm.on = false; g.nextSeed = seed; g.applySea(seas[sea_]); sea.sculpts.length = 0; world.chunks.size && 0; for (let i = 0; i < 30; i++) world.update(0, 0, g.clock);
    const p = find(world) || { x: 0, z: 0, yaw: .6 }; for (let i = 0; i < 30; i++) world.update(p.x, p.z, g.clock); ship.x = p.x; ship.z = p.z; ship.yaw = p.yaw; ship.speed = p.speed || 13; ship.turn = ship.lean = 0; surfer.bail = 0; g.floatShip(); shipObj.updateMatrixWorld(true); TV.jump(); g.shadeWorld(); cut(); g.combo.names.length = 0; g.combo.pts = 0; for (const b of birds) { const o = b.userData.orbit; b.position.set(p.x + Math.cos(o.a) * o.r, o.h, p.z + Math.sin(o.a) * o.r); } return p;
  }
  let isle = null, pit = null;
  // The fullest archipelago in reach: start off to one side of it, going past.
  const byIsles = (dist = 215, side = 1) => (w) => { let b = null, n = -1; for (const i of w.isles) { const c = w.rocks.reduce((m, r) => m + (hyp(r.x - i.x, r.z - i.z) < 150 ? r.r : 0), 0); if (c > n) { n = c; b = i; } } isle = b; if (!b) return null; for (let k = 0; k < 16; k++) { const a = k * .39 + 1, x = b.x + Math.sin(a) * dist, z = b.z + Math.cos(a) * dist; if (!w.hit(x, z, 26)) return { x, z, yaw: a - Math.PI / 2 * side + side * -.35, speed: 14 }; } return null; };
  const openWater = (yaw = .6) => (w) => { isle = null; let b = null, n = -1; for (let i = -6; i <= 6; i++) for (let j = -6; j <= 6; j++) { const x = i * 60, z = j * 60; let d = 1e9; for (const r of w.rocks) d = Math.min(d, hyp(r.x - x, r.z - z) - r.r, hyp(r.x - x - Math.sin(yaw) * 130, r.z - z - Math.cos(yaw) * 130) - r.r); for (const r of w.whirls) d = Math.min(d, hyp(r.x - x, r.z - z) - r.r * 1.6, hyp(r.x - x - Math.sin(yaw) * 130, r.z - z - Math.cos(yaw) * 130) - r.r); if (d > n) { n = d; b = { x, z }; } } return { ...b, yaw, speed: 13 }; };
  const byPit = (w) => { let b = null, n = 1e9; for (const p of w.whirls) { const near = w.rocks.filter((r) => hyp(r.x - p.x, r.z - p.z) < p.r + r.r + 40).length; const c = near * 100 - p.r + hyp(p.x, p.z) * .05; if (c < n) { n = c; b = p; } } pit = b; if (!b) return null; return { x: b.x + 105, z: b.z - 40, yaw: Math.atan2(-105, 90), speed: 13 }; };
  const onto = (o) => { g.hopOff(); rider.set(o); };

  const loop = () => { g.slow += clamp(slowTo - g.slow, -3.5 * W.dt, 3.5 * W.dt); g.shadeWorld(); };
  const ch = (o) => ({ title: o.title, say: o.say, secs: o.secs,
    enter() { slowTo = g.slow = 1; const [m, sw] = o.mood || [o.sea]; setMood(m, 0, sw); go(o.sea, o.seed || 1, o.find || openWater()); helm.set(o.helm ? o.helm() : {}); if (o.surf) onto(o.surf); director.set(o.shots(), o.dir || {}); this.s = o.start ? o.start() : null; },
    step(dt, t) { loop(); const q = dt * g.slow; helm.step(q); rider.step(q); return this.s ? this.s(dt, t) : false; },
    shot(c, dt) { director.shot(c, dt); for (const x of g.pixies) x.visible = x.position.distanceToSquared(c.position) > 16; g.warlock.userData.light.intensity *= .05; shipObj.userData.lamp.intensity *= .10; }, leave() { g.slow = slowTo = 1; g.hush(); } });
  const meet = (kind, when) => () => { let on = false; return (dt, t) => { if (!on && t > when) { on = true; encounter.kind = ['serpent', 'whale', 'kraken'].indexOf(kind); g.startEncounter(ship.x, ship.z, Math.sin(ship.yaw), Math.cos(ship.yaw), ship.speed); } return on && !encounter.live && t > when + 5; }; };
  const around = (R, speed, extra) => () => { const e = () => { const b = beast(); return b || { x: ship.x + Math.sin(ship.yaw) * 90, z: ship.z + Math.cos(ship.yaw) * 90 }; }; return { round: e, radius: R, speed, ...extra }; };
  const past = (o = {}) => () => ({ round: isle || { x: 0, z: 0 }, radius: 128, breathe: 26, speed: 15, dir: 1, ...o });
  const A = () => isle;

  const P = {
    castOff: (o = {}) => ch({ title: 'A rove on the Wend', say: 'a rove on the Wend', secs: 56, sea: 'wend', seed: 3, find: openWater(-.75), helm: () => ({ course: -.75 }), shots: () => [[() => S.moon({ dist: 52 }), 12], [() => S.prow(), 9], [() => S.beam(), 10], [() => S.deck(), 9], [() => S.high(), 14]], ...o }),
    isles: (o = {}) => ch({ title: 'The archipelago', secs: 88, sea: 'wend', seed: 7, find: byIsles(), helm: past(), shots: () => [[() => S.isle({ at: A }), 13], [() => S.chase(), 11], [() => S.bow(), 10], [() => S.beam({ side: -1 }), 11], [() => S.high(), 14], [() => S.isle({ at: A, side: -1, up: 3 }), 12], [() => S.round({ from: 2 }), 11]], ...o }),
    birds: (o = {}) => ch({ title: 'Albatrosses', secs: 50, sea: 'wend', seed: 11, mood: ['deepnight'], find: openWater(-.5), helm: () => ({ course: -.5 }), shots: () => [[() => S.bird(), 13], [() => S.deck({ back: 1 }), 9], [() => S.bird({ i: 3, side: -1 }), 11], [() => S.moon({ dist: 38, off: 6, fov: 46 }), 11], [() => S.round({ up: 2, fov: 58 }), 10]], ...o }),
    whale: (o = {}) => ch({ title: 'A whale', say: 'company', secs: 46, sea: 'wend', seed: 12, mood: ['wend', { gd: .0018 }], find: openWater(-.5), helm: around(62, 8), start: meet('whale', 6), dir: { breach: 1 }, shots: () => [[() => S.bow(), 6], [() => M.over({ up: 4 }), 9], [() => M.near({ dist: 40, up: 2 }), 12], [() => M.over({ off: -14, up: 3 }), 9], [() => M.near({ side: -1, dist: 44, up: 6 }), 12]], ...o }),
    surf1: (o = {}) => ch({ title: 'He bends the sea', say: 'he bends the sea', secs: 84, sea: 'wend', seed: 14, find: openWater(-.7), surf: { plan: ['carve', 'ramp', 'ramp', 'bowl', 'ramp', 'carve', 'roller'], falls: 46 }, shots: () => [[() => F.chase(), 8], [() => F.lip(), 14], [() => F.side(), 9], [() => F.moon(), 9], [() => F.front(), 9], [() => F.high(), 9], [() => F.lip({ side: -1 }), 14], [() => F.chase({ off: -1.6 }), 8]], ...o }),
    hush: (o = {}) => ch({ title: 'A drift on the Hush', say: 'a drift on the Hush', secs: 92, sea: 'hush', seed: 5, find: byIsles(200), helm: past({ speed: 10, radius: 122 }), shots: () => [[() => S.moon({ dist: 50 }), 14], [() => S.isle({ at: A, up: 2 }), 13], [() => S.deck(), 11], [() => S.bow({ up: 1.2 }), 12], [() => S.high({ up: 10 }), 14], [() => S.beam({ up: 1.1 }), 12], [() => S.isle({ at: A, side: -1 }), 13]], start: () => { let d = false; return (dt, t) => { if (!d && t > 42) { d = true; setMood('gold', 32); } }; }, ...o }),
    serpent: (o = {}) => ch({ title: 'Something long', secs: 44, sea: 'hush', seed: 9, mood: ['hush', { gd: .0045 }], find: openWater(-.4), helm: around(58, 9), start: meet('serpent', 4), shots: () => [[() => S.beam(), 5], [() => M.over({ up: 3.5 }), 10], [() => M.near({ dist: 30, up: 2 }), 11], [() => M.from({ up: 5 }), 9], [() => M.over({ off: -10 }), 10]], ...o }),
    surf2: (o = {}) => ch({ title: 'Gold water', secs: 80, sea: 'hush', seed: 6, mood: ['gold'], find: openWater(-.35), surf: { plan: ['roller', 'ramp', 'carve', 'bowl', 'ramp'], carve: 7 }, shots: () => [[() => F.front({ dist: 7.5 }), 10], [() => F.side(), 9], [() => F.moon({ dist: 8 }), 10], [() => F.lip(), 14], [() => F.chase(), 9], [() => F.side({ side: -1 }), 9], [() => F.high(), 9]], ...o }),
    brine: (o = {}) => ch({ title: 'A reave on the Brine', say: 'a reave on the Brine', secs: 72, sea: 'brine', seed: 4, find: byIsles(225), helm: past({ speed: 24, radius: 145 }), shots: () => [[() => S.moon({ dist: 40 }), 11], [() => S.bow({ dist: 24 }), 10], [() => S.isle({ at: A }), 12], [() => S.prow({ side: -1 }), 9], [() => S.beam(), 10], [() => S.high(), 13], [() => S.deck(), 9]], ...o }),
    pool: (o = {}) => ch({ title: 'The whirlpool', secs: 58, sea: 'brine', seed: 8, find: byPit, helm: () => ({ round: pit || { x: 0, z: 0 }, radius: pit ? pit.r * 1.02 : 60, speed: 15, whirls: 0, dir: -1 }), shots: () => [[() => S.high({ up: 20, back: 34 }), 11], [() => S.pit(), 14], [() => S.beam({ side: 1, up: 3.5 }), 8], [() => S.pit({ up: 22, out: .9, side: -.5, fov: 62 }), 14], [() => S.deck(), 8]], ...o }),
    kraken: (o = {}) => ch({ title: 'Arms', secs: 38, sea: 'brine', seed: 10, find: openWater(-.6), helm: around(46, 8), start: meet('kraken', 4), shots: () => [[() => S.bow(), 5], [() => M.over({ up: 4.5, back: 27 }), 9], [() => M.near({ dist: 38, up: 2.5 }), 10], [() => M.from({ up: 6 }), 8], [() => M.over({ off: -14, up: 3 }), 8]], ...o }),
    surf3: (o = {}) => ch({ title: 'Pixies', say: 'pixies at his heels', secs: 84, sea: 'wend', seed: 16, mood: ['deepnight'], find: openWater(-.55), surf: { plan: ['ramp', 'bowl', 'ramp', 'carve', 'ramp', 'roller'] }, shots: () => [[() => F.front({ dist: 5.4 }), 9], [() => F.chase({ back: 7.5 }), 9], [() => F.lip(), 14], [() => F.moon(), 10], [() => F.side(), 9], [() => F.high(), 9], [() => F.side({ side: -1, up: .7 }), 9]], ...o }),
    home: (o = {}) => ch({ title: 'Homeward', secs: 52, sea: 'wend', seed: 21, find: openWater(-.65), helm: () => ({ course: -.65, speed: 15 }), shots: () => [[() => S.deck({ back: 1 }), 9], [() => S.moon({ dist: 60, fov: 36 }), 15], [() => S.prow({ side: -1 }), 9], [() => S.high({ up: 12, back: 36 }), 22]], start: () => { let d = false; return (dt, t) => { if (!d && t > 6) { d = true; setMood('deepnight', 40); } }; }, ...o }),
  };
  W.plays('wend', { styles: {
    long: { title: 'Three seas', chapters: () => [P.castOff(), P.isles(), P.birds(), P.whale(), P.surf1(), P.hush(), P.serpent(), P.surf2(), P.brine(), P.pool(), P.kraken(), P.surf3(), P.home()] },
    surf: { title: 'Bending the sea', chapters: () => [P.surf1({ secs: 66, seed: 24, say: '' }), P.surf2({ secs: 62, seed: 26 }), P.surf3({ secs: 66, seed: 27, say: '' })] },
    dusk: { title: 'A quiet dusk', chapters: () => [P.hush({ seed: 31, say: '', mood: ['gold'], secs: 80, start: null }), P.birds({ sea: 'hush', seed: 32, mood: ['gold', { sun: [-20, 11] }] }), P.isles({ seed: 33, helm: past({ speed: 11 }), secs: 76 }), P.home({ seed: 34 })] },
    deep: { title: 'Deep company', chapters: () => [P.serpent({ seed: 41, mood: ['gold'] }), P.whale({ seed: 42, say: '' }), P.kraken({ seed: 43 })] },
  } });
  g.probe = () => [g.mode, 'x', me().x.toFixed(0), 'z', me().z.toFixed(0), 'v', (g.mode === 'ship' ? ship.speed : hyp(surfer.vx, surfer.vz)).toFixed(0), g.mode === 'surf' ? [rider.act && rider.act.kind, surfer.air ? 'AIR ' + (rider.air ? rider.air.left.toFixed(1) + ' ' + rider.air.q.length + ' sp' + rider.air.spin.toFixed(1) : '') : '', 'y', surfer.y.toFixed(1), surfer.bail > 0 ? 'BAIL' : '', 'combo', g.combo.names.length].join(' ') : '', encounter.live ? encounter.live.kind : '', isle ? 'isle ' + hyp(isle.x - ship.x, isle.z - ship.z).toFixed(0) : '', 'rock', Math.min(...world.rocks.map((r) => hyp(r.x - me().x, r.z - me().z) - r.r)).toFixed(0)].join(' ');
  W.begin();
}
