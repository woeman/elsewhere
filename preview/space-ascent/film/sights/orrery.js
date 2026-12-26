// The Orrery Gate: brass rings turning round a hole in the sky. Inside is a tunnel of folded colour, and it is a
// real one: 70 km long, flown through by hand, with another gate at the far end.
import * as THREE from 'three';
import { mergeGeometries } from 'three/addons/utils/BufferGeometryUtils.js';
import { KM, V, rng, stone, uni, HEAD, halo, ball, geo, fbmC } from './kit.js';
import { LOGV } from '../../shaders.js';
import { SPACE } from '../cosmos.js';

export const TUNNEL = { r: 2100, len: 70 * KM };
const COLOURS = `
  vec3 pal(float t){ t = fract(t) * 6.0; vec3 a = vec3(0.16, 0.03, 0.55), b = vec3(0.85, 0.05, 0.4), c = vec3(1.0, 0.5, 0.1), d = vec3(0.5, 0.04, 0.12), e = vec3(0.02, 0.5, 0.6), f = vec3(0.05, 0.14, 0.75);
    return t < 1.0 ? mix(a, b, smoothstep(0.0, 1.0, t)) : t < 2.0 ? mix(b, c, smoothstep(1.0, 2.0, t)) : t < 3.0 ? mix(c, d, smoothstep(2.0, 3.0, t)) : t < 4.0 ? mix(d, e, smoothstep(3.0, 4.0, t)) : t < 5.0 ? mix(e, f, smoothstep(4.0, 5.0, t)) : mix(f, a, smoothstep(5.0, 6.0, t)); }
  float gLeft = 0.0, gWall = 1e7;
  // Looking along the inside of the tunnel: four nested veils of folded pattern, each its own depth.
  vec3 tunnel(vec3 ro, vec3 rd){
    vec3 col = vec3(0.0); float T = 1.0; const float R = ${TUNNEL.r.toFixed(1)}, L = ${TUNNEL.len.toFixed(1)}; float ends = 0.0;
    for (int i = 0; i < 4; i++) {
      float rr = R * (0.52 + 0.16 * float(i)); vec2 p = ro.xy, d = rd.xy; float A = max(dot(d, d), 1e-7), Bq = dot(p, d), Cq = dot(p, p) - rr * rr, h = Bq * Bq - A * Cq; if (Cq > 0.0 && i < 3) continue; float t = (-Bq + sqrt(max(h, 0.0))) / A; vec3 q = ro + rd * t; float z = q.z; bool past = z > L || z < 0.0;
      if (past) { if (i == 3) ends = 1.0; continue; } if (i == 3) gWall = t;
      float a = atan(q.y, q.x), dist = t; float turn = z / 9000.0 * (i % 2 == 0 ? 1.0 : -1.0) + uTime * 0.06 * (float(i) - 1.5); float N = i == 3 ? 12.0 : 6.0 + 2.0 * float(i); float f = abs(fract((a + turn) / 6.2831853 * N) - 0.5) * 2.0;
      float zz = z / 5200.0 - uTime * 0.05; vec3 s = vec3(f * 0.42, zz * 0.5, float(i) * 0.27 + uTime * 0.004); vec3 w = vec3(texture(uN3, s).r, texture(uN3, s + 0.37).r, 0.0) - 0.5; float n = texture(uN3, s * vec3(1.0, 1.0, 1.0) + w * 0.55).a, m = texture(uN3, s * 2.4 + w * 0.8).a;
      float lace = pow(smoothstep(0.52, 0.93, n * 0.65 + m * 0.42), 1.6), vein = pow(1.0 - abs(f - n) , 9.0); float ringz = pow(0.5 + 0.5 * cos(zz * 25.0 + n * 6.0), 22.0);
      vec3 c = pal(z / 52000.0 + (n - 0.5) * 0.5 + float(i) * 0.09 + uTime * 0.01); float g = (i == 3 ? 0.05 + 0.3 * n * n : 0.0) + lace * lace * 1.5 + vein * 0.3 + ringz * 0.55; float haze = exp(-dist / 30000.0);
      float al = i == 3 ? 1.0 : clamp(lace * 0.5 + ringz * 0.3, 0.0, 0.75); vec3 e = c * c * g * (i == 3 ? 1.0 : 1.1) + vec3(1.0, 0.7, 0.45) * pow(lace, 6.0) * 0.6; e = mix(vec3(0.85, 0.42, 0.35) * 0.3 * (z > ro.z ? 1.0 : 0.5), e, haze); col += T * e; T *= 1.0 - al;
    }
    if (ends > 0.5) { float k = rd.z > 0.0 ? (L - ro.z) : ro.z; col += T * vec3(1.0, 0.72, 0.5) * smoothstep(12000.0, 60000.0, k) * 0.7; gLeft = T; }
    float ax = max(rd.z, -rd.z); col += vec3(1.0, 0.7, 0.42) * pow(ax, 260.0) * 0.8 * smoothstep(3000.0, 40000.0, rd.z > 0.0 ? L - ro.z : ro.z);
    return col;
  }`;

