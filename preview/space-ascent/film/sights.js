// The sights beyond the Veil: great things to fly towards, each with its own colour of light. This file keeps
// them: builds them once, hides what is out of view, lights the ship from the nearest, marks the far ones with a
// star, and draws the ship's trail and the dust streaming by. Each sight lives in its own file in sights/.
import * as THREE from 'three';
import { U, C as PC, R as PR } from './world.js';
import { LOGV, LOGF } from '../shaders.js';
import { KM, V, rng, uni } from './sights/kit.js';
import { brokenMoon } from './sights/moon.js';
import { theWell } from './sights/well.js';
import { cathedral } from './sights/cathedral.js';
import { leviathan } from './sights/leviathan.js';
import { orreryGate } from './sights/orrery.js';
import { comet } from './sights/comet.js';
import { sleeper, reachingHand, veilCurtains, left } from './sights/figures.js';
import { makeVolumes, canyon, theEye } from './sights/volume.js';

// Where they stand, in kilometres from the launch pad (y is up).
export const AT = {
  moon: [70, 90, 118], well: [-330, 190, 160], canyon: [60, 330, 250], eye: [420, 260, -120], cathedral: [118, 64, -70],
  gate: [240, 155, -99], leviathan: [-60, 190, -190], comet: [-190, 60, 40], sleeper: [-95, 96, 105],
};
const at = (k) => V(...AT[k]).multiplyScalar(KM);

