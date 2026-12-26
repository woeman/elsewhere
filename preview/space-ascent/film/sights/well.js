// The Well: a black hole. The light round it really is bent: each ray is walked through the hole's pull, so the
// far side of the disc arches over the top and the stars behind smear into rings.
import * as THREE from 'three';
import { KM, V, uni } from './kit.js';
import { HASH, LOGV, LOGF } from '../../shaders.js';
import { SPACE } from '../cosmos.js';

export function theWell(at) {
  const RS = 5 * KM, B = 21, g = new THREE.Group(); g.position.copy(at);
  const tilt = new THREE.Quaternion().setFromEuler(new THREE.Euler(0.36, 0.2, -0.3)), inv = new THREE.Matrix3().setFromMatrix4(new THREE.Matrix4().makeRotationFromQuaternion(tilt.clone().invert()));
  const back = inv.clone().transpose();
  const m = new THREE.Mesh(new THREE.SphereGeometry(RS * B, 48, 32), new THREE.ShaderMaterial({
    side: THREE.BackSide, depthFunc: THREE.AlwaysDepth, depthWrite: true, blending: THREE.CustomBlending, blendSrc: THREE.OneFactor, blendDst: THREE.SrcAlphaFactor,
    uniforms: uni({ uC: at, uInv: inv, uBack: back, uLite: 1 }),
    vertexShader: `#include <common>\n${LOGV}\nvarying vec3 vD; varying float vCz; void main(){ vCz = -(modelViewMatrix * vec4(0.0, 0.0, 0.0, 1.0)).z; vD = (modelMatrix * vec4(position, 1.0)).xyz - cameraPosition; gl_Position = projectionMatrix * modelViewMatrix * vec4(position, 1.0);\n#include <logdepthbuf_vertex>\n}`,
    fragmentShader: `#include <common>\n${LOGF}\nprecision highp sampler3D; uniform sampler3D uN3; uniform vec3 uC; uniform mat3 uInv, uBack; uniform float uTime, uPix, uSpaceK, uLite; varying vec3 vD; varying float vCz;
      ${HASH}\n${SPACE}
      vec4 disc(vec3 p, vec3 v){
        float r = length(p.xz); if (r < 2.7 || r > 12.5) return vec4(0.0);
        float u = (r - 2.7) / 9.8, ph = atan(p.z, p.x);
        // The gas winds up as it turns; two winds cross-fade so it never tightens for ever.
        float w = 5.2 / pow(r, 1.5), T = 26.0, dens = 0.0, fine = 0.0;
        for (int k = 0; k < 2; k++) {
          float f = fract(uTime / T + float(k) * 0.5), a = ph + (f - 0.5) * T * w + r * 0.9 + float(k) * 2.4, wt = 1.0 - abs(f * 2.0 - 1.0);
          vec3 q = vec3(cos(a) * 0.42, sin(a) * 0.42, r * 0.16);
          float n = textureLod(uN3, q * vec3(1.0, 1.0, 1.6), 0.0).r, s = textureLod(uN3, vec3(q.xy * 0.45, r * 0.62 + float(k) * 0.3), 0.0).a;
          dens += wt * (n * 0.62 + s * 0.6); fine += wt * textureLod(uN3, vec3(q.xy * 0.8, r * 1.9), 0.0).b;
        }
        float body = smoothstep(0.34, 0.9, dens) * (0.35 + 1.1 * fine);
        float edge = smoothstep(0.0, 0.05, u) * pow(1.0 - u, 1.25);
        vec3 c = mix(vec3(1.0, 0.9, 0.72), vec3(1.0, 0.5, 0.13), smoothstep(0.0, 0.2, u));
        c = mix(c, vec3(0.95, 0.12, 0.2), smoothstep(0.16, 0.48, u)); c = mix(c, vec3(0.38, 0.09, 0.75), smoothstep(0.42, 0.85, u));
        vec3 dir = normalize(vec3(-p.z, 0.0, p.x)); float beta = 0.62 / sqrt(max(r - 1.0, 1.0)) * 1.3; float dop = 1.0 / (1.0 + beta * dot(dir, v)); dop = pow(dop, 2.2);
        c = mix(c, c * vec3(0.75, 0.95, 1.5), clamp((dop - 1.0) * 0.4, 0.0, 0.7));
        float hot = 1.0 / (0.34 + u * 1.5);
        return vec4(c * body * edge * hot * dop * 0.62, clamp(body * edge * 1.5, 0.0, 0.96));
      }
      void main(){
        #include <logdepthbuf_fragment>
        vec3 rd = normalize(vD), ro = (cameraPosition - uC) / ${RS.toFixed(1)};
        float b = dot(ro, rd), h = b * b - dot(ro, ro) + ${(B * B).toFixed(1)}; if (h <= 0.0) discard;
        float imp = sqrt(max(dot(ro, ro) - b * b, 0.0)); float t0 = max(-b - sqrt(h), 0.0);
        vec3 p = uInv * (ro + rd * t0), v = uInv * rd; vec3 L = cross(p, v); float h2 = dot(L, L);
        vec3 col = vec3(0.0); float T = 1.0; bool fell = false; float glow = 0.0;
        float jt = h13(vec3(gl_FragCoord.xy, 1.0));
        for (int i = 0; i < 110; i++) {
          float r = length(p); if (r < 1.02) { fell = true; break; }
          float dt = clamp(r * 0.11, 0.05, 1.6); if (i == 0) dt *= 0.4 + 0.6 * jt;
          vec3 a = -1.5 * h2 * p / (r * r * r * r * r); v += a * dt; vec3 n = p + v * dt;
          if (p.y * n.y < 0.0) { float k = p.y / (p.y - n.y); vec4 d = disc(mix(p, n, k), normalize(v)); col += T * d.rgb; T *= 1.0 - d.a; }
          glow += dt * exp(-abs(n.y) * 1.5) * exp(-max(length(n.xz) - 3.0, 0.0) * 0.42) * step(2.0, length(n.xz)) * 0.02;
          p = n; if (r > ${(B + 0.5).toFixed(1)} && dot(p, v) > 0.0) break; if (T < 0.02) break;
        }
        float fade = 1.0 - smoothstep(${(B * 0.34).toFixed(1)}, ${(B * 0.97).toFixed(1)}, imp);
        vec3 outd = normalize(mix(rd, uBack * normalize(v), fell ? 1.0 : fade));
        if (!fell) col += T * space(outd);
        col += vec3(1.0, 0.42, 0.2) * glow * T;
        float keep = fell ? 1.0 : max(1.0 - smoothstep(${(B * 0.62).toFixed(1)}, ${(B * 0.97).toFixed(1)}, imp), 1.0 - T); keep *= uSpaceK; gl_FragColor = vec4(col * keep, 1.0 - keep);
        #ifdef USE_LOGDEPTHBUF_EXT
          // What lies behind the hole stays behind it.
          gl_FragDepthEXT = (imp < ${(B * 0.5).toFixed(1)} || fell || T < 0.6) && uSpaceK > 0.5 ? log2(1.0 + max(vCz, 1.0)) * logDepthBufFC * 0.5 : 1.0;
        #endif
      }`,
  }));
  m.frustumCulled = false; m.renderOrder = -90; g.add(m);
  return { group: g, name: 'The Well', reach: RS * B, core: RS * 13, light: [1.0, 0.55, 0.3], power: 1.6, RS, tilt, solids: [{ c: V(), r: RS * 1.7 }], order: true };
}