export function orreryGate(at, towards) {
  const g = new THREE.Group(); g.position.copy(at); const dir = towards.clone().sub(at).normalize(); const q = new THREE.Quaternion().setFromUnitVectors(V(0, 0, 1), dir); g.quaternion.copy(q);
  const brass = (o = {}) => stone({ a: [0.5, 0.33, 0.13], b: [0.16, 0.08, 0.035], scale: 1 / 2600, bump: 0.06, amb: [0.1, 0.09, 0.16], rim: [0.4, 0.26, 0.14], glowAt: at.clone(), glow: [2.0, 1.5, 2.4], glowR: 3400, fhead: 'uniform samplerCube uCosmos;', side: THREE.DoubleSide,
    extra: `vec3 R = reflect(-Vw, N); vec3 rf = textureLod(uCosmos, R, 0.0).rgb * 5.0 + vec3(0.02, 0.025, 0.05); float sp = pow(max(dot(R, uSunDir), 0.0), 26.0); float wear = smoothstep(0.35, 0.7, h); vec3 mt = mix(vec3(0.55, 0.3, 0.1), vec3(1.0, 0.72, 0.34), wear); col = col * 0.7 + mt * (rf + vec3(1.0, 0.9, 0.75) * sp * 2.0 * wear); col = mix(col, vec3(0.06, 0.2, 0.17) * L * 0.8, smoothstep(0.62, 0.3, crev) * 0.45); ${o.extra || ''}` });
  const M = brass();
  // A ring turned on a lathe: stepped mouldings, and teeth cut in its outer edge.
  const ring = (R, w, h, teeth, depth, seg = 288) => { const P = [[-w, -h], [-w * 0.72, -h * 1.12], [-w * 0.55, -h * 0.72], [w * 0.2, -h * 0.72], [w * 0.35, -h], [w, -h * 0.85], [w, h * 0.85], [w * 0.35, h], [w * 0.2, h * 0.72], [-w * 0.55, h * 0.72], [-w * 0.72, h * 1.12], [-w, h], [-w, -h]]; const G = new THREE.LatheGeometry(P.map(([x, y]) => new THREE.Vector2(R + x, y)), seg); if (teeth) { const p = G.attributes.position; for (let i = 0; i < p.count; i++) { const x = p.getX(i), z = p.getZ(i), r = Math.hypot(x, z); if (r > R + w * 0.8) { const a = Math.atan2(z, x), t = Math.cos(a * teeth), k = 1 + (depth * Math.max(-1, Math.min(1, t * 3))) / r; p.setX(i, x * k); p.setZ(i, z * k); } } } G.computeVertexNormals(); const n = G.toNonIndexed(); n.deleteAttribute('uv'); return n; };
  const bead = (r, x, y, z) => { const b = new THREE.SphereGeometry(r, 18, 12).toNonIndexed(); b.deleteAttribute('uv'); b.translate(x, y, z); return b; };
  const finish = (list, m = M) => { const G = mergeGeometries(list), n = G.attributes.position.count, ax = new Float32Array(n * 2); for (let i = 0; i < n; i++) ax[i * 2 + 1] = 1; G.setAttribute('aux', new THREE.BufferAttribute(ax, 2)); const o = new THREE.Mesh(G, m); o.frustumCulled = false; return o; };
  const rings = [];
  // The still ring, holding the hole open. Both gates have one.
  const gate = () => { const L = [ring(2350, 230, 260, 48, 90)]; for (let i = 0; i < 24; i++) { const a = i / 24 * Math.PI * 2; L.push(bead(70, Math.cos(a) * 2350, 290, Math.sin(a) * 2350)); L.push(bead(70, Math.cos(a) * 2350, -290, Math.sin(a) * 2350)); } const m = finish(L); m.rotation.x = Math.PI / 2; return m; };
  g.add(gate()); const far = gate(); far.position.z = TUNNEL.len; g.add(far);
  [[3300, 150, 170, 72, 60, [1, 0, 0.2], 0.05], [4150, 120, 210, 0, 0, [0.3, 1, 0], -0.036], [5050, 170, 150, 96, 70, [0.6, 0.2, 1], 0.027], [6300, 110, 280, 0, 0, [1, 0.7, 0], -0.018], [7700, 200, 180, 144, 80, [0.1, 1, 0.5], 0.012]].forEach(([R, w, h, t, d, ax, sp], k) => {
    const L = [ring(R, w, h, t, d)]; const n = 4 + k * 2; for (let i = 0; i < n; i++) { const a = i / n * Math.PI * 2; L.push(bead(w * 1.25, Math.cos(a) * R, 0, Math.sin(a) * R)); }
    if (k % 2) for (let i = 0; i < 180; i++) { const a = i / 180 * Math.PI * 2, b = new THREE.CylinderGeometry(9, 9, h * (i % 5 ? 0.35 : 0.75), 5).toNonIndexed(); b.deleteAttribute('uv'); b.translate(Math.cos(a) * (R - w - 6), 0, Math.sin(a) * (R - w - 6)); L.push(b); }
    const m = finish(L), h2 = new THREE.Group(); h2.add(m); g.add(h2); rings.push({ o: h2, ax: V(...ax).normalize(), sp, ph: k * 1.3 });
  });
  // Worlds in little, riding the rings: each a lit glass globe.
  const orbs = []; [[3300, 330, [0.1, 0.55, 0.9], [0.95, 0.7, 0.3]], [4150, 460, [0.9, 0.2, 0.25], [0.35, 0.06, 0.3]], [5050, 380, [0.25, 0.9, 0.55], [0.05, 0.2, 0.5]], [6300, 640, [0.95, 0.6, 0.2], [0.6, 0.15, 0.1]], [7700, 520, [0.55, 0.35, 1.0], [0.1, 0.5, 0.8]]].forEach(([R, r, c0, c1], k) => {
    const m = new THREE.Mesh(new THREE.SphereGeometry(r, 48, 32), new THREE.ShaderMaterial({ uniforms: uni({ uC0: new THREE.Color(...c0), uC1: new THREE.Color(...c1), uS: k * 0.31 }), vertexShader: `#include <common>\n${LOGV}\nvarying vec3 vP; varying vec3 vN; varying vec3 vV; void main(){ vP = normalize(position); vN = normalize(mat3(modelMatrix) * normal); vV = normalize(cameraPosition - (modelMatrix * vec4(position, 1.0)).xyz); gl_Position = projectionMatrix * modelViewMatrix * vec4(position, 1.0);\n#include <logdepthbuf_vertex>\n}`,
      fragmentShader: `${HEAD}\nuniform vec3 uC0, uC1; uniform float uS; varying vec3 vP; varying vec3 vN; varying vec3 vV; void main(){\n#include <logdepthbuf_fragment>\nfloat w = texture(uN3, vP * 0.3 + uS).r - 0.5; float n = texture(uN3, vec3(vP.x * 0.2, vP.y * 0.9, vP.z * 0.2) + w * 0.4 + uS + uTime * 0.004).a; float rim = pow(1.0 - max(dot(vN, vV), 0.0), 2.4); vec3 c = mix(uC1, uC0, smoothstep(0.4, 0.8, n)); c = c * c * (0.5 + 1.1 * smoothstep(0.5, 0.9, n)) + uC0 * rim * 1.6 + vec3(1.0, 0.9, 0.75) * pow(max(dot(reflect(-vV, vN), uSunDir), 0.0), 60.0) * 2.0; gl_FragColor = vec4(c * uSpaceK, 1.0); }` }));
    m.position.set(R, 0, 0); rings[k].o.add(m); m.frustumCulled = false; orbs.push(m);
  });
  // The hole itself, seen from outside: the same tunnel, looked at through its mouth.
  const inv = new THREE.Matrix4().compose(at, q, V(1, 1, 1)).invert(), tm = new THREE.ShaderMaterial({ side: THREE.DoubleSide, blending: THREE.CustomBlending, blendSrc: THREE.OneFactor, blendDst: THREE.SrcAlphaFactor, uniforms: uni({ uInv: inv }), vertexShader: `#include <common>\n${LOGV}\nvarying vec3 vL; varying vec3 vC; uniform mat4 uInv; void main(){ vL = (uInv * modelMatrix * vec4(position, 1.0)).xyz; vC = (uInv * vec4(cameraPosition, 1.0)).xyz; gl_Position = projectionMatrix * modelViewMatrix * vec4(position, 1.0);\n#include <logdepthbuf_vertex>\n}`,
    fragmentShader: `${HEAD}\nuniform float uPix;\n${SPACE}\n${COLOURS}\nvarying vec3 vL; varying vec3 vC; void main(){\n#include <logdepthbuf_fragment>\nvec3 rd = normalize(vL - vC); bool inside = vC.z > 0.0 && vC.z < ${TUNNEL.len.toFixed(1)} && length(vC.xy) < ${TUNNEL.r.toFixed(1)}; vec3 c = tunnel(inside ? vC : vL + rd, rd); if (!inside && (vC.z < 0.0 ? rd.z < 0.0 : rd.z > 0.0)) discard; if (!inside) { float r = length(vL.xy) / ${TUNNEL.r.toFixed(1)}; c += vec3(1.0, 0.75, 0.5) * smoothstep(0.86, 1.0, r) * 1.2; } gl_FragColor = vec4(c * uSpaceK, inside ? gLeft : 0.0);
#ifdef USE_LOGDEPTHBUF_EXT
if (inside) gl_FragDepthEXT = gWall > 9e6 ? 1.0 : log2(1.0 + gWall * 0.5) * logDepthBufFC * 0.5;
#endif
}` });
  const mouth = new THREE.Mesh(new THREE.CircleGeometry(TUNNEL.r, 96), tm), exit = new THREE.Mesh(new THREE.CircleGeometry(TUNNEL.r, 96), tm); exit.position.z = TUNNEL.len; for (const m of [mouth, exit]) { m.frustumCulled = false; g.add(m); }
  const pipe = new THREE.Mesh(new THREE.SphereGeometry(1, 24, 16), tm); pipe.frustumCulled = false; pipe.renderOrder = -70; pipe.visible = false; g.add(pipe);
  g.add(halo(15 * KM, `float a = atan(q.y, q.x) + uTime * 0.02; float ry = texture(uN3, vec3(cos(a) * 0.7, sin(a) * 0.7, uTime * 0.008)).a; c = mix(vec3(0.9, 0.35, 1.0), vec3(1.0, 0.65, 0.3), ry) * pow(1.0 - r, 4.0) * (0.12 + 0.5 * ry * ry);`, {}, 4));
  const loc = V(), s = { group: g, q, name: 'The Orrery Gate', reach: 82 * KM, core: 9 * KM, light: [1.0, 0.6, 0.75], power: 1.1, solids: [], dir, exitAt: at.clone().addScaledVector(dir, TUNNEL.len), inTunnel: false,
    update(t, dt, d, ship, cam) {
      for (const r of rings) r.o.quaternion.setFromAxisAngle(r.ax, r.ph + t * r.sp);
      loc.copy(cam).applyMatrix4(inv); const inside = loc.z > 0 && loc.z < TUNNEL.len && Math.hypot(loc.x, loc.y) < TUNNEL.r; s.inTunnel = inside; pipe.visible = inside; mouth.visible = exit.visible = !inside; far.visible = !inside || loc.z > TUNNEL.len - 26000; for (const r of rings) r.o.visible = !inside; 
      if (inside) { pipe.position.copy(loc); pipe.scale.setScalar(2e5); }
    } };
  return s;
}
