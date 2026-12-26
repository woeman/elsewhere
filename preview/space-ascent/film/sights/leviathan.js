// The Leviathan: something the size of a country, made of stars, swimming a slow ring through the dark.
import * as THREE from 'three';
import { KM, V, rng, uni, HEAD, halo } from './kit.js';
import { LOGV, LOGF } from '../../shaders.js';

const L = 62 * KM, ORB = 78 * KM;
const PROF = [[0, 0], [0.0053, 0.16], [0.013, 0.31], [0.05, 0.5], [0.085, 0.74], [0.115, 0.78], [0.15, 0.66], [0.2, 0.74], [0.29, 1], [0.4, 0.93], [0.54, 0.68], [0.7, 0.42], [0.84, 0.22], [0.95, 0.09], [1, 0.02]];
function prof(s) { for (let i = 1; i < PROF.length; i++) if (s <= PROF[i][0]) { const a = PROF[i - 1], b = PROF[i], t = (s - a[0]) / (b[0] - a[0]), k = t * t * (3 - 2 * t); return a[1] + (b[1] - a[1]) * k; } return 0.02; }

// The swim: a wave runs from head to tail, the great wings beat, and the whole body leans round its ring.
const SWIM = `
  vec3 swim(vec3 p, float fin){
    float z = p.z / ${L.toFixed(1)}; float tail = 0.5 - z; float ph = z * 5.6 + uTime * 0.42; float amp = (0.05 + tail * tail * 0.95) * 7200.0;
    float w = abs(p.x) / 21000.0; float beat = sin(uTime * 0.42 + z * 3.0 - w * 1.7);
    p.y += fin * pow(w, 1.45) * 9500.0 * beat; p.x *= 1.0 - fin * w * 0.16 * beat * beat;
    p.y += sin(ph) * amp * 0.62; p.x += sin(ph * 0.62 + 1.3) * amp * 0.55;
    p.x -= p.z * p.z / (2.0 * ${ORB.toFixed(1)}); return p;
  }`;
