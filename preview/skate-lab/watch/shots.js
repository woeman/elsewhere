// The filmer. Each shot takes the camera, the time step, what the skater is doing and whether
// the picture has just cut, and puts the camera somewhere a person with a camera would.
import * as THREE from '../../pale-ski/vendor/three.module.min.js';
import { V } from './look.js';
const C = window.SkateCore, clamp = C.clamp, v3 = (x = 0, y = 0, z = 0) => new THREE.Vector3(x, y, z), UP = v3(0, 1, 0);
const ease = (a, b, r, dt) => a + (b - a) * (1 - Math.exp(-r * dt));
const st = { pos: v3(), look: v3(), fov: 50, roll: 0, d: 1, dir: v3(0, 0, 1), lift: 0, t: 0, seed: 0 };
export const camState = st;
function floorAt(p) { let h = 0; const P = window.SkatePark; for (const [a, b] of [[0, 0], [.22, 0], [-.22, 0], [0, .22], [0, -.22]]) h = Math.max(h, C.surface(P, -p.x + a, p.z + b)); return h; }
function settle(cam, dt, cut, want, look, fov, view, o = {}) {
  const f = floorAt(want) + (o.floor ?? .13); if (want.y < f) want.y = f;
  want.z = clamp(want.z, -40, 32.4); if (cut) { st.pos.copy(want); st.look.copy(look); st.fov = fov; st.t = 0; } else { const r = o.follow ?? 9, l = o.aim ?? 9; st.pos.x = ease(st.pos.x, want.x, r, dt); st.pos.y = ease(st.pos.y, want.y, Math.min(r, 7), dt); st.pos.z = ease(st.pos.z, want.z, r, dt); st.look.x = ease(st.look.x, look.x, l, dt); st.look.y = ease(st.look.y, look.y, l * .8, dt); st.look.z = ease(st.look.z, look.z, l, dt); st.fov = ease(st.fov, fov, 4, dt); }
  st.t += dt; const f2 = floorAt(st.pos) + .1; if (st.pos.y < f2) st.pos.y = f2;
  // a hand, not a machine
  const h = o.hand ?? 1, t = st.t + st.seed, w = (a, b) => Math.sin(t * a + b) * .6 + Math.sin(t * a * 2.3 + b * 2) * .4; cam.up.copy(UP); cam.position.copy(st.pos).add(v3(w(1.7, 0) * .012, w(2.1, 2) * .012, w(1.3, 4) * .012).multiplyScalar(h)); cam.lookAt(st.look.x + w(1.1, 1) * .02 * h, st.look.y + w(1.5, 3) * .018 * h, st.look.z); view.fov = st.fov; view.roll = (o.roll || 0) + w(.9, 5) * .008 * h; view.fish = o.fish || 0; view.aper = o.aper || 0; view.focus = st.pos.distanceTo(o.on || look);
}
// d is the way the run is going, north 1 or south -1. side 1 is his right.
const lineDir = (I, d) => { const w = v3(I.fwd.x, 0, I.fwd.z); if (w.z * d < 0 || !I.s) w.multiplyScalar(-1); w.z = d * Math.max(.55, Math.abs(w.z)); return w.normalize(); };
const follow = (o) => Object.assign((cam, dt, I, cut, view) => { const d = o.d || 1; if (cut) st.dir.copy(lineDir(I, d)); st.dir.lerp(lineDir(I, d), 1 - Math.exp(-3 * dt)).normalize(); const D = st.dir, R = v3(-D.z, 0, D.x), s = o.side || 1, sp = clamp(I.s.v / 8, 0, 1), base = I.pos.clone(); base.y = I.s.mode === 'air' ? base.y * .55 + st.lift * .45 : base.y; if (cut) st.lift = I.pos.y; st.lift = ease(st.lift, I.pos.y, 5, dt); const k = st.t * (o.drift || 0);
  const want = base.clone().addScaledVector(D, (o.back || 0) + k).addScaledVector(R, s * (o.out || 0)); want.y = Math.max(0, base.y - .09) * (o.ride ?? .75) + (o.h || .4); const look = I.pos.clone().addScaledVector(D, o.ahead || 0).addScaledVector(R, s * (o.across || 0)); look.y = I.pos.y * (o.rise ?? .85) + (o.eye ?? .45);
  settle(cam, dt, cut, want, look, (o.fov || 55) + 6 * sp * (o.rush ?? 1), view, { fish: o.fish, follow: o.stiff || 11, aim: o.aim || 12, hand: o.hand ?? 1, roll: (o.roll || 0) * s, aper: o.aper, on: I.pos }); }, { where: (x, y, z) => [x + (o.side || 1) * (o.out || 0) * (o.d || 1), (o.h || .4) + y * (o.ride ?? .75), z + (o.d || 1) * (o.back || 0)] });
