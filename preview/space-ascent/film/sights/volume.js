// Clouds you can fly inside: a real volume of coloured gas, walked by each ray at half size and laid behind the
// ship. One picture is shared; only the most important cloud in view is drawn.
import * as THREE from 'three';
import { KM, V, uni } from './kit.js';
import { HASH } from '../../shaders.js';

const FIELDS = {
  // A canyon torn through a great cloud: tall curtains either side of a river of light.
  canyon: `
    #define BOX vec3(7.6, 5.4, 11.5)
    float gNear = 99.0; float axisX(float z){ return sin(z * 0.42) * 1.25 + sin(z * 0.97 + 1.0) * 0.35; }
    float dens(vec3 p, bool fine){
      float X = p.x - axisX(p.z), w = abs(X);
      vec3 e = p / BOX; float er = dot(e * e, vec3(1.0, 1.0, 0.85)); if (er > 1.0) return 0.0;
      vec3 q = vec3(p.x, p.y * 0.55, p.z) * 0.15; float env = 1.0;
      vec4 a = texture(uN3, q + vec3(0.0, uTime * 0.0004, 0.0));
      float open = w - 0.8 - 0.2 * abs(p.y + 0.8) - (a.r - 0.5) * 2.4; env = smoothstep(1.0, 0.45, er * 1.2 + (0.5 - a.r) * 1.7 + (0.45 - a.g) * 1.0 + 0.2) * smoothstep(1.0, 0.8, er); if (env <= 0.0) return 0.0;
      float wall = smoothstep(0.0, 1.5, open); float veil = 0.16 * smoothstep(-1.0, 0.4, open);
      if (wall + veil < 0.01) return 0.0;
      vec4 b = texture(uN3, q * vec3(2.3, 1.5, 2.3) + (a.gbr - 0.5) * 0.22);
      float n = a.r * 0.52 + b.a * 0.3 + b.g * 0.26; if (fine) { vec4 c = texture(uN3, q * vec3(6.3, 4.4, 6.3) + (b.rgb - 0.5) * 0.2); n += (c.a - 0.55) * 0.24 + (c.g - 0.5) * 0.16; if (gNear < 7.0) { vec4 e2 = texture(uN3, q * vec3(17.0, 13.0, 17.0) + (c.rgb - 0.5) * 0.25); n += ((e2.a - 0.55) * 0.16 + (e2.b - 0.5) * 0.1) * (1.0 - gNear / 7.0); } }
      return smoothstep(0.5 + 0.2 * (1.0 - env), 0.66, n) * (wall * 7.0 + veil * 0.5) * env;
    }
    void shade(vec3 p, float d, float jt, out vec3 em, out float ab){
      float X = p.x - axisX(p.z); vec3 river = vec3(axisX(p.z), -1.6, p.z), tl = river - p; float rl = length(tl); tl /= rl;
      float sh = exp(-dens(p + tl * 0.22, false) * 0.55 - dens(p + tl * 0.7, false) * 0.6);
      float hue = texture(uN3, p * 0.028 + 0.4).r, up = clamp(p.y * 0.14 + 0.5, 0.0, 1.0);
      vec3 body = mix(vec3(0.95, 0.04, 0.3), vec3(0.0, 0.42, 0.55), smoothstep(0.4, 0.58, hue + (up - 0.5) * 0.3));
      body = mix(body, vec3(0.24, 0.06, 1.0), smoothstep(0.5, 0.95, up) * 0.75);
      float thin = exp(-d * 0.7);
      
      float I = sh * sh * (0.12 + 0.88 * thin) * 2.4 / (1.0 + rl * rl * 0.5);
      em = body * body * (0.03 + 0.9 * thin * (0.1 + sh)) + vec3(0.75, 0.03, 0.26) * I * 0.8 + vec3(1.0, 0.36, 0.05) * I * I * 1.3; ab = 1.5;
    }
    vec3 air(vec3 p){ float X = p.x - axisX(p.z); vec3 e = p / BOX; float r2 = X * X + (p.y + 1.6) * (p.y + 1.6) * 1.6; return (vec3(1.0, 0.3, 0.12) * 0.022 / (0.15 + r2) + vec3(0.01, 0.03, 0.16) * 0.05) * max(0.0, 1.0 - dot(e, e)); }`,
  // An eye: a dead star's thrown-off shells, with lids of dark cloud that slowly close and open.
  eye: `
    #define BOX vec3(7.4, 7.4, 7.4)
    uniform vec3 uE0, uE1, uE2; uniform float uLid;
    vec3 gFr; float lidEdge(vec3 f){ float k = 1.0 - (f.x * f.x) / 29.0; return uLid * 2.75 * max(k, 0.0) * sqrt(max(k, 0.0)); }
    float dens(vec3 p, bool fine){
      vec3 f = vec3(dot(p, uE0), dot(p, uE1), dot(p, uE2)); float r = length(f.xy), l = length(p); if (l > 7.2) return 0.0;
      float env = 1.0 - smoothstep(5.0, 7.1, l);
      vec4 a = texture(uN3, f * 0.085 + 0.2); float n0 = a.r - 0.5;
      // Lids first.
      float lid = smoothstep(-0.15, 0.9, abs(f.y) - lidEdge(f) + n0 * 1.7 + max(0.0, abs(f.x) - 5.0)) * (1.0 - smoothstep(1.6, 3.2, abs(f.z - 0.5)));
      float d = 0.0;
      if (lid > 0.01) { float n = a.r * 0.5 + texture(uN3, vec3(f.x * 0.16, f.y * 0.36, f.z * 0.2) + a.gbr * 0.14).a * 0.55; if (fine) n += (texture(uN3, f * 0.7).b - 0.5) * 0.2; d += max(0.0, n - 0.42) * lid * 7.0; }
      // The iris: a shallow bowl of strands running outward from the pupil.
      float bowl = f.z - r * r * 0.05 + 0.3, th = exp(-bowl * bowl * 1.1);
      if (r < 4.6 && th > 0.03) {
        vec2 c = f.xy / max(r, 0.01); float s = texture(uN3, vec3(c * 1.5, r * 0.07 - uTime * 0.0012)).a, s2 = texture(uN3, vec3(c * 4.2 + n0 * 0.1, r * 0.16 + 0.3)).b, s3 = texture(uN3, vec3(c * 0.6, r * 0.24)).r;
        float ring = smoothstep(1.05 + n0 * 0.5, 1.7, r) * (1.0 - smoothstep(3.3, 4.4 + n0, r)); d += max(0.0, s * 0.62 + s2 * 0.62 + s3 * 0.3 - 0.8) * ring * th * 9.5;
      }
      return d * env;
    }
    void shade(vec3 p, float d, float jt, out vec3 em, out float ab){
      vec3 f = vec3(dot(p, uE0), dot(p, uE1), dot(p, uE2)); float r = length(f.xy), l = length(p); vec3 tl = -p / l;
      float sh = exp(-dens(p + tl * 0.5, false) * 1.3 - dens(p + tl * 1.2, false) * 0.9);
      float lid = smoothstep(-0.3, 0.8, abs(f.y) - lidEdge(f));
      vec3 iris = mix(vec3(0.95, 0.9, 0.55), vec3(0.08, 0.85, 0.75), smoothstep(1.2, 2.1, r)); iris = mix(iris, vec3(0.12, 0.25, 1.0), smoothstep(1.9, 3.0, r)); iris = mix(iris, vec3(1.0, 0.18, 0.12), smoothstep(2.9, 3.9, r));
      vec3 lc = mix(vec3(0.35, 0.03, 0.12), vec3(0.12, 0.05, 0.36), texture(uN3, p * 0.04).r * 1.6 - 0.3);
      iris = iris * iris * 1.5 + iris * 0.1; em = mix(iris * (0.15 + sh * 1.5) * (0.55 + 0.9 * exp(-d * 1.5)), lc * 0.3 + vec3(1.0, 0.32, 0.2) * sh * 7.0 / (1.0 + l * l * 0.28), lid); ab = mix(0.75, 1.5, lid);
    }
    vec3 air(vec3 p){ vec3 f = vec3(dot(p, uE0), dot(p, uE1), dot(p, uE2)); float l = length(p), open = smoothstep(0.4, -0.5, abs(f.y) - lidEdge(f)); return (vec3(0.03, 0.5, 0.75) * exp(-l * 0.7) * smoothstep(0.7, 1.9, l) * 0.3 * open + vec3(0.8, 0.92, 1.0) * 0.02 / (0.004 + l * l * l * 1.4) * exp(-l * 1.6)) * smoothstep(0.05, 0.4, uLid); }`,
};
const mats = {};
function material(kind) {
  return mats[kind] || (mats[kind] = new THREE.ShaderMaterial({
    depthTest: false, depthWrite: false, glslVersion: THREE.GLSL3,
    uniforms: uni({ uRo: V(), uX: V(), uY: V(), uZ: V(), uTan: new THREE.Vector2(), uE0: V(1, 0, 0), uE1: V(0, 1, 0), uE2: V(0, 0, 1), uLid: 1, uStep: kind === 'eye' ? 1.25 : 1 }),
    vertexShader: `out vec2 vP; void main(){ vP = position.xy; gl_Position = vec4(position.xy, 0.0, 1.0); }`,
    fragmentShader: `precision highp float; precision highp sampler3D; in vec2 vP; out vec4 oC; uniform sampler3D uN3; uniform vec3 uRo, uX, uY, uZ; uniform vec2 uTan; uniform float uTime, uSpaceK, uStep;
      ${FIELDS[kind]}
      void main(){
        vec3 rd = normalize(uX * vP.x * uTan.x + uY * vP.y * uTan.y - uZ);
        vec3 a = (-BOX - uRo) / rd, b = (BOX - uRo) / rd, lo = min(a, b), hi = max(a, b); float t0 = max(max(lo.x, max(lo.y, lo.z)), 0.0), t1 = min(hi.x, min(hi.y, hi.z));
        vec3 C = vec3(0.0); float T = 1.0;
        if (t1 > t0) {
          float jt = fract(52.9829189 * fract(dot(gl_FragCoord.xy, vec2(0.06711056, 0.00583715)))); const int N = 104; float len = t1 - t0, x = 0.0, thick = 1.0;
          for (int i = 0; i < N; i++) {
            // Short steps near the pilot and inside the gas, longer ones far off and in the clear.
            float s0 = x, dt = min((0.07 + x * 0.027) * thick * uStep, len - x); x += dt; if (dt <= 0.0) break; vec3 p = uRo + rd * (t0 + s0 + dt * jt);
            ${kind === 'canyon' ? 'gNear = t0 + s0;' : ''} float d = dens(p, true); vec3 em = air(p) * dt; float al = 0.0; thick = d > 0.004 ? 0.7 : min(thick * 1.2, 1.0);
            if (d > 0.004) { vec3 e; float ab; shade(p, d, jt, e, ab); al = 1.0 - exp(-d * dt * ab * 1.7); em += e * al; }
            C += T * em; T *= 1.0 - al; if (T < 0.025) break;
          }
        }
        oC = vec4(C * uSpaceK, 1.0 - (1.0 - T) * uSpaceK);
      }`,
  }));
}

