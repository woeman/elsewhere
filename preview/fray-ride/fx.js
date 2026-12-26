// Spell and battle effects: particles, fireball, lightning, gale wave, hearten pillar, aim ring, ravens.
import * as THREE from 'three';
import { FX } from './art.js';

function softDot() {
  const c = document.createElement('canvas'); c.width = c.height = 64; const x = c.getContext('2d');
  const g = x.createRadialGradient(32, 32, 0, 32, 32, 32); g.addColorStop(0, 'rgba(255,255,255,1)'); g.addColorStop(0.4, 'rgba(255,255,255,0.5)'); g.addColorStop(1, 'rgba(255,255,255,0)');
  x.fillStyle = g; x.fillRect(0, 0, 64, 64); return new THREE.CanvasTexture(c);
}

// A pool of point particles with per-particle colour, size and life.
export class Particles {
  constructor(scene, max, additive) {
    this.max = max; this.n = 0;
    this.p = new Float32Array(max * 3); this.v = new Float32Array(max * 3); this.c = new Float32Array(max * 3); this.s = new Float32Array(max); this.life = new Float32Array(max); this.age = new Float32Array(max); this.grow = new Float32Array(max); this.drag = new Float32Array(max); this.grav = new Float32Array(max);
    this.alpha = new Float32Array(max); this.amax = new Float32Array(max);
    const geo = new THREE.BufferGeometry();
    geo.setAttribute('position', new THREE.BufferAttribute(this.p, 3).setUsage(THREE.DynamicDrawUsage));
    geo.setAttribute('color', new THREE.BufferAttribute(this.c, 3).setUsage(THREE.DynamicDrawUsage));
    this.sizeAttr = new THREE.BufferAttribute(new Float32Array(max), 1).setUsage(THREE.DynamicDrawUsage); geo.setAttribute('size', this.sizeAttr);
    this.aAttr = new THREE.BufferAttribute(this.alpha, 1).setUsage(THREE.DynamicDrawUsage); geo.setAttribute('alpha', this.aAttr);
    const mat = new THREE.ShaderMaterial({
      transparent: true, depthWrite: false, blending: additive ? THREE.AdditiveBlending : THREE.NormalBlending,
      uniforms: { uMap: { value: softDot() }, uScale: { value: 600 }, uTone: !additive && window.Watch ? (window.Watch.g.tone ||= { value: new THREE.Vector4(1, 1, 1, 1) }) : { value: new THREE.Vector4(1, 1, 1, 1) }, uPx: window.Watch ? (window.Watch.g.px ||= { value: 1 }) : { value: 1 } }, // uPx: sprites keep their size on a big screen
      vertexShader: 'uniform float uPx; attribute float size; attribute float alpha; varying vec3 vC; varying float vA; void main(){ vC=color; vA=alpha; vec4 mv=modelViewMatrix*vec4(position,1.0); gl_PointSize = uPx * min(size * 420.0 / max(1.0, -mv.z), 220.0); gl_Position=projectionMatrix*mv; }',
      fragmentShader: 'uniform sampler2D uMap; uniform vec4 uTone; varying vec3 vC; varying float vA; void main(){ vec4 t=texture2D(uMap, gl_PointCoord); gl_FragColor=vec4(vC*uTone.rgb, t.a*vA*uTone.a); }',
      vertexColors: true,
    });
    this.points = new THREE.Points(geo, mat); this.points.frustumCulled = false; scene.add(this.points);
  }
  emit(x, y, z, vx, vy, vz, color, size, life, { grow = 0, drag = 0.5, grav = 0, alpha = 1 } = {}) {
    if (this.n >= this.max) return;
    const i = this.n++;
    this.p[i * 3] = x; this.p[i * 3 + 1] = y; this.p[i * 3 + 2] = z; this.v[i * 3] = vx; this.v[i * 3 + 1] = vy; this.v[i * 3 + 2] = vz;
    this.c[i * 3] = color.r; this.c[i * 3 + 1] = color.g; this.c[i * 3 + 2] = color.b; this.s[i] = size; this.life[i] = life; this.age[i] = 0; this.grow[i] = grow; this.drag[i] = drag; this.grav[i] = grav; this.amax[i] = alpha;
  }
  update(dt) {
    let w = 0;
    for (let i = 0; i < this.n; i++) {
      this.age[i] += dt; if (this.age[i] >= this.life[i]) continue;
      const k = Math.max(0, 1 - this.drag[i] * dt);
      this.v[i * 3] *= k; this.v[i * 3 + 1] = this.v[i * 3 + 1] * k - this.grav[i] * dt; this.v[i * 3 + 2] *= k;
      if (w !== i) {
        for (let a = 0; a < 3; a++) { this.p[w * 3 + a] = this.p[i * 3 + a]; this.v[w * 3 + a] = this.v[i * 3 + a]; this.c[w * 3 + a] = this.c[i * 3 + a]; }
        this.s[w] = this.s[i]; this.life[w] = this.life[i]; this.age[w] = this.age[i]; this.grow[w] = this.grow[i]; this.drag[w] = this.drag[i]; this.grav[w] = this.grav[i]; this.amax[w] = this.amax[i];
      }
      this.p[w * 3] += this.v[w * 3] * dt; this.p[w * 3 + 1] += this.v[w * 3 + 1] * dt; this.p[w * 3 + 2] += this.v[w * 3 + 2] * dt;
      const t = this.age[w] / this.life[w];
      this.sizeAttr.array[w] = this.s[w] * (1 + this.grow[w] * t);
      this.alpha[w] = Math.min(1, (1 - t) * 1.6) * Math.min(1, this.age[w] * 12) * this.amax[w];
      w++;
    }
    this.n = w;
    const g = this.points.geometry; g.setDrawRange(0, w);
    g.attributes.position.needsUpdate = true; g.attributes.color.needsUpdate = true; this.sizeAttr.needsUpdate = true; this.aAttr.needsUpdate = true;
  }
}

