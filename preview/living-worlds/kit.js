// A copy of ../haven-isle/kit.js, made by tools/living-data/build.py. Edit that one.
// Draws the islanders and creatures from the same shape lists the Unity game reads (haven.js), and moves them
// the same way HavenFigure.cs does. Shapes are in Unity's coordinates (z forward, left-handed), so each figure
// sits in a group mirrored in z; three.js turns the faces the right way round by itself.
(function () {
  "use strict";
  const T = THREE, TAU = Math.PI * 2;

  class Builder {
    constructor() { this.p = []; }
    tri(a, b, c) { this.p.push(...a, ...b, ...c); }
    triOut(a, b, c, i) {
      const u = [b[0] - a[0], b[1] - a[1], b[2] - a[2]], v = [c[0] - a[0], c[1] - a[1], c[2] - a[2]];
      const n = [u[1] * v[2] - u[2] * v[1], u[2] * v[0] - u[0] * v[2], u[0] * v[1] - u[1] * v[0]];
      const m = [0, 1, 2].map(k => (a[k] + b[k] + c[k]) / 3 - i[k]);
      n[0] * m[0] + n[1] * m[1] + n[2] * m[2] < 0 ? this.tri(a, c, b) : this.tri(a, b, c);
    }
    quad(a, b, c, d, i) { this.triOut(a, b, c, i); this.triOut(a, c, d, i); }
    lathe(o, scale, prof, seg) {
      const at = (q, t) => [o[0] + q[0] * Math.cos(t) * scale[0], o[1] + q[1] * scale[1], o[2] + q[0] * Math.sin(t) * scale[2]];
      for (let i = 0; i < prof.length - 1; i++) for (let j = 0; j < seg; j++) {
        const t0 = j * TAU / seg, t1 = (j + 1) * TAU / seg;
        const a = at(prof[i], t0), b = at(prof[i], t1), c = at(prof[i + 1], t0), d = at(prof[i + 1], t1);
        this.tri(a, c, d); this.tri(a, d, b);
      }
    }
    sphere(o, r, seg, rings) {
      const prof = []; for (let i = 0; i <= rings; i++) prof.push([Math.sin(Math.PI * i / rings), -Math.cos(Math.PI * i / rings)]);
      this.lathe(o, r, prof, seg);
    }
    torus(o, R, r, sR = 16, sr = 5) {
      const P = (t, p) => [o[0] + Math.cos(t) * (R + r * Math.cos(p)), o[1] + r * Math.sin(p), o[2] + Math.sin(t) * (R + r * Math.cos(p))];
      for (let i = 0; i < sR; i++) for (let j = 0; j < sr; j++) {
        const t0 = i * TAU / sR, t1 = (i + 1) * TAU / sR, p0 = j * TAU / sr, p1 = (j + 1) * TAU / sr, tm = (t0 + t1) / 2;
        this.quad(P(t0, p0), P(t1, p0), P(t1, p1), P(t0, p1), [o[0] + Math.cos(tm) * R, o[1], o[2] + Math.sin(tm) * R]);
      }
    }
    beam(a, b, w, h) {
      const f = new T.Vector3(b[0] - a[0], b[1] - a[1], b[2] - a[2]); if (f.length() < 1e-4) return; f.normalize();
      const up = Math.abs(f.y) > .98 ? new T.Vector3(0, 0, 1) : new T.Vector3(0, 1, 0);
      const r = new T.Vector3().crossVectors(up, f).normalize().multiplyScalar(w / 2), u = new T.Vector3().crossVectors(f, r).normalize().multiplyScalar(h / 2);
      const ring = c => [[-1, -1], [1, -1], [1, 1], [-1, 1]].map(([i, j]) => [c[0] + r.x * i + u.x * j, c[1] + r.y * i + u.y * j, c[2] + r.z * i + u.z * j]);
      const p = ring(a), q = ring(b), m = [0, 1, 2].map(k => (a[k] + b[k]) / 2);
      for (let k = 0; k < 4; k++) this.quad(p[k], p[(k + 1) % 4], q[(k + 1) % 4], q[k], m);
      this.quad(...p, m); this.quad(...q, m);
    }
    shape(s) {
      const [k, ...n] = s, o = n.slice(0, 3);
      if (k === "sphere") { const r = n.slice(3, 6), big = Math.max(...r) > .1; this.sphere(o, r, big ? 14 : 8, big ? 9 : 5); }
      else if (k === "cone") this.lathe(o, [1, 1, 1], [[0, 0], [n[3], 0], [0, n[4]]], 8);
      else if (k === "taper") this.lathe(o, [1, 1, 1], [[0, 0], [n[3], 0], [n[4], n[5]], [0, n[5]]], 10);
      else if (k === "torus") this.torus(o, n[3], n[4]);
      else if (k === "beam") this.beam(o, n.slice(3, 6), n[6], n[7]);
      else if (k === "lathe") this.lathe(o, [1, 1, 1], n[4], n[3]);
    }
    geometry() {
      const g = new T.BufferGeometry();
      g.setAttribute("position", new T.Float32BufferAttribute(this.p, 3));
      g.computeVertexNormals();
      return g;
    }
  }

  // Swatches, straight from Mats.cs: 0 is gothic night, 1 is sunny farm.
  const mats = {}; let night = true;
  const mixed = (a, k) => { const n = a[0], d = a[1], q = night ? .5 : 1; return n.map((v, i) => (v + (d[i] - v) * q) * k); };
  function paint(m, key) {
    const s = HAVEN.palette[key];
    m.color.setRGB(...mixed(s.c, 1)).convertSRGBToLinear();
    const e = mixed(s.e, 1), top = Math.max(...e, 1e-6), k = Math.min(1, .95 / top);
    m.emissive.setRGB(e[0] * k, e[1] * k, e[2] * k).convertSRGBToLinear();
  }
  function mat(key) {
    if (mats[key]) return mats[key];
    const m = mats[key] = new T.MeshStandardMaterial({ roughness: .8 });
    if (/lagoon|dew|obsidian|gold|iron/.test(key)) m.roughness = .3;
    if (key === "cobweb") { m.transparent = true; m.opacity = .45; m.depthWrite = false; }
    paint(m, key);
    return m;
  }
  function setNight(on) { night = on; for (const k in mats) paint(mats[k], k); }

  const rad = Math.PI / 180, E = new T.Euler(), Q = new T.Quaternion(), sin = Math.sin, abs = Math.abs;
  const quat = (x, y, z) => Q.setFromEuler(E.set(x * rad, y * rad, z * rad, "YXZ"));

  class Figure {
    constructor(id, art) {
      this.root = new T.Group();                 // place and turn this one
      this.model = new T.Group(); this.mirror = new T.Group(); this.mirror.scale.z = -1;
      this.root.add(this.mirror); this.mirror.add(this.model);
      this.anim = art.anim; this.height = art.height; this.scale = art.scale || 1;
      this.parts = {}; this.rest = {}; this.home = {};
      this.t = [...id].reduce((a, c) => a + c.charCodeAt(0), 0) % 100 * .1; this.blink = this.t + 2;
      this.lunge = this.flinch = this.slump = this.yaw = this.nod = 0; this.talking = false; this.look = null;
      for (const p of art.parts) {
        const b = new Builder(); p.s.forEach(s => b.shape(s));
        const m = new T.Mesh(b.geometry(), mat(p.m)); m.castShadow = true;
        if (p.at) m.position.set(...p.at);
        if (p.rot) m.quaternion.copy(quat(...p.rot));
        (this.parts[p.p] || this.model).add(m);
        this.parts[p.n] = m; this.rest[p.n] = m.quaternion.clone(); this.home[p.n] = m.position.clone();
      }
    }
    /** Turn to face a point (x, z). */
    face(x, z) { this.root.rotation.y = Math.atan2(-(x - this.root.position.x), -(z - this.root.position.z)); }
    turn(n, x, y, z) { const p = this.parts[n]; if (p) p.quaternion.copy(this.rest[n]).multiply(quat(x, y, z)); }
    shift(n, x, y, z) { const p = this.parts[n], h = this.home[n]; if (p) p.position.set(h.x + x, h.y + y, h.z + z); }
    update(dt) {
      const c = this.t += dt, P = this.parts; let up = 0, sway = 0, flap = 0;
      this.flinch = Math.max(0, this.flinch - dt * 2.5); this.lunge = Math.max(0, this.lunge - dt * 2.2);
      let yaw = sin(c * .4) * 12, nod = sin(c * .9) * 2;
      if (this.look) {
        const d = this.root.worldToLocal(this.look.clone()); d.z = -d.z; d.y -= this.height * .85;
        yaw = Math.max(-65, Math.min(65, Math.atan2(d.x, d.z) / rad)); nod = Math.max(-25, Math.min(25, -Math.atan2(d.y, Math.hypot(d.x, d.z)) / rad));
      }
      const k = Math.min(1, dt * 4); this.yaw += (yaw - this.yaw) * k; this.nod += (nod - this.nod) * k;
      const Y = this.yaw, N = this.nod, L = this.lunge;
      switch (this.anim) {
        case "person": {
          const t = this.talking ? 1 : 0;
          this.turn("head", N + t * sin(c * 7) * 3, Y, t * sin(c * 3.1) * 3);
          this.turn("armL", sin(c * 1.3) * 2 - t * (10 + sin(c * 4.3) * 9), 0, sin(c * 1.1) * 1.5);
          this.turn("armR", sin(c * 1.2 + 1) * 2, 0, sin(c) * 1.5); sway = sin(c * .8) * .8; break;
        }
        case "hop":
          up = Math.max(0, sin(c * 5)) * (c % 5 < 1.3 ? .09 : 0);
          this.turn("head", N, Y * .8, sin(c * 2) * 3); this.turn("tail", 0, 0, sin(c * 3) * 25);
          flap = up > .01 ? 40 : 4; this.turn("wingL", 0, 0, -flap); this.turn("wingR", 0, 0, flap); sway = sin(c * 1.7) * 1.5; break;
        case "float": {
          const bee = !!P.sting; up = sin(c * 1.9) * .09 + .08; flap = sin(c * (bee ? 55 : 2.4)) * (bee ? 32 : 10);
          this.turn("wingL", 0, 0, -flap); this.turn("wingR", 0, 0, flap); this.turn("head", N * .6, Y * .6, 0); sway = sin(c * 1.2) * 3; break;
        }
        case "flock": {
          const gulls = !!P.g1wingL;
          for (let i = 1; i <= 5; i++) {
            const ph = i * 1.9;
            this.shift("g" + i, 0, gulls ? sin(c * 1.8 + ph) * .12 : Math.max(0, sin(c * 6 + ph)) * .05, gulls ? sin(c * .9 + ph) * .08 : 0);
            this.turn("g" + i, gulls ? 0 : sin(c * 3 + ph) * 8, Y * .5, 0);
            flap = sin(c * 7 + ph) * 28; this.turn("g" + i + "wingL", 0, 0, -flap); this.turn("g" + i + "wingR", 0, 0, flap);
          } break;
        }
        case "maw": this.turn("jaw", -abs(sin(c * 1.1)) * 9 - L * 26, 0, sin(c * .7) * 2); break;
        case "maw2": { const o = abs(sin(c * .9)) * .06 + L * .16; this.shift("jawL", -o, 0, 0); this.shift("jawR", o, 0, 0); break; }
        case "chain": for (let i = 0; i < 7; i++) this.turn("link" + i, i ? 0 : sin(c * 1.6) * 14 - L * 60, i ? sin(c * 1.6 - i * .4) * 5 : 0, 0); break;
        case "sway":
          sway = sin(c * 1.3) * 2.5; this.turn("head", N * .7, Y * .7, sin(c * .9) * 4);
          this.turn("wingL", 0, 0, sin(c * 1.6) * 8 - L * 40); this.turn("wingR", 0, 0, -sin(c * 1.6) * 8 + L * 40); break;
      }
      if (P.eyes && !/chain|maw|flock/.test(this.anim)) { if (c > this.blink + .13) this.blink = c + 1.8 + (c * 7.3) % 3; P.eyes.visible = c < this.blink; }
      const s = this.scale, m = this.model;
      m.position.set(sin(c * 60) * this.flinch * .06, up, sin(L * Math.PI) * .9 - this.flinch * .25);
      m.quaternion.copy(quat(L * 14 - this.flinch * 12 + this.slump * 18, 0, sway));
      m.scale.set(s, s * (1 + sin(c * 1.8) * .012) * (1 - this.slump * .35), s);
    }
  }
  window.HavenKit = { Builder, Figure, mat, setNight };
})();