const RAYS = 240000;
export function makeVolumes(scene) {
  const rt = new THREE.WebGLRenderTarget(4, 4, { type: THREE.HalfFloatType, depthBuffer: false, generateMipmaps: false });
  const tri = new THREE.BufferGeometry(); tri.setAttribute('position', new THREE.Float32BufferAttribute([-1, -1, 0, 3, -1, 0, -1, 3, 0], 3));
  const sc = new THREE.Scene(), cam = new THREE.Camera(), quad = new THREE.Mesh(tri, material('canyon')); quad.frustumCulled = false; sc.add(quad);
  const show = new THREE.Mesh(tri, new THREE.ShaderMaterial({
    depthTest: false, depthWrite: false, transparent: false, uniforms: { t: { value: rt.texture }, px: { value: new THREE.Vector2(1, 1) } }, blending: THREE.CustomBlending, blendEquation: THREE.AddEquation, blendSrc: THREE.OneFactor, blendDst: THREE.SrcAlphaFactor,
    vertexShader: `varying vec2 vU; void main(){ vU = position.xy * 0.5 + 0.5; gl_Position = vec4(position.xy, 0.0, 1.0); }`, fragmentShader: `uniform sampler2D t; uniform vec2 px; varying vec2 vU; void main(){ gl_FragColor = (texture2D(t, vU) * 2.0 + texture2D(t, vU + vec2(px.x, px.y * 0.5)) + texture2D(t, vU + vec2(-px.x, -px.y * 0.5)) + texture2D(t, vU + vec2(px.x * 0.5, -px.y)) + texture2D(t, vU + vec2(-px.x * 0.5, px.y))) / 6.0; float l = dot(gl_FragColor.rgb, vec3(0.3, 0.55, 0.15)); gl_FragColor.rgb = max(mix(vec3(l), gl_FragColor.rgb, 1.4), 0.0); }`,
  }));
  show.frustumCulled = false; show.renderOrder = -80; show.visible = false; scene.add(show);
  const list = [], size = new THREE.Vector2(), v = V(), UNIT = 10 * KM; let best = null;
  return {
    list, ease: 1,
    add(kind, at, o) { const s = { kind, volume: true, group: null, at, mat: material(kind), light: o.light, power: o.power, name: o.name, reach: o.reach, core: o.core, solids: [], update: o.update || (() => {}), q: o.q || new THREE.Quaternion() }; s.iq = s.q.clone().invert(); list.push(s); return s; },
    pick(s) { best = s; show.visible = !!s; },
    paint(renderer, camera) {
      if (!best) return;
      renderer.getDrawingBufferSize(size);
      // Half size, but never more than a budget of rays: on a big or sharp screen this gas is by far the dearest thing drawn, and soft enough not to show it.
      const f = Math.min(0.5, Math.sqrt(RAYS / (size.x * size.y)) * this.ease), w = Math.max(2, Math.round(size.x * f)), h = Math.max(2, Math.round(size.y * f)); if (rt.width !== w || rt.height !== h) rt.setSize(w, h); show.material.uniforms.px.value.set(1 / w, 1 / h);
      const u = best.mat.uniforms; u.uRo.value.copy(camera.position).sub(best.at).multiplyScalar(1 / UNIT).applyQuaternion(best.iq);
      camera.matrixWorld.extractBasis(u.uX.value, u.uY.value, u.uZ.value); for (const k of ['uX', 'uY', 'uZ']) u[k].value.applyQuaternion(best.iq);
      u.uTan.value.set(Math.tan(camera.fov * Math.PI / 360) * camera.aspect, Math.tan(camera.fov * Math.PI / 360));
      quad.material = best.mat; renderer.setRenderTarget(rt); renderer.render(sc, cam); renderer.setRenderTarget(null);
    },
  };
}
export function canyon(vols, at, q) { return vols.add('canyon', at, { q, name: 'The Torn Canyon', reach: 135 * KM, core: 50 * KM, light: [1.0, 0.42, 0.45], power: 0.9 }); }
export function theEye(vols, at) {
  const look = V(0, 0, 1), to = V(), x = V(), y = V(), up = V(0, 1, 0);
  const s = vols.add('eye', at, {
    name: 'The Eye', reach: 72 * KM, core: 45 * KM, light: [0.35, 0.8, 1.0], power: 0.9,
    // It turns, slowly, to watch the ship.
    update(t, dt, d, ship) {
      to.copy(ship).sub(at).normalize(); look.lerp(to, 1 - Math.exp(-dt * 0.35)).normalize(); x.crossVectors(up, look).normalize(); y.crossVectors(look, x);
      const u = s.mat.uniforms; u.uE0.value.copy(x); u.uE1.value.copy(y); u.uE2.value.copy(look);
      const c = (t % 31) / 31, bl = Math.exp(-Math.pow((c - 0.8) * 13, 2)); u.uLid.value = (0.93 + 0.07 * Math.sin(t * 0.3)) * (1 - bl * 0.97);
    },
    reset(ship) { look.copy(ship).sub(at).normalize(); },
  }); s.turn = (ship) => look.copy(ship).sub(at).normalize(); return s;
}
