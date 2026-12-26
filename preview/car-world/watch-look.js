// Watch me play: richer looks for the camera. Loaded only by watch-run.js, so ordinary play is unchanged.
// Everything here is drawn in code: no downloads. It dresses what art.js and world.js have already built.
import * as THREE from 'three';
import { makeNoise, rng, smooth, clamp, lerp } from './noise.js';
import { H, N, SIZE, HALF, STEP, roadAt, groundRaw, treeMats, seasonUniforms, roadMaterials, coastZ, LOCH, waterUniforms } from './world.js';

const V3 = THREE.Vector3, C = (h) => new THREE.Color(h), W = window.Watch;
const shared = { uTime: { value: 0 }, uNight: { value: 0 }, uLeafy: { value: 1 } };

const NOISE = `
float wh(vec2 p){ p = fract(p * vec2(0.1031, 0.1030)); p += dot(p, p.yx + 33.33); return fract((p.x + p.y) * p.x * 7.13); }
float wn(vec2 p){ vec2 i = floor(p), f = fract(p); f = f*f*(3.0-2.0*f);
  return mix(mix(wh(i), wh(i+vec2(1,0)), f.x), mix(wh(i+vec2(0,1)), wh(i+vec2(1,1)), f.x), f.y); }
float wf(vec2 p){ float s=0.0,a=0.5; for(int i=0;i<4;i++){ s+=a*wn(p); p=mat2(1.6,1.2,-1.2,1.6)*p; a*=0.5; } return s/0.9375; }`;
const BUMP = `
vec3 wBump(vec3 N, vec3 p, float h){ vec3 sx=dFdx(p), sy=dFdy(p); vec3 r1=cross(sy,N), r2=cross(N,sx); float det=dot(sx,r1);
  vec2 dh=vec2(dFdx(h),dFdy(h)); vec3 g=sign(det)*(dh.x*r1+dh.y*r2); return normalize(abs(det)*N - g + N*1e-7); }`;


//FINISH
class Finish {
  constructor(renderer) {
    this.r = renderer; const o = { type: THREE.HalfFloatType, depthBuffer: false };
    this.main = new THREE.WebGLRenderTarget(4, 4, { type: THREE.HalfFloatType, samples: 4 });
    this.a = [0, 1, 2, 3].map(() => new THREE.WebGLRenderTarget(4, 4, o)); this.b = [0, 1, 2, 3].map(() => new THREE.WebGLRenderTarget(4, 4, o));
    this.sc = new THREE.Scene(); this.cam = new THREE.OrthographicCamera(-1, 1, 1, -1, 0, 1); this.q = new THREE.Mesh(new THREE.PlaneGeometry(2, 2), null); this.q.frustumCulled = false; this.sc.add(this.q);
    const vs = 'varying vec2 vU; void main(){ vU = uv; gl_Position = vec4(position.xy, 0.0, 1.0); }', mk = (u, f) => new THREE.ShaderMaterial({ uniforms: u, vertexShader: vs, fragmentShader: f, depthTest: false, depthWrite: false });
    this.bright = mk({ t: { value: null }, uE: { value: 1 } }, 'uniform sampler2D t; uniform float uE; varying vec2 vU; void main(){ vec3 c = min(texture2D(t, vU).rgb * uE, vec3(12.0)); float l = max(c.r, max(c.g, c.b)); gl_FragColor = vec4(c * smoothstep(0.75, 1.9, l), 1.0); }');
    this.blur = mk({ t: { value: null }, d: { value: new THREE.Vector2() } }, 'uniform sampler2D t; uniform vec2 d; varying vec2 vU; void main(){ vec3 c = texture2D(t, vU).rgb * 0.227; c += (texture2D(t, vU + d * 1.385).rgb + texture2D(t, vU - d * 1.385).rgb) * 0.316; c += (texture2D(t, vU + d * 3.23).rgb + texture2D(t, vU - d * 3.23).rgb) * 0.0703; gl_FragColor = vec4(c, 1.0); }');
    this.mix = mk({ t: { value: null }, b0: { value: null }, b1: { value: null }, b2: { value: null }, b3: { value: null }, uSun: { value: new THREE.Vector3() }, uSunC: { value: new THREE.Color() }, uE: { value: 1 }, uSat: { value: 1 }, uTint: { value: new THREE.Vector3(1, 1, 1) }, uT: { value: 0 }, uAsp: { value: 1 }, uWhite: { value: 0 } }, `
      uniform sampler2D t, b0, b1, b2, b3; uniform vec3 uSun, uSunC, uTint; uniform float uE, uSat, uT, uAsp, uWhite; varying vec2 vU;
      vec3 aces(vec3 v){ v *= 0.72; return clamp((v * (2.51 * v + 0.03)) / (v * (2.43 * v + 0.59) + 0.14), 0.0, 1.0); }
      void main(){
        vec3 c = texture2D(t, vU).rgb * uE;
        vec3 bl = texture2D(b0, vU).rgb * 0.3 + texture2D(b1, vU).rgb * 0.3 + texture2D(b2, vU).rgb * 0.26 + texture2D(b3, vU).rgb * 0.24; c += bl * 0.42;
        if (uSun.z > 0.0) { vec2 dv = (uSun.xy - vU) / 22.0, p = vU + dv * fract(sin(dot(vU, vec2(12.9, 78.2))) * 43758.5); vec3 s = vec3(0.0); float w = 1.0; for (int i = 0; i < 22; i++) { s += texture2D(b1, clamp(p, 0.0, 1.0)).rgb * w; w *= 0.94; p += dv; } c += s / 22.0 * 0.6 * uSun.z; }
        c *= uTint; c = aces(c); c = pow(c, vec3(1.0 / 2.2));
        float l = dot(c, vec3(0.3, 0.59, 0.11)); c = mix(vec3(l), c, uSat); c = mix(c, c * c * (3.0 - 2.0 * c), 0.28);
        vec2 q = (vU - 0.5) * vec2(min(uAsp, 1.8) / 1.5, 1.0); c *= 1.0 - 0.5 * smoothstep(0.32, 1.05, length(q));
        c += (fract(sin(dot(vU + fract(uT), vec2(41.3, 289.1))) * 45758.5) - 0.5) * 0.018;
        gl_FragColor = vec4(mix(c, vec3(1.0, 0.99, 0.96), uWhite), 1.0); }`);
    this.size = new THREE.Vector2(); this.v = new V3();
  }
  pass(m, to) { this.q.material = m; this.r.setRenderTarget(to); this.r.render(this.sc, this.cam); }
  draw(scene, camera, mood, sunDir, time, white) {
    const r = this.r, s = r.getDrawingBufferSize(this.size); if (W.g.px) W.g.px.value = s.y / 400; if (this.main.width !== s.x || this.main.height !== s.y) { this.main.setSize(s.x, s.y); for (let i = 0; i < 4; i++) { const k = 4 << i; this.a[i].setSize(Math.max(2, s.x / k | 0), Math.max(2, s.y / k | 0)); this.b[i].setSize(this.a[i].width, this.a[i].height); } }
    r.setRenderTarget(this.main); r.render(scene, camera);
    const sh = r.shadowMap.autoUpdate; r.shadowMap.autoUpdate = false;
    this.bright.uniforms.t.value = this.main.texture; this.bright.uniforms.uE.value = mood.exp; this.pass(this.bright, this.a[0]);
    for (let i = 0; i < 4; i++) { const u = this.blur.uniforms, w = this.a[i].width, h = this.a[i].height; if (i) { u.t.value = this.a[i - 1].texture; u.d.value.set(0.5 / w, 0); this.pass(this.blur, this.a[i]); }
      for (let k = 0; k < 2; k++) { u.t.value = this.a[i].texture; u.d.value.set((1 + k) / w, 0); this.pass(this.blur, this.b[i]); u.t.value = this.b[i].texture; u.d.value.set(0, (1 + k) / h); this.pass(this.blur, this.a[i]); } }
    const u = this.mix.uniforms; u.t.value = this.main.texture; for (let i = 0; i < 4; i++) u['b' + i].value = this.a[i].texture;
    const v = this.v.copy(camera.position).addScaledVector(sunDir, 1000).project(camera); const f = camera.getWorldDirection(new V3()).dot(sunDir);
    const edge = Math.max(Math.abs(v.x), Math.abs(v.y)); u.uSun.value.set(v.x * 0.5 + 0.5, v.y * 0.5 + 0.5, f > 0 ? smooth(1.7, 0.8, edge) * smooth(0.1, 0.4, f) : 0);
    u.uE.value = mood.exp; u.uSat.value = mood.sat; u.uTint.value.set(...mood.tint); u.uT.value = time % 10; u.uAsp.value = s.x / s.y; u.uWhite.value = white || 0;
    r.setRenderTarget(null); this.pass(this.mix, null); r.shadowMap.autoUpdate = sh;
  }
}


//MESHER
class Mesher {
  constructor() { this.p = []; this.n = []; this.c = []; this.u = []; }
  tri(a, b, c, ca, cb, cc, na, nb, nc, ua = [0.02, 0.02], ub = ua, uc = ua) { this.p.push(...a, ...b, ...c); this.n.push(...na, ...nb, ...nc); this.c.push(...ca, ...cb, ...cc); this.u.push(...ua, ...ub, ...uc); }
  limb(a, b, ra, rb, col, seg = 6) {
    const A = new V3(...a), B = new V3(...b), d = B.clone().sub(A).normalize(), x = new V3(d.y, d.z, d.x).cross(d).normalize(), y = d.clone().cross(x);
    for (let i = 0; i < seg; i++) { const t0 = i / seg * 6.283, t1 = (i + 1) / seg * 6.283, n0 = x.clone().multiplyScalar(Math.cos(t0)).addScaledVector(y, Math.sin(t0)), n1 = x.clone().multiplyScalar(Math.cos(t1)).addScaledVector(y, Math.sin(t1));
      const p = (P, n, r) => P.clone().addScaledVector(n, r).toArray(); const a0 = p(A, n0, ra), a1 = p(A, n1, ra), b0 = p(B, n0, rb), b1 = p(B, n1, rb), N0 = n0.toArray(), N1 = n1.toArray();
      this.tri(a0, a1, b0, col, col, col, N0, N1, N0); this.tri(a1, b1, b0, col, col, col, N1, N1, N0); }
  }
  build() { const g = new THREE.BufferGeometry(); g.setAttribute('position', new THREE.Float32BufferAttribute(this.p, 3)); g.setAttribute('normal', new THREE.Float32BufferAttribute(this.n, 3)); g.setAttribute('color', new THREE.Float32BufferAttribute(this.c, 3)); g.setAttribute('uv', new THREE.Float32BufferAttribute(this.u, 2)); g.computeBoundingSphere(); return g; }
}

