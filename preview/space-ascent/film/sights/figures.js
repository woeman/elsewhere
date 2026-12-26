// The two carved figures (made by carve.mjs): the Sleeper, a stone giant curled asleep round a small moon, and
// the Reaching Hand, which stands out of the sea through the cloud deck on the way up. And the Veil itself:
// curtains of light hung across the climb.
import * as THREE from 'three';
import { KM, V, rng, stone, uni, HEAD, halo, motes, ball, geo, fbmC } from './kit.js';
import { U, C as PC, R as PR, toWorld, upAt } from '../world.js';
import { ATMO, LOGV, LOGF } from '../../shaders.js';

const waiting = [];
export const carved = Promise.all.bind(Promise, waiting);
export let left = 0;
function load(name, then) {
  left++;
  const p = fetch(new URL('sights/' + name, document.baseURI).href).then((r) => { if (!r.ok) throw new Error(r.status); return r.arrayBuffer(); }).then((b) => {
    const h = new DataView(b), nv = h.getUint32(0, true), ni = h.getUint32(4, true), s = h.getFloat32(8, true), g = new THREE.BufferGeometry(), nb = new Int8Array(b, 12 + nv * 6, nv * 4), sh = new Uint8Array(b, 12 + nv * 6, nv * 4), pos = new Float32Array(nv * 3), src = new Int16Array(b, 12, nv * 3), nor = new Int8Array(nv * 4), aux = new Uint8Array(nv * 4);
    for (let i = 0; i < nv * 3; i++) pos[i] = src[i] / 32767 * s; for (let i = 0; i < nv; i++) { nor[i * 4] = nb[i * 4]; nor[i * 4 + 1] = nb[i * 4 + 1]; nor[i * 4 + 2] = nb[i * 4 + 2]; aux[i * 4 + 1] = sh[i * 4 + 3]; }
    g.setAttribute('position', new THREE.BufferAttribute(pos, 3)); g.setAttribute('normal', new THREE.InterleavedBufferAttribute(new THREE.InterleavedBuffer(nor, 4), 3, 0, true)); g.setAttribute('aux', new THREE.InterleavedBufferAttribute(new THREE.InterleavedBuffer(aux, 4), 2, 0, true)); g.setIndex(new THREE.BufferAttribute(new Uint32Array(b, 12 + nv * 10 + (nv & 1 ? 2 : 0), ni), 1)); g.computeBoundingSphere(); then(g);
  }).catch((e) => console.warn('carving missing', name, e && e.message)).finally(() => { left--; });
  waiting.push(p);
}

