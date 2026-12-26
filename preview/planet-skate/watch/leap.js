// The Gyre leap: off a lit ramp on one planet and down onto another. The sums are the game's own
// (tryGyre, startGyre and stepGyre in js/main.js), so he goes where a player would go.
const THREE = window.THREE, V3 = THREE.Vector3, W = window.SkateWorld, SK = window.SkateSkater, DT = 1 / 120, clamp = (v, a, b) => v < a ? a : v > b ? b : v;
// a ramp and a moment when the next world hangs over the end of it
export function windowFor(A, B) {
  const ca = new V3(), cb = new V3(); let best = null, bs = -1e9; for (const f of A.feats) { if (!f.gyre) continue; const lip = W.localToDir(f, A.radius, f.L, 0, new V3()), fwd = W.localToDir(f, A.radius, f.L + 4, 0, new V3()).sub(lip).normalize(), at = lip.clone().multiplyScalar(A.radius); for (let t = 0; t < 4000; t += 1) { if (W.gapBetween(A, B, t) > W.LAUNCH_WINDOW) continue; W.orbitPos(A, t, ca); W.orbitPos(B, t, cb); const r = cb.clone().sub(ca).sub(at).normalize(), el = r.dot(lip), ah = r.dot(fwd), sun = -ca.clone().normalize().dot(lip); if (el < .28 || el > .93) continue; const s = ah * 1.6 - Math.abs(el - .6) - Math.abs(sun - .3) * .8 - W.gapBetween(A, B, t) / 300; if (s > bs) { bs = s; best = { f, t, s }; } } } return best;
}
export function leaper(brain) {
  const g = { on: false, to: null }, up = new V3(), pos = new V3(), prev = new V3(), dir = new V3();
  g.aim = (B, plan) => { g.to = B; g.plan = plan; g.on = false; g.landed = 0; };
  g.step = () => {
    const S = brain.S; if (!g.to) return false;
    if (S.mode !== 'gyre') { const L = S.launch; if (S.mode === 'air' && L && !L.checked && L.gyre && L.rise > 2.5) { L.checked = true; const A = S.planet, B = g.to, wp = A.center.clone().add(S.p), n = wp.clone().sub(B.center).normalize(), m0 = S.v.clone(); if (m0.length() > 40) m0.setLength(40); g.T = clamp(1.5 + W.gapBetween(A, B, g.when) / 55, 1.9, 4.2); Object.assign(g, { on: true, A, B, t: 0, S0: S.p.clone(), up0: S.p.clone().normalize(), m0: m0.multiplyScalar(g.T * .9), n, E: n.clone().multiplyScalar(W.heightAt(B, n) + 1.2) }); S.mode = 'gyre'; pos.copy(wp); brain.m.plan = null; brain.job = null; for (let i = 0; i < Math.abs(g.plan.spin); i++) SK.handle(S, { type: 'spin', dir: Math.sign(g.plan.spin) }); SK.handle(S, { type: 'trickKey', trick: g.plan.trick }); } else return false; }
    g.t += DT; const s = Math.min(1, g.t / g.T), s2 = s * s, s3 = s2 * s; prev.copy(pos); pos.copy(g.A.center).add(g.S0).multiplyScalar(2 * s3 - 3 * s2 + 1).addScaledVector(g.m0, s3 - 2 * s2 + s).addScaledVector(g.B.center.clone().add(g.E), -2 * s3 + 3 * s2).addScaledVector(g.n, -9 * g.T * (s3 - s2)); if (g.t > DT * 1.5) dir.subVectors(pos, prev).normalize(); S.v.copy(dir).multiplyScalar(prev.distanceTo(pos) / DT);
    const k = s * s * (3 - 2 * s); up.copy(pos).sub(g.A.center).normalize().lerp(prev.copy(pos).sub(g.B.center).normalize(), k).normalize(); prev.copy(pos); S.p.copy(pos).sub(S.planet.center); S.n.copy(up); const grab = g.t > .8 && g.t < g.T - .5 ? 1 : 0; SK.airExtras(S, DT, { spinAxis: 0, grabL: g.plan.grab === 'L' ? grab : 0, grabR: g.plan.grab === 'R' ? grab : 0 }, up); S.airT += DT;
    if (s >= 1) { const B = g.B; S.planet = B; S.p.copy(pos).sub(B.center); const d = S.p.clone().normalize(), t = dir.clone().addScaledVector(d, -dir.dot(d)); if (t.lengthSq() < 1e-4) t.copy(S.f); t.normalize(); const back = S.f.dot(t) < 0; S.f.copy(t); if (back) S.f.negate(); S.v.copy(t).multiplyScalar(10).addScaledVector(d, -4); S.mode = 'air'; S.launch = { checked: true }; S.gyreDone = true; g.on = false; g.to = null; g.landed = 1; const stop = d.clone().multiplyScalar(B.radius).addScaledVector(t, B.radius * .9).normalize(), far = d.clone().multiplyScalar(-1).addScaledVector(t, .4).normalize(); brain.m = Object.assign(brain.fresh({ stops: [{ d: stop, r: 6, v: 11 }, { d: far, r: 6, v: 11 }], loop: true, gap: 1.2 }), {}); }
    return true;
  };
  return g;
}
