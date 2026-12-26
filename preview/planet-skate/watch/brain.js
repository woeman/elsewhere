// The skater's head. He rides the game's own physics (js/skate.js) with the game's own moves,
// and before he commits to anything he imagines it: the same physics, run ahead on a copy.
// Everything he does goes through ride(), so what he imagined is what happens.
const THREE = window.THREE, V3 = THREE.Vector3, W = window.SkateWorld, SK = window.SkateSkater;
export const DT = 1 / 120;
const clamp = (v, a, b) => v < a ? a : v > b ? b : v, D2R = Math.PI / 180;

// ------------------------------------------------------------- copies to think with
export function copyOf(S) {
  const o = Object.assign({}, S);
  for (const k of ['p', 'v', 'f', 'n']) o[k] = S[k].clone();
  if (S.f0) o.f0 = S.f0.clone();
  o.flip = S.flip ? { ...S.flip } : null; o.flipQueue = S.flipQueue ? { ...S.flipQueue } : null; o.launch = S.launch ? { ...S.launch } : null;
  o.grind = S.grind ? { ...S.grind } : null; o.info = { ...S.info }; o.combo = []; o.comboPts = 0; o.comboMult = 0; o.events = [];
  o.airPieces = S.airPieces ? Object.assign(S.airPieces.slice(), { ollie: S.airPieces.ollie }) : undefined;
  return o;
}
export const dirAt = S => S.p.clone().normalize();
const tang = (v, up) => v.addScaledVector(up, -v.dot(up));
const angTo = (a, b, up) => Math.atan2(new V3().crossVectors(a, b).dot(up), a.dot(b));

// ------------------------------------------------------------- where he is going
// A route is a list of stops. {d: direction on the planet, r: how near counts, v: speed he wants}
// plus what is there: rail (index), or nothing. A bowl route just keeps crossing the bowl.
function aim(S, m, up) {
  const R = m.route, P = S.planet;
  if (R.bowl) {
    const f = R.bowl, c = clamp(up.dot(f.c), -1, 1), rho = P.radius * Math.acos(c);
    const x = up.dot(f.t1), y = up.dot(f.t2), az = Math.atan2(y, x), vr = -(S.v.dot(f.c) - S.v.dot(up) * c);   // outward speed
    // coming back in: pick the far wall, a bit to one side
    if (m.tgt === null || (vr < 0 && m.out) || rho > f.r + 3) { if (m.tgt !== null) m.k++; const off = R.offs[m.k % R.offs.length]; m.tgt = az + Math.PI + off; m.out = false; }
    if (vr > 0 && rho > f.r * .45) m.out = true;
    const far = f.r * 1.05; return { d: W.localToDir(f, P.radius, Math.cos(m.tgt) * far, Math.sin(m.tgt) * far, new V3()), v: R.v, ease: rho > f.r * .55 && vr > 0 ? .35 : 1 };
  }
  if (R.pipe) {   // along the equator, wall to wall
    const lon = Math.atan2(up.z, up.x), lat = Math.asin(clamp(up.y, -1, 1)), vy = S.v.y;
    const side = m.side || 1, W0 = R.pipe.W / P.radius;
    if (Math.abs(lat) > W0 * .6 && Math.sign(lat) === side && vy * side < 0 && S.mode === 'ground') m.side = -side;
    const s = m.side || 1, lead = R.leads[(m.k = m.side !== side ? m.k + 1 : m.k) % R.leads.length] / P.radius;
    const lo = lon + R.way * lead, la = s * W0 * 1.02; return { d: new V3(Math.cos(la) * Math.cos(lo), Math.sin(la), Math.cos(la) * Math.sin(lo)), v: R.v, ease: Math.abs(lat) > W0 * .5 && Math.sign(lat) === s ? .3 : 1 };
  }
  if (R.snake) { const f = R.snake; let b = -2, bi = m.i; for (let k = m.i; k < Math.min(f.path.length, m.i + 14); k++) { const q = up.dot(f.path[k]); if (q > b) { b = q; bi = k; } } m.i = bi; if (bi > f.path.length - 12) m.done = true; const sp = S.v.length(), a = f.path[Math.min(f.path.length - 1, bi + Math.round(3 + sp * .16))]; return { d: a, v: R.v, ease: 1, sway: R.sway }; }
  let q = R.stops[m.i % R.stops.length];
  const near = P.radius * Math.acos(clamp(up.dot(q.d), -1, 1)), to = tang(q.d.clone(), up), ahead = to.dot(S.v);
  if (near < (q.r || 3) || (ahead < 0 && near < (q.r || 3) + 5)) { m.i++; if (m.i >= R.stops.length && !R.loop) { m.done = true; m.i = R.stops.length - 1; } q = R.stops[m.i % R.stops.length]; }
  // on the way to a line (rail or ramp), get onto the line first
  if (q.from) { const L = tang(q.d.clone().sub(q.from), up).normalize(), side = new V3().crossVectors(up, L), o = tang(up.clone().sub(q.from), up), off = P.radius * up.clone().sub(q.from).dot(side), look = clamp(near * .45, 2.2, 9); const goal = up.clone().multiplyScalar(P.radius).addScaledVector(side, -off).addScaledVector(L, look).normalize(); return { d: goal, v: q.v, ease: 1 }; }
  return { d: q.d, v: q.v, ease: 1 };
}