export function sleeper(at, q) {
  const qi = q.clone().invert();
  const S = 9.5 * KM, g = new THREE.Group(); g.position.copy(at); g.quaternion.copy(q);
  // The moon, held.
  const b = ball(56), p = new Float32Array(b.count * 3), ax = new Float32Array(b.count * 2), rd = rng(12), cr = Array.from({ length: 60 }, () => [V(rd() - 0.5, rd() - 0.5, rd() - 0.5).normalize(), 0.03 + 0.2 * Math.pow(rd(), 3)]), c = V();
  for (let i = 0; i < b.count; i++) { c.fromArray(b.dirs, i * 3); let h = (fbmC(c.x * 0.4, c.y * 0.4, c.z * 0.4 + 0.3, 5, 0) - 0.5) * 0.05; for (const [d, r] of cr) { const e = c.distanceTo(d) / r; if (e < 1.4) h += e < 1 ? (e * e - 1) * 0.2 * r + 0.035 * r : 0.035 * r * (1.4 - e) / 0.4; } c.multiplyScalar(S * (0.985 + h)); p.set([c.x, c.y, c.z], i * 3); ax[i * 2 + 1] = 1; }
  const mg = geo({ position: [p, 3], aux: [ax, 2] }, b.index); mg.computeVertexNormals();
  const moon = new THREE.Mesh(mg, stone({ a: [0.15, 0.17, 0.23], b: [0.07, 0.085, 0.13], scale: 1 / 9000, bump: 0.45, amb: [0.2, 0.34, 0.8], rim: [0.35, 0.6, 1.0], extra: `col += vec3(0.1, 0.24, 0.6) * (0.16 + 0.35 * smoothstep(0.55, 0.85, texture(uN3, P * 0.5).a)) * (0.9 + 0.1 * sin(uTime * 0.45));` })); moon.frustumCulled = false; g.add(moon);
  const body = stone({ a: [0.15, 0.15, 0.175], b: [0.085, 0.085, 0.108], dirt: 0.5, scale: 1 / 5200, bump: 0.34, amb: [0.09, 0.1, 0.26], rim: [0.22, 0.34, 0.75], glowAt: at.clone(), glow: [0.9, 1.7, 3.9], glowR: S * 1.02,
    // It breathes, about four times a minute.
    vert: `{ float th = atan(p.y, p.x); float m = exp(-pow((th + 0.12) * 1.7, 2.0)); float br = 0.5 - 0.5 * cos(uTime * 0.42); p.xy += normalize(p.xy) * m * br * ${(S * 0.022).toFixed(1)} * smoothstep(${(S * 1.02).toFixed(1)}, ${(S * 1.5).toFixed(1)}, length(p)); }`,
    extra: `float br = 0.5 - 0.5 * cos(uTime * 0.42 - 0.6); float th = atan(vP.y, vP.x); vec3 wp = P + 0.05 * (texture(uN3, P * 3.1).rgb - 0.5); float vn = min(abs(texture(uN3, wp * 0.62).r - 0.5), abs(texture(uN3, wp * 1.25 + 0.4).r - 0.5) * 1.7); float vmask = smoothstep(0.42, 0.62, texture(uN3, P * 0.2 + 0.5).r); float fw = fwidth(vn); float seam = (1.0 - smoothstep(0.002, 0.013 + fw * 1.2, vn)) * 0.013 / (0.013 + fw * 0.6) * vmask + 0.16 * (1.0 - smoothstep(0.0, 0.07, vn)) * vmask;
      col *= 0.5 + 0.5 * smoothstep(0.0, 0.7, aux.y); col += vec3(1.0, 0.27, 0.045) * seam * (0.35 + 1.2 * br * exp(-pow((th + 0.1) * 0.9, 2.0))) * 1.5;
      // Frost and small lights gathered where nothing has moved for an age.
      float up = smoothstep(0.35, 0.85, dot(N, normalize(W - uGlowW))); float moss = smoothstep(0.55, 0.75, texture(uN3, P * 1.3 + 0.7).r) * up; col = mix(col, vec3(0.13, 0.24, 0.3) * L, moss * 0.3); float pts = smoothstep(0.86, 0.93, texture(uN3, P * 9.0).g) * moss; col += vec3(0.35, 0.95, 1.0) * pts * (0.6 + 0.4 * sin(uTime * 0.9 + P.x * 40.0)) * 1.6;` });
  load('giant.bin', (G) => { G.scale(S, S, S); const m = new THREE.Mesh(G, body); m.frustumCulled = false; g.add(m); });
  g.add(halo(S * 2.7, `c = vec3(0.12, 0.3, 0.95) * pow(1.0 - r, 3.4) * 0.5;`, {}, 4));
  // What it dreams: lights that leave the brow and wander off.
  const a0 = 47 * Math.PI / 180, head = V(Math.cos(a0) * 1.27, Math.sin(a0) * 1.27, 0.3).multiplyScalar(S), n = 2600, dp = new Float32Array(n * 3), dd = new Float32Array(n * 4); for (let i = 0; i < n; i++) { const big = i < 260; dp.set([rd(), rd(), rd()], i * 3); dd.set([big ? 900 + rd() * 1500 : 12 + rd() * 20, big ? 0.05 + rd() * 0.05 : 1.6 + 4.0 * Math.pow(rd(), 3), rd(), rd()], i * 4); }
  g.add(motes(dp, dd, { c0: [1.0, 0.55, 0.3], c1: [0.55, 0.3, 1.0], soft: 1.8, near: 50, uniforms: { uHd: { value: head } }, vhead: 'uniform vec3 uHd;', vert: `{ float u = fract(position.x + uTime * (0.006 + dat.w * 0.004)); float a = position.y * 6.2832 + u * 9.0 + uTime * 0.03; float w = (0.05 + u * 1.05) * (0.3 + position.z) * ${(S * 0.8).toFixed(1)}; vec3 d = normalize(vec3(0.35, 0.75, 0.62)); vec3 s1 = normalize(cross(d, vec3(0.0, 0.0, 1.0))), s2 = cross(d, s1); float bend = u * u * ${(S * 1.3).toFixed(1)}; p = uHd + d * u * ${(S * 3.4).toFixed(1)} + (s1 * cos(a) + s2 * sin(a)) * w + s1 * bend * sin(uTime * 0.02 + 1.0); k = smoothstep(0.0, 0.06, u) * pow(1.0 - u, 1.4); }` }));
  return { group: g, q, name: 'The Sleeper', reach: S * 4.2, core: S * 2.1, light: [0.45, 0.65, 1.0], power: 1.0, S, head, solids: [{ c: V(), r: S * 1.04 }, ...[[-68, 0.3, 0.33], [-35, 0.3, 0.3], [0, 0.32, 0.38], [47, 0.27, 0.26], [-110, 0.25, 0.27], [-150, 0.2, 0.22]].map(([a, h, r]) => ({ c: V(Math.cos(a * Math.PI / 180) * (1 + h) * S, Math.sin(a * Math.PI / 180) * (1 + h) * S, 0), r: r * S }))].map((o) => ({ ...o, local: (v) => v.applyQuaternion(qi) })) }; // solids are tested in the figure's own frame
}