export class Effects {
  constructor(scene) {
    this.scene = scene; this.root = new THREE.Group(); scene.add(this.root);
    this.glow = new Particles(this.root, 6000, true);
    this.smoke = new Particles(this.root, 5000, false);
    this.col = {}; for (const k in FX) this.col[k] = new THREE.Color(FX[k]);
    this.fireballs = []; this.bolts = []; this.waves = []; this.pillars = []; this.flashes = [];
    const ring = new THREE.RingGeometry(0.85, 1, 48); ring.rotateX(-Math.PI / 2);
    this.aim = new THREE.Mesh(ring, new THREE.MeshBasicMaterial({ color: FX.aim, transparent: true, opacity: 0.6, depthWrite: false, depthTest: false, toneMapped: false }));
    this.aim.renderOrder = 5; this.root.add(this.aim);
    this.light = new THREE.PointLight(FX.fire, 0, 70, 1.4); this.root.add(this.light);
    this.ravens = [];
    this.dotTex = softDot(); this.sprites = [];
  }
  burstSprite(p, color, size, dur) {
    const m = new THREE.Sprite(new THREE.SpriteMaterial({ map: this.dotTex, color, transparent: true, blending: THREE.AdditiveBlending, depthWrite: false, toneMapped: false }));
    m.position.copy(p); m.scale.setScalar(size); this.root.add(m); this.sprites.push({ m, t: 0, dur, size });
  }

  fireball(from, to, onHit) {
    const core = new THREE.Mesh(new THREE.SphereGeometry(0.45, 12, 8), new THREE.MeshBasicMaterial({ color: FX.fireCore, toneMapped: false }));
    core.position.copy(from); this.root.add(core);
    const halo = new THREE.Sprite(new THREE.SpriteMaterial({ map: this.dotTex, color: FX.fire, transparent: true, blending: THREE.AdditiveBlending, depthWrite: false, toneMapped: false }));
    halo.scale.setScalar(4); core.add(halo);
    const d = from.distanceTo(to), T = Math.max(0.35, d / 48);
    const v = new THREE.Vector3().subVectors(to, from).divideScalar(T); v.y += 0.5 * 14 * T;
    this.fireballs.push({ mesh: core, v, t: 0, T, onHit });
  }

