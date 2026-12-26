// The Commuter on a board, drawn from a recording of the game's own physics.
// Because the film runs a moment behind the skating, he can see what is coming: knees go before
// the pop, feet go looking for the bolts before the landing.
import * as THREE from '../../pale-ski/vendor/three.module.min.js';
import { GLTFLoader } from '../../pale-ski/vendor/GLTFLoader.js';
import { V, U } from './look.js';
const C = window.SkateCore, clamp = C.clamp, wrap = C.wrap, PI = Math.PI;
const sm = x => { x = clamp(x, 0, 1); return x * x * (3 - 2 * x); }, mix = (a, b, t) => a + (b - a) * t, bump = (x, a, b, c) => sm((x - a) / (b - a)) * (1 - sm((x - b) / (c - b)));
const v3 = (x = 0, y = 0, z = 0) => new THREE.Vector3(x, y, z), qx = a => new THREE.Quaternion().setFromAxisAngle(v3(1, 0, 0), a), qy = a => new THREE.Quaternion().setFromAxisAngle(v3(0, 1, 0), a), qz = a => new THREE.Quaternion().setFromAxisAngle(v3(0, 0, 1), a);
export const SKIN = m => { const old = m.onBeforeCompile; m.onBeforeCompile = (s, r) => { old && old.call(m, s, r); if (/Flannel/.test(m.name)) { s.uniforms.uMid = U.uMid; s.uniforms.uHor = U.uHor; s.fragmentShader = s.fragmentShader.replace('#include <common>', '#include <common>\nuniform vec3 uMid,uHor;').replace('#include <emissivemap_fragment>', '#include <emissivemap_fragment>\ntotalEmissiveRadiance+=max(diffuseColor.rgb,vec3(.02,.05,.055))*(uMid+uHor)*.16;'); } s.fragmentShader = s.fragmentShader.replace('#include <dithering_fragment>', '#include <dithering_fragment>\nif(!(gl_FragColor.r+gl_FragColor.g+gl_FragColor.b<1e5))gl_FragColor.rgb=vec3(.1);gl_FragColor=vec4(min(gl_FragColor.rgb,vec3(24.)),.5);'); }; m.customProgramCacheKey = (k => () => k + 'skin' + m.type + (/Flannel/.test(m.name) ? 'f' : ''))(old ? old.toString().length : 0); return m; };

// ------------------------------------------------------------------ the recording
export class Tape {
  constructor(n = 4200) { this.n = n; this.a = []; for (let i = 0; i < n; i++) this.a.push({ t: -1 }); this.head = 0; this.count = 0; this.ev = []; this.last = null; this.steer = 0; this.rx = 0; this.ry = 0; this.fakie = 0; this.revert = 0; this.jump = true; }
  cut() { this.jump = true; }
  add(s, g, steer, ry) {
    const f = this.a[this.head], L = this.last; this.head = (this.head + 1) % this.n; this.count = Math.min(this.n, this.count + 1);
    const T = f.t = (this.time = (this.time || 0) + C.DT); this.steer += (steer - this.steer) * .06; this.ry += (ry - this.ry) * .08;
    f.x = s.x; f.y = s.y; f.z = s.z; f.v = s.v; f.vy = s.vy; f.mode = s.mode; f.air = s.air; f.flip = s.flip; f.steer = this.steer; f.ry = this.ry; f.grindId = s.grindId; f.qa = s.quarterAir ? s.quarterAir.duration : 0; f.qdir = s.quarterAir ? s.quarterAir.q.dir : 0;
    const tele = this.jump || !L || Math.hypot(L.x - s.x, L.z - s.z) > .45; f.cut = tele; this.jump = false;
    const E = (k, o) => { this.ev.push({ k, t: T, ...o }); if (this.ev.length > 260) this.ev.shift(); };
    if (tele) { this.fakie = 0; this.off = 0; this.turn = 0; E('cut'); }
    else {
      // the core turns him round when he rolls back down; a skater just rides it out fakie
      const dy = wrap(s.yaw - this.rawYaw); if (Math.abs(dy) > 1.2) { this.fakie = this.fakie ? 0 : 1; this.off = wrap(this.off - dy); this.turnAt = T; }
      if (s.mode !== L.mode) {
        if (s.mode === 'air') { const popped = !!s.flip && !s.quarterAir; E(popped ? 'pop' : s.quarterAir ? 'launch' : 'drop', { trick: s.flip, from: L.mode, dur: s.quarterAir?.duration, dir: s.quarterAir?.q.dir }); }
        if (L.mode === 'air' && s.mode === 'roll') E('land', { vy: L.vy, h: s.y }); if (s.mode === 'grind') E('lock', { x0: L.x, y0: L.y }); if (s.mode === 'bail') E('bail', { from: L.mode, v: s.v / .3, x: s.x, y: s.y, z: s.z, yaw: s.yaw });
      }
      if (s.fx === 'Push' && s.eventId !== this.eid) E('push');
    }
    this.eid = s.eventId; this.rawYaw = s.yaw;
    // out of fakie with a quick revert once he is on the flat
    if (this.off && s.mode === 'roll' && T - this.turnAt > .55 && !C.quarterAt(window.SkatePark, s.x, s.z)) { if (!this.turning) { this.turning = T; this.from = this.off; E('revert'); } const u = sm((T - this.turning) / .42); this.off = this.from * (1 - u); if (u >= 1) { this.off = 0; this.turning = 0; this.fakie = 0; } } else if (this.turning) { this.off *= .97; if (Math.abs(this.off) < .02) { this.off = 0; this.turning = 0; } }
    f.yaw = s.yaw + this.off; this.last = { x: s.x, y: s.y, z: s.z, vy: s.vy, mode: s.mode }; return f;
  }
  at(t, out) {
    const n = this.n, newest = this.a[(this.head - 1 + n) % n]; let k = Math.floor((newest.t - t) / C.DT); k = clamp(k, 0, this.count - 2);
    const b = this.a[(this.head - 1 - k + 2 * n) % n], a = this.a[(this.head - 2 - k + 2 * n) % n], u = b.cut ? 1 : clamp((t - a.t) / C.DT, 0, 1);
    Object.assign(out, b); if (!b.cut) for (const q of ['x', 'y', 'z', 'v', 'vy', 'steer', 'ry']) out[q] = mix(a[q], b[q], u); if (!b.cut) out.yaw = a.yaw + wrap(b.yaw - a.yaw) * u; if (a.mode === b.mode) out.air = mix(a.air, b.air, u); out.t = t; return out;
  }
  prev(k, t) { for (let i = this.ev.length - 1; i >= 0; i--) { const e = this.ev[i]; if (e.t <= t) { if (k.includes(e.k)) return e; if (e.k === 'cut') return null; } } return null; }
  next(k, t) { for (const e of this.ev) if (e.t > t) { if (e.k === 'cut') return null; if (k.includes(e.k)) return e; } return null; }
}