export const HAND = { x: -4300, z: 8700, alt: 2050, size: 1500 };
export function reachingHand() {
  const g = new THREE.Group(), at = toWorld(HAND.x, HAND.alt, HAND.z), up = upAt(at), q = new THREE.Quaternion().setFromUnitVectors(V(0, 1, 0), up).multiply(new THREE.Quaternion().setFromEuler(new THREE.Euler(0.05, -0.62, 0.1))); g.position.copy(at); g.quaternion.copy(q);
  const m = new THREE.ShaderMaterial({ uniforms: uni({}),
    vertexShader: `#include <common>\n${LOGV}\n${ATMO}\nattribute vec2 aux; varying vec3 vP; varying vec3 vN; varying vec3 vW; varying vec3 vL; varying vec3 vT; varying vec3 vS; varying float vA; varying mat3 vM; void main(){ vP = position; vA = aux.y; vM = mat3(modelMatrix); vN = normalize(vM * normal); vec4 w = modelMatrix * vec4(position, 1.0); vW = w.xyz; vec3 d = w.xyz - cameraPosition; atmo(cameraPosition - uPC, normalize(d), length(d), 6, vL, vT); vS = sunTrans(w.xyz - uPC); gl_Position = projectionMatrix * modelViewMatrix * vec4(position, 1.0);\n#include <logdepthbuf_vertex>\n}`,
    fragmentShader: `#include <common>\n${LOGF}\nprecision highp sampler3D; uniform sampler3D uN3; uniform sampler2D uNoise;\n${ATMO}\nvarying vec3 vP; varying vec3 vN; varying vec3 vW; varying vec3 vL; varying vec3 vT; varying vec3 vS; varying float vA; varying mat3 vM;
      float rel(vec3 p){ return texture(uN3, p).a * 0.42 + texture(uN3, p * 2.9 + 0.3).r * 0.3 + texture(uN3, p * 8.7).g * 0.18 + texture(uN3, p * 27.0).b * 0.1; }
      void main(){
        #include <logdepthbuf_fragment>
        vec3 P = vP * ${(1 / 2600).toFixed(8)}, N = normalize(vN); float h = rel(P), e = 0.005; vec3 dg = vec3(rel(P + vec3(e, 0.0, 0.0)), rel(P + vec3(0.0, e, 0.0)), rel(P + vec3(0.0, 0.0, e))) - h; dg = vM * dg; N = normalize(N - (dg - N * dot(dg, N)) * 4.5);
        float alt = length(vW - uPC) - PR; vec3 alb = mix(vec3(0.045, 0.04, 0.04), vec3(0.165, 0.142, 0.125), smoothstep(0.3, 0.72, h)); float strat = texture(uN3, vec3(0.2, vP.y * 0.0013, 0.4) + P * 0.25).r; alb *= 0.75 + 0.5 * strat;
        // Green where it is wet, pale salt where the wind has been.
        vec3 U2 = normalize(vW - uPC); float shelf = smoothstep(0.35, 0.8, dot(N, U2)); alb = mix(alb, vec3(0.09, 0.12, 0.045), shelf * smoothstep(4600.0, 2600.0, alt) * 0.8); alb = mix(alb, vec3(0.34, 0.34, 0.37), shelf * smoothstep(4300.0, 5600.0, alt) * 0.6);
        float ao = smoothstep(0.0, 0.85, vA) * (0.55 + 0.45 * smoothstep(0.25, 0.6, h)); float nl = max(dot(N, uSunDir), 0.0); vec3 V2 = normalize(cameraPosition - vW);
        vec3 c = alb * (vS * uSunI * nl / PI * smoothstep(0.1, 0.5, vA) + skyAmbient(vW - uPC, N) * ao * 1.35 + vS * uSunI * 0.03 * ao); float rim = pow(1.0 - max(dot(N, V2), 0.0), 3.0); c += vS * uSunI * rim * max(dot(-V2, uSunDir), 0.0) * 0.05;
        // Old light still in the lines of the palm.
        float ln = smoothstep(0.8, 0.9, texture(uN3, P * 0.55 + 0.2).a * 0.65 + texture(uN3, P * 1.9).a * 0.35); c += vec3(1.0, 0.42, 0.12) * ln * (0.6 + 0.4 * sin(uTime * 0.5 + vP.y * 0.002)) * 0.7 * smoothstep(1500.0, 3000.0, alt);
        gl_FragColor = vec4(c * vT + vL, 1.0);
      }` });
  load('hand.bin', (G) => { G.scale(HAND.size, HAND.size, HAND.size); G.computeBoundingSphere(); g.add(new THREE.Mesh(G, m)); });
  const s = HAND.size, qi = q.clone().invert(), solids = [[0, -2, 0, 0.5], [0, -1.2, 0, 0.5], [0, -0.4, 0, 0.45], [0, 0.4, 0, 0.5], [0, 0.95, 0, 0.5], [0.85, 0.75, -0.3, 0.22], [1, 1.2, -0.3, 0.14], [-0.5, 1.35, -0.05, 0.16], [0.18, 1.6, -0.02, 0.17], [0.2, 2.1, -0.1, 0.16], [0.5, 1.6, 0.02, 0.16], [0.56, 2.05, 0, 0.14]].map(([x, y, z, r]) => ({ c: V(x * s, y * s, z * s), r: r * s, local: (v) => v.applyQuaternion(qi) }));
  return { group: g, q, name: 'The Reaching Hand', reach: 5200, core: 4000, light: [0, 0, 0], power: 0, dim: 0, solids, ground: true, S: s };
}