export function leviathan(at) {
  const g = new THREE.Group(), body = new THREE.Group(); g.position.copy(at); g.add(body);
  const pos = [], nor = [], par = [], idx = [];
  // par = (s along the body, v round or across it, which part: 0 body, 1 wing, 2 sail, 3 ribbon)
  const grid = (nu, nv, f, part) => { const o = pos.length / 3; for (let i = 0; i <= nu; i++) for (let j = 0; j <= nv; j++) { const r = f(i / nu, j / nv); pos.push(r[0], r[1], r[2]); nor.push(0, 0, 0); par.push(r[3], r[4], part); if (i < nu && j < nv) { const k = o + i * (nv + 1) + j; idx.push(k, k + 1, k + nv + 1, k + 1, k + nv + 2, k + nv + 1); } } };
  const zs = (s) => (0.5 - s) * L, R = 4300;
  grid(190, 44, (u, v) => { const a = v * Math.PI * 2, r = prof(u) * R, c = Math.cos(a), s = Math.sin(a); const belly = s < 0 ? 0.86 : 1.0 + 0.1 * Math.exp(-Math.pow((u - 0.2) * 7, 2)); const jaw = u < 0.13 && Math.abs(s) < 0.22 ? 0.9 : 1; return [c * r * 1.08 * jaw, s * r * belly + (u < 0.12 ? -600 * (0.12 - u) / 0.12 : 0), zs(u), u, v]; }, 0);
  const nBody = idx.length;
  for (const sd of [-1, 1]) {
    // Wings: long, swept, with a ragged trailing edge.
    grid(96, 22, (u, v) => { const span = u * 19000, sw = Math.pow(u, 1.35) * 13500, chord = 9500 * Math.pow(1 - u, 0.72) + 350, rag = v > 0.7 ? (v - 0.7) / 0.3 * (1500 * Math.sin(u * 34) + 1100 * Math.sin(u * 71 + 1)) * (0.3 + u) : 0; return [sd * (R * 0.72 + span), -700 * (1 - u) + 500 * Math.sin(v * 3.14) * (1 - u), zs(0.2) - sw - v * chord - rag, 0.2 + v * 0.16 + u * 0.1, u, 0]; }, 1);
    grid(40, 10, (u, v) => { const chord = 4300 * Math.pow(1 - u, 0.8) + 150; return [sd * (R * 0.36 + u * 5600), -600 - u * 900, zs(0.6) - Math.pow(u, 1.2) * 4600 - v * chord, 0.6 + v * 0.05, u]; }, 1);
    // Horns swept back off the brow, and long feelers trailing from the jaw.
    grid(40, 4, (u, v) => { const w = (v - 0.5) * 900 * Math.pow(1 - u, 1.2); return [sd * (R * 0.5 + 2600 * Math.sin(u * 2.2)), R * 0.45 + 3600 * Math.sin(u * 1.5) + w * 0.5, zs(0.09) - u * 11500 + w, 0.1, u * 0.7]; }, 3);
    for (const [k, y] of [[0, -0.3], [1, -0.55]]) grid(60, 3, (u, v) => { const w = (v - 0.5) * 420 * Math.pow(1 - u, 0.7); return [sd * (R * 0.38 + 4200 * Math.pow(u, 0.7) + 900 * Math.sin(u * 8 + k * 2)), R * y - 2600 * u * (k + 0.6) + 700 * Math.sin(u * 7 + k) + w, zs(0.035) + 3000 * Math.sin(u * 2.6) * (1 - u) - u * (24000 + k * 6000), 0.1, u]; }, 3);
    // Tail streamers.
    grid(80, 5, (u, v) => { const wv = Math.sin(u * 9 + sd) * 900 * u; return [sd * (150 + Math.pow(u, 0.8) * 5200) + wv, (v - 0.5) * (1900 * Math.pow(1 - u, 0.8) + 60) * (1 + 0.5 * Math.sin(u * 5)), zs(0.965) - u * 25000, 0.97, u]; }, 3);
  }
  grid(170, 10, (u, v) => { const s = 0.13 + u * 0.72, h = 4200 * Math.pow(Math.sin(Math.min(1, u * 1.02) * Math.PI), 0.7) * (0.75 + 0.25 * Math.abs(Math.sin(u * 40))); return [0, prof(s) * R * 0.96 + v * h, zs(s) - v * h * 0.75, s, v]; }, 2);
  const geo = new THREE.BufferGeometry(); geo.setAttribute('position', new THREE.Float32BufferAttribute(pos, 3)); geo.setAttribute('par', new THREE.Float32BufferAttribute(par, 3)); geo.setIndex(idx); geo.computeVertexNormals(); geo.addGroup(0, nBody, 0); geo.addGroup(nBody, idx.length - nBody, 1);
  const mk = (blend, frag) => new THREE.ShaderMaterial({ side: THREE.DoubleSide, transparent: true, depthWrite: false, blending: THREE.CustomBlending, blendSrc: THREE.OneFactor, blendDst: THREE.OneMinusSrcAlphaFactor, uniforms: uni({}),
    vertexShader: `#include <common>\n${LOGV}\nattribute vec3 par; uniform float uTime; varying vec3 vP; varying vec3 vN; varying vec3 vW; varying vec3 vR; ${SWIM} void main(){ vP = position; vR = par; vec3 p = swim(position, par.z == 1.0 ? 1.0 : 0.0); vN = normalize(mat3(modelMatrix) * normal); vW = (modelMatrix * vec4(p, 1.0)).xyz; gl_Position = projectionMatrix * modelViewMatrix * vec4(p, 1.0);\n#include <logdepthbuf_vertex>\n}`,
    fragmentShader: frag });
  const fins = mk(0, `${HEAD}\nvarying vec3 vP; varying vec3 vN; varying vec3 vW; varying vec3 vR;
    float st(vec3 p, float want){ vec3 i = floor(p), f = fract(p) - 0.5; float h = h13(i); if (h > want) return 0.0; vec3 o = vec3(h13(i + 3.1), h13(i + 7.7), h13(i + 1.9)) - 0.5; float d = length(f - o * 0.6); return (0.3 + 3.0 * pow(h13(i + 5.0), 6.0)) * smoothstep(0.17, 0.0, d); }
    void main(){
      #include <logdepthbuf_fragment>
      vec3 V = normalize(cameraPosition - vW); float ndv = abs(dot(normalize(vN), V)), rim = pow(1.0 - ndv, 2.6); vec3 q = vP / 24000.0;
      vec3 w = vec3(texture(uN3, q + uTime * 0.0012).r, texture(uN3, q + 0.4).r, texture(uN3, q + 0.8).r) - 0.5; float n = texture(uN3, q * 1.7 + w * 0.7).a, m = texture(uN3, q * 0.8 - w * 0.4).r;
      vec3 teal = vec3(0.03, 0.62, 0.72), vio = vec3(0.36, 0.1, 0.95), rose = vec3(0.95, 0.14, 0.45), gold = vec3(1.0, 0.62, 0.22);
      vec3 c = mix(vio, teal, smoothstep(0.35, 0.65, m)); c = mix(c, rose, smoothstep(0.58, 0.8, n) * 0.7); c *= c * 0.9; float al, k; if (vR.z > 0.5) rim = 0.0;
      // Depth: stars held at two depths inside it.
      vec3 inn = (vP - V * 900.0) / 620.0, inn2 = (vP - V * 3600.0) / 1150.0; float stars = st(inn, 0.12) + st(inn2, 0.2) * 1.4;
      // Close to, the skin is finely grained and lit from under.
      float fine = texture(uN3, vP / 3400.0 + w * 0.3).a * 0.6 + texture(uN3, vP / 1300.0).r * 0.4; c *= 0.45 + 1.25 * smoothstep(0.3, 0.75, fine);
      if (vR.z < 0.5) { float s = vR.x, fl = abs(fract(vR.y + 0.25) - 0.5) * 2.0; float rb = exp(-pow((fract(s * 46.0 + abs(fract(vR.y + 0.25) - 0.5) * 2.2) - 0.5) * 5.2, 2.0)) * smoothstep(0.13, 0.2, s) * (1.0 - smoothstep(0.42, 0.62, s)) * smoothstep(0.02, 0.3, ndv) * smoothstep(0.03, 0.2, fl) * (1.0 - smoothstep(0.5, 0.92, fl));  float sp = exp(-pow((fract(vR.y + 0.75) - 0.5) * 26.0, 2.0)) * smoothstep(0.05, 0.12, s) * (0.25 + 0.75 * pow(0.5 + 0.5 * cos(s * 377.0), 2.0)); float beat = 0.55 + 0.45 * sin(uTime * 0.8 + s * 22.0);
        c = c * (0.03 + 0.4 * pow(smoothstep(0.42, 0.9, n), 2.0)) + gold * gold * (rb * 0.3 + sp * 0.8) * beat + mix(vio * vio, teal * teal, smoothstep(0.3, 0.7, m)) * rim * mix(0.5, 1.5, smoothstep(0.02, 0.14, s)) + c * rim * 0.5; al = 0.88;
        float e = length(vec2((s - 0.085) * 62.0, (abs(fract(vR.y + 0.25) - 0.5) - 0.18) * 38.0)); c += (vec3(1.0, 0.85, 0.5) * exp(-e * e * 7.0) * 9.0 + vec3(0.1, 0.7, 0.9) * exp(-e * 2.2) * 0.8); }
      else if (vR.z < 1.5) { float ray = pow(0.5 + 0.5 * cos(vR.x * 300.0 + vR.y * 5.0), 7.0); float edge = 1.0 - smoothstep(0.55, 1.0, vR.y); float ts = 0.55 + 0.45 * sin(uTime * 0.6 - vR.y * 9.0); c = c * (0.06 + 0.3 * n * n) + mix(teal * teal, vio * vio, vR.y) * ray * 0.45 * ts + rose * rose * pow(vR.y, 4.0) * 0.4; al = 0.55 * (0.35 + 0.65 * edge); float tip = smoothstep(1.0, 0.72, vR.y); c *= tip; al *= tip; }
      else if (vR.z < 2.5) { float ray = pow(0.5 + 0.5 * cos(vR.x * 330.0), 9.0); c = c * 0.1 + mix(gold * gold, vio * vio, vR.y) * ray * 0.5 * (1.0 - vR.y * 0.6) + vio * vio * 0.05; al = 0.35 * (1.0 - vR.y); float foot = smoothstep(0.0, 0.2, vR.y); c *= foot; al *= foot; }
      else { c = mix(teal * teal, rose * rose, vR.y) * (0.25 + 0.6 * n) * pow(1.0 - vR.y, 1.2); al = 0.2 * (1.0 - vR.y); }
      if (vR.z > 0.5) { float nr = smoothstep(150.0, 2200.0, length(cameraPosition - vW)); c *= nr; al *= nr; } // fly through a wing and it parts
      c += (vec3(0.7, 0.88, 1.0) * stars) * 1.3; gl_FragColor = vec4(c * uSpaceK * 1.35, al * uSpaceK);
    }`);
  // The body hides what is behind it (its own far side too); the fins and feelers stay sheer.
  const hide = fins.clone(), k0 = 60 * 45 + 11, nm = geo.attributes.normal; Object.assign(hide.uniforms, fins.uniforms);
  hide.depthWrite = true; hide.side = nm.getX(k0) * pos[k0 * 3] + nm.getY(k0) * pos[k0 * 3 + 1] > 0 ? THREE.FrontSide : THREE.BackSide;
  const skin = new THREE.Mesh(geo, [hide, fins]);
  skin.frustumCulled = false; skin.renderOrder = 5; body.add(skin);
  // Star-points along its surface, so it still reads as a constellation from far away.
  const N = 15000, rd = rng(19), pp = new Float32Array(N * 3), pd = new Float32Array(N * 4), a = V(), b = V(), c = V();
  for (let i = 0; i < N; i++) { const t = Math.floor(rd() * idx.length / 3) * 3; a.fromArray(pos, idx[t] * 3); b.fromArray(pos, idx[t + 1] * 3); c.fromArray(pos, idx[t + 2] * 3); let u = rd(), v = rd(); if (u + v > 1) { u = 1 - u; v = 1 - v; } a.multiplyScalar(1 - u - v).addScaledVector(b, u).addScaledVector(c, v); const part = par[idx[t] * 3 + 2]; pp.set([a.x + (rd() - 0.5) * 260, a.y + (rd() - 0.5) * 260, a.z + (rd() - 0.5) * 260], i * 3); pd.set([24 + 90 * Math.pow(rd(), 5), 0.35 + 3.2 * Math.pow(rd(), 5), rd(), part === 1 ? 1 : 0], i * 4); }
  const pg = new THREE.BufferGeometry(); pg.setAttribute('position', new THREE.BufferAttribute(pp, 3)); pg.setAttribute('dat', new THREE.BufferAttribute(pd, 4));
  const pts = new THREE.Points(pg, new THREE.ShaderMaterial({ transparent: true, depthWrite: false, blending: THREE.AdditiveBlending, uniforms: uni({}),
    vertexShader: `#include <common>\n${LOGV}\nattribute vec4 dat; uniform float uTime, uPix, uSpaceK; varying vec3 vC; ${SWIM} void main(){ vec3 p = swim(position, dat.w); vec4 mv = modelViewMatrix * vec4(p, 1.0); gl_Position = projectionMatrix * mv; float s = dat.x / length(mv.xyz) / uPix; gl_PointSize = clamp(s * 2.2, 1.7, 40.0); float tw = 0.65 + 0.35 * sin(uTime * (0.7 + dat.z * 2.0) + dat.z * 60.0); vC = mix(vec3(0.45, 0.85, 1.0), mix(vec3(0.75, 0.5, 1.0), vec3(1.0, 0.75, 0.45), step(0.8, dat.z)), step(0.55, dat.z)) * dat.y * tw * uSpaceK * min(1.0, 0.3 + s);\n#include <logdepthbuf_vertex>\n#ifdef USE_LOGDEPTHBUF_EXT\nvFragDepth = 1.0 + max(1.0, gl_Position.w - 420.0);\n#endif\n}`,
    fragmentShader: `#include <common>\n${LOGF}\nvarying vec3 vC; void main(){\n#include <logdepthbuf_fragment>\nfloat r = length(gl_PointCoord - 0.5) * 2.0; gl_FragColor = vec4(vC * exp(-r * r * 4.0) * smoothstep(1.0, 0.7, r), 1.0); }` }));
  pts.frustumCulled = false; pts.renderOrder = 6; body.add(pts);
  const s = { group: g, name: 'The Leviathan', reach: ORB + 45 * KM, core: 46 * KM, light: [0.25, 0.75, 1.0], power: 0.7, solids: [], ORB, L, head: V(), fwd: V(), mid: V(), centre: at.clone(),
    // Where it is at a moment (used by the runs too).
    where(t, out) { const a = 0.9 + t * 0.0105; return out.set(Math.cos(a) * ORB, Math.sin(a * 2) * 6 * KM, Math.sin(a) * ORB); },
    update(t) { s.where(t, body.position); s.where(t + 6, a).sub(body.position).normalize(); s.fwd.copy(a); b.set(0, 1, 0); c.crossVectors(b, a).normalize(); b.crossVectors(a, c); M.makeBasis(c, b, a); body.quaternion.setFromRotationMatrix(M); s.mid.copy(body.position).add(at); s.head.copy(s.mid).addScaledVector(a, L * 0.42); s.up.copy(b); s.side.copy(c); }, always: true, up: V(0, 1, 0), side: V(1, 0, 0) };
  const M = new THREE.Matrix4(); s.update(0); return s;
}