function boughTexture() {
  const c = document.createElement('canvas'); c.width = 128; c.height = 128; const x = c.getContext('2d'), r = rng(12); x.lineCap = 'round';
  const twig = (x0, y0, a, len, w) => { const x1 = x0 + Math.cos(a) * len, y1 = y0 + Math.sin(a) * len; x.strokeStyle = '#6b5a48'; x.lineWidth = w; x.beginPath(); x.moveTo(x0, y0); x.lineTo(x1, y1); x.stroke();
    const n = Math.round(len / 1.5); for (let i = 0; i <= n; i++) { const u = i / n, px = x0 + (x1 - x0) * u, py = y0 + (y1 - y0) * u; for (const s of [-1, 1]) { const l = Math.round(120 + r() * 135); x.strokeStyle = `rgb(${l},${l},${l})`; x.lineWidth = 1.7; const b = a + s * (0.75 + r() * 0.35), q = 6.5 * (1 - u * 0.35); x.beginPath(); x.moveTo(px, py); x.lineTo(px + Math.cos(b) * q, py + Math.sin(b) * q); x.stroke(); } } };
  twig(8, 64, 0, 112, 3); for (let i = 0; i < 9; i++) { const u = i / 9, px = 16 + u * 88, l = 46 * Math.pow(1 - u, 0.75) + 9; twig(px, 64, 0.85, l, 1.6); twig(px, 64, -0.85, l, 1.6); }
  x.fillStyle = '#fff'; x.fillRect(0, 118, 10, 10);
  const t = new THREE.CanvasTexture(c); t.colorSpace = THREE.SRGBColorSpace; t.anisotropy = 4; return t;
}
let boughTex = null;
function pine(v, frost) {
  const M = new Mesher(), r = rng(50 + v), H = 9.5 + v * 1.6, tiers = 12;
  M.limb([0, -0.4, 0], [0, H * 0.55, 0], 0.22, 0.12, C('#4a382a').toArray(), 6); M.limb([0, H * 0.55, 0], [0, H * 0.99, 0], 0.12, 0.02, C('#4a382a').toArray(), 5);
  const dark = C(['#1d3524', '#223a22', '#263a26'][v]), tip = C(['#5b8550', '#6b8c4e', '#5f8a5e'][v]), snow = C('#dbe5f2');
  for (let t = 0; t < tiers; t++) {
    const k = t / (tiers - 1), y = H * (0.13 + 0.83 * k), R = (2.75 - 2.35 * Math.pow(k, 0.85)) * (0.88 + r() * 0.24), n = k > 0.8 ? 5 : 8, off = r() * 6;
    for (let i = 0; i < n; i++) {
      const a = off + i / n * 6.283 + (r() - 0.5) * 0.3, L = R * (0.82 + r() * 0.36), dr = 0.32 + r() * 0.22 - k * 0.35, w = L * 0.44 + 0.12, y0 = y + (r() - 0.5) * 0.3, ca = Math.cos(a), sa = Math.sin(a), tw = (r() - 0.5) * 0.5;
      const at = (u, s) => [ca * L * u - sa * w * s, y0 - dr * L * u * u + Math.abs(s) * -0.14 * w + s * tw * w * 0.6, sa * L * u + ca * w * s];
      const n0 = [ca * 0.35, 0.93, sa * 0.35], n1 = [ca * 0.75, 0.66, sa * 0.75], c0 = dark.clone().toArray(), c1 = dark.clone().lerp(tip, 0.75 + r() * 0.25); if (frost) c1.lerp(snow, 0.3 + r() * 0.35); const c2 = c1.toArray();
      for (const s of [-1, 1]) { const A = at(0, 0), D = at(1, 0), E = at(1, s), B = at(0, s), v0 = 0.5, v1 = 0.5 + s * 0.5; M.tri(A, D, E, c0, c2, c2, n0, n1, n1, [0.06, v0], [1, v0], [1, v1]); M.tri(A, E, B, c0, c2, c0, n0, n1, n0, [0.06, v0], [1, v1], [0.06, v1]); }
    }
  }
  return M.build();
}
function leafTexture() {
  const c = document.createElement('canvas'); c.width = c.height = 128; const x = c.getContext('2d'), r = rng(31);
  for (let i = 0; i < 62; i++) { const a = r() * 6.28, d = Math.sqrt(r()) * 50, px = 66 + Math.cos(a) * d, py = 66 + Math.sin(a) * d, s = 0.62 + r() * 0.38, l = Math.round(165 + r() * 90);
    x.save(); x.translate(px, py); x.rotate(r() * 6.28); x.scale(s, s); x.fillStyle = `rgb(${l},${l},${l})`; x.beginPath(); x.moveTo(0, -11); x.quadraticCurveTo(9, -3, 0, 12); x.quadraticCurveTo(-9, -3, 0, -11); x.fill(); x.restore(); }
  x.fillStyle = '#fff'; x.fillRect(0, 118, 10, 10);
  const t = new THREE.CanvasTexture(c); t.colorSpace = THREE.SRGBColorSpace; t.anisotropy = 4; return t;
}

function softDot() {
  const c = document.createElement('canvas'); c.width = c.height = 64; const x = c.getContext('2d');
  const g = x.createRadialGradient(32, 32, 0, 32, 32, 32); g.addColorStop(0, 'rgba(255,255,255,1)'); g.addColorStop(0.4, 'rgba(255,255,255,0.5)'); g.addColorStop(1, 'rgba(255,255,255,0)');
  x.fillStyle = g; x.fillRect(0, 0, 64, 64); return new THREE.CanvasTexture(c);
}