// One step of riding: steering, pushing, and whatever he has decided to do.
const up = new V3(), want = new V3(), tr = new V3();
export function ride(S, m) {
  m.t += DT; up.copy(S.p).normalize();
  const I = { steer: 0, push: 0, brake: 0, crouch: 0, spinAxis: 0, grabL: 0, grabR: 0, grindHold: null, events: [] }, g = m.plan;
  if (S.mode === 'ground' || S.mode === 'grind') {
    const a = aim(S, m, up); want.copy(a.d).sub(up); tang(want, up); tr.copy(S.f).multiplyScalar(S.fakie ? -1 : 1); tang(tr, up);
    let k = angTo(tr, want, up); if (a.sway) k += Math.sin(m.t * a.sway[0]) * a.sway[1];
    const st = clamp(-k * 2.4, -1, 1) * a.ease; m.st += (st - m.st) * .09; I.steer = m.st;
    const v = S.v.dot(tr) / (tr.length() || 1), flat = S.info.kind !== 'bowl' || S.n.dot(up) > .93;
    m.rest = Math.max(0, (m.rest || 0) - DT);
    if (S.mode === 'ground' && !g?.pop && v < a.v && flat && S.n.dot(up) > .9) { if (!m.pushing && !m.rest) { m.pushing = .42; m.pushAt = m.t; } } if (m.pushing > 0) { m.pushing -= DT; I.push = 1; if (m.pushing <= 0) { m.pushing = 0; m.rest = v < a.v * .6 ? .16 : .5; } }
    if (v > a.v * 1.3 && a.v < 30) I.brake = .5;
    m.air = 0;
  } else if (S.mode === 'air') { m.st *= .9; m.pushing = 0; m.air += DT; }
  if (g) {
    if (g.pop && !g.popped) { const left = g.popAt - m.t; I.crouch = clamp(1 - Math.abs(left - .12) * 2.4, 0, 1) * (left > 0 ? 1 : 0); if (left <= 0 && (S.mode === 'ground' || S.mode === 'grind')) { if (g.spin) for (let i = 0; i < Math.abs(g.spin); i++) SK.handle(S, { type: 'spin', dir: Math.sign(g.spin) }); SK.handle(S, g.pop); g.popped = true; g.inAir = true; } }
    if (S.mode === 'air') {
      if (!g.pop && !g.inAir && S.launch && S.launch.kind !== 'pop') g.inAir = true;
      if (g.inAir) {
        while (g.n < g.air.length && m.air >= g.air[g.n].t) SK.handle(S, g.air[g.n++].ev);
        if (g.grab && m.air > g.grab[0] && m.air < g.grab[1]) I[g.grab[2]] = 1;
      }
    } else if (g.inAir && S.mode !== 'gyre') { if (S.mode === 'grind') { if (g.hold) I.grindHold = g.hold; } if (S.mode !== 'grind' || g.n >= g.air.length) m.plan = S.mode === 'grind' ? null : null; }
    if (g.hold) I.grindHold = g.hold;
  }
  SK.step(S, DT, I); m.I = I; return I;
}
const copyMem = m => ({ ...m, plan: m.plan ? { ...m.plan } : null, I: null });