  explosion(p, scale = 1) {
    const C = this.col;
    for (let i = 0; i < 160 * scale; i++) {
      const a = Math.random() * 6.28, e = Math.random() * 1.2, s = 6 + Math.random() * 16;
      this.glow.emit(p.x, p.y + 0.5, p.z, Math.cos(a) * Math.cos(e) * s, Math.sin(e) * s + 3, Math.sin(a) * Math.cos(e) * s, Math.random() < 0.3 ? C.fireCore : C.fire, 1.2 + Math.random() * 2.2, 0.5 + Math.random() * 0.9, { drag: 2.2, grav: 4, grow: 0.8 });
    }
    for (let i = 0; i < 60 * scale; i++) {
      const a = Math.random() * 6.28, s = 2 + Math.random() * 5;
      this.smoke.emit(p.x + Math.cos(a) * 2, p.y + 1 + Math.random() * 2, p.z + Math.sin(a) * 2, Math.cos(a) * s, 2 + Math.random() * 4, Math.sin(a) * s, C.smoke, 2.5 + Math.random() * 2.5, 2.5 + Math.random() * 2.5, { grow: 1.8, drag: 1.2, grav: -0.6, alpha: 0.55 });
    }
    this.flash(p, FX.fire, 600 * scale, 0.5);
    this.burstSprite(p.clone().add(new THREE.Vector3(0, 2, 0)), FX.fire, 26 * scale, 0.5);
    this.burstSprite(p.clone().add(new THREE.Vector3(0, 1.5, 0)), FX.fireCore, 12 * scale, 0.3);
    this.shock(p, FX.fireCore, 12 * scale, 0.45);
  }

  flash(p, color, intensity, dur) { this.flashes.push({ p: p.clone(), color: new THREE.Color(color), I: intensity, t: 0, dur }); }

  shock(p, color, radius, dur) {
    const m = new THREE.Mesh(new THREE.RingGeometry(0.7, 1, 48).rotateX(-Math.PI / 2), new THREE.MeshBasicMaterial({ color, transparent: true, opacity: 0.8, depthWrite: false, toneMapped: false, side: THREE.DoubleSide }));
    m.position.copy(p).add(new THREE.Vector3(0, 0.4, 0)); this.root.add(m);
    this.waves.push({ mesh: m, t: 0, dur, r: radius });
  }

  lightning(p, onFlash) {
    const pts = []; let x = p.x + (Math.random() - 0.5) * 30, z = p.z + (Math.random() - 0.5) * 30, y = p.y + 140;
    while (y > p.y) { pts.push(new THREE.Vector3(x, y, z)); y -= 6 + Math.random() * 10; x += (p.x - x) * 0.18 + (Math.random() - 0.5) * 9; z += (p.z - z) * 0.18 + (Math.random() - 0.5) * 9; }
    pts.push(p.clone());
    const group = new THREE.Group();
    const mat = new THREE.MeshBasicMaterial({ color: FX.thunder, toneMapped: false, transparent: true });
    for (let i = 0; i < pts.length - 1; i++) {
      const a = pts[i], b = pts[i + 1], len = a.distanceTo(b);
      const seg = new THREE.Mesh(new THREE.CylinderGeometry(0.45, 0.45, len, 5), mat);
      seg.position.copy(a).add(b).multiplyScalar(0.5); seg.quaternion.setFromUnitVectors(new THREE.Vector3(0, 1, 0), new THREE.Vector3().subVectors(b, a).normalize());
      group.add(seg);
      if (Math.random() < 0.3) { // forks
        const fork = new THREE.Mesh(new THREE.CylinderGeometry(0.12, 0.12, len * 1.2, 3), mat);
        fork.position.copy(seg.position).add(new THREE.Vector3((Math.random() - 0.5) * 6, -2, (Math.random() - 0.5) * 6)); fork.rotation.set(Math.random(), 0, Math.random()); group.add(fork);
      }
    }
    this.root.add(group);
    this.bolts.push({ group, t: 0, mat });
    const C = this.col;
    for (let i = 0; i < 120; i++) { const a = Math.random() * 6.28, s = 4 + Math.random() * 14; this.glow.emit(p.x, p.y + 0.3, p.z, Math.cos(a) * s, 2 + Math.random() * 8, Math.sin(a) * s, C.thunder, 0.3 + Math.random() * 0.4, 0.3 + Math.random() * 0.5, { drag: 3, grav: 8 }); }
    for (let i = 0; i < 30; i++) { const a = Math.random() * 6.28; this.smoke.emit(p.x + Math.cos(a), p.y + 1, p.z + Math.sin(a), Math.cos(a) * 3, 2, Math.sin(a) * 3, C.smoke, 3, 3, { grow: 1.5, drag: 1, grav: -0.5 }); }
    this.flash(p.clone().add(new THREE.Vector3(0, 10, 0)), FX.thunder, 2500, 0.25);
    this.burstSprite(p.clone().add(new THREE.Vector3(0, 2, 0)), FX.thunder, 30, 0.4);
    this.shock(p, FX.thunder, 9, 0.35);
    onFlash && onFlash();
  }