// ------------------------------------------------------------------ the board
export function board() {
  const g = new THREE.Group(), L = .93, W = .252, N = 56, K = 14, th = .0125, kick = .29, pos = [], nor = [], uv = [], ix = [], bp = [], bn = [], buv = [], bix = [], ep = [], ec = [], eix = [], en = [];
  const half = u => { const e = L / 2 - W / 2 * .92, a = Math.max(0, (Math.abs(u) - e) / (L / 2 - e)); return W / 2 * Math.pow(Math.max(0, 1 - Math.pow(a, 2.35)), 1 / 2.35) * (1 - .035 * Math.pow(Math.abs(u) / (L / 2), 2)); };
  const rise = (u, w) => { const a = Math.max(0, Math.abs(u) - kick), k = u > 0 ? .40 : .37; return (a < .05 ? a * a / .1 * k * 2 : (a - .025) * k * 2 * .5 + .0 + (a - .05) * k * .0) + .009 * Math.pow(w / (W / 2), 2) * (Math.abs(u) < kick + .04 ? 1 : .6); };
  for (let i = 0; i <= N; i++) { const s = i / N * 2 - 1, u = L / 2 * Math.sign(s) * (1 - Math.pow(1 - Math.abs(s), 1.35)), h = half(u); for (let j = 0; j <= K; j++) { const w = (j / K * 2 - 1) * h, y = rise(u, w); pos.push(w, y, u); uv.push(w / W + .5, u / L + .5); bp.push(w * .985, y - th, u * .996); buv.push(w / W + .5, u / L + .5); } }
  for (let i = 0; i < N; i++) for (let j = 0; j < K; j++) { const a = i * (K + 1) + j, b = a + 1, c = a + K + 1, d = c + 1; ix.push(a, c, b, b, c, d); bix.push(a, b, c, b, d, c); }
  const mk = (p, t, i) => { const q = new THREE.BufferGeometry(); q.setAttribute('position', new THREE.Float32BufferAttribute(p, 3)); q.setAttribute('uv', new THREE.Float32BufferAttribute(t, 2)); q.setIndex(i); q.computeVertexNormals(); return q; };
  // the ply edge: seven thin layers, one dyed
  const ring = []; for (let i = 0; i <= N; i++) ring.push([i, K]); for (let i = N; i >= 0; i--) ring.push([i, 0]); const plies = [0xc79a62, 0xb98350, 0xd4a970, 0x2aa09a, 0xc79a62, 0xb98350, 0xd2a56a].map(h => new THREE.Color(h)); let k = 0;
  for (let l = 0; l < 7; l++) for (let r = 0; r < ring.length; r++) { const a = ring[r], b = ring[(r + 1) % ring.length], A = (a[0] * (K + 1) + a[1]) * 3, B = (b[0] * (K + 1) + b[1]) * 3, y = (o, f) => mix(pos[o + 1], bp[o + 1], f); for (const [o, f] of [[A, l / 7], [B, l / 7], [B, (l + 1) / 7], [A, (l + 1) / 7]]) { ep.push(mix(pos[o], bp[o], f), y(o, f), mix(pos[o + 2], bp[o + 2], f)); ec.push(plies[l].r, plies[l].g, plies[l].b); } eix.push(k, k + 1, k + 2, k, k + 2, k + 3); k += 4; }
  const eg = new THREE.BufferGeometry(); eg.setAttribute('position', new THREE.Float32BufferAttribute(ep, 3)); eg.setAttribute('color', new THREE.Float32BufferAttribute(ec, 3)); eg.setIndex(eix); eg.computeVertexNormals();
  const cv = (w, h, f) => { const c = document.createElement('canvas'); c.width = w; c.height = h; f(c.getContext('2d'), w, h); const t = new THREE.CanvasTexture(c); t.colorSpace = THREE.SRGBColorSpace; t.anisotropy = 8; return t; };
  const grip = cv(256, 1024, (x, w, h) => { x.fillStyle = '#1b1b1e'; x.fillRect(0, 0, w, h); for (let i = 0; i < 26000; i++) { const q = 20 + Math.random() * 75; x.fillStyle = `rgba(${q},${q},${q + 4},.5)`; x.fillRect(Math.random() * w, Math.random() * h, 1, 1); } x.fillStyle = 'rgba(120,116,110,.10)'; for (const y of [.13, .25, .72, .87]) for (let i = 0; i < 60; i++) { x.beginPath(); x.ellipse(w * (.5 + (Math.random() - .5) * .6), h * (y + (Math.random() - .5) * .08), 4 + Math.random() * 22, 2 + Math.random() * 7, Math.random() * 3, 0, 7); x.fill(); } for (const y of [.5 - .286 / L, .5 + .286 / L]) for (const a of [-1, 1]) for (const b of [-1, 1]) { x.fillStyle = '#c9c4b8'; x.beginPath(); x.arc(w * .5 + a * 26, h * y + b * 24, 5, 0, 7); x.fill(); x.fillStyle = '#444'; x.beginPath(); x.arc(w * .5 + a * 26, h * y + b * 24, 2, 0, 7); x.fill(); } });
  const art = cv(320, 1180, (x, w, h) => { const q = x.createLinearGradient(0, 0, 0, h); q.addColorStop(0, '#14365c'); q.addColorStop(.35, '#1f8a8a'); q.addColorStop(.62, '#f4b24e'); q.addColorStop(1, '#d4413f'); x.fillStyle = q; x.fillRect(0, 0, w, h); const cs = ['#fff0c9', '#f7c257', '#ee7f3f', '#c93a48', '#6d235c', '#25184a']; for (let i = 0; i < 6; i++) { x.fillStyle = cs[5 - i]; x.beginPath(); x.arc(w / 2, h * .5, 250 - i * 38, 0, 7); x.fill(); } x.save(); x.translate(w / 2, h * .5); x.fillStyle = '#25184a'; x.beginPath(); x.ellipse(0, 0, 50, 27, 0, 0, 7); x.fill(); x.fillStyle = '#5fe0d0'; x.beginPath(); x.arc(0, 0, 22, 0, 7); x.fill(); x.fillStyle = '#101'; x.beginPath(); x.arc(0, 0, 11, 0, 7); x.fill(); x.fillStyle = '#fff'; x.beginPath(); x.arc(6, -7, 5, 0, 7); x.fill(); x.restore(); x.strokeStyle = '#fff0c9'; x.lineWidth = 7; for (let i = 0; i < 9; i++) for (const s of [-1, 1]) { x.beginPath(); for (let k = 0; k <= 20; k++) { const u = k / 20, yy = h * .5 + s * (h * .24 + i * 24), xx = u * w; x[k ? 'lineTo' : 'moveTo'](xx, yy + Math.sin(u * 9 + i * .7) * 9); } x.globalAlpha = 1 - i * .1; x.stroke(); } x.globalAlpha = 1; for (let i = 0; i < 90; i++) { x.strokeStyle = `rgba(215,190,150,${.15 + Math.random() * .4})`; x.lineWidth = 1 + Math.random() * 2.5; const yy = h * (.5 + (Math.random() < .5 ? -1 : 1) * Math.random() * .2); x.beginPath(); const xx = Math.random() * w; x.moveTo(xx, yy); x.lineTo(xx + (Math.random() - .5) * 90, yy + (Math.random() - .5) * 16); x.stroke(); } });
  const deck = new THREE.Group(); g.add(deck);
  const put = (geo, m) => { const o = new THREE.Mesh(geo, SKIN(m)); o.castShadow = o.receiveShadow = true; deck.add(o); return o; };
  put(mk(pos, uv, ix), new THREE.MeshStandardMaterial({ map: grip, roughness: .93 })); put(mk(bp, buv, bix), new THREE.MeshPhysicalMaterial({ map: art, roughness: .32, clearcoat: .6, clearcoatRoughness: .25 })); put(eg, new THREE.MeshStandardMaterial({ vertexColors: true, roughness: .6, side: THREE.DoubleSide }));
  const steel = new THREE.MeshStandardMaterial({ color: 0xc9cdd0, roughness: .28, metalness: .95 }), dark = new THREE.MeshStandardMaterial({ color: 0x9aa0a4, roughness: .4, metalness: .9 }), ur = new THREE.MeshStandardMaterial({ color: 0xf2e6c8, roughness: .42 }), hub = new THREE.MeshStandardMaterial({ color: 0xd2453c, roughness: .4 }), bush = new THREE.MeshStandardMaterial({ color: 0xe8a030, roughness: .5 });
  const wheelG = new THREE.LatheGeometry([[0, -.017], [.012, -.017], [.0135, -.0135], [.023, -.0165], [.0285, -.0125], [.0305, -.007], [.0305, .007], [.0285, .0125], [.023, .0165], [.0135, .0135], [.012, .017], [0, .017]].map(p => new THREE.Vector2(p[0], p[1])), 26); wheelG.rotateZ(PI / 2); wheelG.computeVertexNormals();
  const wheels = [];
  for (const s of [-1, 1]) { const T = new THREE.Group(); T.position.set(0, -th, s * .286); deck.add(T); const p = (geo, m, x, y, z, r) => { const o = new THREE.Mesh(geo, SKIN(m)); o.position.set(x, y, z); if (r) o.rotation.set(...r); o.castShadow = true; T.add(o); return o; };
    p(new THREE.BoxGeometry(.055, .008, .082), dark, 0, -.004, 0); p(new THREE.CylinderGeometry(.013, .016, .02, 14), bush, 0, -.021, s * -.006, [s * .35, 0, 0]); p(new THREE.CylinderGeometry(.012, .012, .014, 12), dark, 0, -.036, s * -.012, [s * .35, 0, 0]);
    const ha = p(new THREE.CylinderGeometry(.012, .012, .132, 14), steel, 0, -.050, 0, [0, 0, PI / 2]); ha.scale.set(1.15, 1, .95); p(new THREE.ConeGeometry(.024, .07, 4), steel, 0, -.043, 0, [0, PI / 4, PI]); p(new THREE.CylinderGeometry(.004, .004, .222, 8), dark, 0, -.050, 0, [0, 0, PI / 2]);
    for (const w of [-1, 1]) { const q = new THREE.Group(); q.position.set(w * .092, -.050, 0); T.add(q); const a = new THREE.Mesh(wheelG, SKIN(ur)); a.castShadow = true; q.add(a); const h = new THREE.Mesh(new THREE.CylinderGeometry(.0105, .0105, .0352, 12), SKIN(hub)); h.rotation.z = PI / 2; q.add(h); for (let i = 0; i < 3; i++) { const m = new THREE.Mesh(new THREE.BoxGeometry(.0356, .004, .015), SKIN(dark)); m.rotation.x = i * PI / 3; q.add(m); } wheels.push(q); } }
  // the origin is the deck between the feet; wheels touch .093 below it
  g.userData = { wheels, deck }; return g;
}
export const DECK = .093;