// ------------------------------------------------------------- the moves he knows
const FLAT = [['ollie', 1], ['kickflip', 3], ['heelflip', 3], ['shove', 2], ['treflip', 2.5], ['hardflip', 2]], pop = (trick, nose) => ({ type: 'trickKey', trick, load: nose ? 'nose' : 'tail' });
const late = trick => ({ type: 'trickKey', trick }), SPIN = d => ({ type: 'spin', dir: d });
const nameOf = g => (g.nose ? 'n-' : '') + (g.trick || 'air') + (g.spin ? 's' + Math.abs(g.spin) : '') + (g.grab ? 'g' + g.grab[2] : '');

export class Brain {
  constructor(S, rnd) { this.S = S; this.rnd = rnd || Math.random; this.recent = []; this.log = []; this.m = this.fresh(null); this.job = null; this.slow = 0; }
  fresh(route) { return { t: 0, route, i: 0, k: 0, tgt: null, out: false, side: 1, st: 0, air: 0, plan: null, pushing: 0, rest: 0, done: false }; }
  // put him somewhere: only ever in the dark
  place(P, d, fwd, v, route) {
    const S = this.S; SK.respawn(S, P); S.p.copy(d).normalize(); S.p.multiplyScalar(W.heightAt(P, S.p.clone(), S.info) + .005);
    const u = dirAt(S); S.f.copy(tang(fwd.clone(), u).normalize()); S.v.copy(S.f).multiplyScalar(v); W.normalAt(P, u, S.n); S.events.length = 0; S.fakie = false; S.crouch = 0; S.lean = 0; S.spinPending = 0; S.airPieces = [];
    this.m = this.fresh(route); this.job = null; this.slow = 0; this.lastTrick = 0; this.bails = 0; this.count = 0;
  }
  // imagine: ride ahead with a plan, and say how it went
  imagine(S0, m0, plan, secs) {
    const S = copyOf(S0), m = copyMem(m0); m.plan = plan ? { ...plan, n: 0 } : null; const r = { ok: false, took: 0, land: 0, air: 0, top: 0, pieces: [], bail: false, grind: null, S, m }; let was = S.mode, after = 0;
    for (let i = 0; i < secs * 120; i++) {
      ride(S, m); for (const e of S.events) { if (e.type === 'bail' || e.type === 'respawn') r.bail = true; if (e.type === 'piece') r.pieces.push(e.name); if (e.type === 'grindStart' && !r.grind) r.grind = { t: m.t - m0.t, name: e.name, i: S.grind?.i, t0: S.grind?.t, rl: S.grind?.rl }; } S.events.length = 0;
      if (r.bail) return r;
      if (S.mode === 'air' && was !== 'air') { if (!r.took) { r.took = m.t - m0.t; r.kind = S.launch?.kind; r.S1 = null; } } if (S.mode === 'air' && r.took && !r.land) { r.air = Math.max(r.air, S.airT); r.top = Math.max(r.top, S.p.length() - W.heightAt(S.planet, S.p.clone().normalize())); }
      if (S.mode !== 'air' && was === 'air' && r.took && !r.land) { r.land = m.t - m0.t; const f = m0.route.bowl; r.inBowl = !f || S.planet.radius * Math.acos(clamp(dirAt(S).dot(f.c), -1, 1)) < f.r - .15; r.nz = S.n.dot(dirAt(S)); }
      if (r.land && S.mode === 'ground') { after += DT; if (after > .5) { r.ok = true; break; } } was = S.mode;
    }
    if (r.grind && !r.bail) r.ok = true; r.v = S.v.length(); return r;
  }
  use(name) { this.recent.push(name); if (this.recent.length > 14) this.recent.shift(); }
  fresh01(name) { let s = 1; this.recent.forEach((n, i) => { if (n === name) s *= .25 + .5 * (1 - (i + 1) / this.recent.length); }); return s; }
  // what could he do with this much air?
  *airPlans(air, vert) {
    const R = this.rnd, out = [], add = (g, w) => out.push([{ air: [], ...g }, w]); const tricks = air > .62 ? ['kickflip', 'heelflip', 'treflip', 'hardflip', 'shove'] : ['kickflip', 'shove'], spins = air > 1.5 ? [0, 1, -1, 2, -2, 3, -3] : air > .85 ? [0, 1, -1, 2, -2] : [0, 1, -1];
    for (const s of spins) { const ev = Array.from({ length: Math.abs(s) }, (_, i) => ({ t: .03 + i * .02, ev: SPIN(Math.sign(s)) }));
      add({ air: ev, spin: s, trick: '' }, .5); if (air > .55) for (const h of ['grabL', 'grabR']) add({ air: ev, spin: s, trick: '', grab: [air * .22, air * .72, h] }, 1.5);
      for (const t of tricks) { if (air < .8 && s) continue; add({ air: ev.concat({ t: .05 + (Math.abs(s) ? .02 : 0), ev: late(t) }), spin: s, trick: t }, 1.2); if (air > 1.35) add({ air: ev.concat({ t: .05, ev: late(t) }), spin: s, trick: t, grab: [.05 + .62, air - .32, R() < .5 ? 'grabL' : 'grabR'] }, 2); } }
    for (const o of out) o[2] = o[1] * this.fresh01(nameOf(o[0])) * this.fresh01(o[0].trick || 'g') * (.6 + .8 * R()); out.sort((a, b) => b[2] - a[2]); for (const o of out) yield o;
  }
  // thinking is spread over frames: each yield is one imagined run
  *think() {
    const S = this.S, m = this.m, R = this.rnd, lead = .22; if (S.mode !== 'ground' && S.mode !== 'grind') return;
    // where he will be when he has made up his mind
    const F = this.imagine0(lead); if (!F) return; yield; const { S: A, m: M } = F, T0 = M.t;
    if (A.mode === 'grind') { // ride it, then pop off near the end
      const base = this.imagine(A, M, null, 6); yield; const end = base.took || base.land || 0; if (!end || base.bail) { if (!base.bail) return; }
      const opts = []; for (const [t, w] of FLAT) for (const s of [0, 0, 1, -1]) opts.push([t, s, w * this.fresh01('out' + t) * (.5 + R()) * (s ? .6 : 1)]); opts.sort((a, b) => b[2] - a[2]); const tEnd = clamp((base.took || 1) - .10, .05, 5);
      for (const [t, s] of opts.slice(0, 9)) { const g = { pop: pop(t), popAt: T0 + tEnd, spin: s, trick: t, air: [], n: 0 }; const r = this.imagine(A, M, g, tEnd + 3.2); yield; if (r.ok && !r.bail && r.took) { this.use('out' + t); return this.commit(g, 'out ' + t, r); } } return;
    }
    if (A.mode !== 'ground') return;
    const free = this.imagine(A, M, null, 2.6); yield; const stop = M.route.stops ? M.route.stops[M.i % M.route.stops.length] : null;
    // a rail coming up
    if (stop && stop.rail !== undefined) {
      const up = dirAt(A), rl = A.planet.rails[stop.rail], first = stop.d, dist = A.planet.radius * Math.acos(clamp(up.dot(first), -1, 1)), v = A.v.length(); if (dist > 4 && dist / Math.max(v, 1) < 1.75 && !free.bail) {
        const best = []; const hang = 1.05 * 7.4 * 2 / A.planet.gravity, tr = R() < .62 ? ['kickflip', 'heelflip', 'treflip', 'shove', 'hardflip', 'ollie'] : ['ollie', 'kickflip', 'shove'];
        for (let k = 0; k < 9; k++) for (const t of k < 1 ? tr.slice(0, 1) : [tr[k % tr.length], 'ollie']) { const at = clamp(dist / v - hang * (.95 - .085 * k), .02, 1.7), g = { pop: pop(t), popAt: T0 + at, spin: 0, trick: t, air: [], n: 0, hold: [null, null, 'U', 'D'][Math.floor(R() * 4)] }; const r = this.imagine(A, M, g, at + 1.7); yield; if (r.grind && r.grind.rl === rl && !r.bail) best.push([this.fresh01('in' + t) * (t === 'ollie' ? .5 : 1.2) * (.7 + R() * .6), g, r, t]); if (best.length > 3) break; }
        if (best.length) { best.sort((a, b) => b[0] - a[0]); const [, g, r, t] = best[0]; this.use('in' + t); return this.commit(g, 'into rail ' + t, r); }
      } if (dist / Math.max(v, 1) < 2.4) return;
    }
    // the ground is about to run out: that is what ramps are for
    if (free.took && free.took < 1.5 && free.air > .42) {
      if (free.took > .9) return; let n = 0, alt = null; for (const [g, w] of this.airPlans(free.air, free.top > 2)) { g.n = 0; const r = this.imagine(A, M, g, free.took + free.air + 1.3); yield; const good = r.ok && !r.bail && r.v > 1.5 && r.inBowl; if (good) { this.use(nameOf(g)); if (g.trick) this.use(g.trick); return this.commit(g, 'air ' + nameOf(g), r); } if (++n > 16) break; }
      return;
    }
    // flat ground: something for the hands and feet to do
    if (!free.took && M.t - (this.lastTrick || 0) > (M.route.gap ?? 2.2) && A.v.length() > 5 && !free.bail && !(M.route.bowl)) {
      const opts = []; for (const [t, w] of FLAT) for (const s of [0, 0, 1, -1, 2]) for (const nose of [0, 0, 1]) opts.push([t, s, nose, w * this.fresh01('f' + t) * (.4 + R()) * (s ? .55 : 1) * (nose ? .6 : 1)]); opts.sort((a, b) => b[3] - a[3]);
      for (const [t, s, nose] of opts.slice(0, 7)) { const g = { pop: pop(t, nose), nose, popAt: T0 + .18, spin: s, trick: t, air: [], n: 0 }; const r = this.imagine(A, M, g, 2.6); yield; if (r.ok && !r.bail && !r.grind) { this.use('f' + t); return this.commit(g, 'flat ' + nameOf(g), r); } }
    }
  }
  imagine0(secs) { const S = copyOf(this.S), m = copyMem(this.m); m.plan = null; for (let i = 0; i < secs * 120; i++) { ride(S, m); if (S.mode === 'bail' || S.mode === 'air') return null; } S.events.length = 0; return { S, m }; }
  commit(g, name, r) { this.next = { g, name, r }; this.m.plan = { ...g, n: 0 }; this.lastTrick = this.m.t + (r.land || r.took || 0); this.count++; this.log.push([+this.m.t.toFixed(2), name, r.pieces.join(' + '), 'air ' + r.air.toFixed(2), 'top ' + r.top.toFixed(1)]); if (this.log.length > 400) this.log.shift(); }
  step(budget) {
    const S = this.S, m = this.m; ride(S, m);
    if (!m.plan && !this.job && S.mode !== 'air' && S.mode !== 'bail') { if ((this.wait = (this.wait || 0) - DT) <= 0) { this.job = this.think(); this.wait = .12; } }
    if (S.mode === 'bail' && m.plan) { m.plan = null; } if (S.mode === 'air' || S.mode === 'bail') this.job = null;
    this.slow = S.mode === 'ground' && S.v.length() < 1.2 ? this.slow + DT : 0;
  }
  // call once a frame with how many imagined runs he may have
  mull(n) { while (this.job && n-- > 0) { const r = this.job.next(); if (r.done) this.job = null; } }
}

