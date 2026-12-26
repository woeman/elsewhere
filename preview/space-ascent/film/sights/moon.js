// The Broken Moon: a shell blown apart round a molten heart, with a river of its own rubble in orbit.
import * as THREE from 'three';
import { KM, V, rng, ball, geo, rock, stone, halo, motes, uni, HEAD, fbmC, n3 } from './kit.js';
import { LOGV } from '../../shaders.js';

const LAVA = `vec3 lava(float h){ return vec3(1.0, 0.16, 0.02) * smoothstep(0.0, 0.55, h) * 0.75 + vec3(1.0, 0.4, 0.05) * smoothstep(0.42, 0.85, h) * 1.5 + vec3(1.0, 0.72, 0.3) * smoothstep(0.78, 1.05, h) * 2.6; }`;

export function brokenMoon(at) {
  const R = 14 * KM, g = new THREE.Group(), rd = rng(41); g.position.copy(at);
  // Cells of a cracked ball: every piece is one cell, seen from its own seed.
  const seeds = [];
  while (seeds.length < 21) { const p = V(rd() * 2 - 1, rd() * 2 - 1, rd() * 2 - 1); const l = p.length(); if (l > 0.93 || l < 0.42) continue; if (seeds.every((s) => s.distanceTo(p) > 0.36)) seeds.push(p); }
  const b = ball(30), N = b.count, T = seeds.length, pos = new Float32Array(N * T * 3), aux = new Float32Array(N * T * 2), cen = new Float32Array(N * T * 3), spin = new Float32Array(N * T * 4), idx = [];
  const craters = Array.from({ length: 26 }, () => [V(rd() - 0.5, rd() - 0.5, rd() - 0.5).normalize(), 0.05 + rd() * rd() * 0.2]);
  const q = V(), c = V();
  seeds.forEach((s, k) => {
    const near = seeds.filter((o) => o !== s).map((o) => { const n = o.clone().sub(s), l = n.length(); return [n.x / l, n.y / l, n.z / l, l / 2]; }), inner = [-s.x / s.length(), -s.y / s.length(), -s.z / s.length(), s.length() - 0.33];
    const ax = V(rd() - 0.5, rd() - 0.5, rd() - 0.5).normalize(), w = (rd() - 0.5) * 0.02, away = 1.36 + rd() * 0.5 + (k % 5 === 0 ? 0.55 : 0), o = k * N;
    for (let i = 0; i < N; i++) {
      const x = b.dirs[i * 3], y = b.dirs[i * 3 + 1], z = b.dirs[i * 3 + 2], P = 16; let sum = 0;
      for (const n of near) { const d = x * n[0] + y * n[1] + z * n[2]; if (d > 0.02) sum += Math.pow(d / n[3], P); }
      { const d = x * inner[0] + y * inner[1] + z * inner[2]; if (d > 0.02) sum += Math.pow(d / inner[3], P); }
      const bb = s.x * x + s.y * y + s.z * z, tS = -bb + Math.sqrt(bb * bb + 1 - s.lengthSq()), sh = Math.pow(1 / tS, P); sum += sh;
      const t = Math.pow(sum, -1 / P), crust = sh / sum;
      q.set(s.x + x * t, s.y + y * t, s.z + z * t);
      let h = (fbmC(q.x * 0.35, q.y * 0.35, q.z * 0.35, 5, 3) - 0.5) * (0.05 + 0.13 * (1 - crust));
      if (crust > 0.4) for (const [cd, cr] of craters) { const e = c.copy(q).normalize().distanceTo(cd) / cr; if (e < 1.35) h += (e < 1 ? (e * e - 1) * 0.35 * cr + 0.06 * cr : 0.06 * cr * (1.35 - e) / 0.35) * crust; }
      const j = o + i, l = q.length() || 1; q.multiplyScalar(1 + h / l * 0.9);
      pos[j * 3] = (q.x - s.x) * R; pos[j * 3 + 1] = (q.y - s.y) * R; pos[j * 3 + 2] = (q.z - s.z) * R;
      aux[j * 2] = (1 - crust) * (1 - Math.min(1, Math.max(0, (l - 0.3) / 0.68))); aux[j * 2 + 1] = 0.55 + 0.45 * crust;
      cen[j * 3] = s.x * R * away; cen[j * 3 + 1] = s.y * R * away; cen[j * 3 + 2] = s.z * R * away;
      spin[j * 4] = ax.x; spin[j * 4 + 1] = ax.y; spin[j * 4 + 2] = ax.z; spin[j * 4 + 3] = w;
    }
    for (const v of b.index) idx.push(v + o);
  });
  const mg = geo({ position: [pos, 3], aux: [aux, 2], cen: [cen, 3], spin: [spin, 4] }, idx); mg.computeVertexNormals();
  const glow = { glowAt: at.clone(), glow: [6.8, 1.9, 0.4], glowR: 12 * KM, amb: [0.09, 0.1, 0.24], rim: [0.18, 0.24, 0.55] };
  const crust = new THREE.Mesh(mg, stone({
    ...glow, a: [0.2, 0.18, 0.2], b: [0.075, 0.066, 0.085], scale: 1 / 16000, bump: 0.5, fhead: LAVA,
    vhead: 'attribute vec3 cen; attribute vec4 spin;',
    vert: `{ float a = sin(uTime * 0.05 + spin.x * 9.0) * 0.12 + spin.w * uTime, c = cos(a), s = sin(a); vec3 k = spin.xyz; p = p * c + cross(k, p) * s + k * dot(k, p) * (1.0 - c); n = n * c + cross(k, n) * s + k * dot(k, n) * (1.0 - c); p += cen * (1.0 + 0.012 * sin(uTime * 0.21 + spin.y * 20.0)); vP = position + cen * 0.7; }`,
    extra: `float cr = texture(uN3, P * 1.1).a * 0.6 + texture(uN3, P * 3.7 + 0.4).a * 0.4; float pul = 0.85 + 0.15 * sin(uTime * 0.6 + P.x * 9.0);
      float heat = aux.x * 1.36 + smoothstep(0.55, 0.9, cr) * smoothstep(0.02, 0.3, aux.x) * 0.55 - 0.12; col = mix(col, col * 0.4, smoothstep(0.1, 0.5, heat)) + lava(min(heat * pul - (1.0 - cr) * 0.35, 0.74 + 0.2 * cr));`,
  }));
  crust.frustumCulled = false; g.add(crust);
  // The heart.
  const hb = ball(40), hg = geo({ position: [new Float32Array(hb.dirs).map((v) => v * R * 0.3), 3] }, hb.index);
  const heart = new THREE.Mesh(hg, new THREE.ShaderMaterial({
    uniforms: uni({}), vertexShader: `#include <common>\n${LOGV}\nprecision highp sampler3D; uniform sampler3D uN3; uniform float uTime; varying vec3 vP; varying vec3 vN; varying vec3 vV;
      void main(){ vP = position / ${(R * 0.3).toFixed(1)}; float h = textureLod(uN3, vP * 0.3 + uTime * 0.003, 0.0).a; vec3 p = position * (0.93 + h * 0.18); vN = normalize(position); vec4 mv = modelViewMatrix * vec4(p, 1.0); vV = normalize(cameraPosition - (modelMatrix * vec4(p, 1.0)).xyz); gl_Position = projectionMatrix * mv;\n#include <logdepthbuf_vertex>\n}`,
    fragmentShader: `${HEAD}\n${LAVA}\nvarying vec3 vP; varying vec3 vN; varying vec3 vV; void main(){\n#include <logdepthbuf_fragment>
      vec3 w = vec3(texture(uN3, vP * 0.4 + uTime * 0.004).r, texture(uN3, vP * 0.4 + 0.3 - uTime * 0.003).r, texture(uN3, vP * 0.4 + 0.7).r) - 0.5;
      float a = texture(uN3, vP * 0.55 + w * 0.5 + uTime * 0.005).a, d = texture(uN3, vP * 1.9 + w * 0.6 - uTime * 0.008).a; float h = a * 0.7 + d * 0.38;
      float rim = pow(1.0 - max(dot(vN, vV), 0.0), 2.0); gl_FragColor = vec4(lava(smoothstep(0.45, 1.0, h) * 0.98 + 0.04) + vec3(1.0, 0.22, 0.04) * rim * 1.1, 1.0); }`,
  })); heart.frustumCulled = false; g.add(heart);
  g.add(halo(R * 2.6, `float a = atan(q.y, q.x); float ry = texture(uN3, vec3(cos(a) * 0.5, sin(a) * 0.5, uTime * 0.006)).r * texture(uN3, vec3(cos(a) * 1.7, sin(a) * 1.7, 0.3 - uTime * 0.01)).b; float f = pow(1.0 - r, 3.2);
    c = vec3(1.0, 0.34, 0.08) * f * (0.1 + 0.9 * ry) * 0.8 + vec3(1.0, 0.5, 0.2) * pow(1.0 - r, 11.0) * 0.9;`));
  // The river: rubble in a tilted, uneven ring. Big pieces are finer meshes.
  const river = new THREE.Group(); river.rotation.set(0.42, 0, 0.3); g.add(river);
  const rm = stone({ ...glow, a: [0.24, 0.21, 0.21], b: [0.07, 0.06, 0.075], scale: 1.1, bump: 0.55, tumble: true });
  const M = new THREE.Matrix4(), Q = new THREE.Quaternion(), P = V(), Sv = V(), rocks = [];
  const place = (r) => { const a = rd() * Math.PI * 2, u = (rd() + rd() + rd()) / 3 - 0.5, arm = 1 + 0.07 * Math.sin(a * 3 + 1); P.set(Math.cos(a), 0, Math.sin(a)).multiplyScalar(R * (2.35 * arm + u * 1.15)); P.y = ((rd() + rd()) - 1) * R * 0.17 * (1 - Math.abs(u) * 1.2); return P; };
  [[15, 90, 900, 2300], [8, 420, 260, 900], [4, 1500, 40, 260]].forEach(([n, count, lo, hi], k) => {
    for (let v = 0; v < 2; v++) {
      const rg = rock(n, 7 + k * 5 + v), cnt = count / 2; rg.setAttribute('aux', new THREE.BufferAttribute(new Float32Array(rg.attributes.position.count * 2).map((_, i) => i & 1), 2));
      const sp = new Float32Array(cnt * 4), im = new THREE.InstancedMesh(rg, rm, cnt);
      for (let i = 0; i < cnt; i++) {
        const s = lo + (hi - lo) * Math.pow(rd(), 2.2); place(); Q.set(rd() - 0.5, rd() - 0.5, rd() - 0.5, rd() - 0.5).normalize(); im.setMatrixAt(i, M.compose(P, Q, Sv.setScalar(s)));
        const ax = V(rd() - 0.5, rd() - 0.5, rd() - 0.5).normalize(); sp.set([ax.x, ax.y, ax.z, (rd() - 0.5) * 0.5 / (1 + s / 200)], i * 4);
        if (s > 130) rocks.push([P.clone(), s * 0.42]);
      }
      rg.setAttribute('aSpin', new THREE.InstancedBufferAttribute(sp, 4)); im.frustumCulled = false; river.add(im);
    }
  });
  const nd = 2600, dp = new Float32Array(nd * 3), dd = new Float32Array(nd * 4);
  for (let i = 0; i < nd; i++) { place(); dp.set([P.x, P.y * 1.3, P.z], i * 3); const big = i < 420; dd.set([big ? 1800 + rd() * 4200 : 14 + rd() * 26, big ? 0.012 + rd() * 0.014 : 0.5 + rd() * 1.4, rd(), rd()], i * 4); }
  river.add(motes(dp, dd, { c0: [1.0, 0.32, 0.1], c1: [0.95, 0.5, 0.42], soft: 1.7, near: 60 }));
  const solids = [{ c: V(), r: R * 0.36 }, ...seeds.map((s, k) => ({ c: V(cen[k * N * 3], cen[k * N * 3 + 1], cen[k * N * 3 + 2]), r: R * 0.24 }))];
  return { group: g, name: 'The Broken Moon', reach: R * 3.1, light: [1.0, 0.42, 0.14], power: 1.5, R, solids, river, riverRocks: rocks, update(t) { river.rotation.y = t * 0.0011; } };
}