export function veilCurtains() {
  const g = new THREE.Group(), rd = rng(8), pos = [], uv = [], idx = [], id = [];
  // Long wavering ribbons laid round the place where ships go up.
  for (let k = 0; k < 7; k++) {
    const n = 130, a0 = rd() * 6.28, r0 = 5200 + k * 2300, lo = 8200 + rd() * 2600, hi = lo + 3600 + rd() * 3200, sp = 1.6 + rd() * 1.4, o = pos.length / 3, f1 = 2 + rd() * 2, f2 = 6 + rd() * 4, ph = rd() * 6;
    for (let i = 0; i <= n; i++) { const u = i / n, a = a0 + u * sp, r = r0 + 1700 * Math.sin(u * 6.28 * f1 * 0.5 + ph) + 520 * Math.sin(u * 6.28 * f2 * 0.5); const x = Math.sin(a) * r, z = Math.cos(a) * r + 2500, p = toWorld(x, lo, z), q = toWorld(x * 1.04, hi, z * 1.04); pos.push(p.x, p.y, p.z, q.x, q.y, q.z); uv.push(u, 0, u, 1); id.push(k, k); if (i < n) { const j = o + i * 2; idx.push(j, j + 1, j + 2, j + 1, j + 3, j + 2); } }
  }
  const G = new THREE.BufferGeometry(); G.setAttribute('position', new THREE.Float32BufferAttribute(pos, 3)); G.setAttribute('uv', new THREE.Float32BufferAttribute(uv, 2)); G.setAttribute('kid', new THREE.Float32BufferAttribute(id, 1)); G.setIndex(idx);
  const m = new THREE.Mesh(G, new THREE.ShaderMaterial({ transparent: true, depthWrite: false, side: THREE.DoubleSide, blending: THREE.AdditiveBlending, uniforms: uni({}),
    vertexShader: `#include <common>\n${LOGV}\nattribute float kid; varying vec2 vU; varying float vK; varying vec3 vW; void main(){ vU = uv; vK = kid; vW = (modelMatrix * vec4(position, 1.0)).xyz; gl_Position = projectionMatrix * modelViewMatrix * vec4(position, 1.0);\n#include <logdepthbuf_vertex>\n}`,
    fragmentShader: `${HEAD}\nuniform float uCamAlt; uniform vec3 uPC; varying vec2 vU; varying float vK; varying vec3 vW; void main(){\n#include <logdepthbuf_fragment>
      float x = vU.x * 3.2 + vK * 1.7, v = vU.y; float w = texture(uN3, vec3(x * 0.4, vK * 0.3, uTime * 0.004)).r; float ray = texture(uN3, vec3(x * 2.6 + w * 0.8, v * 0.05, uTime * 0.007 + vK)).a, fine = texture(uN3, vec3(x * 9.0 + w * 2.0, v * 0.12, uTime * 0.012)).b; float fold = smoothstep(0.3, 0.72, texture(uN3, vec3(x * 0.7, 0.3 + vK * 0.17, uTime * 0.003)).r);
      float hgt = 0.35 + 0.65 * smoothstep(0.35, 0.8, ray); float shape = smoothstep(0.0, 0.035, v) * pow(max(0.0, 1.0 - v / hgt), 1.5) + 0.8 * exp(-v * 26.0) * smoothstep(0.0, 0.02, v); float k = (pow(ray, 2.5) * 1.6 + fine * 0.35) * fold * shape * smoothstep(0.0, 0.08, vU.x) * smoothstep(1.0, 0.92, vU.x);
      vec3 c = mix(vec3(0.12, 1.0, 0.62), vec3(0.95, 0.18, 0.55), smoothstep(0.05, 0.45, v + 0.12 * sin(vK * 2.0))); c = mix(c, vec3(0.35, 0.16, 1.0), smoothstep(0.35, 0.9, v)); float night = smoothstep(0.1, -0.2, dot(normalize(vW - uPC), uSunDir)); float d = length(vW - cameraPosition);
      gl_FragColor = vec4(c * c * k * mix(0.75, 1.3, night) * max(smoothstep(2600.0, 8500.0, uCamAlt), night * 0.6) * smoothstep(60.0, 700.0, d) * (1.0 - smoothstep(60000.0, 160000.0, uCamAlt)), 1.0); }` }));
  m.frustumCulled = false; m.renderOrder = 4; g.add(m); return { mesh: g, update(alt) { m.visible = alt < 150000; } };
}