export function makeSights(scene, renderer, camera, hooks = {}) {
  const vols = makeVolumes(scene), by = {}, list = [];
  const keep = (k, s) => { s.key = k; s.at = s.at || (s.group ? s.group.position : V()); s.core = s.core || s.reach; by[k] = s; list.push(s); if (s.group) { s.group.visible = false; scene.add(s.group); } };
  let veil = null;
  const jobs = [
    () => keep('hand', reachingHand()),
    () => { veil = veilCurtains(); scene.add(veil.mesh); },
    () => keep('moon', brokenMoon(at('moon'))),
    () => keep('well', theWell(at('well'))),
    () => keep('canyon', canyon(vols, at('canyon'), new THREE.Quaternion().setFromEuler(new THREE.Euler(-0.35, 0.5, 0.12)))),
    () => keep('cathedral', cathedral(at('cathedral'))),
    () => keep('leviathan', leviathan(at('leviathan'))),
    () => keep('gate', orreryGate(at('gate'), at('eye'))),
    () => keep('comet', comet(at('comet'), new THREE.Quaternion().setFromEuler(new THREE.Euler(0.3, 2.2, 0.2)))),
    () => keep('sleeper', sleeper(at('sleeper'), new THREE.Quaternion().setFromEuler(new THREE.Euler(-0.25, 0.7, 0.5)))),
    () => keep('eye', theEye(vols, at('eye'))),
  ];
  const total = jobs.length;

  // ---------- Far stars: one for each sight, so there is always something to steer by ----------
  const MAXB = 16, bp = new Float32Array(MAXB * 3), bc = new Float32Array(MAXB * 3), bg = new THREE.BufferGeometry();
  bg.setAttribute('position', new THREE.BufferAttribute(bp, 3)); bg.setAttribute('col', new THREE.BufferAttribute(bc, 3));
  const beacons = new THREE.Points(bg, new THREE.ShaderMaterial({
    transparent: true, depthWrite: false, blending: THREE.AdditiveBlending, uniforms: uni({}),
    vertexShader: `#include <common>\n${LOGV}\nattribute vec3 col; uniform float uPix; varying vec3 vC; void main(){ vC = col; gl_Position = projectionMatrix * modelViewMatrix * vec4(position, 1.0); gl_PointSize = min(0.055 / uPix, 110.0);\n#include <logdepthbuf_vertex>\n}`,
    fragmentShader: `#include <common>\n${LOGF}\nvarying vec3 vC; void main(){\n#include <logdepthbuf_fragment>\nvec2 q = gl_PointCoord * 2.0 - 1.0; float r = length(q); float s = exp(-r * r * 90.0) * 5.0 + exp(-r * 7.0) * 0.5 + exp(-abs(q.x) * 60.0 - abs(q.y) * 5.0) * 0.8 + exp(-abs(q.y) * 60.0 - abs(q.x) * 5.0) * 0.8; gl_FragColor = vec4(vC * s * smoothstep(1.0, 0.6, r), 1.0); }`,
  }));
  beacons.frustumCulled = false; beacons.renderOrder = 8; scene.add(beacons);

  // ---------- The ship's trail: a ribbon of light that says how far she has come ----------
  const TN = 220, tp = new Float32Array(TN * 2 * 3), tn = new Float32Array(TN * 2 * 3), ts = new Float32Array(TN * 2 * 2), ti = [];
  for (let i = 0; i < TN - 1; i++) { const a = i * 2; ti.push(a, a + 1, a + 2, a + 1, a + 3, a + 2); }
  for (let i = 0; i < TN; i++) { ts[i * 4] = ts[i * 4 + 2] = i / (TN - 1); ts[i * 4 + 1] = -1; ts[i * 4 + 3] = 1; }
  const tg = new THREE.BufferGeometry(); tg.setAttribute('position', new THREE.BufferAttribute(tp, 3)); tg.setAttribute('nxt', new THREE.BufferAttribute(tn, 3)); tg.setAttribute('st', new THREE.BufferAttribute(ts, 2)); tg.setIndex(ti);
  const trailM = new THREE.ShaderMaterial({
    transparent: true, depthWrite: false, blending: THREE.AdditiveBlending, side: THREE.DoubleSide, uniforms: uni({ uPow: 0 }),
    vertexShader: `#include <common>\n${LOGV}\nattribute vec3 nxt; attribute vec2 st; uniform float uPix; varying vec2 vS; varying float vK; varying float vD; void main(){ vS = st; vec4 a = modelViewMatrix * vec4(position, 1.0), b = modelViewMatrix * vec4(nxt, 1.0); vec3 d = b.xyz - a.xyz; vec3 n = cross(d, a.xyz); float l = length(n); n = l > 1e-4 ? n / l : vec3(0.0);
      float w = 1.1 + st.x * 9.0, m = length(a.xyz) * uPix * 1.3; vK = w / max(w, m); vD = smoothstep(8.0, 160.0, length(a.xyz)); a.xyz += n * st.y * max(w, m); gl_Position = projectionMatrix * a;\n#include <logdepthbuf_vertex>\n}`,
    fragmentShader: `#include <common>\n${LOGF}\nuniform float uPow; varying vec2 vS; varying float vK; varying float vD; void main(){\n#include <logdepthbuf_fragment>\nfloat e = 1.0 - abs(vS.y); float k = pow(1.0 - vS.x, 1.6); vec3 c = mix(vec3(0.5, 0.95, 1.0), vec3(1.0, 0.42, 0.18), smoothstep(0.0, 0.35, vS.x)); c = mix(c, vec3(0.5, 0.2, 0.9), smoothstep(0.35, 1.0, vS.x)); gl_FragColor = vec4(c * e * e * k * uPow * (0.35 + 0.65 * vK) * smoothstep(0.0, 0.03, vS.x) * vD * 0.8, 1.0); }`,
  });
  const trail = new THREE.Mesh(tg, trailM); trail.frustumCulled = false; trail.renderOrder = 6; scene.add(trail);
  const past = Array.from({ length: TN }, () => V()); let head = 0, gone = 0, first = true;
  const tail = V();
  function trailReset(p) { for (const q of past) q.copy(p); first = false; gone = 0; }
  function trailStep(ship, q, speed, power, dt, k) {
    tail.set(0, -0.3, -6.5).applyQuaternion(q).add(ship);
    if (first || past[head].distanceTo(tail) > 60 * KM) trailReset(tail);
    gone += dt; if (gone > 0.045) { gone = 0; head = (head + TN - 1) % TN; }
    past[head].copy(tail);
    trail.visible = k > 0.01; if (!trail.visible) return;
    // Positions are kept near the ship so far-off flights stay steady.
    trail.position.copy(tail);
    for (let i = 0; i < TN; i++) {
      const a = past[(head + i) % TN], b = i < TN - 1 ? past[(head + i + 1) % TN] : a, o = i * 6;
      tp[o] = tp[o + 3] = a.x - tail.x; tp[o + 1] = tp[o + 4] = a.y - tail.y; tp[o + 2] = tp[o + 5] = a.z - tail.z;
      const l = i < TN - 1 ? b : past[(head + i - 1) % TN], f = i < TN - 1 ? 1 : -1;
      tn[o] = tn[o + 3] = tp[o] + (l.x - a.x) * f; tn[o + 1] = tn[o + 4] = tp[o + 1] + (l.y - a.y) * f; tn[o + 2] = tn[o + 5] = tp[o + 2] + (l.z - a.z) * f;
    }
    tg.attributes.position.needsUpdate = tg.attributes.nxt.needsUpdate = true;
    trailM.uniforms.uPow.value = k * (0.35 + power * 1.3);
  }

  // ---------- Dust streaming past: the only thing out here that shows speed ----------
  const DN = 900, dp = new Float32Array(DN * 6), de = new Float32Array(DN * 2), dr = rng(5);
  for (let i = 0; i < DN; i++) { const x = dr(), y = dr(), z = dr(); dp.set([x, y, z, x, y, z], i * 6); de[i * 2 + 1] = 1; }
  const dg = new THREE.BufferGeometry(); dg.setAttribute('position', new THREE.BufferAttribute(dp, 3)); dg.setAttribute('end', new THREE.BufferAttribute(de, 1));
  const dustM = new THREE.ShaderMaterial({
    transparent: true, depthWrite: false, blending: THREE.AdditiveBlending, uniforms: uni({ uCam: V(), uVel: V(), uTint: new THREE.Color(0.5, 0.6, 0.9), uK: 0 }),
    vertexShader: `#include <common>\n${LOGV}\nattribute float end; uniform vec3 uCam, uVel; uniform float uK; varying float vA; void main(){ const float S = 900.0; vec3 p = (fract(position - uCam) - 0.5) * S; float d = length(p); vA = uK * (1.0 - smoothstep(S * 0.25, S * 0.5, d)) * smoothstep(8.0, 40.0, d) * (1.0 - end * 0.85); p -= uVel * end * 0.02; gl_Position = projectionMatrix * vec4(mat3(viewMatrix) * p, 1.0);\n#include <logdepthbuf_vertex>\n}`,
    fragmentShader: `#include <common>\n${LOGF}\nuniform vec3 uTint; varying float vA; void main(){\n#include <logdepthbuf_fragment>\ngl_FragColor = vec4(uTint * vA, 1.0); }`,
  });
  const dust = new THREE.LineSegments(dg, dustM); dust.frustumCulled = false; dust.renderOrder = 6; scene.add(dust);

  // Is the planet in the way?
  const bpv = V(), bpc = V();
  function behindPlanet(cam, p) { bpv.copy(p).sub(cam); const l = bpv.length(); bpv.multiplyScalar(1 / l); bpc.copy(PC).sub(cam); const a = bpc.dot(bpv); return a > 0 && a < l && bpc.lengthSq() - a * a < PR * PR * 0.94; }

  // ---------- Each frame ----------
  const fr = new THREE.Frustum(), pm = new THREE.Matrix4(), sph = new THREE.Sphere(), lightDir = V(0, 1, 0), lightCol = new THREE.Color(), tmp = V(), tint = new THREE.Color(), base = new THREE.Color(0.35, 0.42, 0.7);
  const S = {
    list, by, vols, AT, light: { dir: lightDir, col: lightCol, k: 0 }, get ready() { return jobs.length === 0 && left === 0; }, total, current: null, trailReset, hold: null,
    build(n = 1) { while (n-- && jobs.length) { const before = list.length; jobs.shift()(); const s = list[before]; if (s && s.group) { s.group.visible = true; try { renderer.compile(s.group, camera, scene); } catch (e) { /* compiled when first seen */ } s.group.visible = false; } } },
    // Solid things push the ship away rather than let her through.
    bump(pos, vel) {
      let hit = false;
      for (const s of list) {
        if (!s.solids.length || tmp.copy(pos).sub(s.at).length() > s.reach) continue;
        for (const o of s.solids) { tmp.copy(pos).sub(s.at); if (o.local) o.local(tmp); tmp.sub(o.c); const d = tmp.length(); if (d < o.r) { tmp.multiplyScalar(1 / (d || 1)); pos.addScaledVector(tmp, o.r - d); const v = vel.dot(tmp); if (v < 0) vel.addScaledVector(tmp, -v * 1.2); hit = true; } }
      }
      return hit;
    },
    update(t, dt, ship, power) {
      const k = U.uSpaceK.value, cam = camera.position; camera.updateMatrixWorld(); pm.multiplyMatrices(camera.projectionMatrix, camera.matrixWorldInverse); fr.setFromProjectionMatrix(pm);
      let bestV = null, bv = 0, sum = 0; tmp.set(0, 0, 0); tint.copy(base); let near = null, nd = 1e12, n = 0; lightCol.setRGB(0, 0, 0); let lx = 0, ly = 0, lz = 0;
      for (const s of list) {
        const d = cam.distanceTo(s.at); sph.center.copy(s.at); sph.radius = s.reach; const seen = (s.ground ? U.uCamAlt.value < 60000 : k > 0.003) && !behindPlanet(cam, s.at) && fr.intersectsSphere(sph) && s.reach / d > 0.004;
        if (s.group) s.group.visible = seen;
        if (seen || s.always) s.update && s.update(t, dt, d, ship.pos, cam);
        if (s.volume && seen) { const w = s.reach / Math.max(d, 1) ; if (w > bv) { bv = w; bestV = s; } }
        if (s.ground) continue;
        const ds = ship.pos.distanceTo(s.at), w = s.power / (1 + Math.pow(ds / (s.core * 1.15), 2.4)); sum += w; lightCol.r += s.light[0] * w; lightCol.g += s.light[1] * w; lightCol.b += s.light[2] * w; lx += (s.at.x - ship.pos.x) / ds * w; ly += (s.at.y - ship.pos.y) / ds * w; lz += (s.at.z - ship.pos.z) / ds * w;
        const e = ds - s.core; if (e < nd) { nd = e; near = s; }
        if (n < MAXB) { const far = Math.min(1, Math.max(0, d / s.core - 4) / 5) * k * 0.55 * (s.dim === undefined ? 1 : s.dim); bp[n * 3] = s.at.x; bp[n * 3 + 1] = s.at.y; bp[n * 3 + 2] = s.at.z; for (let i = 0; i < 3; i++) bc[n * 3 + i] = (s.light[i] * 0.8 + 0.2) * far; n++; }
      }
      bg.setDrawRange(0, n); bg.attributes.position.needsUpdate = bg.attributes.col.needsUpdate = true; beacons.visible = k > 0.01;
      vols.pick(bestV); if (veil) veil.update(U.uCamAlt.value);
      const l = Math.hypot(lx, ly, lz) || 1; lightDir.set(lx / l, ly / l, lz / l); S.light.k = Math.min(1.2, sum) * k; S.current = near && nd < near.core * 0.6 && k > 0.5 ? near : null;
      if (sum > 0.02) tint.lerp(lightCol, Math.min(0.8, sum));
      trailStep(ship.pos, ship.q, ship.speed, power, dt, k);
      dustM.uniforms.uCam.value.set(cam.x / 900 % 1, cam.y / 900 % 1, cam.z / 900 % 1); dustM.uniforms.uVel.value.copy(ship.vel); dustM.uniforms.uTint.value.copy(tint); dustM.uniforms.uK.value = k * Math.min(1, ship.vel.length() / 500) * 0.3; dust.visible = k > 0.01 && ship.vel.length() > 30;
    },
    paint() { vols.paint(renderer, camera); },
    ease(k) { vols.ease = k; },
  };
  return S;
}