// ------------------------------------------------------------------ the skater
export async function commuter(url) {
  const gltf = await new GLTFLoader().loadAsync(url), m = gltf.scene, B = n => m.getObjectByName(n), S = .9, FS = .475, root = new THREE.Group(); root.add(m); m.scale.setScalar(S);
  const paper = [], tether = [];
  m.traverse(o => { if (!o.isMesh) return; o.frustumCulled = false; o.castShadow = o.receiveShadow = true; if (/FX_/.test(o.name) || /capillaries|Veins/.test(o.material.name)) { o.visible = false; return; } if (/Morning_edition/.test(o.name)) paper.push(o); if (/Tether|Transit/.test(o.name + o.material.name)) { o.castShadow = false; tether.push(o); } o.material = SKIN(o.material); if (o.material.emissiveIntensity > 1) o.material.emissiveIntensity *= .62; if (o.material.map) o.material.map.anisotropy = 8; });
  m.updateMatrixWorld(true); const inv = m.matrixWorld.clone().invert(), R = {}, all = ['Hips', 'Spine', 'Chest', 'Neck', 'commuterHead', 'Robe', 'Tea', 'FootL', 'FootR', 'CurrentL', 'CurrentR', 'GatewayL', 'GatewayR', 'beltR', 'beltL', 'beltwind', 'Nightcap0', 'Nightcap1', 'Nightcap2', 'Nightcap3', 'Newspaper', 'ShoulderL', 'ShoulderR', 'ArmL', 'ArmR', 'ForearmL', 'ForearmR', 'HandL', 'HandR'];
  for (const n of all) { const b = B(n); if (!b) { console.warn('no bone', n); continue; } const M = inv.clone().multiply(b.matrixWorld), p = v3(), q = new THREE.Quaternion(), s = v3(); M.decompose(p, q, s); R[n] = { b, p, q, p0: b.position.clone(), q0: b.quaternion.clone(), s0: b.scale.clone() }; }
  const reach = { up: R.ArmL.p.distanceTo(R.ForearmL.p), lo: R.ForearmL.p.distanceTo(R.HandL.p) };
  const cap = { a: v3(), v: v3(), last: null, vel: v3() }, robe = { a: v3(), v: v3() }, tea = { p: null, v: v3(), tilt: v3() };
  const me = { root, model: m, paperOn: 0 };
  const P = v3(), Q = new THREE.Quaternion(), tmp = v3();

  const foot = (side, pt, yaw, pitch, roll) => { const r = R['Foot' + side], b = r.b, q = new THREE.Quaternion().setFromEuler(new THREE.Euler(pitch, yaw, roll, 'YXZ')); const c0 = v3(side === 'L' ? .345 : -.345, 0, .27), d = r.p.clone().sub(c0).multiplyScalar(FS / S).applyQuaternion(q); b.position.copy(pt).add(d); b.quaternion.copy(q).multiply(r.q0); b.scale.setScalar(FS / S); return b.position.clone(); };
  const seg = (r, dir, parentQ) => { const cur = v3(0, 1, 0).applyQuaternion(parentQ.clone().multiply(r.q0)); const rot = new THREE.Quaternion().setFromUnitVectors(cur, dir); const world = rot.multiply(parentQ.clone().multiply(r.q0)); r.b.quaternion.copy(parentQ.clone().invert().multiply(world)); return world; };
  function arm(side, target, pole, chestP, chestQ, handQ, w) {
    const sh = R['Shoulder' + side], a = R['Arm' + side], f = R['Forearm' + side], h = R['Hand' + side];
    sh.b.quaternion.copy(sh.q0); const sP = sh.p0.clone().applyQuaternion(chestQ).add(chestP), sQ = chestQ.clone().multiply(sh.q0), aP = a.p0.clone().applyQuaternion(sQ).add(sP);
    let to = target.clone().sub(aP), d = clamp(to.length(), .06, (reach.up + reach.lo) * .985); to.normalize(); const cosA = clamp((reach.up ** 2 + d * d - reach.lo ** 2) / (2 * reach.up * d), -1, 1), pp = pole.clone().addScaledVector(to, -pole.dot(to)).normalize(), el = aP.clone().addScaledVector(to, cosA * reach.up).addScaledVector(pp, Math.sqrt(1 - cosA * cosA) * reach.up);
    const aQ = seg(a, el.clone().sub(aP).normalize(), sQ), fQ = seg(f, aP.clone().addScaledVector(to, d).sub(el).normalize(), aQ); h.b.quaternion.copy(h.q0);
    if (w < 1) { a.b.quaternion.slerp(a.q0, 1 - w); f.b.quaternion.slerp(f.q0, 1 - w); }
  }
  const spring = (o, tx, ty, tz, k, c, dt) => { const n = Math.max(1, Math.ceil(dt / .008)), h = dt / n; for (let i = 0; i < n; i++) { o.v.x += ((tx - o.a.x) * k - o.v.x * c) * h; o.v.y += ((ty - o.a.y) * k - o.v.y * c) * h; o.v.z += ((tz - o.a.z) * k - o.v.z * c) * h; o.a.addScaledVector(o.v, h); } };

  // p: hipU hipY hipW (deck space, metres), hipYaw, bow, side lean, chestYaw, headYaw, headPitch, feet, hands
  me.pose = (p, basis, at, dt, wind) => {
    root.matrixAutoUpdate = true; root.position.copy(at); root.quaternion.copy(basis); root.updateMatrixWorld(true);
    const H = R.Hips, Sp = R.Spine, Ch = R.Chest, k = 1 / S;
    H.b.position.set(p.hu * k, p.hy * k, p.hw * k); H.b.quaternion.setFromEuler(new THREE.Euler(p.bow * .35, p.hipYaw, p.lean, 'YXZ'));
    Sp.b.quaternion.setFromEuler(new THREE.Euler(p.bow * .4, p.chestYaw * .4, p.lean2 * .5, 'YXZ')); Ch.b.quaternion.setFromEuler(new THREE.Euler(p.bow * .25, p.chestYaw * .6, p.lean2 * .5, 'YXZ'));
    R.Neck.b.quaternion.setFromEuler(new THREE.Euler(-p.bow * .45 + p.headPitch * .4, p.headYaw * .4, -p.lean2 * .5, 'YXZ')).multiply(R.Neck.q0); R.commuterHead.b.quaternion.setFromEuler(new THREE.Euler(-p.bow * .35 + p.headPitch * .6, p.headYaw * .6, -p.lean2 * .3, 'YXZ')).multiply(R.commuterHead.q0);
    const hQ = H.b.quaternion, spP = Sp.p0.clone().applyQuaternion(hQ).add(H.b.position), spQ = hQ.clone().multiply(Sp.b.quaternion), chP = Ch.p0.clone().applyQuaternion(spQ).add(spP), chQ = spQ.clone().multiply(Ch.b.quaternion);
    const fl = p.fl, fr = p.fr, aL = foot('L', v3(fl.u * k, fl.y * k, fl.w * k), fl.yaw, fl.pitch, fl.roll || 0), aR = foot('R', v3(fr.u * k, fr.y * k, fr.w * k), fr.yaw, fr.pitch, fr.roll || 0);
    // the light tethers: from hem to ankle, whatever is between
    for (const [s, a] of [['L', aL], ['R', aR]]) { const G = R['Gateway' + s], gp = G.p0.clone().applyQuaternion(hQ).add(H.b.position), up = v3(0, .058 * FS / S / .5 * .5, 0), st = a.clone().add(up), d = gp.clone().sub(st), c = R['Current' + s]; c.b.position.copy(st); const L = d.length(); c.b.quaternion.setFromUnitVectors(v3(0, 1, 0), d.divideScalar(L)); c.b.scale.set(1, L, 1); if (p.gone) c.b.scale.setScalar(.001); }
    const hand = o => v3(o[0] * k, o[1] * k, o[2] * k).applyQuaternion(qy(p.hipYaw * .7 + p.chestYaw * .8)).add(chP); const arms = 1 - me.paperOn;
    arm('L', p.absL ? v3(p.absL[0] * k, p.absL[1] * k, p.absL[2] * k) : hand(p.hl), v3(.3, -.7, -.65), chP, chQ, null, arms); arm('R', p.absR ? v3(p.absR[0] * k, p.absR[1] * k, p.absR[2] * k) : hand(p.hr), v3(-.3, -.7, -.65), chP, chQ, null, arms);
    for (const o of paper) o.visible = me.paperOn > .02; R.Newspaper.b.scale.setScalar(Math.max(.001, sm(me.paperOn)));
    // cap, belt and hem follow a little late
    const lw = wind.clone().applyQuaternion(root.quaternion.clone().invert()); if (dt > 0 && dt < .2) { if (cap.last) { const ac = lw.clone().sub(cap.last).divideScalar(Math.max(dt, .004)).clampLength(0, 40); spring(cap, clamp(lw.z * -.03 + ac.z * -.018, -1.1, 1.1), 0, clamp(lw.x * .05 + ac.x * .02, -1.2, 1.2), 60, 7, dt); spring(robe, clamp(-lw.z * .05, -.6, .6), clamp(-lw.y * .1, -.35, .75), clamp(lw.x * .055, -.6, .6), 70, 9, dt); } cap.last = lw.clone(); }
    const up = clamp(-lw.y * .06, -.3, .5); for (let i = 0; i < 4; i++) { const r = R['Nightcap' + i], w = .28 + i * .17; r.b.quaternion.setFromEuler(new THREE.Euler(cap.a.x * w - up * .3, 0, cap.a.z * w)).multiply(r.q0); }
    R.Robe.b.quaternion.setFromEuler(new THREE.Euler(robe.a.x * .5, 0, robe.a.z * .5)).multiply(R.Robe.q0); R.Robe.b.scale.set(1 + robe.a.y * .28, clamp(p.hem ?? 1, .55, 1.1) * (1 - Math.max(0, robe.a.y) * .16), 1 + robe.a.y * .28);
    for (const n of ['beltR', 'beltL', 'beltwind']) { const r = R[n]; if (r) r.b.quaternion.setFromEuler(new THREE.Euler(robe.a.x * .8 - up, 0, robe.a.z * .9)).multiply(r.q0); }
    // the tea keeps its own level, always half a step behind
    const want = v3(p.tea[0], p.tea[1], p.tea[2]).applyQuaternion(qy(new THREE.Euler().setFromQuaternion(root.quaternion, 'YXZ').y)).add(at); if (!tea.p || tea.p.distanceTo(want) > 6 || p.snap) { tea.p = want.clone(); tea.v.copy(wind); }
    if (dt > 0) { const n = Math.max(1, Math.ceil(dt / .008)), h = Math.min(dt, .1) / n; for (let i = 0; i < n; i++) { const a = want.clone().sub(tea.p).multiplyScalar(90).add(wind.clone().sub(tea.v).multiplyScalar(13)); tea.v.addScaledVector(a, h); tea.p.addScaledVector(tea.v, h); want.addScaledVector(wind, 0); } tea.tilt.lerp(tea.v.clone().sub(wind).multiplyScalar(.06).clampLength(0, .3), Math.min(1, dt * 6)); }
    const T = R.Tea.b, ti = root.quaternion.clone().invert(); T.position.copy(root.worldToLocal(tea.p.clone())).multiplyScalar(k); T.quaternion.copy(ti).multiply(new THREE.Quaternion().setFromEuler(new THREE.Euler(tea.tilt.z, 0, -tea.tilt.x))).multiply(R.Tea.q0); T.scale.setScalar(1);
  };
  me.reset = () => { tea.p = null; cap.last = null; cap.a.set(0, 0, 0); cap.v.set(0, 0, 0); robe.a.set(0, 0, 0); robe.v.set(0, 0, 0); };
  return me;
}