// A pool of point particles with per-particle colour, size and life.
class Particles {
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
      uniforms: { uMap: { value: softDot() }, uScale: { value: 600 }, uPx: (W.g.px ||= { value: 1 }) },
      vertexShader: 'uniform float uPx; attribute float size; attribute float alpha; varying vec3 vC; varying float vA; void main(){ vC=color; vA=alpha; vec4 mv=modelViewMatrix*vec4(position,1.0); gl_PointSize = uPx * min(size * 420.0 / max(1.0, -mv.z), 220.0); gl_Position=projectionMatrix*mv; }',
      fragmentShader: 'uniform sampler2D uMap; varying vec3 vC; varying float vA; void main(){ vec4 t=texture2D(uMap, gl_PointCoord); gl_FragColor=vec4(vC, t.a*vA); }',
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


// ------------------------------------------------------------------ haze that thins with height
function hazeEverywhere() {
  const K = THREE.ShaderChunk;
  K.fog_pars_vertex = '#ifdef USE_FOG\n varying float vFogDepth; varying float vFogY;\n#endif\n';
  K.fog_vertex = '#ifdef USE_FOG\n vFogDepth = -mvPosition.z; vFogY = (inverse(viewMatrix) * mvPosition).y;\n#endif\n';
  K.fog_pars_fragment = '#ifdef USE_FOG\n uniform vec3 fogColor; varying float vFogDepth; varying float vFogY; uniform float fogNear; uniform float fogFar;\n#endif\n';
  K.fog_fragment = `#ifdef USE_FOG
    float hazeT = 1.0 - exp(-pow(max(0.0, vFogDepth - fogNear * 0.3) / (fogFar * 0.62), 1.25));
    hazeT *= mix(0.5, 0.95, exp(-max(vFogY - 30.0, 0.0) * 0.005));
    gl_FragColor.rgb = mix(gl_FragColor.rgb, fogColor, clamp(hazeT, 0.0, 1.0));
  #endif`;
}

// ------------------------------------------------------------------ mountains: loose rock slides off anything too steep
function weather(H, w, h, cell, limit, rounds, keep, blur = 3) {
  for (let b = 0; b < blur; b++) { const S = H.slice(); for (let j = 1; j < h - 1; j++) for (let i = 1; i < w - 1; i++) { const k = j * w + i; if (keep && keep[k]) continue; H[k] = S[k] * 0.36 + (S[k - 1] + S[k + 1] + S[k - w] + S[k + w]) * 0.16; } }
  const N = [-1, 1, -w, w, -w - 1, w + 1, -w + 1, w - 1];
  for (let r = 0; r < rounds; r++) {
    const fwd = r & 1;
    for (let jj = 1; jj < h - 1; jj++) { const j = fwd ? jj : h - 1 - jj; for (let ii = 1; ii < w - 1; ii++) {
      const i = fwd ? ii : w - 1 - ii, k = j * w + i; if (keep && keep[k]) continue;
      let best = 0, bk = -1; const c = H[k];
      for (let n = 0; n < 8; n++) { const d = (c - H[k + N[n]]) - limit * cell * (n > 3 ? 1.41 : 1); if (d > best) { best = d; bk = k + N[n]; } }
      if (bk >= 0) { H[k] -= best * 0.5; if (!keep || !keep[bk]) H[bk] += best * 0.42; }
    } }
  }
  // the outermost rows and columns were never touched above
  for (let j = 0; j < h; j++) { H[j * w] = H[j * w + 1]; H[j * w + w - 1] = H[j * w + w - 2]; } for (let i = 0; i < w; i++) { H[i] = H[w + i]; H[(h - 1) * w + i] = H[(h - 2) * w + i]; }
}
// Only the high ground, well away from any road, is touched.
export function soften(H, N) { const n = N + 1, keep = new Uint8Array(n * n); for (let j = 0; j < n; j++) for (let i = 0; i < n; i++) { const x = -HALF + i * STEP, z = -HALF + j * STEP; if (H[j * n + i] < 105 || z > 300 || roadAt(x, z, 40).road) keep[j * n + i] = 1; } weather(H, n, n, STEP, 0.95, 26, keep, 3);
  // gullies and buttresses, so no summit is a plain cone
  const NZ = makeNoise(41); for (let j = 1; j < N; j++) for (let i = 1; i < N; i++) { const k = j * n + i; if (keep[k]) continue; const x = -HALF + i * STEP, z = -HALF + j * STEP, a = smooth(115, 230, H[k]); if (a) H[k] += a * ((NZ.ridged(x / 150, z / 150, 4) - 0.45) * 62 + NZ.fbm(x / 34, z / 34, 3) * 9); } }

// ------------------------------------------------------------------ land, road and stone: close-up detail
function terrain(mat) {
  const old = mat.onBeforeCompile;
  mat.onBeforeCompile = (s, r) => { old(s, r); s.fragmentShader = s.fragmentShader.replace('varying vec4 vBiome;', NOISE + BUMP + '\nvarying vec4 vBiome;')
    .replace('clamp(fl, 0.0, 1.0) * 0.75', 'clamp(fl, 0.0, 1.0) * 0.45')
    .replace('vec3 moor = mix(uMoor, uHeather,', 'vec3 moor = mix(uMoor, mix(vec3(dot(uHeather, vec3(0.33))), uHeather, 0.62) * vec3(0.9, 0.85, 0.85),')
    .replace('float chalk = vBiome.z * smoothstep(0.35, 0.6, slope);', 'vec3 gN = normalize(cross(dFdx(vWPos), dFdy(vWPos))); float face = smoothstep(0.22, 0.4, 1.0 - abs(gN.y) + (vn(p * 0.35 + h * 0.2) - 0.5) * 0.1); float chalk = max(vBiome.z * smoothstep(0.35, 0.6, slope), step(0.35, vBiome.z) * face);')
    .replace('col = mix(col, chalkC, chalk);', `float run = p.x * 0.8 + p.y * 0.6; float crack = smoothstep(0.42, 0.2, wf(vec2(run * 0.16 + wn(vec2(run, h) * 0.07) * 1.5, h * 0.025))), bed = smoothstep(0.62, 0.8, wn(vec2(run * 0.02, h * 0.75)));
      chalkC *= (1.0 - 0.42 * crack) * (1.0 - 0.22 * bed) * (0.82 + 0.3 * wf(vec2(run * 0.35, h * 0.22))); chalkC = mix(chalkC, vec3(0.42, 0.46, 0.27), 0.65 * smoothstep(0.6, 0.72, wf(vec2(run * 0.09, h * 0.07) + 5.0))); chalkC = mix(chalkC, chalkC * vec3(0.62, 0.66, 0.6), smoothstep(9.0, 2.0, h)); rock *= 1.0 - chalk;
      col = mix(col, chalkC, chalk);
      float meadowK = (1.0 - chalk) * (1.0 - clamp(rock, 0.0, 1.0)) * (1.0 - vBiome.x) * (1.0 - vBiome.y), big = wf(p * 0.011 + 4.0), mid = wf(p * 0.045 + 9.0);
      col = mix(col, col * vec3(0.6, 0.68, 0.58), smoothstep(0.5, 0.68, big) * meadowK); col = mix(col, vec3(0.34, 0.31, 0.14) * (0.6 + 0.8 * dot(col, vec3(1.0))), smoothstep(0.54, 0.7, mid) * 0.5 * meadowK);`)
    .replace('vec4 diffuseColor = vec4( col, opacity );', `
      float dst = length(vViewPosition), nearK = 1.0 - smoothstep(40.0, 240.0, dst); float na = wf(p * 0.9), nc = wn(p * 5.5), nb = wf(p * 0.12 + 3.0), snowK = clamp(sn, 0.0, 1.0);
      float rk = clamp(rock, 0.0, 1.0); float strata = wf(vec2(h * 0.24 + wn(p * 0.05) * 3.0, (p.x + p.y) * 0.03));
      col *= mix(1.0, 0.6 + 0.52 * na + 0.28 * nc, (0.35 + 0.65 * nearK) * (1.0 - 0.8 * snowK)) * (0.8 + 0.4 * nb);
      col *= mix(1.0, 0.45 + 0.95 * strata * (0.6 + 0.8 * wf(vec2(p.x + p.y, h) * 0.3)), rk * (1.0 - snowK));
      float drift = wf(p * 0.35 + vec2(h * 0.1, 0.0)); col = mix(col, col * vec3(0.8, 0.87, 1.0), snowK * smoothstep(0.55, 0.35, drift) * 0.7);
      float gl = dot(col, vec3(0.3, 0.59, 0.11)); col = mix(vec3(gl), col, 0.72) * mix(vec3(0.8, 0.74, 0.72), vec3(1.0), snowK);
      vec4 diffuseColor = vec4( col, opacity );`)
    .replace('#include <normal_fragment_maps>', `#include <normal_fragment_maps>
      float foot = max(length(dFdx(p)), length(dFdy(p))), fineK = 1.0 - smoothstep(0.03, 0.12, foot), midK = 1.0 - smoothstep(0.04, 0.2, foot);
      normal = wBump(normal, -vViewPosition, (na * 0.3 * midK + nc * 0.04 * fineK) * nearK * (1.0 - 0.75 * snowK) + drift * 0.35 * snowK * nearK + (strata * 1.6 + wf(vec2(p.x - p.y, h) * 0.3) * 1.2) * rk);`)
    .replace('#include <lights_physical_fragment>', '#include <lights_physical_fragment>\n material.specularColor *= mix(0.12, 1.0, snowK);')
    .replace('#include <roughnessmap_fragment>', '#include <roughnessmap_fragment>\n roughnessFactor = mix(roughnessFactor, 0.55, snowK * smoothstep(0.72, 0.9, wn(vWPos.xz * 60.0)) * nearK);'); };
  mat.customProgramCacheKey = () => 'w-terrain'; mat.needsUpdate = true;
}
function patch(mat, key, col, bump) {
  mat.onBeforeCompile = (s) => {
    Object.assign(s.uniforms, { uSnowW: seasonUniforms.uSnowAmt, uSnowL: seasonUniforms.uSnowLine });
    s.vertexShader = s.vertexShader.replace('#include <common>', '#include <common>\nvarying vec3 vWP; varying vec3 vWN;').replace('#include <fog_vertex>', `#include <fog_vertex>
      vec4 wpD = vec4(transformed, 1.0); vec3 wnD = objectNormal;
      #ifdef USE_INSTANCING
        wpD = instanceMatrix * wpD; wnD = mat3(instanceMatrix) * wnD;
      #endif
      vWP = (modelMatrix * wpD).xyz; vWN = normalize(mat3(modelMatrix) * wnD);`);
    s.fragmentShader = s.fragmentShader.replace('#include <common>', '#include <common>\nvarying vec3 vWP; varying vec3 vWN; uniform float uSnowW, uSnowL;\n' + NOISE + BUMP).replace('#include <color_fragment>', '#include <color_fragment>\n' + col).replace('#include <normal_fragment_maps>', '#include <normal_fragment_maps>\n' + bump);
  };
  mat.customProgramCacheKey = () => 'w-' + key; mat.needsUpdate = true;
}
const SNOWTOP = 'float sT = uSnowW * step(uSnowL, 60.0) * smoothstep(0.55, 0.8, vWN.y + (wn(vWP.xz * 1.5) - 0.5) * 0.3); diffuseColor.rgb = mix(diffuseColor.rgb, vec3(0.9, 0.93, 0.98), sT);';

// ------------------------------------------------------------------ trees: boughs and leaves, near and far
const grey = (v) => [v, v, v];
function fir(v) {
  const M = new Mesher(), r = rng(50 + v), HH = 10.5, tiers = 12;
  for (let t = 0; t < tiers; t++) { const k = t / (tiers - 1), y = HH * (0.13 + 0.83 * k), R = (2.75 - 2.35 * Math.pow(k, 0.85)) * (0.88 + r() * 0.24), n = k > 0.8 ? 5 : 8, off = r() * 6;
    for (let i = 0; i < n; i++) { const a = off + i / n * 6.283 + (r() - 0.5) * 0.3, L = R * (0.82 + r() * 0.36), dr = 0.32 + r() * 0.22 - k * 0.35, w = L * 0.44 + 0.12, y0 = y + (r() - 0.5) * 0.3, ca = Math.cos(a), sa = Math.sin(a), tw = (r() - 0.5) * 0.5;
      const at = (u, s) => [ca * L * u - sa * w * s, y0 - dr * L * u * u + Math.abs(s) * -0.14 * w + s * tw * w * 0.6, sa * L * u + ca * w * s], n0 = [ca * 0.35, 0.93, sa * 0.35], n1 = [ca * 0.75, 0.66, sa * 0.75], c0 = grey(0.62), c1 = grey(1.5 + r() * 0.7);
      for (const s of [-1, 1]) { const A = at(0, 0), D = at(1, 0), E = at(1, s), B = at(0, s), v1 = 0.5 + s * 0.5; M.tri(A, D, E, c0, c1, c1, n0, n1, n1, [0.06, 0.5], [1, 0.5], [1, v1]); M.tri(A, E, B, c0, c1, c0, n0, n1, n0, [0.06, 0.5], [1, v1], [0.06, v1]); } } }
  return M.build();
}
const LEAFY = { birch: { H: 3.6, blobs: [[0, 6.6, 0, 1.5], [0.6, 5.2, 0.4, 1.2], [-0.6, 5.6, -0.3, 1.2], [0.1, 8.1, 0, 1.0], [-0.2, 4.4, 0.6, 0.9]], r0: 0.17 }, oak: { H: 3.2, blobs: [[0, 6.8, 0, 2.2], [2.0, 5.7, 0.6, 1.7], [-1.9, 5.9, -0.7, 1.7], [0.3, 5.6, 2.0, 1.6], [-0.4, 5.7, -2.0, 1.6], [0.2, 8.4, 0.3, 1.5]], r0: 0.48 }, rowan: { H: 2.2, blobs: [[0, 4.8, 0, 1.5], [1.0, 4.0, 0.4, 1.2], [-0.9, 4.1, -0.4, 1.2], [0, 3.8, 1.0, 1.0]], r0: 0.2 } };
function leafy(kind) { const L = LEAFY[kind], M = new Mesher(), r = rng(kind.length * 31), mid = new V3(0, L.H + 2, 0), rnd = [];
  for (const [bx, by, bz, br] of L.blobs) for (let i = 0; i < Math.round(br * (kind === 'oak' ? 11 : 13)); i++) { const d = new V3(r() - 0.5, r() - 0.42, r() - 0.5).normalize(), p = new V3(bx, by, bz).addScaledVector(d, br * (0.5 + r() * 0.5)), s = (kind === 'oak' ? 0.85 : 0.58) + r() * 0.35, q = new THREE.Quaternion().setFromEuler(new THREE.Euler(r() * 6, r() * 6, r() * 6)), ux = new V3(s, 0, 0).applyQuaternion(q), uy = new V3(0, s, 0).applyQuaternion(q);
    const n = p.clone().sub(mid).normalize().multiplyScalar(0.75).add(d.multiplyScalar(0.35)).add(new V3(0, 0.25, 0)).normalize().toArray(), c = grey(0.62 + 0.6 * clamp((p.y - L.H) / 5, 0, 1) + r() * 0.45), P = (a, b) => p.clone().addScaledVector(ux, a).addScaledVector(uy, b).toArray(), A = P(-1, -1), B = P(1, -1), D = P(1, 1), E = P(-1, 1), k = r();
    M.tri(A, B, D, c, c, c, n, n, n, [0.03, 0], [1, 0], [1, 1]); M.tri(A, D, E, c, c, c, n, n, n, [0.03, 0], [1, 1], [0.03, 1]); for (let z = 0; z < 6; z++) rnd.push(p.x, p.y, p.z, k); }
  const g = M.build(); g.setAttribute('aLeaf', new THREE.Float32BufferAttribute(rnd, 4)); return g; }
function bones(kind) { const M = new Mesher(), r = rng(kind.length * 17); if (kind === 'pine') { M.limb([0, -0.4, 0], [0, 6, 0], 0.24, 0.13, [1, 1, 1], 6); M.limb([0, 6, 0], [0, 10.3, 0], 0.13, 0.02, [1, 1, 1], 5); return M.build(); }
  const L = LEAFY[kind], w = [1, 1, 1]; M.limb([0, -0.4, 0], [0.05, L.H, 0.05], L.r0, L.r0 * 0.62, w, 7); for (const [x, y, z, br] of L.blobs) { M.limb([0.05, L.H * (0.75 + r() * 0.25), 0.05], [x * 0.8, y - 0.2, z * 0.8], L.r0 * 0.42, L.r0 * 0.14, w, 5); for (let i = 0; i < 4; i++) { const a = r() * 6.28; M.limb([x * 0.65, y - 0.6, z * 0.65], [x + Math.cos(a) * br * 0.8, y + r() * br * 0.8, z + Math.sin(a) * br * 0.8], L.r0 * 0.13, 0.012, w, 3); } } return M.build(); }

function forest(g, group) {
  const kinds = ['pine', 'birch', 'oak', 'rowan'], leafT = leafTexture(), boughT = boughTexture(), cells = [], m4 = new THREE.Matrix4(), CELL = 200;
  const face = (s) => { s.fragmentShader = s.fragmentShader.replace('#include <normal_fragment_begin>', THREE.ShaderChunk.normal_fragment_begin.replace('gl_FrontFacing ? 1.0 : - 1.0', '1.0')).replace('#include <map_fragment>', '#include <map_fragment>\n diffuseColor.a *= 1.0 + 0.9 * smoothstep(30.0, 200.0, length(vViewPosition));'); };
  for (const kind of kinds) {
    const cm = treeMats[kind], canopy = group.children.find((o) => o.isInstancedMesh && o.material === cm), trunk = group.children[group.children.indexOf(canopy) + 1], pineK = kind === 'pine', geo = pineK ? fir(0) : leafy(kind), leg = bones(kind);
    const near = new THREE.MeshLambertMaterial({ map: pineK ? boughT : leafT, alphaTest: pineK ? 0.36 : 0.42, side: THREE.DoubleSide, vertexColors: true });
    near.color = cm.color; // one colour, turned by the season
    near.onBeforeCompile = (s) => { face(s); s.uniforms.uTime = shared.uTime; s.uniforms.uLeafy = shared.uLeafy; s.uniforms.uSnowW = seasonUniforms.uSnowAmt; s.uniforms.uSnowL = seasonUniforms.uSnowLine;
      s.vertexShader = s.vertexShader.replace('#include <common>', `#include <common>\nuniform float uTime, uLeafy, uSnowW, uSnowL; ${pineK ? '' : 'attribute vec4 aLeaf;'}`).replace('#include <begin_vertex>', `#include <begin_vertex>
        float wo = instanceMatrix[3][0]; ${pineK ? '' : 'transformed = mix(aLeaf.xyz, transformed, step(aLeaf.w, uLeafy));'} transformed.xz += vec2(sin(uTime * 1.3 + wo + position.y), cos(uTime * 1.1 + wo * 1.7 + position.x)) * 0.045 * max(0.0, position.y - 2.0) * 0.5;`)
        .replace('#include <color_vertex>', `#include <color_vertex>\n ${pineK ? 'float sw = uSnowW * step(uSnowL, 60.0); vColor.xyz = mix(vColor.xyz, vec3(3.6, 3.4, 3.6), sw * smoothstep(0.7, 1.6, color.x) * 0.55);' : ''}`); };
    // bake a picture of the tree for the far woods
    const S = kind === 'oak' ? 9.4 : pineK ? 11.2 : 9.6, rt = new THREE.WebGLRenderTarget(256, 256, { generateMipmaps: true, minFilter: THREE.LinearMipmapLinearFilter, magFilter: THREE.LinearFilter }), sc = new THREE.Scene(), bm = new THREE.Mesh(geo, new THREE.MeshBasicMaterial({ map: near.map, alphaTest: near.alphaTest, side: THREE.DoubleSide, vertexColors: true, color: '#8c8c8c', toneMapped: false })); sc.add(bm);
    const cam = new THREE.OrthographicCamera(-S / 2, S / 2, S, 0, 0.1, 60); cam.position.set(0, 0, 20); cam.updateMatrixWorld(); const R = g.renderer, tm = R.toneMapping, cc = R.getClearColor(new THREE.Color()), ca = R.getClearAlpha(); R.toneMapping = THREE.NoToneMapping; R.setRenderTarget(rt); R.setClearColor(0x707070, 0); R.clear(); R.render(sc, cam); R.setRenderTarget(null); R.setClearColor(cc, ca); R.toneMapping = tm;
    const F = new Mesher(); for (const a of [0, 1.57]) { const x = Math.cos(a) * S / 2, z = Math.sin(a) * S / 2, n = [0, 0.8, 0.6], n2 = [0, 0.35, 0.94], w = grey(1.75); F.tri([-x, 0, -z], [x, 0, z], [x, S, z], w, w, w, n2, n2, n, [0, 0], [1, 0], [1, 1]); F.tri([-x, 0, -z], [x, S, z], [-x, S, -z], w, w, w, n2, n, n, [0, 0], [1, 1], [0, 1]); }
    const farG = F.build(), far = new THREE.MeshLambertMaterial({ map: rt.texture, alphaTest: 0.3, side: THREE.DoubleSide, vertexColors: true }); far.color = cm.color; if (!pineK) far.onBeforeCompile = (s) => { face(s); s.uniforms.uLeafy = shared.uLeafy; s.fragmentShader = s.fragmentShader.replace('#include <common>', '#include <common>\nuniform float uLeafy;').replace('#include <alphatest_fragment>', 'if (uLeafy < 0.2) discard;\n#include <alphatest_fragment>'); }; else far.onBeforeCompile = face;
    const tm2 = new THREE.MeshStandardMaterial({ color: kind === 'birch' ? '#cfcac0' : '#4b3a2a', roughness: 1 }); patch(tm2, 'bark' + kind, `float bk = wf(vec2(atan(vWN.z, vWN.x) * 3.0, vWP.y * ${kind === 'birch' ? '5.0' : '1.2'})); diffuseColor.rgb *= ${kind === 'birch' ? 'mix(0.18, 1.0, smoothstep(0.32, 0.46, bk))' : '0.55 + 0.9 * bk'};`, 'normal = wBump(normal, -vViewPosition, bk * 0.05);');
    const by = new Map(); for (let i = 0; i < canopy.count; i++) { canopy.getMatrixAt(i, m4); const x = m4.elements[12], z = m4.elements[14], k = Math.floor(x / CELL) + ',' + Math.floor(z / CELL); if (!by.has(k)) by.set(k, []); by.get(k).push(m4.clone()); }
    for (const [k, L] of by) { const [cx, cz] = k.split(',').map(Number), mk = (gg, mm) => { const o = new THREE.InstancedMesh(gg, mm, L.length); return o; }; const a = mk(geo, near), b = mk(farG, far), t = mk(leg, tm2); L.forEach((m, i) => a.setMatrixAt(i, m)); b.instanceMatrix = t.instanceMatrix = a.instanceMatrix; a.castShadow = t.castShadow = true; a.receiveShadow = true; group.add(a, b, t); a.computeBoundingSphere(); b.boundingSphere = a.boundingSphere; t.boundingSphere = a.boundingSphere; for (const o of [a, b, t]) o.matrixAutoUpdate = false; cells.push({ x: (cx + 0.5) * CELL, z: (cz + 0.5) * CELL, a, b, t, pineK }); }
    group.remove(canopy, trunk); canopy.geometry.dispose(); trunk.geometry.dispose(); canopy.dispose(); trunk.dispose();
  }
  return (p) => { for (const c of cells) { const d = Math.max(0, Math.hypot(c.x - p.x, c.z - p.z) - CELL * 0.5), n = d < 170; c.a.visible = n && (c.pineK || shared.uLeafy.value > 0.02); c.b.visible = !n && d < 2300; c.t.visible = d < 420; } };
}

// ------------------------------------------------------------------ grass along the roads
function meadow(g, group, small) {
  const n = N + 1, t = new Float32Array(n * n * 4);
  for (let j = 0; j < n; j++) for (let i = 0; i < n; i++) { const k = j * n + i, h = H[k], x = -HALF + i * STEP, z = -HALF + j * STEP; const sl = Math.hypot(H[j * n + Math.min(N, i + 1)] - H[j * n + Math.max(0, i - 1)], H[Math.min(N, j + 1) * n + i] - H[Math.max(0, j - 1) * n + i]) / (2 * STEP);
    let a = (1 - smooth(0.45, 0.8, sl)) * smooth(3, 6, h) * (1 - smooth(230, 300, h)); if (z > coastZ(x) - 6) a = 0; if (h < LOCH.level + 0.8 && Math.hypot((x - LOCH.x) / LOCH.rx, (z - LOCH.z) / LOCH.rz) < 1.15) a = 0; t[k * 4] = h; t[k * 4 + 1] = a; t[k * 4 + 2] = smooth(250, 700, x); t[k * 4 + 3] = smooth(120, 240, h); }
  const hT = new THREE.DataTexture(t, n, n, THREE.RGBAFormat, THREE.FloatType); hT.magFilter = hT.minFilter = THREE.LinearFilter; hT.needsUpdate = true;
  // distance from the road's edge, so no blade grows through the tarmac
  const RN = 2048, d8 = new Uint8Array(RN * RN).fill(255), px = SIZE / RN; for (const r of W.g.roads) for (let i = 0; i < r.n; i++) { const cx = (r.xs[i] + HALF) / px, cz = (r.zs[i] + HALF) / px; for (let b = -9; b <= 9; b++) for (let a = -9; a <= 9; a++) { const u = Math.round(cx) + a, v = Math.round(cz) + b; if (u < 0 || v < 0 || u >= RN || v >= RN) continue; const d = Math.hypot((u + 0.5) * px - HALF - r.xs[i], (v + 0.5) * px - HALF - r.zs[i]) - r.half, q = clamp(Math.round((d + 6) / 16 * 255), 0, 255), k = v * RN + u; if (q < d8[k]) d8[k] = q; } }
  const rT = new THREE.DataTexture(d8, RN, RN, THREE.RedFormat); rT.magFilter = rT.minFilter = THREE.LinearFilter; rT.needsUpdate = true;
  const uCam = { value: new V3() }, uCar = { value: new V3(0, -999, 0) };
  const make = (count, Wd, geo, o) => {
    const gg = new THREE.InstancedBufferGeometry(); for (const k in geo.attributes) gg.setAttribute(k, geo.attributes[k]); gg.setIndex(geo.index); gg.instanceCount = count; const r = rng(o.seed), off = new Float32Array(count * 4); for (let i = 0; i < count; i++) { off[i * 4] = r() * Wd; off[i * 4 + 1] = r() * Wd; off[i * 4 + 2] = r() * 6.28; off[i * 4 + 3] = r(); } gg.setAttribute('aOff', new THREE.InstancedBufferAttribute(off, 4));
    const m = new THREE.MeshLambertMaterial({ side: THREE.DoubleSide, vertexColors: true });
    m.onBeforeCompile = (s) => { Object.assign(s.uniforms, seasonUniforms, { uH: { value: hT }, uR: { value: rT }, uCam, uCar, uTime: shared.uTime, uW: { value: Wd } });
      s.vertexShader = s.vertexShader.replace('#include <common>', `#include <common>
        uniform sampler2D uH, uR; uniform float uW, uTime, uFlowerAmt, uSnowLine, uSnowAmt; uniform vec3 uCam, uCar, uGrass, uGrass2, uMoor, uHeather, uVerge, uFlowers; attribute vec4 aOff;
        float hsh(vec2 p){ p = fract(p*vec2(123.34, 456.21)); p += dot(p, p+45.32); return fract(p.x*p.y); }
        float vn(vec2 p){ vec2 i=floor(p), f=fract(p); f=f*f*(3.-2.*f); return mix(mix(hsh(i),hsh(i+vec2(1,0)),f.x), mix(hsh(i+vec2(0,1)),hsh(i+vec2(1,1)),f.x), f.y); }`)
        .replace('#include <color_vertex>', '').replace('#include <beginnormal_vertex>', 'vec3 objectNormal = vec3(0.0, 1.0, 0.0);')
        .replace('#include <begin_vertex>', `
          vec2 wp = uCam.xz + mod(aOff.xy - uCam.xz + uW * 0.5, uW) - uW * 0.5; vec2 guv = (wp / ${SIZE.toFixed(1)} + 0.5) * ${(N / n).toFixed(6)} + ${(0.5 / n).toFixed(6)};
          vec4 ht = texture2D(uH, guv); float d = length(wp - uCam.xz), rd = texture2D(uR, wp / ${SIZE.toFixed(1)} + 0.5).r * 16.0 - 6.0, rn = aOff.w;
          float clump = vn(wp * 0.35), patchy = vn(wp * 0.06 + 5.0), moorK = max(ht.b, ht.a * 0.7), verge = 1.0 - smoothstep(1.0, 6.0, rd);
          float fade = (1.0 - smoothstep(uW * 0.36, uW * 0.5, d)) * smoothstep(${o.from}, d), snow = uSnowAmt * smoothstep(uSnowLine - 35.0, uSnowLine + 35.0, ht.r + 20.0);
          float amount = ht.g * smoothstep(0.55, 1.6, rd) * ${o.flower ? 'step(rn, 0.25 + uFlowerAmt * smoothstep(0.35, 0.75, vn(wp * 0.045 + 11.0)) + moorK * 0.25) * smoothstep(0.02, 0.2, uFlowerAmt)' : '(1.0 - 0.35 * moorK * step(0.6, rn))'};
          float hgt = (0.35 + 0.65 * rn) * (0.4 + 0.85 * clump) * amount * fade * ${o.tall} * (0.75 + 0.7 * verge * patchy) * (1.0 - 0.45 * snow) * smoothstep(0.8, 3.0, d);
          vec3 p = position; float cs = cos(aOff.z), sn = sin(aOff.z); p.xz *= ${o.wide} * step(0.03, hgt); p.y *= hgt; float bend = position.y * position.y * hgt; p = vec3(p.x * cs - p.z * sn, p.y, p.x * sn + p.z * cs);
          float gust = vn(wp * 0.028 - vec2(uTime * 0.42, uTime * 0.2)); float lean = 0.12 + 0.7 * gust * gust + 0.08 * sin(uTime * 2.6 + wp.x * 0.7 + rn * 6.0); p.x += lean * bend * 0.9; p.z += lean * bend * 0.4;
          vec2 away = wp - uCar.xz; float pd = length(away); if (pd < 4.0) { p.xz += normalize(away + 0.001) * (4.0 - pd) * position.y * 0.14; p.y *= smoothstep(0.6, 2.6, pd); }
          vec3 transformed = vec3(wp.x, ht.r - 0.05, wp.y) + p;
          vec3 gc = mix(uGrass, uGrass2, smoothstep(0.35, 0.75, vn(wp * 0.012) * 0.65 + vn(wp * 0.05) * 0.35)); gc = mix(gc, mix(uMoor, uHeather, smoothstep(0.45, 0.7, vn(wp * 0.03 + 7.0))), moorK); gc = mix(gc, uVerge, verge * 0.5); gc = mix(vec3(dot(gc, vec3(0.3, 0.59, 0.11))), gc, 0.66) * vec3(0.82, 0.72, 0.66);
          vec3 tip = gc * vec3(1.5, 1.32, 1.1) + vec3(0.02, 0.02, 0.0); vColor = mix(gc * (0.5 + 0.3 * clump), tip * (0.75 + 0.5 * rn) * (0.85 + 0.4 * gust), position.y); vColor = mix(vColor, vec3(0.86, 0.9, 0.97), snow * smoothstep(0.1, 0.7, position.y) * 0.75);
          ${o.flower ? 'vColor = mix(vColor, uFlowers * (0.55 + 0.5 * rn), color.r * (1.0 - snow));' : ''}`);
      s.fragmentShader = s.fragmentShader.replace('#include <normal_fragment_begin>', THREE.ShaderChunk.normal_fragment_begin.replace('gl_FrontFacing ? 1.0 : - 1.0', '1.0')); };
    m.customProgramCacheKey = () => 'cg' + o.seed; const mesh = new THREE.Mesh(gg, m); mesh.frustumCulled = false; mesh.receiveShadow = true; group.add(mesh);
  };
  const blade = new THREE.BufferGeometry(), bp = [], bc = [], bi = []; for (const [ox, oz, a, h] of [[0, 0, 0, 1], [0.07, 0.05, 1.4, 0.82], [-0.06, 0.06, 2.6, 0.9]]) { const b = bp.length / 3, ca = Math.cos(a), sa = Math.sin(a); for (const [x, y, z] of [[-0.011, 0, 0], [0.011, 0, 0], [-0.009, 0.5, 0.03], [0.009, 0.5, 0.03], [0, 1, 0.12]]) { bp.push(ox + x * ca - z * sa, y * h, oz + x * sa + z * ca); bc.push(0, 0, 0); } bi.push(b, b + 1, b + 2, b + 1, b + 3, b + 2, b + 2, b + 3, b + 4); }
  blade.setAttribute('position', new THREE.Float32BufferAttribute(bp, 3)); blade.setAttribute('color', new THREE.Float32BufferAttribute(bc, 3)); blade.setIndex(bi);
  const head = new THREE.BufferGeometry(), hp = [], hc = [], hi = []; for (const a of [0, 1.57]) { const b = hp.length / 3, ca = Math.cos(a), sa = Math.sin(a); for (const [x, y, k] of [[-0.006, 0, 0], [0.006, 0, 0], [-0.03, 0.6, 1], [0.03, 0.6, 1], [-0.03, 0.85, 1], [0.03, 0.85, 1], [0, 1.08, 1]]) { hp.push(x * ca, y, x * sa); hc.push(k, k, k); } hi.push(b, b + 1, b + 2, b + 1, b + 3, b + 2, b + 2, b + 3, b + 4, b + 3, b + 5, b + 4, b + 4, b + 5, b + 6); }
  head.setAttribute('position', new THREE.Float32BufferAttribute(hp, 3)); head.setAttribute('color', new THREE.Float32BufferAttribute(hc, 3)); head.setIndex(hi);
  const k = small ? 0.45 : 1; make(Math.round(120000 * k), 72, blade, { seed: 9, tall: '0.95', wide: '1.25', from: '-1.0, 0.0' }); make(Math.round(56000 * k), 330, blade, { seed: 10, tall: '1.05', wide: '(1.8 + d * 0.04)', from: '24.0, 40.0' }); make(Math.round(22000 * k), 100, head, { seed: 11, tall: '0.85', wide: '0.8', from: '-1.0, 0.0', flower: 1 });
  return { uCam, uCar };
}

// ------------------------------------------------------------------ sky
function sky(mesh) {
  const m = mesh.material, u = m.uniforms; Object.assign(u, { uTime: shared.uTime, uNight: shared.uNight, uCover: { value: 0.5 } });
  m.fragmentShader = `uniform vec3 uTop, uHor, uGlow, uSun; uniform float uTime, uNight, uCover; varying vec3 vD; ${NOISE}
    float cl(vec2 p){ float s=0.0,a=0.52; for(int i=0;i<6;i++){ s+=a*wn(p); p=mat2(1.6,1.2,-1.2,1.6)*p+0.7; a*=0.5; } return s; }
    void main(){ vec3 d = normalize(vD), S = normalize(uSun); float e = max(d.y, 0.0), sd = max(dot(d, S), 0.0);
      vec3 col = mix(uHor, mix(uHor, uTop, 0.55), smoothstep(0.0, 0.16, e)); col = mix(col, uTop * 0.85, smoothstep(0.08, 0.75, e));
      col += uGlow * (pow(sd, 6.0) * 0.3 + pow(sd, 60.0) * 0.7) * (1.0 - uNight * 0.75);
      col += mix(uGlow * smoothstep(0.99955, 0.9998, sd) * 9.0, vec3(2.4, 2.5, 2.7) * smoothstep(0.99935, 0.9996, sd) * (0.65 + 0.35 * wf(d.xy * 60.0)), uNight);
      if (uNight > 0.01) { vec2 q = vec2(atan(d.z, d.x), d.y) * 260.0, sc = floor(q); float st = wh(sc + 3.7); col += step(0.982, st) * smoothstep(0.34, 0.0, length(fract(q) - 0.5)) * smoothstep(0.03, 0.3, d.y) * (0.6 + 0.4 * sin(uTime * (2.0 + st * 3.0) + st * 90.0)) * uNight * 1.2;
        float az = atan(d.x, d.z), cu = wf(vec2(az * 2.6 + uTime * 0.012, 2.0 + uTime * 0.02)), up = (d.y - (0.2 + 0.12 * sin(az * 1.7 + uTime * 0.03) + 0.12 * cu)) / 0.34, ray = 0.55 + 0.45 * wn(vec2(az * 46.0 + cu * 9.0, uTime * 0.25)); float au = smoothstep(0.0, 0.12, up) * exp(-max(up, 0.0) * 2.6) * ray * smoothstep(0.38, 0.7, cu); col += mix(vec3(0.1, 0.95, 0.55), vec3(0.45, 0.2, 0.9), smoothstep(0.1, 0.8, up)) * au * 0.5 * uNight * smoothstep(0.2, -0.6, d.z); }
      vec2 cp = d.xz / (e + 0.16) * 1.15 + vec2(uTime * 0.006, uTime * 0.003); float den = cl(cp), lit = cl(cp + S.xz * 0.16), c = smoothstep(1.0 - uCover, 1.28 - uCover, den), sh = clamp(0.55 + (den - lit) * 3.4, 0.0, 1.0);
      vec3 cd = mix(uTop * 0.55 + 0.16, uHor * 0.45, 0.5), cb = mix(vec3(1.0), uGlow, 0.45) * 1.05; vec3 cc = mix(cd, cb, sh) + uGlow * pow(sd, 6.0) * 0.5; cc = mix(cc, cc * vec3(0.09, 0.11, 0.19), uNight); cc = mix(cc, uHor, (1.0 - smoothstep(0.02, 0.3, e)) * 0.55);
      col = mix(col, cc, c * smoothstep(0.0, 0.12, d.y) * 0.93); float hi = smoothstep(0.5, 0.95, wf(vec2(cp.x * 0.5 + cp.y * 0.2, cp.y * 2.4) + 20.0)); col = mix(col, mix(cb, uHor, 0.4), hi * 0.22 * smoothstep(0.1, 0.4, e) * (1.0 - c) * (1.0 - uNight));
      col = mix(col, uHor * 0.85, smoothstep(0.02, -0.1, d.y)); gl_FragColor = vec4(max(col, 0.0), 1.0);
      #include <tonemapping_fragment>
      #include <colorspace_fragment>
    }`; m.needsUpdate = true;
}

// ------------------------------------------------------------------ rubber on the road
class Skids { constructor(scene) { this.n = 700; this.i = 0; this.p = new Float32Array(this.n * 12); this.a = new Float32Array(this.n * 4); const g = new THREE.BufferGeometry(); g.setAttribute('position', new THREE.BufferAttribute(this.p, 3).setUsage(THREE.DynamicDrawUsage)); g.setAttribute('aA', new THREE.BufferAttribute(this.a, 1).setUsage(THREE.DynamicDrawUsage)); const ix = []; for (let k = 0; k < this.n; k++) { const b = k * 4; ix.push(b, b + 2, b + 1, b + 1, b + 2, b + 3); } g.setIndex(ix);
    this.m = new THREE.Mesh(g, new THREE.ShaderMaterial({ transparent: true, depthWrite: false, side: THREE.DoubleSide, polygonOffset: true, polygonOffsetFactor: -6, polygonOffsetUnits: -6, uniforms: { uC: { value: C('#0b0b0c') } }, vertexShader: 'attribute float aA; varying float vA; void main(){ vA = aA; gl_Position = projectionMatrix * viewMatrix * vec4(position, 1.0); }', fragmentShader: 'uniform vec3 uC; varying float vA; void main(){ gl_FragColor = vec4(uC, vA); }' })); this.m.frustumCulled = false; this.m.renderOrder = 1; scene.add(this.m); this.last = {}; }
  clear() { this.p.fill(0); this.a.fill(0); this.last = {}; this.m.geometry.attributes.position.needsUpdate = this.m.geometry.attributes.aA.needsUpdate = true; }
  put(id, x, y, z, nx, nz, w, a) { const L = this.last[id], c = [x - nx * w, y, z - nz * w, x + nx * w, y, z + nz * w, a]; if (L && a > 0.02 && Math.hypot(L[0] - c[0], L[2] - c[2]) < 0.45) return; if (L && (a > 0.02 || L[6] > 0.02) && Math.hypot(L[0] - c[0], L[2] - c[2]) < 4) { const k = this.i * 12, q = this.i * 4; this.p.set([L[0], L[1], L[2], L[3], L[4], L[5], c[0], c[1], c[2], c[3], c[4], c[5]], k); this.a.set([L[6], L[6], a, a], q); this.i = (this.i + 1) % this.n; this.m.geometry.attributes.position.needsUpdate = this.m.geometry.attributes.aA.needsUpdate = true; } this.last[id] = c; } }

// ------------------------------------------------------------------ everything together
export class Look {
  constructor(g, small) {
    this.g = g; this.o = {}; hazeEverywhere(); const { scene, renderer } = g, group = g.world.group; this.fin = new Finish(renderer); this.small = small;
    const tm = group.children.find((o) => o.isMesh && o.geometry.attributes.aBiome); terrain(tm.material);
    patch(roadMaterials.tarmac, 'tarmac', 'float dR = length(vViewPosition); float ra = wn(vWP.xz * 22.0), rb = wf(vWP.xz * 0.45); diffuseColor.rgb *= mix(1.0, 0.62 + 0.75 * ra, (1.0 - smoothstep(8.0, 45.0, dR)) * 0.6) * (0.72 + 0.5 * rb); float crack = smoothstep(0.028, 0.0, abs(wf(vWP.xz * 0.32) - 0.5)) * smoothstep(0.5, 0.75, wn(vWP.xz * 0.05)); diffuseColor.rgb *= 1.0 - 0.45 * crack; float wS = uSnowW * step(uSnowL, 60.0); diffuseColor.rgb = mix(diffuseColor.rgb, vec3(0.84, 0.88, 0.94), wS * smoothstep(0.38, 0.62, wf(vWP.xz * 0.3 + 4.0)) * 0.8);', 'normal = wBump(normal, -vViewPosition, ra * 0.008 * (1.0 - smoothstep(6.0, 30.0, dR)) * (1.0 - smoothstep(0.006, 0.03, max(length(dFdx(vWP.xz)), length(dFdy(vWP.xz))))));');
    patch(roadMaterials.gravel, 'gravel', 'float dR = length(vViewPosition); float ra = wn(vWP.xz * 9.0), rb = wf(vWP.xz * 0.5); diffuseColor.rgb *= mix(1.0, 0.5 + 0.95 * ra, (1.0 - smoothstep(15.0, 70.0, dR)) * 0.7) * (0.7 + 0.55 * rb); float wS = uSnowW * step(uSnowL, 60.0); diffuseColor.rgb = mix(diffuseColor.rgb, vec3(0.84, 0.88, 0.94), wS * smoothstep(0.3, 0.55, rb) * 0.85);', 'normal = wBump(normal, -vViewPosition, (ra * 0.04 + rb * 0.12) * (1.0 - smoothstep(15.0, 60.0, dR)));');
    this.water(group);
    this.windows = []; group.traverse((o) => { if (!o.isMesh || !o.material.isMeshStandardMaterial) return; const hex = o.material.color.getHexString(), m = o.material; if (hex === 'f7c46a' || hex === '2b3440') { this.windows.push(m); return; }
      if (hex === '6e6a63' || hex === '6f6e6a' || hex === '5c5a64' || hex === '9a968a') { m.flatShading = false; patch(m, 'stone', 'vec3 aw = abs(normalize(vWN)); vec2 q = aw.y > 0.7 ? vWP.xz : vec2(aw.x > aw.z ? vWP.z : vWP.x, vWP.y); float row = floor(q.y / 0.55); vec2 b = vec2(q.x / 1.1 + mod(row, 2.0) * 0.5 + wh(vec2(row, 3.0)) * 0.3, q.y / 0.55), fr = fract(b); float tone = wh(floor(b) + 17.0), ed = min(min(fr.x, 1.0 - fr.x) * 1.7, min(fr.y, 1.0 - fr.y)), fa = smoothstep(90.0, 260.0, length(vViewPosition)), jo = mix(smoothstep(0.02, 0.1, ed + (wn(q * 6.0) - 0.5) * 0.06), 0.9, fa); float na = wf(q * 1.8); diffuseColor.rgb *= (0.6 + 0.5 * tone + 0.4 * na) * (0.45 + 0.55 * jo) * (0.7 + 0.6 * wf(q * 0.13)); diffuseColor.rgb = mix(diffuseColor.rgb, vec3(0.1, 0.13, 0.05), smoothstep(0.55, 0.75, wf(q * 0.3 + 9.0)) * 0.4);' + SNOWTOP, 'normal = wBump(normal, -vViewPosition, (jo * 0.08 + na * 0.08) * (1.0 - fa));'); }
      else if (hex === '7b7a74') { m.flatShading = false; patch(m, 'rock', 'vec2 q = abs(vWN.y) > 0.6 ? vWP.xz : vec2(vWP.x + vWP.z, vWP.y); float na = wf(q * 1.3); diffuseColor.rgb *= 0.45 + 0.95 * na; diffuseColor.rgb = mix(diffuseColor.rgb, vec3(0.12, 0.15, 0.06), smoothstep(0.5, 0.95, vWN.y) * smoothstep(0.45, 0.62, wf(q * 0.4)) * 0.7);' + SNOWTOP, 'normal = wBump(normal, -vViewPosition, na * 0.3);'); } });
    this.woods = forest(g, group); g.roads = W.g.roads; this.grass = meadow(g, group, small);
    this.sky = scene.children.find((o) => o.isMesh && o.geometry.type === 'SphereGeometry'); sky(this.sky); for (const o of scene.children) if (o.isGroup && o.children[0] && o.children[0].isSprite) o.visible = false;
    this.sun = scene.children.find((o) => o.isDirectionalLight); this.hemi = scene.children.find((o) => o.isHemisphereLight); const L = this.sun.shadow.camera; L.left = L.bottom = -62; L.right = L.top = 62; L.updateProjectionMatrix(); if (!small) { this.sun.shadow.mapSize.set(4096, 4096); this.sun.shadow.map?.dispose(); this.sun.shadow.map = null; } this.sun.shadow.normalBias = 0.25;
    const wp = scene.children.find((o) => o.isPoints); if (wp) wp.material.fragmentShader = wp.material.fragmentShader.replace('if (dot(c,c) > 0.25) discard;', 'float wa = vS * 40.0; c = mat2(cos(wa), -sin(wa), sin(wa), cos(wa)) * c * vec2(1.0, 1.9); if (dot(c,c) > 0.2) discard;');
    this.air = new Particles(scene, 2600, false); this.spark = new Particles(scene, 500, true); for (const q of [this.air, this.spark]) (q.m || q.mesh || q.points).renderOrder = 3; this.skids = new Skids(scene);
    this.lamps = [-1, 1].map((s) => { const l = new THREE.SpotLight('#fff0d0', 0, 150, 0.52, 0.65, 1.15); l.castShadow = false; scene.add(l, l.target); l.userData.s = s; return l; });
    const beam = new THREE.Mesh(new THREE.CylinderGeometry(6, 0.6, 130, 16, 1, true).translate(0, 65, 0).rotateX(Math.PI / 2), new THREE.MeshBasicMaterial({ color: '#fff2c8', transparent: true, opacity: 0, blending: THREE.AdditiveBlending, depthWrite: false, side: THREE.DoubleSide, fog: false })); beam.position.set(850, groundRaw(850, 838) + 23, 838); scene.add(beam); this.beam = beam;
    this.cones = [-1, 1].map((s) => { const m = new THREE.Mesh(new THREE.ConeGeometry(2.6, 13, 20, 1, true).translate(0, -6.5, 0).rotateX(-Math.PI / 2), new THREE.ShaderMaterial({ transparent: true, depthWrite: false, blending: THREE.AdditiveBlending, side: THREE.DoubleSide, uniforms: { uA: { value: 0 } }, vertexShader: 'varying float vZ, vR; void main(){ vZ = position.z / 13.0; vec3 cn = normalMatrix * normal, cv = (modelViewMatrix * vec4(position, 1.0)).xyz; vR = abs(dot(cn, cv)) / max(length(cn) * length(cv), 0.001); gl_Position = projectionMatrix * modelViewMatrix * vec4(position, 1.0); }', fragmentShader: 'uniform float uA; varying float vZ, vR; void main(){ float k = 1.0 - clamp(vZ, 0.0, 1.0); gl_FragColor = vec4(vec3(1.0, 0.92, 0.75), uA * k * k * vR * vR * vR * 0.12); }' })); m.userData.s = s; m.visible = false; scene.add(m); return m; });
    this.v = new V3(); this.v2 = new V3(); this.mood = { exp: 1.0, sat: 1.12, tint: [1, 1, 1] }; this.dir = new V3(0, 1, 0);
  }
  // black ice under blown snow, with white cracks; ripples that sharpen close to the camera
  water(group) {
    group.traverse((o) => { const m = o.isMesh && o.material; if (!m || !m.uniforms || !m.uniforms.uLoch) return;
      m.fragmentShader = m.fragmentShader.replace('-0.5)*0.06, ice)', '-0.5)*0.0, ice)').replace('void main(){', NOISE + '\nvoid main(){').replace(/vec3 iceC = [^;]+;/, `
        vec2 q2 = p + 3.0 * vec2(wn(p * 0.09), wn(p * 0.09 + 7.0)); float far = length(cameraPosition - vW), fr = wf(p * 0.022), dr = wf(vec2(p.x * 0.05 + p.y * 0.03, p.y * 0.012));
        float c1 = smoothstep(0.016, 0.0, abs(wf(q2 * 0.045) - 0.5)), c2 = smoothstep(0.022, 0.0, abs(wf(q2 * 0.13 + 9.0) - 0.5)) * (1.0 - smoothstep(25.0, 110.0, far));
        vec3 iceC = mix(vec3(0.10, 0.22, 0.30), vec3(0.24, 0.42, 0.50), fr) * (0.8 + 0.4 * wf(p * 0.5)); iceC = mix(iceC, vec3(0.62, 0.76, 0.82), clamp(c1 * 0.75 + c2 * 0.45, 0.0, 0.85));
        float blown = smoothstep(0.5, 0.62, dr * 0.6 + wf(p * 0.11) * 0.42); iceC = mix(iceC, vec3(0.80, 0.86, 0.93) * (0.9 + 0.14 * wn(p * 3.0)), blown * 0.9);`)
        .replace('vec3 col = mix(base, uSky, fres * (1.0 - ice*0.6) * 0.8 + 0.08);', `n.xz += (vec2(wn(p * 0.9 + t * 0.8), wn(p * 0.9 - t * 0.7 + 5.0)) - 0.5) * 0.22 * (1.0 - ice) * (1.0 - smoothstep(20.0, 220.0, length(cameraPosition - vW))); n = normalize(n); fres = pow(1.0 - max(dot(n, V), 0.0), 4.0);
        vec3 col = mix(base, uSky, fres * (1.0 - ice * 0.25) * 0.8 + 0.08);`);
      m.needsUpdate = true; });
  }
  enter(o, g) { this.o = o; this.fresh = 2; this.skids.clear(); this.air.n = 0; this.spark.n = 0; }
  // the sky on the paintwork
  // sky, far hills and road mirrored in the paint, worked out in the shader so it is the same in every chapter
  shine(car) { const D = this.g.driver, G = this.gloss ||= { uSkT: { value: C('#fff') }, uSkH: { value: C('#fff') }, uGr: { value: C('#333') }, uGl: { value: 1 } };
    car.model.group.traverse((q) => { const m = q.material; if (!q.isMesh || !m.isMeshStandardMaterial || (D && isIn(q, D.root))) return; if (m.clearcoat && m.roughness > 0.2) m.roughness = 0.24; if (m.userData.gloss) return; m.userData.gloss = 1; const old = m.onBeforeCompile, key = m.customProgramCacheKey();
      m.onBeforeCompile = (s, r) => { old.call(m, s, r); Object.assign(s.uniforms, G); s.fragmentShader = s.fragmentShader.replace('#include <common>', '#include <common>\nuniform vec3 uSkT, uSkH, uGr; uniform float uGl;').replace('#include <opaque_fragment>', `
        vec3 vG = normalize(vViewPosition), rG = inverseTransformDirection(reflect(-vG, normal), viewMatrix); float upG = rG.y, bump = 0.05 + 0.035 * sin(atan(rG.x, rG.z) * 7.0) + 0.02 * sin(atan(rG.x, rG.z) * 17.0);
        vec3 evG = mix(uGr, mix(uSkH * 0.45, mix(uSkH, uSkT, smoothstep(0.05, 0.7, upG)), smoothstep(bump, bump + 0.04, upG)), smoothstep(-0.04, 0.02, upG));
        outgoingLight += evG * (0.05 + 0.3 * pow(1.0 - clamp(dot(normal, vG), 0.0, 1.0), 3.5)) * pow(1.0 - roughnessFactor, 1.5) * uGl;
        #include <opaque_fragment>`); };
      m.customProgramCacheKey = () => key + 'gloss'; m.needsUpdate = true; }); }
  // tinted glass: a cabin that reads as solid, with the driver just visible
  glaze(car) { const cab = car.model.group.children[1]; if (!cab || !cab.isMesh) return; const m = cab.material; m.transparent = true; cab.renderOrder = 2;
    const D = this.g.driver, seat = car.model.driverSeat; if (D && seat) { const h = cab.userData.roof - 0.05 - seat.position.y; D.root.scale.setScalar(h * 1.02); }
    m.onBeforeCompile = (s) => { s.vertexShader = s.vertexShader.replace('#include <common>', '#include <common>\nattribute float aGl; varying float vGl;').replace('#include <begin_vertex>', '#include <begin_vertex>\n vGl = aGl;'); s.fragmentShader = s.fragmentShader.replace('#include <common>', '#include <common>\nvarying float vGl;').replace('#include <color_fragment>', '#include <color_fragment>\n diffuseColor.a = mix(0.5, 1.0, smoothstep(0.35, 0.65, vGl));').replace('#include <opaque_fragment>', 'float gR = clamp(dot(outgoingLight, vec3(0.6)), 0.0, 1.0); diffuseColor.a = max(diffuseColor.a, min(1.0, gR)); \n#include <opaque_fragment>'); }; m.customProgramCacheKey = () => 'glass'; m.needsUpdate = true; if (car.model.interior) car.model.interior.position.y -= 0.16; }
  light() { // called after the game has set the season's light
    const o = this.o, n = o.night || 0, dk = o.dusk || 0, u = this.sky.material.uniforms, S = this.sun, d = this.dir.copy(u.uSun.value);
    if (dk) { d.y = lerp(d.y, 0.09, dk); d.normalize(); u.uHor.value.lerp(C('#ff9a5a'), dk * 0.6); u.uTop.value.lerp(C('#2c3a72'), dk * 0.6); u.uGlow.value.lerp(C('#ff7a3a'), dk * 0.7); S.color.lerp(C('#ff9a5c'), dk * 0.8); this.g.scene.fog.color.lerp(C('#b98a86'), dk * 0.6); this.hemi.intensity *= 1 - 0.35 * dk; }
    if (n) { d.set(-0.45, 0.42, -0.78).normalize(); u.uTop.value.set('#05091c'); u.uHor.value.set('#1c2748'); u.uGlow.value.set('#8fa8e0'); S.color.set('#9db8ff'); S.intensity = 1.5; this.hemi.color.set('#4a62a8'); this.hemi.groundColor.set('#10141f'); this.hemi.intensity = 1.35; waterUniforms.uDeep.value.set('#0a1430'); waterUniforms.uShallow.value.set('#122046'); waterUniforms.uLochCol.value.set('#0c1836'); waterUniforms.uSky.value.set('#2a3a68'); waterUniforms.uSunCol.value.set('#8ea6e8'); this.g.scene.fog.color.set('#141d38'); }
    else { S.intensity *= 1.55; this.hemi.intensity *= 1.3; }
    u.uSun.value.copy(d); waterUniforms.uSunDir.value.copy(d); if (dk) { waterUniforms.uSky.value.copy(u.uHor.value); waterUniforms.uSunCol.value.copy(S.color); } shared.uNight.value = n; u.uCover.value = o.cover ?? (o.season % 4 >= 3 ? 0.6 : 0.5); this.mood.exp = n ? 1.85 : dk ? 1.08 : 1.0; this.mood.sat = 1.1; for (const m of this.windows) m.emissiveIntensity = n ? 3.2 : dk ? 1.6 : 0.2;
  }
  fx(dt) {
    const c = this.g.car; if (!c) return; const G = c.model.group, col = this.col ||= { smoke: C('#d4d6da'), dust: C('#a98f6c'), snow: C('#eef3fa'), grass: C('#7a7a4a'), ice: C('#dfeefa') }, v = this.v, winter = this.g.winter;
    const nx = Math.cos(c.heading()), nz = -Math.sin(c.heading());
    for (let i = 0; i < 4; i++) { const w = c.wheels[i]; v.set(w.x, 0.05, w.z).applyQuaternion(G.quaternion).add(G.position); const s = w.surface, sp = c.speed; if (!w.contact) { this.skids.last[i] = null; continue; }
      const loose = s !== 'tarmac', amt = loose ? clamp((sp - 5) / 22, 0, 1) * (w.front ? 0.35 : 1) + w.slip * 1.4 : w.slip * (sp > 5 ? 1.2 : 0);
      if (Math.random() < amt * dt * 60 * 0.55) { const C0 = winter && s !== 'tarmac' ? (s === 'ice' ? col.ice : col.snow) : s === 'tarmac' ? (winter ? col.snow : col.smoke) : s === 'gravel' ? col.dust : col.grass, big = s === 'gravel' || winter ? 1 : 0.8; this.air.emit(v.x + (Math.random() - 0.5) * 0.4, v.y + 0.1, v.z + (Math.random() - 0.5) * 0.4, c.vel.x * 0.28 + (Math.random() - 0.5) * 2, 0.7 + Math.random() * 1.6, c.vel.z * 0.28 + (Math.random() - 0.5) * 2, C0, (0.9 + Math.random() * 1.1) * big, 1.1 + Math.random() * 1.5, { grow: 3.4, drag: 1.3, grav: -0.25, alpha: (s === 'tarmac' ? 0.3 : s === 'ice' ? 0.13 : 0.24) * (this.o.night ? 0.35 : 1) }); }
      if (loose && w.slip > 0.3 && Math.random() < 0.5) for (let k = 0; k < 2; k++) this.air.emit(v.x, v.y + 0.05, v.z, c.vel.x * 0.5 + (Math.random() - 0.5) * 5, 2 + Math.random() * 3.5, c.vel.z * 0.5 + (Math.random() - 0.5) * 5, winter ? col.snow : C0dark(col.dust), 0.12 + Math.random() * 0.14, 0.7, { drag: 0.4, grav: 9, alpha: 0.9 });
      this.skids.m.material.uniforms.uC.value.set(s === 'ice' ? '#dfeaf2' : winter ? '#5a6472' : loose ? '#3a2c1e' : '#0b0b0c'); this.skids.put(i, v.x, groundRaw(v.x, v.z) > v.y + 0.3 ? v.y : v.y + 0.02 - 0.03, v.z, nx, nz, 0.1, s === 'tarmac' ? clamp(w.slip * 0.75 - 0.08, 0, 0.6) : s === 'ice' ? 0.3 + w.slip * 0.3 : 0.12 + w.slip * 0.3); }
    if (this.exh) { this.exh -= dt; }
  }
  draw(scene, camera, dt, indoor) {
    if (indoor) { this.fin.draw(scene, camera, { exp: 1.15, sat: 1.08, tint: [1, 1, 1] }, new V3(0, -1, 0), W.time, 0); return; }
    const c = this.g.car; if (!c) return; shared.uTime.value = W.time % 3600; this.light(); if (this.fresh && --this.fresh === 0) { this.glaze(c); this.shine(c); }
    if (this.gloss) { const G = this.gloss, u = this.sky.material.uniforms; G.uSkT.value.copy(u.uTop.value); G.uSkH.value.copy(u.uHor.value); G.uGr.value.set('#26282b').lerp(seasonUniforms.uVerge.value, 0.3).multiplyScalar(this.o.night ? 0.15 : 1); G.uGl.value = this.o.night ? 3 : 1; }
    const { A, B, f } = W.g.blend(W.g.state.seasonT); shared.uLeafy.value = lerp(A.trees.leaf, B.trees.leaf, f);
    this.grass.uCam.value.copy(camera.position); this.grass.uCar.value.copy(c.model.group.position); this.woods(camera.position); this.fx(dt); this.air.update(dt); this.spark.update(dt);
    // the shadow map covers what is in frame, on whole texels
    const d = camera.getWorldDirection(this.v2); d.y = 0; d.normalize(); const near = camera.position.distanceTo(c.pos) < 60, t = this.v.copy(near ? c.pos : c.pos).addScaledVector(d, near ? 26 : 0), q = 124 / 4096 * 8; t.x = Math.round(t.x / q) * q; t.z = Math.round(t.z / q) * q; this.sun.target.position.copy(t); this.sun.position.copy(t).addScaledVector(this.dir, 300); this.sun.target.updateMatrixWorld();
    const on = this.o.night ? 1 : (this.o.dusk || 0) > 0.45 ? 0.45 : 0, G = c.model.group, L = c.model.spec.length / 2; for (const l of this.lamps) { l.intensity = on * 340; l.position.set(l.userData.s * 0.62, 0.68, L + 0.05).applyQuaternion(G.quaternion).add(G.position); l.target.position.set(l.userData.s * 1.1, -0.9, L + 26).applyQuaternion(G.quaternion).add(G.position); l.target.updateMatrixWorld(); }
    for (const m of this.cones) { m.visible = on > 0; m.material.uniforms.uA.value = on; m.position.set(m.userData.s * 0.62, 0.66, L).applyQuaternion(G.quaternion).add(G.position); m.quaternion.copy(G.quaternion); } c.model.setHeadlights(on ? 2.4 : this.g.winter ? 1 : 0);
    this.beam.material.opacity = on * 0.12; this.beam.rotation.y = W.time * 0.5;
    this.fin.draw(scene, camera, this.mood, this.dir, W.time, 0);
  }
}
const _dk = new THREE.Color(); function C0dark(c) { return _dk.copy(c).multiplyScalar(0.45); }
function isIn(o, root) { while (o) { if (o === root) return true; o = o.parent; } return false; }