// ------------------------------------------------------------- places worth skating
const LL = W.dirLL, P = Object.fromEntries(W.PLANETS.map(p => [p.id, p])), feat = (p, type, i = 0) => p.feats.filter(f => f.type === type)[i];
const at = (p, f, x, y) => W.localToDir(f, p.radius, x, y, new V3());
const through = (p, f, back, v, after = 5, r = 3, y = 0) => [{ d: at(p, f, -back, y), r: 4, v }, { d: at(p, f, f.L ? f.L : 0, y), from: at(p, f, -back, y), r: 1.5, v }];
// a rail as two stops: line up, then ride at its near end
function railStops(p, i, v, flip) { const r = p.rails[i], a = r.pts[0].clone().normalize(), b = r.pts[r.pts.length - 1].clone().normalize(), [s, e] = flip ? [b, a] : [a, b], L = tang(e.clone().sub(s), s).normalize(), pre = s.clone().multiplyScalar(p.radius).addScaledVector(L, -13).normalize(); return [{ d: pre, r: 4, v }, { d: s.clone().multiplyScalar(p.radius).addScaledVector(L, .8).normalize(), from: pre, r: 1.6, v, rail: i }, { d: e.clone().multiplyScalar(p.radius).addScaledVector(L, 5).normalize(), from: s, r: 3, v }]; }
export const SPOTS = {
  pool: { p: P.ossuary, bowl: ['bowl', 0], v: 11.5, offs: [.42, -.3, .55, .25, -.5, -.35, .6] },
  kidney: { p: P.ossuary, bowl: ['bowl', 1], v: 10, offs: [.5, .35, -.45, .3, -.6] },
  basin: { p: P.hush, bowl: ['bowl', 0], v: 18.5, offs: [.35, .5, -.3, .42, -.5, .28] },
  crater: { p: P.cinder, bowl: ['bowl', 0], v: 14, offs: [.45, -.35, .3, .55, -.42] },
  ring: { p: P.prism, pipe: ['ringpipe', 0], v: 11.5, way: 1, leads: [15, 19, 13, 23, 17] },
  snake: { p: P.cinder, snake: ['snake', 0], v: 9, sway: [1.9, .5] }
};
export function openSpot(brain, id, rnd) {
  const s = SPOTS[id], p = s.p; if (s.bowl) { const f = feat(p, ...s.bowl), a = rnd() * 6.28; brain.place(p, at(p, f, Math.cos(a) * f.r * .36, Math.sin(a) * f.r * .36), at(p, f, -Math.cos(a) * 3, -Math.sin(a) * 3).sub(at(p, f, Math.cos(a) * 3, Math.sin(a) * 3)), 7, { bowl: f, offs: s.offs, v: s.v }); }
  else if (s.pipe) { const lo = rnd() * 6.28; brain.place(p, new V3(Math.cos(lo), 0, Math.sin(lo)), new V3(-Math.sin(lo), .35, Math.cos(lo)), 9, { pipe: feat(p, 'ringpipe'), way: s.way, leads: s.leads, v: s.v }); }
  else if (s.snake) { const f = feat(p, 'snake'); brain.place(p, f.path[4], f.path[10].clone().sub(f.path[4]), 5, { snake: f, v: s.v, sway: s.sway }); }
}
// the line he will really take, for keeping trees and stones out of it
export function trace(r, secs = 60) { const b = new Brain(SK.create(r.p), () => .5), out = []; openRoute(b, r); const S = b.S; let last = null; for (let i = 0; i < secs * 120 && !b.m.done; i++) { ride(S, b.m); S.events.length = 0; if (!last || last.distanceTo(S.p) > 2.5) { last = S.p.clone(); out.push(last.clone().normalize()); } } return out; }
export function openRoute(brain, r) { brain.place(r.p, r.start || r.stops[0].d, r.fwd || r.stops[1].d.clone().sub(r.stops[0].d), r.v0 || 7, { stops: r.stops, loop: r.loop, gap: r.gap }); }
export const ROUTES = {
  plaza: () => { const p = P.vesper; return { p, loop: true, gap: 1.6, stops: [...railStops(p, 0, 10), ...through(p, feat(p, 'kicker', 0), 14, 11), ...railStops(p, 1, 10.5), ...through(p, feat(p, 'spine', 0), 14, 11), ...railStops(p, 3, 10.5), ...railStops(p, 2, 10, true)] }; },
  banks: () => { const p = P.vesper, a = feat(p, 'bank', 0), b = feat(p, 'bank', 1); return { p, loop: true, gap: 2, stops: [{ d: at(p, b, 6, .5), from: at(p, a, -6, .5), r: 2.5, v: 10 }, { d: at(p, a, 6, -.5), from: at(p, b, -6, -.5), r: 2.5, v: 10 }], start: at(p, a, -8, 0), fwd: at(p, b, 0, 0).sub(at(p, a, 0, 0)) }; },
  quarters: () => { const p = P.vesper, a = feat(p, 'quarter', 0), b = feat(p, 'quarter', 1); return { p, loop: true, gap: 3, stops: [{ d: at(p, b, 4.4, 1), r: 1.5, v: 11 }, { d: at(p, a, 4.4, -1), r: 1.5, v: 11 }], start: at(p, a, -6, 0), fwd: at(p, b, 0, 0).sub(at(p, a, 0, 0)) }; },
  bomb: () => { const p = P.hush, k = [0, 1, 2].map(i => feat(p, 'kicker', i)); return { p, gap: 2.4, v0: 7, stops: [{ d: LL(84, 0), r: 5, v: 12 }, ...k.flatMap(f => through(p, f, 16, 40)), { d: LL(20, 0), r: 9, v: 40 }, { d: LL(4, 4), r: 9, v: 40 }], start: LL(87, 0), fwd: LL(80, 0).sub(LL(87, 0)) }; },
  hushRails: () => { const p = P.hush; return { p, gap: 2, v0: 7, stops: [...railStops(p, 0, 12), ...railStops(p, 1, 14), { d: LL(38, 58), r: 8, v: 30 }], start: LL(86, 60), fwd: LL(80, 60).sub(LL(86, 60)) }; }
};