// ------------------------------------------------------------------ acting
const S0 = {}, S1 = {};
export function perform(tape, t, who, bd, park, dt, info) {
  const s = tape.at(t, S0), g = info || {}, pop = tape.prev(['pop'], t), land = tape.prev(['land'], t), lock = tape.prev(['lock'], t), push = tape.prev(['push'], t), launch = tape.prev(['launch'], t), drop = tape.prev(['drop', 'pop', 'launch'], t), bail = tape.prev(['bail'], t), rev = tape.prev(['revert'], t);
  const nPop = tape.next(['pop'], t), nLand = tape.next(['land', 'lock', 'bail'], t), air = s.mode === 'air', grind = s.mode === 'grind';
  const tp = nPop && s.mode !== 'air' ? nPop.t - t : 9, sp = pop ? t - pop.t : 9, sl = land ? t - land.t : 9, sk = lock ? t - lock.t : 9, tl = air && nLand ? nLand.t - t : 9;
  const F = V(Math.sin(s.yaw), 0, Math.cos(s.yaw)), Rr = V(Math.cos(s.yaw), 0, -Math.sin(s.yaw)), up = v3(0, 1, 0);
  // ---- ground under the trucks gives the board its slope
  let slope = 0, h = s.y; const q = C.quarterAt(park, s.x, s.z), sn = Math.sin(s.yaw), cs = Math.cos(s.yaw);
  if (s.qa) { const u = clamp(s.air / s.qa, 0, 1), sl0 = C.quarterProfile(park.quarters[s.qdir > 0 ? 1 : 0], 9).slope; slope = Math.atan(sl0) * s.qdir * cs * (1 - .25 * Math.sin(PI * u)); }
  else if (!air && !grind) { if (q) slope = Math.atan(q.slope * q.q.dir * cs); else { const e = .26, a = C.surface(park, s.x + sn * e, s.z + cs * e), b = C.surface(park, s.x - sn * e, s.z - cs * e); if (Math.abs(a - b) < .3) slope = Math.atan2(a - b, 2 * e); } }
  // ---- the board through the air
  const trick = pop && (air || sp < .02) && !s.qa ? pop.trick : s.qa && s.flip ? s.flip : '', rot = C.boardRotation(trick, s.air), nollie = trick === 'Nollie', flat = trick === 'Ollie' || nollie; let pitch = 0, roll = rot.roll, spin = rot.yaw, lift = 0;
  if (trick && !s.qa) { const a = s.air, k = flat ? .62 : .34, up1 = Math.min(1, a / .07), lev = 1 - sm((a - .09) / .2), most = Math.asin(clamp((Math.max(0, s.y - C.surface(park, s.x, s.z)) + .075) / .44, 0, .95)); pitch = Math.min(k * up1 * lev, most) * (nollie ? -1 : 1); if (flat) pitch -= .16 * bump(a, .2, .36, .56) * (nollie ? -1 : 1); pitch += trick === 'Hardflip' ? rot.pitch * .55 : 0; }
  if (tp < .06) pitch += .19 * sm(1 - tp / .06) * (nPop.trick === 'Nollie' ? -1 : 1) * (s.mode === 'grind' ? .8 : 1);
  if (grind) { const w = sm(sk / .12); pitch += clamp(s.ry, -1, 1) * .16 * w; roll = .05 * Math.sin(t * 9) * (1 - sm(sk / .5)); }
  if (air && !trick && !s.qa) pitch = -.05 * Math.sin(Math.min(1, s.air / .4) * PI);
  // settle: the wheels take the landing
  const hit = sl < .5 ? Math.exp(-sl * 9) : 0, squash = land ? clamp(-land.vy / 6, .25, 1.2) : 0;
  // ---- lean into turns
  const lean = clamp(s.steer * s.v * .055, -.42, .42) * (air || grind ? .3 : 1);
  // ---- deck position; ease the moments the physics snaps
  let px = s.x, pz = s.z, py = s.y; if (lock && sk < .14) { const e = 1 - sm(sk / .14); px += (lock.x0 - s.x) * e; }
  const base = grind ? .058 : DECK, grd = sm(sk / .08); const dy = (grind ? mix(DECK, base, grd) : DECK);
  const un = v3().copy(up).applyQuaternion(new THREE.Quaternion().setFromAxisAngle(v3().crossVectors(up, F).normalize(), -slope));      // surface normal
  const nrm = up.clone().multiplyScalar(Math.cos(slope)).addScaledVector(F, -Math.sin(slope)), fwd = F.clone().multiplyScalar(Math.cos(slope)).addScaledVector(up, Math.sin(slope));
  const dp = V(px, py, pz).addScaledVector(nrm, dy);
  const bail1 = bail && s.mode === 'bail' ? t - bail.t : -1;
  // board basis from pitch, roll and spin about the deck's own axes (the game's own order)
  const bx = (u, y, w) => { let yy = y * Math.cos(roll) + w * Math.sin(roll), ww = w * Math.cos(roll) - y * Math.sin(roll); const uu = u * Math.cos(pitch) - yy * Math.sin(pitch); yy = u * Math.sin(pitch) + yy * Math.cos(pitch); const uz = uu * Math.cos(spin) - ww * Math.sin(spin), wx = uu * Math.sin(spin) + ww * Math.cos(spin); return fwd.clone().multiplyScalar(uz).addScaledVector(nrm, yy).addScaledVector(Rr, wx); };
  const bz = bx(1, 0, 0), by = bx(0, 1, 0), bX = bx(0, 0, -1);
  bd.matrixAutoUpdate = false; const steerTilt = grind ? 0 : clamp(lean * .35, -.13, .13); const M = new THREE.Matrix4().makeBasis(bX, by, bz); if (steerTilt) M.multiply(new THREE.Matrix4().makeRotationZ(steerTilt));
  // while rolling, a pitched board turns on its back wheels, not its middle
  const piv = !air && Math.abs(pitch) > .001 ? Math.sign(pitch) * .286 : 0; const bp = dp.clone(); if (piv) bp.addScaledVector(fwd, 0).addScaledVector(nrm, Math.abs(Math.sin(pitch)) * .286);
  M.setPosition(bp); bd.matrix.copy(M); for (const w of bd.userData.wheels) w.rotation.x += s.v * dt / .0305 * (grind ? .25 : air ? .8 : 1);
  bd.matrixWorldNeedsUpdate = true;

  // ---- his body. Deck space: u toward the nose, w toward the toes.
  const p = { hu: 0, hy: .60, hw: -.035, hipYaw: .30, bow: .30, lean: 0, lean2: 0, chestYaw: .34, headYaw: .72, headPitch: 0, hl: [.40, -.04, .20], hr: [-.40, .0, .10], tea: [-.62, 1.12, -.12], fl: { u: .215, y: .008, w: .02, yaw: .36, pitch: 0 }, fr: { u: -.262, y: .008, w: .012, yaw: -.06, pitch: 0 }, hem: 1 };
  const breathe = Math.sin(t * 2.1) * .006; let crouch = .06 + .02 * Math.sin(t * .8), arms = 0;
  p.fr.y += Math.max(0, .262 - .27) * .4;
  // feet sit with the kick of the deck and tilt with it
  const cUp = bump(-tp, -.42, -.09, .02), set = nPop ? sm((.42 - tp) / .22) * (tp < .42 ? 1 : 0) : 0, nTrick = nPop && tp < .55 ? nPop.trick : '';
  if (set) { const nol = nTrick === 'Nollie'; if (nol) { p.fl.u = mix(p.fl.u, .37, set); p.fl.y += .02 * set; p.fr.u = mix(p.fr.u, -.15, set); } else { p.fr.u = mix(p.fr.u, -.375, set); p.fr.y += .022 * set; p.fr.pitch = 0; p.fl.u = mix(p.fl.u, nTrick === 'Ollie' ? .06 : .12, set); p.fl.w = mix(p.fl.w, /Heel|Laser/.test(nTrick) ? .045 : -.03, set); p.fl.yaw = mix(p.fl.yaw, /Kick|Tre|Hard/.test(nTrick) ? .62 : .25, set); } }
  crouch += .235 * cUp; p.bow += .34 * cUp; if (cUp) { p.hl = [.36, -.20, .16].map((v, i) => mix(p.hl[i], v, cUp)); p.hr = [-.34, -.22, .06].map((v, i) => mix(p.hr[i], v, cUp)); }
  // ---- push
  const since = push ? t - push.t : 9, wallSoon = q ? 1 : 0, nx = push ? tape.next(['push'], push.t + .01) : null, PT = nx && nx.t - push.t < .7 ? nx.t - push.t - .10 : .70; let pu = since < PT && s.mode === 'roll' && !(pop && pop.t > push.t) ? since / PT : -1;
  if (pu < 0) { const np = tape.next(['push', 'pop'], t); if (np && np.k === 'push' && np.t - t < (PT < .7 ? .10 : .16)) pu = -(np.t - t) / (PT < .7 ? .10 : .16); else pu = null; }
  if (pu !== null) {
    const a = pu < 0 ? 1 + pu : pu, on = pu < 0 ? sm(a) * .55 : sm(a < .1 ? .55 + a * 4.5 : 1) * (1 - sm((a - .66) / .30)); const gy = -DECK + .004;
    p.hipYaw += .62 * on; p.chestYaw += .24 * on; p.headYaw -= .55 * on; p.hu += .085 * on; p.hw += .055 * on; crouch += .10 * on + (pu >= 0 ? .05 * bump(a, .0, .3, .6) : 0); p.bow += .24 * on; p.fl.yaw += .62 * on; p.fl.u += .0 * on; p.lean -= .05 * on;
    if (pu < 0) { const k = sm(a); p.fr = { u: mix(-.262, .11, k), y: mix(.01, .02 + gy * k, k) + .07 * Math.sin(PI * k), w: mix(.012, .285, k), yaw: mix(-.06, 1.05, k), pitch: -.2 * Math.sin(PI * k) }; }
    else { let u, y, w = .285, yaw = 1.2, pi = 0; if (a < .42) { const k = a / .42; u = mix(.11, -.56, k); y = gy; pi = .55 * sm((k - .55) / .45); y += .045 * sm((k - .6) / .4); } else if (a < .62) { const k = sm((a - .42) / .2); u = mix(-.56, -.60, k); y = mix(gy + .045, .16, k); pi = mix(.55, .75, k); } else { const k = sm((a - .62) / .36); u = mix(-.60, -.262, k); y = mix(.16, .012, k) + .06 * Math.sin(PI * k); w = mix(.285, .012, k); yaw = mix(1.2, -.06, k); pi = mix(.75, 0, k); } p.fr = { u, y, w, yaw, pitch: pi }; }
    const sw = pu < 0 ? a * .5 : .5 + a; p.hl = [mix(p.hl[0], .30 - .34 * Math.sin(sw * 2.4), on), -.13 - .02 * on, mix(p.hl[2], .30, on)]; p.hr = [mix(p.hr[0], -.30 + .34 * Math.sin(sw * 2.4), on), -.12, mix(p.hr[2], .16, on)];
  }
  // ---- in the air: jump off the tail, tuck, find the board, reach for the ground
  if (air && trick && !s.qa) {
    const a = s.air, dur = C.tricks[trick][2], T = tl < 5 ? a + tl : Math.max(.58, a + .43), kick = flat ? 0 : bump(a, .0, .11, .30), clear = flat ? 0 : bump(a, .02, dur * .5, dur * .98), ext = bump(a, -.05, .035, .15), tuck = bump(a, .06, .27, T - .03), reachG = sm((a - (T - .15)) / .15), nose = flat ? sm((a - .03) / .16) : 0;
    crouch += -.10 * ext + .20 * tuck - .05 * reachG; p.bow += .20 * tuck; const f0 = nollie ? p.fr : p.fl, f1 = nollie ? p.fl : p.fr, sg = nollie ? -1 : 1;
    const surf = u => pitch * u;                                   // how high the deck is under each foot
    p.fl.u = nollie ? mix(.37, .235, sm(a / .25)) : mix(.10, flat ? .285 : .225, nose || sm((a - .1) / (dur - .1))); p.fr.u = nollie ? mix(-.15, -.27, sm(a / .2)) : mix(-.375, -.265, sm((a - .04) / .2));
    p.fl.y = .010 + Math.max(0, flat ? Math.sin(pitch) * p.fl.u : 0) + clear * .235; p.fr.y = .012 + (flat ? Math.sin(pitch) * p.fr.u + .015 * ext : 0) + clear * .255 + .05 * ext * (flat ? 0 : 1);
    if (flat) { p.fl.pitch = 0; p.fl.roll = -pitch * .9 * (nollie ? .7 : 1); p.fr.roll = -pitch * .8; p.fl.yaw = mix(.25, .5, nose); }
    const toe = /Heel|Laser/.test(trick) ? 1 : -1; p.fl.w += kick * .16 * toe; p.fl.u += kick * .13; p.fl.y -= kick * .05; p.fl.yaw += -.55 * kick * toe * -1; p.fl.pitch = -.25 * clear + (toe > 0 ? -.3 : .35) * kick; p.fr.pitch = -.18 * clear; if (/Tre|Laser/.test(trick)) { const sc = bump(a, 0, .08, .26); p.fr.w += (trick === 'Tre flip' ? -.17 : .17) * sc; p.fr.u -= .06 * sc; p.fr.yaw += (trick === 'Tre flip' ? .5 : -.5) * sc; }
    arms = tuck; p.hl = [mix(.34, .47, tuck), mix(.06, .16, tuck) + .14 * ext, .14]; p.hr = [mix(-.36, -.50, tuck), mix(.04, .20, tuck) + .14 * ext, -.02]; p.hem = 1 - .16 * tuck;
    p.lift = .04 * ext + .03 * tuck; p.chestYaw += .1 * tuck; if (tuck > .1) p.headPitch += .30 * bump(a, .04, .22, T);
  } else if (air && !s.qa) { const T = tl < 5 ? s.air + tl : Math.max(.4, s.air + .43), k = Math.sin(clamp(s.air / T, 0, 1) * PI); crouch += .10 * k; p.hl = [.44, .10 + .08 * k, .12]; p.hr = [-.46, .12 + .1 * k, 0]; }
  if (s.qa) { // over the coping: knees up, trailing hand down to the board
    const u = clamp(s.air / s.qa, 0, 1), k = sm(u / .3) * (1 - sm((u - .72) / .28)), has = !!s.flip && !/Ollie|Nollie/.test(s.flip), dur = has ? C.tricks[s.flip][2] / s.qa : 1, clear = has ? bump(u, .02, dur * .5, dur) : 0; crouch += .21 * k; p.bow += .42 * k; p.fl.y += clear * .22; p.fr.y += clear * .24; p.fl.w += -.12 * bump(u, 0, .16, .42) * (has ? 1 : 0);
    p.hl = [.46, .22 * k, .10]; p.hr = [-.40, .1, .1]; if (!has && s.qa > .42) { p.grab = k; p.absR = null; } p.hem = 1 - .18 * k; p.headPitch += .25 * k; }
  // ---- landing: knees swallow it, then up
  if (sl < .7 && !air) { const k = Math.exp(-sl * 5.2) * Math.sin(clamp(sl * 15, 0, PI * .5)) * squash; crouch += .235 * k; p.bow += .30 * k; p.hl = [.42, mix(-.04, .10, k), .18]; p.hr = [-.44, mix(0, .16, k), .04]; p.headPitch += .12 * k; }
  // ---- grinding: low, square, busy arms
  if (grind) { const k = sm(sk / .1), w = Math.sin(t * 5.3) * .5 + Math.sin(t * 8.9 + 1) * .3; crouch += .10 * k + .09 * Math.exp(-sk * 6) * k; p.bow += .08 * k; p.hl = [.47, .15 + .07 * w, .12]; p.hr = [-.50, .19 - .08 * w, -.02]; p.lean2 += .05 * w; p.hipYaw += .06; p.fl.y += Math.sin(pitch) * .21; p.fr.y -= Math.sin(pitch) * .262; p.hu += pitch * -.35; }
  if (tp < .06 && s.mode !== 'air') { p.fl.y += Math.max(0, pitch) * .5; }
  // ---- steep walls: stay over the board, not over the horizon
  const wall = Math.abs(slope) > .06 ? 1 : 0; if (q && !air) { crouch += .10 * sm(Math.abs(slope) / .6); p.bow += .12 * sm(Math.abs(slope) / .8); p.hu += -Math.sign(slope) * .0; }
  p.lean2 += lean * .55; p.hw += -lean * .06; if (rev && t - rev.t < .5) { const k = bump(t - rev.t, 0, .2, .48); crouch += .10 * k; p.hl = [.36, .16, .3]; p.hr = [-.5, .18, -.12]; }
  if (who.paperOn > 0) { crouch *= 1 - .7 * who.paperOn; p.hipYaw *= 1 - .6 * who.paperOn; p.chestYaw *= 1 - .8 * who.paperOn; p.headYaw *= 1 - .85 * who.paperOn; p.bow *= 1 - .7 * who.paperOn; p.headPitch += .05 * who.paperOn; }
  crouch = clamp(crouch, -.10, .33); p.hy += breathe - crouch + (p.lift || 0); p.hem = Math.min(p.hem, 1 - Math.max(0, crouch - .12) * 1.15);
  // hips lead the feet to the outside of a turn; whole stance tips with the slope
  const tip = slope * (s.qa ? .86 : .82), rl = lean; const n2 = up.clone().multiplyScalar(Math.cos(tip)).addScaledVector(F, -Math.sin(tip)), f2 = F.clone().multiplyScalar(Math.cos(tip)).addScaledVector(up, Math.sin(tip));
  // the deck is his floor, so feet use the deck's slope and hips the softer one
  const bq = new THREE.Quaternion().setFromRotationMatrix(new THREE.Matrix4().makeBasis(fwd, nrm, Rr)); const hipShift = n2.clone().multiplyScalar(p.hy).addScaledVector(f2, p.hu).sub(nrm.clone().multiplyScalar(p.hy).addScaledVector(fwd, p.hu)); p.hu += hipShift.dot(fwd); p.hy += hipShift.dot(nrm); p.hw += rl * .5 * p.hy;
  p.lean += -(tip - slope) * 1 + 0; p.lean2 -= rl * 0; 
  const bodyRoll = rl * .75; p.bow += bodyRoll * .6;
  if (p.grab) { p.absR = [mix(-.4, -.02, p.grab), mix(p.hy + .3, .045, p.grab), mix(.1, .17, p.grab)]; p.bow += .35 * p.grab; p.hy -= .02 * p.grab; }
  const vel = F.clone().multiplyScalar(s.v * (s.qa ? .25 : Math.cos(slope))).addScaledVector(up, air ? s.vy : Math.sin(slope) * s.v);
  if (bail1 >= 0) tumble(p, bd, bail, bail1, s, dp, F, Rr, park);
  // bodies have weight: nothing about him changes in a single frame
  if (bail1 < 0) { const L = who.last, k = r => 1 - Math.exp(-r * Math.max(dt, 0)); if (L && !g.snap && dt < .2) { for (const [q, r] of [['hy', 34], ['hu', 34], ['hw', 34], ['bow', 22], ['lean', 30], ['lean2', 20], ['hipYaw', 18], ['chestYaw', 16], ['headYaw', 12], ['headPitch', 10], ['hem', 20]]) p[q] = mix(L[q], p[q], k(r)); for (const f of ['fl', 'fr']) for (const q in p[f]) p[f][q] = mix(L[f][q] ?? p[f][q], p[f][q], k(48)); for (const f of ['hl', 'hr']) p[f] = p[f].map((v, i) => mix(L[f][i], v, k(15))); } who.last = { ...p, fl: { ...p.fl }, fr: { ...p.fr }, hl: p.hl.slice(), hr: p.hr.slice() }; } else who.last = null;
  p.snap = !!g.snap; const at = p.at || dp; who.pose(p, p.q || bq, at, dt, p.vel || vel);
  return { s, pos: dp, fwd: F, right: Rr, slope, vel, trick, pop, land, lock, launch, bail: bail1, crouch, air, grind, nrm };
}