  gale(p, dir) {
    const C = this.col;
    for (let i = 0; i < 260; i++) {
      const side = (Math.random() - 0.5) * 2, s = 22 + Math.random() * 14;
      const rx = -dir.z * side * 3, rz = dir.x * side * 3;
      this.smoke.emit(p.x + rx, p.y + 0.6 + Math.random() * 2.5, p.z + rz, dir.x * s + rx * 2, Math.random() * 2, dir.z * s + rz * 2, C.gale, 0.5 + Math.random() * 0.5, 0.8 + Math.random() * 0.5, { grow: 2, drag: 1.4, alpha: 0.22 });
    }
  }

  hearten(p) {
    const m = new THREE.Mesh(new THREE.CylinderGeometry(6, 9, 90, 24, 1, true), new THREE.MeshBasicMaterial({ color: FX.hearten, transparent: true, opacity: 0.0, blending: THREE.AdditiveBlending, depthWrite: false, side: THREE.DoubleSide, toneMapped: false }));
    m.position.set(p.x, p.y + 45, p.z); this.root.add(m); this.pillars.push({ mesh: m, t: 0 });
    const C = this.col;
    for (let i = 0; i < 300; i++) { const a = Math.random() * 6.28, r = Math.random() * 30; this.glow.emit(p.x + Math.cos(a) * r, p.y + Math.random() * 4, p.z + Math.sin(a) * r, 0, 2 + Math.random() * 5, 0, C.hearten, 0.35 + Math.random() * 0.3, 2 + Math.random() * 2, { drag: 0.2 }); }
  }

  hoofDust(p, mud, color) {
    const c = mud ? this.col.smoke : color;
    this.smoke.emit(p.x + (Math.random() - 0.5), p.y + 0.1, p.z + (Math.random() - 0.5), (Math.random() - 0.5) * 1.5, 0.5 + Math.random() * 0.6, (Math.random() - 0.5) * 1.5, c, 0.35 + Math.random() * 0.35, 0.7 + Math.random() * 0.6, { grow: 1.5, drag: 1.5, alpha: mud ? 0.5 : 0.3 });
  }
  splash(p) { for (let i = 0; i < 4; i++) this.smoke.emit(p.x, p.y, p.z, (Math.random() - 0.5) * 4, 2 + Math.random() * 3, (Math.random() - 0.5) * 4, new THREE.Color('#dfe9ee'), 0.4 + Math.random() * 0.4, 0.6, { grav: 9, drag: 0.5 }); }
  handSpark(p) { this.glow.emit(p.x, p.y, p.z, (Math.random() - 0.5) * 0.6, 0.6 + Math.random() * 0.6, (Math.random() - 0.5) * 0.6, this.col.spellHand, 0.12 + Math.random() * 0.1, 0.5, { drag: 1 }); }
  fireSmoke(p) { this.smoke.emit(p.x + (Math.random() - 0.5) * 2, p.y + 1, p.z + (Math.random() - 0.5) * 2, 0, 1.5 + Math.random(), 0, this.col.smoke, 2, 4, { grow: 2, drag: 0.2 }); if (Math.random() < 0.5) this.glow.emit(p.x + (Math.random() - 0.5) * 2, p.y + 0.4, p.z + (Math.random() - 0.5) * 2, 0, 2 + Math.random() * 2, 0, this.col.fire, 0.5, 0.6, { drag: 0.5 }); }

  // Ravens circle over wherever the fighting is thickest.
  buildRavens(n) {
    const geo = new THREE.BufferGeometry();
    geo.setAttribute('position', new THREE.Float32BufferAttribute([0, 0, 0.4, -0.9, 0.05, -0.1, 0, 0, -0.3, 0, 0, 0.4, 0, 0, -0.3, 0.9, 0.05, -0.1], 3));
    geo.computeVertexNormals();
    const mat = new THREE.MeshBasicMaterial({ color: '#141214', side: THREE.DoubleSide });
    for (let i = 0; i < n; i++) { const m = new THREE.Mesh(geo, mat); m.scale.setScalar(1.3); this.root.add(m); this.ravens.push({ m, a: Math.random() * 6.28, r: 25 + Math.random() * 40, h: 35 + Math.random() * 25, s: 0.25 + Math.random() * 0.2, ph: Math.random() * 6 }); }
  }