export const shots = {
  // the skate-video lens: a hand's width off the ground, a board's length away
  fish: (d, side) => follow({ d, side, back: -.75, out: 1.32, h: .20, eye: .50, ahead: .12, fov: 84, fish: .62, stiff: 14, aim: 13, ride: .85, roll: .03 }),
  feet: (d, side) => follow({ d, side, back: -.12, out: 1.16, h: .13, eye: .27, ahead: .04, fov: 70, fish: .4, stiff: 17, aim: 16, ride: .92, rise: .95, rush: .3 }),
  tail: (d, side) => follow({ d, side, back: -2.35, out: .55, h: .42, eye: .55, ahead: .8, fov: 66, fish: .3, ride: .7 }),
  lead: (d, side) => follow({ d, side, back: 2.5, out: .95, h: .30, eye: .56, ahead: -.1, fov: 58, fish: .2, stiff: 12, ride: .8 }),
  dolly: (d, side) => follow({ d, side, back: .15, out: 4.1, h: .62, eye: .62, ahead: .55, fov: 36, ride: .45, hand: .5, aper: .55, rush: .4, stiff: 8 }),
  long: (d, side) => follow({ d, side, back: 1.2, out: 6.6, h: 1.05, eye: .7, ahead: .7, fov: 27, ride: .3, hand: .5, aper: .8, rush: .3, stiff: 6 }),
  chase: (d, side) => follow({ d, side, back: -3.1, out: .95, h: 1.0, eye: .72, ahead: 1.5, fov: 50, ride: .7, hand: .7, stiff: 7 }),
  drone: (d, side) => follow({ d, side, back: -3.7, out: 1.7, h: 3.0, eye: .3, ahead: 1.7, fov: 48, ride: .4, hand: .35, stiff: 4, aim: 5 }),
  over: (d, side) => follow({ d, side, back: -.4, out: .7, h: 3.55, eye: 0, ahead: .5, fov: 54, ride: .3, hand: .3, stiff: 5, aim: 7 }),
  // left standing while he goes past: place and height, zooming to keep him about the same size
  stand: (x, y, z, o = {}) => Object.assign((cam, dt, I, cut, view) => { const p = V(x, y, z), off = v3(p.x - I.pos.x, 0, p.z - I.pos.z), near = off.length(); if (near < 1.4) p.addScaledVector(near > .01 ? off.divideScalar(near) : v3(1, 0, 0), 1.4 - near); const dist = p.distanceTo(I.pos), size = o.size || 2.5, fov = clamp(2 * Math.atan(size / 2 / dist) * 180 / Math.PI, o.min || 14, o.max || 74), look = I.pos.clone().addScaledVector(I.vel, o.lead ?? .04); { const e = o.eye ?? .55; look.y = I.pos.y * (I.s.y > .7 ? 1 : .86); look.addScaledVector(I.nrm, e); } if (o.push) p.addScaledVector(look.clone().sub(p).setY(0).normalize(), st.t * o.push); settle(cam, dt, cut, p, look, fov, view, { follow: 20, aim: o.aim || 8, hand: o.hand ?? .7, fish: o.fish || 0, aper: dist > 3.4 ? o.aper ?? .6 : 0, floor: o.floor, on: I.pos }); }, { where: () => [x, y, z], still: true }),
  // a slow look at where we are
  drift: (a, b, la, lb, secs, fov = 46) => (cam, dt, I, cut, view) => { const t = st.t, u = clamp(t / secs, 0, 1), e = u * u * (3 - 2 * u) * .35 + u * .65; settle(cam, dt, cut, V(...a).lerp(V(...b), e), V(...la).lerp(V(...lb), e), fov, view, { follow: 60, aim: 60, hand: .25, aper: 0 }); }
};

// Could a camera there see him there? Walks the line between, over everything solid.
const solid = (x, z) => { const P = window.SkatePark; for (const q of P.quarters) { const d = (z - q.toe) * q.dir - C.quarterLength(q); if (Math.abs(x - q.x) < q.width / 2 && d > 0 && d < 1.15) return C.quarterProfile(q, 9).h; } if (Math.abs(x) < 9.3 && z > 33) return 4.4; return C.surface(P, x, z); };
export function sees(fn, path) {
  if (!path.length) return 1; let ok = 0;
  for (const [x, y, z] of path) { const [cx, cy, cz] = fn.where(x, y, z); let clear = cy > solid(cx, cz) + .02 && cz < 33 && Math.abs(cx) < 13 ? 1 : 0; for (let i = 1; i < 14 && clear; i++) { const u = i / 14, h = solid(cx + (x - cx) * u, cz + (z - cz) * u); if (h > cy + (y + .22 - cy) * u) clear = 0; } for (const r of window.SkatePark.rails) if (clear > 0 && Math.abs(cx - r.x) < .5 && cz > r.start - .5 && cz < r.end + .5 && cy < r.height + .35) clear = .2; if (clear && fn.still) { const r = Math.hypot(cx - x, cz - z); if (r > 13) clear = 0; if (r < 1.15) clear = -1.5; } ok += clear; }
  return ok / path.length;
}
