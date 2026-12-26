// Watch me play, the loch: a true mirror. Still water with a breath of wind on it, or black winter ice
// with cracks, trapped air and snow swept across it. The world is drawn once more, upside down, at half size.
import * as THREE from 'three';
import { LOCH } from './world.js';

export function makeGlass(scene, renderer) {
  const rt = new THREE.WebGLRenderTarget(640, 360, { type: THREE.HalfFloatType, samples: 0 });
  const U = { uMir: { value: rt.texture }, uMat: { value: new THREE.Matrix4() }, uIceK: { value: 0 }, uT: { value: 0 }, uWindK: { value: 1 } };
  // one tile, 8 cells across: thin cracks, their soft edges, cloudy noise, fine noise
  const TS = 1024, tile = new THREE.WebGLRenderTarget(TS, TS, { generateMipmaps: true, minFilter: THREE.LinearMipmapLinearFilter, wrapS: THREE.RepeatWrapping, wrapT: THREE.RepeatWrapping, anisotropy: 8, depthBuffer: false });
  { const q = new THREE.Mesh(new THREE.PlaneGeometry(2, 2), new THREE.ShaderMaterial({ depthTest: false, vertexShader: 'varying vec2 vU; void main(){ vU = uv; gl_Position = vec4(position.xy, 0.0, 1.0); }', fragmentShader: `varying vec2 vU;
      vec2 h2(vec2 p, float m){ p = mod(p, m); p = vec2(dot(p, vec2(127.1, 311.7)), dot(p, vec2(269.5, 183.3))); return fract(sin(p) * 43758.5453); }
      float vn(vec2 p, float m){ vec2 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f); return mix(mix(h2(i, m).x, h2(i + vec2(1, 0), m).x, f.x), mix(h2(i + vec2(0, 1), m).x, h2(i + vec2(1, 1), m).x, f.x), f.y); }
      void main(){ vec2 p = vU * 8.0; float f = vn(p, 8.0) * 0.5 + vn(p * 2.0 + 3.0, 16.0) * 0.27 + vn(p * 4.0 + 5.0, 32.0) * 0.15 + vn(p * 8.0, 64.0) * 0.08;
        vec2 w = p + (vec2(vn(p * 2.0, 16.0), vn(p * 2.0 + 9.0, 16.0)) - 0.5) * 0.7 + (vec2(vn(p * 8.0, 64.0), vn(p * 8.0 + 9.0, 64.0)) - 0.5) * 0.12, g = floor(w), fr = fract(w), mr = vec2(0.0), mg = vec2(0.0); float md = 8.0;
        for (int j = -1; j <= 1; j++) for (int i = -1; i <= 1; i++) { vec2 o = vec2(float(i), float(j)), r = o + h2(g + o, 8.0) - fr; float d = dot(r, r); if (d < md) { md = d; mr = r; mg = o; } }
        md = 8.0; for (int j = -2; j <= 2; j++) for (int i = -2; i <= 2; i++) { vec2 o = mg + vec2(float(i), float(j)), r = o + h2(g + o, 8.0) - fr; if (dot(mr - r, mr - r) > 0.0001) md = min(md, dot(0.5 * (mr + r), normalize(r - mr))); }
        float wd = 0.004 + 0.012 * vn(p * 1.0 + 2.0, 8.0) * vn(p * 4.0, 32.0); gl_FragColor = vec4(1.0 - smoothstep(wd * 0.4, wd + 0.006, md), pow(1.0 - smoothstep(0.0, 0.11, md), 3.0), f, vn(p, 8.0)); }` }));
    const sc = new THREE.Scene(); sc.add(q); q.frustumCulled = false; const was = renderer.getRenderTarget(); renderer.setRenderTarget(tile); renderer.render(sc, new THREE.Camera()); renderer.setRenderTarget(was); q.geometry.dispose(); q.material.dispose(); }
  U.uTex = { value: tile.texture };
  const mat = new THREE.MeshStandardMaterial({ color: '#ffffff', roughness: 0.5, metalness: 0, envMapIntensity: 0.25 });
  mat.onBeforeCompile = (s) => {
    Object.assign(s.uniforms, U);
    s.vertexShader = s.vertexShader.replace('#include <common>', '#include <common>\nuniform mat4 uMat; varying vec4 vMir; varying vec3 vGl;').replace('#include <project_vertex>', '#include <project_vertex>\n vec4 gw = modelMatrix * vec4(transformed, 1.0); vGl = gw.xyz; vMir = uMat * gw;');
    s.fragmentShader = s.fragmentShader.replace('#include <common>', `#include <common>
      uniform sampler2D uMir, uTex; uniform float uIceK, uT, uWindK; varying vec4 vMir; varying vec3 vGl; float gSnow, gFr; vec2 gBend;
      float fb(vec2 p){ return texture2D(uTex, p * 0.125).b; } float vn(vec2 p){ return texture2D(uTex, p * 0.125 + 0.37).a; }
      vec2 crk(vec2 p){ return texture2D(uTex, p * 0.125).rg; }`)
      .replace('#include <map_fragment>', `#include <map_fragment>
        vec3 gV = normalize(cameraPosition - vGl); float gd = distance(cameraPosition, vGl); vec2 gp = vGl.xz; gFr = pow(1.0 - max(gV.y, 0.0), 3.2);
        if (uIceK > 0.5) {
          vec2 dir = vec2(gp.x * 0.030 + gp.y * 0.012, gp.y * 0.11 - gp.x * 0.03); float dr = fb(dir + vec2(fb(gp * 0.02) * 2.0, 0.0)), fine = fb(gp * vec2(0.35, 1.3));
          gSnow = smoothstep(0.50, 0.66, dr + (fine - 0.5) * 0.22); gSnow = max(gSnow, smoothstep(0.56, 0.8, fine) * 0.22 * smoothstep(0.42, 0.5, dr));
          vec2 deep = gp - gV.xz / max(gV.y, 0.25) * 0.35; float near = 1.0 - smoothstep(40.0, 190.0, gd);
          float some = smoothstep(0.36, 0.62, fb(gp * 0.043 + 1.0)), c1 = crk(gp * 0.075).r * (0.25 + 0.75 * some), c2 = crk(gp * 0.29 + 4.0).r * near * smoothstep(0.42, 0.66, fb(gp * 0.09 + 3.0)), c3 = crk(deep * 0.075).g * (0.3 + 0.7 * some); c1 = mix(smoothstep(0.30, 1.0, c1), c1, smoothstep(10.0, 60.0, gd));
          float air = near * smoothstep(0.74, 0.9, vn(deep * 5.3)) * smoothstep(0.45, 0.7, vn(deep * 0.35 + 3.0));
          vec3 ice = mix(vec3(0.010, 0.040, 0.055), vec3(0.030, 0.115, 0.135), fb(gp * 0.05 + 2.0)); ice += vec3(0.05, 0.12, 0.13) * c3 * mix(0.3, 0.8, smoothstep(12.0, 60.0, gd)) + vec3(0.30, 0.42, 0.45) * air * 0.35; ice = mix(ice, vec3(0.62, 0.74, 0.79), clamp(c1 * mix(0.38, 0.75, smoothstep(12.0, 50.0, gd)) + c2 * 0.3, 0.0, 1.0));
          diffuseColor.rgb = mix(ice, vec3(0.72, 0.77, 0.84), gSnow); gBend = (vec2(vn(gp * 0.9), vn(gp * 0.9 + 5.0)) - 0.5) * 0.010 + (vec2(vn(gp * 6.0), vn(gp * 6.0 + 5.0)) - 0.5) * 0.006;
        } else {
          gSnow = 0.0; float a = smoothstep(0.35, 0.7, fb(gp * 0.012 + uT * 0.012)); vec2 r1 = vec2(vn(gp * vec2(0.5, 1.4) + uT * vec2(0.5, 0.9)), vn(gp * vec2(1.3, 0.6) - uT * vec2(0.7, 0.4))) - 0.5, r2 = vec2(vn(gp * 2.7 + uT * 1.3), vn(gp * 2.9 - uT * 1.1)) - 0.5;
          gBend = (r1 * 0.035 + r2 * 0.02) * mix(0.18, 1.0, a) * uWindK; diffuseColor.rgb = vec3(0.012, 0.034, 0.040);
        }`)
      .replace('#include <roughnessmap_fragment>', '#include <roughnessmap_fragment>\n roughnessFactor = mix(uIceK > 0.5 ? 0.22 : 0.12, 0.95, gSnow);')
      .replace('#include <opaque_fragment>', `vec2 mu = vMir.xy / vMir.w; mu += gBend * vec2(0.55, 1.9) * min(1.0, 26.0 / vMir.w + 0.12); vec3 mr = texture2D(uMir, clamp(mu, 0.002, 0.998)).rgb;
        if (uIceK > 0.5) { vec3 m2 = texture2D(uMir, clamp(mu + vec2(0.0, 0.006), 0.002, 0.998)).rgb + texture2D(uMir, clamp(mu - vec2(0.0, 0.006), 0.002, 0.998)).rgb + texture2D(uMir, clamp(mu + vec2(0.003, 0.0), 0.002, 0.998)).rgb; mr = mr * 0.4 + m2 * 0.2; }
        float rk = (0.055 + 0.82 * gFr) * (1.0 - gSnow * 0.96); outgoingLight = outgoingLight * (1.0 - rk) + min(mr, vec3(6.0)) * rk;
        #include <opaque_fragment>`);
  };
  const mesh = new THREE.Mesh(new THREE.CircleGeometry(1, 128).rotateX(-Math.PI / 2), mat); mesh.scale.set(LOCH.rx * 1.12, 1, LOCH.rz * 1.25); mesh.rotation.y = -LOCH.rot; mesh.position.set(LOCH.x, LOCH.level + 0.055, LOCH.z); mesh.receiveShadow = true; mesh.updateMatrixWorld(); scene.add(mesh);

  const cam = new THREE.PerspectiveCamera(), N = new THREE.Vector3(0, 1, 0), P = new THREE.Vector3(), L = new THREE.Vector3(), Q = new THREE.Vector4(), plane = new THREE.Plane(), cp = new THREE.Vector4(), fr = new THREE.Frustum(), fm = new THREE.Matrix4(), size = new THREE.Vector2(), box = new THREE.Sphere(new THREE.Vector3(LOCH.x, LOCH.level, LOCH.z), LOCH.rx * 1.05);
  let on = true;
  function render(camera, dt, ice, wind, hide = []) {
    U.uT.value += dt; U.uIceK.value = ice ? 1 : 0; U.uWindK.value = wind; const y = mesh.position.y;
    fm.multiplyMatrices(camera.projectionMatrix, camera.matrixWorldInverse.copy(camera.matrixWorld).invert()); fr.setFromProjectionMatrix(fm);
    on = camera.position.y > y + 0.05 && camera.position.distanceTo(box.center) < 1100 && fr.intersectsSphere(box); if (!on) return;
    renderer.getDrawingBufferSize(size); const w = Math.max(64, Math.round(size.x * 0.5)), h = Math.max(64, Math.round(size.y * 0.5)); if (rt.width !== w || rt.height !== h) rt.setSize(w, h);
    // the same eye, under the ice, looking up
    P.copy(camera.position); P.y = 2 * y - P.y; L.set(0, 0, -1).applyQuaternion(camera.quaternion); L.y = -L.y; L.add(P); cam.position.copy(P); cam.up.set(0, 1, 0).applyQuaternion(camera.quaternion); cam.up.y = -cam.up.y; cam.lookAt(L); cam.near = camera.near; cam.far = camera.far; cam.updateMatrixWorld(); cam.projectionMatrix.copy(camera.projectionMatrix);
    U.uMat.value.set(0.5, 0, 0, 0.5, 0, 0.5, 0, 0.5, 0, 0, 0.5, 0.5, 0, 0, 0, 1).multiply(cam.projectionMatrix).multiply(cam.matrixWorldInverse);
    // nothing below the surface gets into the picture
    plane.setFromNormalAndCoplanarPoint(N, L.set(0, y - 0.02, 0)).applyMatrix4(cam.matrixWorldInverse); cp.set(plane.normal.x, plane.normal.y, plane.normal.z, plane.constant); const e = cam.projectionMatrix.elements;
    Q.set((Math.sign(cp.x) + e[8]) / e[0], (Math.sign(cp.y) + e[9]) / e[5], -1, (1 + e[10]) / e[14]); cp.multiplyScalar(2 / cp.dot(Q)); e[2] = cp.x; e[6] = cp.y; e[10] = cp.z + 1; e[14] = cp.w; cam.projectionMatrixInverse.copy(cam.projectionMatrix).invert();
    const auto = renderer.shadowMap.autoUpdate, was = renderer.getRenderTarget(), vis = hide.map((o) => o.visible); renderer.shadowMap.autoUpdate = false; mesh.visible = false; for (const o of hide) o.visible = false;
    renderer.setRenderTarget(rt); renderer.clear(); renderer.render(scene, cam); renderer.setRenderTarget(was); mesh.visible = true; hide.forEach((o, i) => { o.visible = vis[i]; }); renderer.shadowMap.autoUpdate = auto;
  }
  return { render, mesh, get on() { return on; } };
}