  update(dt, time, cam, ravenCentre) {
    this.glow.update(dt); this.smoke.update(dt);
    for (let i = this.fireballs.length - 1; i >= 0; i--) {
      const f = this.fireballs[i]; f.t += dt; f.v.y -= 14 * dt; f.mesh.position.addScaledVector(f.v, dt);
      const p = f.mesh.position;
      for (let k = 0; k < 6; k++) this.glow.emit(p.x, p.y, p.z, (Math.random() - 0.5) * 2, (Math.random() - 0.5) * 2, (Math.random() - 0.5) * 2, k % 2 ? this.col.fire : this.col.fireCore, 0.9 + Math.random() * 0.7, 0.4, { drag: 2 });
      this.smoke.emit(p.x, p.y, p.z, 0, 0.5, 0, this.col.smoke, 0.5, 0.9, { grow: 1.5, alpha: 0.35 });
      if (f.t >= f.T) { this.root.remove(f.mesh); f.mesh.geometry.dispose(); this.fireballs.splice(i, 1); f.onHit(p.clone()); }
    }
    for (let i = this.bolts.length - 1; i >= 0; i--) {
      const b = this.bolts[i]; b.t += dt; b.mat.opacity = Math.max(0, 1 - b.t / 0.35) * (0.6 + 0.4 * Math.sin(b.t * 80));
      if (b.t > 0.35) { this.root.remove(b.group); b.group.traverse((o) => o.geometry?.dispose()); this.bolts.splice(i, 1); }
    }
    for (let i = this.waves.length - 1; i >= 0; i--) {
      const w = this.waves[i]; w.t += dt; const k = w.t / w.dur; w.mesh.scale.setScalar(1 + k * w.r); w.mesh.material.opacity = 0.8 * (1 - k);
      if (k >= 1) { this.root.remove(w.mesh); w.mesh.geometry.dispose(); this.waves.splice(i, 1); }
    }
    for (let i = this.pillars.length - 1; i >= 0; i--) {
      const p = this.pillars[i]; p.t += dt; p.mesh.material.opacity = Math.sin(Math.min(1, p.t / 3) * Math.PI) * 0.35; p.mesh.rotation.y += dt * 0.5;
      if (p.t > 3) { this.root.remove(p.mesh); this.pillars.splice(i, 1); }
    }
    for (let i = this.sprites.length - 1; i >= 0; i--) {
      const sp = this.sprites[i]; sp.t += dt; const k = sp.t / sp.dur;
      sp.m.scale.setScalar(sp.size * (0.6 + k * 0.8)); sp.m.material.opacity = 1 - k;
      if (k >= 1) { this.root.remove(sp.m); sp.m.material.dispose(); this.sprites.splice(i, 1); }
    }
    let best = null;
    for (let i = this.flashes.length - 1; i >= 0; i--) { const f = this.flashes[i]; f.t += dt; if (f.t > f.dur) { this.flashes.splice(i, 1); continue; } if (!best || f.I > best.I) best = f; }
    if (best) { this.light.position.copy(best.p); this.light.color.copy(best.color); this.light.intensity = best.I * (1 - best.t / best.dur); } else this.light.intensity = 0;
    if (ravenCentre) for (const r of this.ravens) {
      r.a += r.s * dt; const x = ravenCentre.x + Math.cos(r.a) * r.r, z = ravenCentre.z + Math.sin(r.a) * r.r;
      r.m.position.set(x, ravenCentre.y + r.h + Math.sin(time + r.ph) * 2, z); r.m.rotation.set(0, -r.a, Math.sin(time * 9 + r.ph) * 0.5);
      r.m.scale.set(1.3, 1.3 * (0.6 + 0.4 * Math.abs(Math.sin(time * 9 + r.ph))), 1.3);
    }
  }

  dispose() { this.scene.remove(this.root); this.root.traverse((o) => { o.geometry?.dispose(); o.material?.dispose?.(); }); }
}