// When it goes wrong: he rolls, his feet arrive separately, the board carries on without him.
function tumble(p, bd, e, a, s, dp, F, Rr, park) {
  const v = clamp(e.v * .75, 1.5, 6), slide = v * (1 - Math.exp(-2.6 * a)) / 2.6, at = V(e.x, 0, e.z).addScaledVector(F, slide * 1.1), gz = [-at.x, at.z], gy = C.surface(park, gz[0], gz[1]) < e.y + .3 ? C.surface(park, gz[0], gz[1]) : e.y, y0 = e.y + .55, fall = Math.max(gy + .23, y0 + .9 * a - 7.9 * a * a), roll = sm(a / .75) * PI * 2 - .0, k = sm(a / .15), sit = sm((a - .72) / .35);
  at.y = fall + .10 * Math.abs(Math.sin(a * 7)) * Math.exp(-a * 3); const q = new THREE.Quaternion().setFromAxisAngle(v3().crossVectors(v3(0, 1, 0), F).normalize(), roll + .35 * bump(a, .75, .95, 1.4)).multiply(new THREE.Quaternion().setFromRotationMatrix(new THREE.Matrix4().makeBasis(F, v3(0, 1, 0), Rr)));
  p.q = q; p.at = at; p.hu = 0; p.hy = 0; p.hw = 0; p.lean = 0; p.lean2 = 0; p.bow = mix(.9, .1, sit); p.hipYaw = mix(.3, .9, k); p.chestYaw = .2; p.headYaw = .2 * Math.sin(a * 9) * (1 - sit); p.headPitch = .3 * (1 - sit); p.hem = .85; const fl = Math.sin(a * 13) * .2 * (1 - sit); p.hl = [.42, .22 + fl, .22]; p.hr = [-.42, .22 - fl, .2]; p.absL = p.absR = null;
  // feet: their own little ballistics, in world space, brought back into his frame
  const iq = q.clone().invert(), foot = (du, dw, vu, vy, vw, spin, land) => { const tl = (vy + Math.sqrt(vy * vy + 4 * 7.9 * .35)) / 15.8, b = Math.min(a, tl), after = Math.max(0, a - tl), w = V(e.x, 0, e.z).addScaledVector(F, du + vu * b + .35 * (1 - Math.exp(-3 * after))).addScaledVector(Rr, dw + vw * b); w.y = Math.max(gy + .01, e.y + .15 + vy * b - 7.9 * b * b) + .12 * Math.abs(Math.sin(after * 8)) * Math.exp(-after * 5); const l = w.sub(at).applyQuaternion(iq); return { l, tl, after, sp: spin * (1 - Math.exp(-b * 3)) * 6.28 * (after ? 1 : b / tl) }; };
  const A = foot(.3, .1, v * .72, 3.2, .7, 1), B = foot(-.1, 0, v * .52, 2.5, -.55, -1), un = new THREE.Euler().setFromQuaternion(iq, 'YXZ'); p.fl = { u: A.l.x, y: A.l.y, w: A.l.z, yaw: un.y + A.sp + .5, pitch: un.x + Math.sin(A.sp) * .8, roll: un.z }; p.fr = { u: B.l.x, y: B.l.y, w: B.l.z, yaw: un.y + B.sp, pitch: un.x + Math.sin(B.sp), roll: un.z };
  p.tea = [-.5, .75 - .1 * sit, -.45]; p.vel = F.clone().multiplyScalar(v * Math.exp(-2.6 * a));
  // the board shoots out ahead, flips once and rolls away
  const bs = V(e.x, 0, e.z).addScaledVector(F, v * 1.05 * a * (1 - .16 * a)).addScaledVector(Rr, .75 * a), bt = Math.max(0, 1.9 * a - 7.9 * a * a), by = C.surface(park, -bs.x, bs.z); bs.y = Math.min(by, e.y + .2) + DECK + bt; const m = new THREE.Matrix4().makeBasis(Rr.clone().negate(), v3(0, 1, 0), F), o = bt > 0 ? a / .24 : 1; m.multiply(new THREE.Matrix4().makeRotationY(-a * 1.3)).multiply(new THREE.Matrix4().makeRotationZ(Math.min(1, o) * PI * 2)); m.setPosition(bs); bd.matrix.copy(m);
}
