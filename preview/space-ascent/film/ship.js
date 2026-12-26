// The Rebethan: a drawn stand-in for Meshy's "Rustwave Courier" (Bitslayer, CC0) with the same
// proportions as the Unity stand-in on the warlock branch. Nose along +Z, about 11 m long.
// Drop the real Rebethan.glb on the page (or put it at models/Rebethan.glb) to fly the real model.
import * as THREE from 'three';
import { GLTFLoader } from 'three/addons/loaders/GLTFLoader.js';
import { ART } from '../art.js';

function rustTexture() {
  const c = document.createElement('canvas'); c.width = 1024; c.height = 512;
  const g = c.getContext('2d');
  g.fillStyle = ART.hull.base; g.fillRect(0, 0, 1024, 512);
  // Paint bands that have worn through to rust.
  g.fillStyle = ART.hull.paint; g.globalAlpha = 0.85; g.fillRect(0, 180, 1024, 70); g.globalAlpha = 1;
  let s = 7;
  const r = () => ((s = (s * 16807) % 2147483647) / 2147483647);
  for (let i = 0; i < 900; i++) {
    const x = r() * 1024, y = r() * 512, rad = 2 + r() * r() * 40;
    g.fillStyle = `rgba(${60 + r() * 40},${28 + r() * 20},${16 + r() * 10},${0.12 + r() * 0.3})`;
    g.beginPath(); g.ellipse(x, y, rad * (1 + r()), rad, r() * 3, 0, 7); g.fill();
  }
  for (let i = 0; i < 160; i++) { // rust streaks running aft
    const x = r() * 1024, y = r() * 512;
    const grd = g.createLinearGradient(x, y, x + 60 + r() * 140, y);
    grd.addColorStop(0, 'rgba(70,30,14,0.45)'); grd.addColorStop(1, 'rgba(70,30,14,0)');
    g.fillStyle = grd; g.fillRect(x, y, 200, 1 + r() * 3);
  }
  g.strokeStyle = 'rgba(20,10,6,0.55)'; g.lineWidth = 2;
  for (let x = 0; x < 1024; x += 64 + Math.floor(r() * 3) * 32) { g.beginPath(); g.moveTo(x, 0); g.lineTo(x, 512); g.stroke(); }
  for (let y = 40; y < 512; y += 90) { g.beginPath(); g.moveTo(0, y); g.lineTo(1024, y); g.stroke(); }
  g.fillStyle = 'rgba(30,16,10,0.7)';
  for (let i = 0; i < 400; i++) g.fillRect(r() * 1024, r() * 512, 2, 2); // rivets
  // Bright scratches where the paint has gone to bare metal.
  for (let i = 0; i < 260; i++) { g.strokeStyle = `rgba(${200 + r() * 40},${150 + r() * 50},${110 + r() * 40},${0.1 + r() * 0.3})`; g.lineWidth = 0.6 + r(); const x = r() * 1024, y = r() * 512; g.beginPath(); g.moveTo(x, y); g.lineTo(x + (r() - 0.3) * 40, y + (r() - 0.5) * 6); g.stroke(); }
  const t = new THREE.CanvasTexture(c);
  t.colorSpace = THREE.SRGBColorSpace; t.wrapS = t.wrapT = THREE.RepeatWrapping; t.anisotropy = 8;
  return t;
}

const flameVS = `#include <common>
#include <logdepthbuf_pars_vertex>
varying vec2 vUv; varying vec3 vN; varying vec3 vV;
void main(){ vUv = uv; vec4 w = modelMatrix * vec4(position,1.0); vN = normalize(mat3(modelMatrix)*normal); vV = normalize(cameraPosition - w.xyz);
  gl_Position = projectionMatrix * modelViewMatrix * vec4(position, 1.0);
  #include <logdepthbuf_vertex>
}`;

export function makeShip(envMap, renderer) {
  const root = new THREE.Group();
  const body = new THREE.Group(); // the stand-in look, hidden when the real model loads
  root.add(body);
  const tex = rustTexture();
  const hullM = new THREE.MeshStandardMaterial({ map: tex, bumpMap: tex, bumpScale: 0.6, metalness: 0.5, roughness: 0.5, envMap, envMapIntensity: 1.1 });
  const brassM = new THREE.MeshStandardMaterial({ color: 0xb98544, metalness: 0.95, roughness: 0.3, envMap, envMapIntensity: 1.4 });
  const ironM = new THREE.MeshStandardMaterial({ color: 0x3a3634, metalness: 0.8, roughness: 0.4, envMap });
  // See-through enough to show the pilot, still a dark mirror at a glance.
  const glassM = new THREE.MeshStandardMaterial({ color: 0x0a1418, metalness: 1.0, roughness: 0.04, envMap, emissive: new THREE.Color(ART.hull.canopy), emissiveIntensity: 0.12, transparent: true, opacity: 0.42, depthWrite: false });
  const trimM = new THREE.MeshBasicMaterial({ color: new THREE.Color(ART.hull.trim).multiplyScalar(3.2) });

  const hullG = new THREE.LatheGeometry([
    [0, -5.6], [0.7, -5.5], [1.15, -4.6], [1.3, -2.6], [1.32, -0.6], [1.12, 1.6], [0.8, 3.3], [0.42, 4.7], [0.12, 5.5], [0, 5.65],
  ].map(([x, y]) => new THREE.Vector2(x, y)), 56);
  hullG.rotateX(Math.PI / 2);
  hullG.scale(1, 0.82, 1);
  const hull = new THREE.Mesh(hullG, hullM); body.add(hull);
  const noseG = new THREE.LatheGeometry([[0.72, 3.62], [0.62, 4.0], [0.42, 4.7], [0.12, 5.5], [0, 5.65]].map(([x, y]) => new THREE.Vector2(x, y)), 48); noseG.rotateX(Math.PI / 2); noseG.scale(1, 0.82, 1);
  const nose = new THREE.Mesh(noseG, hullM); nose.visible = false; body.add(nose); // all the pilot sees of her

  // Hoops, pipes and a keel, so the hull has something for the light to catch.
  for (const [z, rad] of [[-4.55, 1.17], [-2.6, 1.31], [-0.6, 1.33], [1.15, 1.19], [3.6, 0.73]]) { const h = new THREE.Mesh(new THREE.TorusGeometry(rad, 0.035, 8, 64), brassM); h.scale.y = 0.82; h.position.z = z; body.add(h); }
  const pipe = (pts, rad, m) => body.add(new THREE.Mesh(new THREE.TubeGeometry(new THREE.CatmullRomCurve3(pts.map((p) => new THREE.Vector3(...p))), 40, rad, 8, false), m));
  for (const s of [-1, 1]) { pipe([[s * 0.5, 0.98, 0.1], [s * 0.72, 0.9, -1.4], [s * 0.7, 0.86, -3.4], [s * 0.4, 0.75, -5.0]], 0.075, brassM); pipe([[s * 0.34, 1.02, -0.2], [s * 0.42, 1.06, -2.0], [s * 0.36, 0.95, -4.4]], 0.05, ironM); pipe([[s * 1.2, -0.35, 0.6], [s * 1.9, -0.42, -1.6], [s * 2.45, -0.35, -3.0]], 0.09, ironM); pipe([[s * 0.5, -0.85, 1.4], [s * 0.62, -1.0, -1.5], [s * 0.45, -0.86, -4.4]], 0.09, brassM); }

  const canopy = new THREE.Mesh(new THREE.SphereGeometry(1, 48, 28), glassM);
  canopy.scale.set(0.78, 0.55, 1.8); canopy.position.set(0, 0.72, 2.0); body.add(canopy);
  canopy.renderOrder = 2;

  // The pilot: The Commuter (Elsewhere's warlock, the same model as the Unity game) under the
  // canopy, nightcap and all. See preview/shared/commuter.js. Hidden in the cockpit view.
  const pilot = window.ElsewhereCommuter
    ? window.ElsewhereCommuter.create(THREE, GLTFLoader, { height: 0.98, renderer, shadows: false })
    : null;
  if (pilot) { pilot.root.position.set(0, 0.26, 1.75); pilot.root.visible = false; body.add(pilot.root); }

  const wingShape = (s) => {
    const sh = new THREE.Shape();
    sh.moveTo(s * 1.0, 1.4); sh.lineTo(s * 6.4, -3.4); sh.lineTo(s * 6.6, -4.5); sh.lineTo(s * 1.0, -3.9); sh.closePath();
    const g = new THREE.ExtrudeGeometry(sh, { depth: 0.2, bevelEnabled: true, bevelThickness: 0.1, bevelSize: 0.16, bevelSegments: 4 });
    g.rotateX(Math.PI / 2); g.translate(0, -0.05, 0);
    return g;
  };
  for (const s of [-1, 1]) {
    const w = new THREE.Mesh(wingShape(s), hullM); w.rotation.z = s * -0.06; body.add(w);
    const fs = new THREE.Shape(); fs.moveTo(0.75, -0.5); fs.quadraticCurveTo(0.2, 0.3, -0.75, 1.55); fs.lineTo(-1.15, 1.6); fs.quadraticCurveTo(-0.95, 0.4, -0.95, -0.5); fs.closePath();
    const fg = new THREE.ExtrudeGeometry(fs, { depth: 0.07, bevelEnabled: true, bevelThickness: 0.04, bevelSize: 0.05, bevelSegments: 3, curveSegments: 12 }); fg.rotateY(-Math.PI / 2);
    const fin = new THREE.Mesh(fg, hullM); fin.position.set(s * 6.5, 0.1, -3.9); fin.rotation.z = s * -0.12; body.add(fin);
    pipe([[s * 1.1, 0.02, 1.35], [s * 3.4, -0.12, -0.75], [s * 6.4, -0.33, -3.4]], 0.07, brassM); // leading edge
    // Inside the nozzle: a hot disc and guide vanes.
    const hot = new THREE.Mesh(new THREE.CircleGeometry(0.47, 24), new THREE.MeshBasicMaterial({ color: new THREE.Color(1.1, 2.6, 3.2) })); hot.rotation.y = Math.PI; hot.position.set(s * 2.5, -0.35, -5.6); body.add(hot);
    for (const z of [-5.35, -4.4, -1.9]) { const h = new THREE.Mesh(new THREE.TorusGeometry(z === -1.9 ? 0.68 : 0.72, 0.045, 8, 40), brassM); h.position.set(s * 2.5, -0.35, z); body.add(h); }
    const tipL = new THREE.Mesh(new THREE.SphereGeometry(0.16, 8, 6), new THREE.MeshBasicMaterial({ color: s > 0 ? new THREE.Color(6, 0.3, 0.2) : new THREE.Color(0.3, 6, 0.6) }));
    tipL.position.set(s * 6.6, 0.0, -4.0); body.add(tipL);
    pipe([[1.17, -4.5], [1.3, -2.6], [1.32, -0.6], [1.13, 1.6], [0.81, 3.3]].map(([x, z]) => [s * (x + 0.02), 0.05, z]), 0.035, trimM);
    const pod = new THREE.Mesh(new THREE.LatheGeometry([[0.5, 0], [0.72, 0.4], [0.68, 4.0], [0.35, 5.0], [0, 5.25]].map(([x, y]) => new THREE.Vector2(x, y)), 16), ironM);
    pod.geometry.rotateX(Math.PI / 2); pod.position.set(s * 2.5, -0.35, -5.8); body.add(pod);
    const nozzle = new THREE.Mesh(new THREE.TorusGeometry(0.52, 0.09, 8, 24), new THREE.MeshBasicMaterial({ color: new THREE.Color(0.8, 2.5, 3.0) }));
    nozzle.position.set(s * 2.5, -0.35, -5.78); body.add(nozzle);
  }
  const tail = new THREE.Shape(); tail.moveTo(0, 0); tail.lineTo(-3.4, 2.4); tail.lineTo(-4.4, 2.5); tail.lineTo(-3.8, 0); tail.closePath();
  const tailG = new THREE.ExtrudeGeometry(tail, { depth: 0.1, bevelEnabled: true, bevelThickness: 0.05, bevelSize: 0.08, bevelSegments: 3 });
  tailG.rotateY(-Math.PI / 2); tailG.translate(-0.08, 0.7, -1.2);
  body.add(new THREE.Mesh(tailG, hullM));
  // Courier cargo pods on the spine.
  for (let i = 0; i < 3; i++) {
    const c = new THREE.Mesh(new THREE.CapsuleGeometry(0.3, 0.75, 8, 20), i === 1 ? hullM : ironM);
    c.rotation.z = Math.PI / 2; c.position.set(0, 1.1, -0.6 - i * 1.25); body.add(c);
  }
  // A lamp on the spine, and a warm light over the pilot.
  const lampM = new THREE.MeshBasicMaterial({ color: new THREE.Color(4.5, 2.2, 0.8) }); { const l = new THREE.Mesh(new THREE.SphereGeometry(0.09, 12, 8), lampM); l.position.set(0, 1.2, 0.35); body.add(l); }

  // The cabin, only drawn from the pilot's seat: brass ribs, a curved panel of lit dials, and a small
  // moon on a chain that swings as she turns.
  const cabin = new THREE.Group(); cabin.visible = false; root.add(cabin);
  const cab = (g, m, x = 0, y = 0, z = 0) => { const o = new THREE.Mesh(g, m); o.position.set(x, y, z); cabin.add(o); return o; }, ctube = (pts, rad, m) => cab(new THREE.TubeGeometry(new THREE.CatmullRomCurve3(pts.map((p) => new THREE.Vector3(...p))), 36, rad, 8, false), m);
  const cabM = new THREE.MeshStandardMaterial({ map: tex, color: 0x6a5648, metalness: 0.4, roughness: 0.6, envMap, envMapIntensity: 0.5, emissive: 0x2a1408, emissiveIntensity: 0.35, side: THREE.DoubleSide }), cbrass = brassM.clone(); cbrass.emissive = new THREE.Color(0x3a1c08); cbrass.emissiveIntensity = 0.45;
  const E = [0, 1.0, 2.05]; // the pilot's eye
  for (const [dz, w, hgt] of [[0.62, 0.98, 0.8], [1.45, 0.86, 0.52]]) ctube(Array.from({ length: 13 }, (_, i) => { const a = (i / 12) * Math.PI; return [Math.cos(a) * w, E[1] - 0.42 + Math.sin(a) * (hgt + 0.42) * 0.96, E[2] + dz - Math.sin(a) * 0.2]; }), 0.028, cbrass);
  for (const s of [-1, 1]) { ctube([[s * 0.55, E[1] + 0.66, E[2] - 0.2], [s * 0.5, E[1] + 0.62, E[2] + 0.5], [s * 0.34, E[1] + 0.28, E[2] + 1.42], [s * 0.2, E[1] - 0.2, E[2] + 2.1]], 0.02, cbrass); ctube([[s * 1.05, E[1] - 0.36, E[2] - 0.3], [s * 0.98, E[1] - 0.4, E[2] + 0.7], [s * 0.72, E[1] - 0.44, E[2] + 1.7]], 0.045, cabM); }
  const dg = new THREE.CylinderGeometry(1.15, 1.25, 0.62, 48, 6, true, -0.95, 1.9), dash = cab(dg, new THREE.ShaderMaterial({ side: THREE.DoubleSide, uniforms: { uT: { value: 0 }, uV: { value: new THREE.Vector4() } },
    vertexShader: `#include <common>\n#include <logdepthbuf_pars_vertex>\nvarying vec2 vUv; varying vec3 vN; void main(){ vUv = uv; vN = normalMatrix * normal; gl_Position = projectionMatrix * modelViewMatrix * vec4(position, 1.0);\n#include <logdepthbuf_vertex>\n}`,
    fragmentShader: `#include <common>\n#include <logdepthbuf_pars_fragment>\nuniform float uT; uniform vec4 uV; varying vec2 vUv; varying vec3 vN;
      float h(vec2 p){ vec3 q = fract(vec3(p.xyx) * 0.1031); q += dot(q, q.yzx + 33.33); return fract((q.x + q.y) * q.z); }
      // A dial: ring, fine ticks, a needle at angle k.
      vec3 dial(vec2 p, float r, float k, vec3 c){ float d = length(p) / r; if (d > 1.1) return vec3(0.0); float a = atan(p.x, p.y); float ring = exp(-pow((d - 0.96) * 22.0, 2.0)), tick = smoothstep(0.75, 0.8, d) * smoothstep(0.92, 0.88, d) * step(0.86, cos(a * 24.0)) * step(abs(a), 2.3); float nd = abs(a - k); nd = min(nd, 6.2832 - nd); float ne = smoothstep(0.05 / max(d, 0.1), 0.0, nd * 1.6) * smoothstep(0.86, 0.8, d); float glow = exp(-d * d * 2.4) * 0.16; float arcf = smoothstep(0.62, 0.64, d) * smoothstep(0.71, 0.69, d) * step(-2.3, a) * step(a, k); return c * (ring * 0.7 + tick * 0.8 + glow + arcf * 0.9) + vec3(1.0, 0.45, 0.2) * ne * 1.6; }
      void main(){
        #include <logdepthbuf_fragment>
        vec2 p = vec2((0.5 - vUv.x) * 2.35, vUv.y * 0.62 - 0.31); vec3 amber = vec3(1.0, 0.55, 0.18), teal = vec3(0.2, 0.9, 0.8);
        vec3 c = vec3(0.028, 0.018, 0.013) * (0.6 + 0.7 * h(floor(p * 260.0))) + vec3(0.05, 0.03, 0.02) * smoothstep(-0.31, 0.31, p.y); float plate = smoothstep(0.004, 0.0, min(abs(fract(p.x / 0.39 + 0.5) - 0.5) * 0.39, abs(p.y + 0.12))); c *= 1.0 - plate * 0.7;
        c += dial(p - vec2(0.0, 0.1), 0.15, uV.x, amber) + dial(p - vec2(-0.36, 0.09), 0.115, uV.y, teal) + dial(p - vec2(0.36, 0.09), 0.115, uV.z, teal) + dial(p - vec2(-0.66, 0.1), 0.09, uV.w, amber) + dial(p - vec2(0.66, 0.1), 0.09, sin(uT * 0.31) * 1.4, amber);
        for (int i = 0; i < 26; i++) { float f = float(i); vec2 q = p - vec2((f - 12.5) * 0.074, -0.19 - 0.045 * mod(f, 2.0)); float on = step(0.35, h(vec2(f, floor(uT * (0.3 + h(vec2(f, 3.0)))))) ); c += mix(amber, h(vec2(f, 9.0)) > 0.6 ? vec3(1.0, 0.15, 0.1) : teal, step(0.5, h(vec2(f, 1.0)))) * (exp(-dot(q, q) * 9000.0) * 2.2 + exp(-length(q) * 90.0) * 0.12) * (0.08 + on); }
        gl_FragColor = vec4(c, 1.0); }` }), 0, E[1] - 0.6, E[2] - 0.12);
  cab(new THREE.CylinderGeometry(1.24, 1.0, 0.8, 40, 1, true, -1.1, 2.2), cabM, 0, E[1] - 1.28, E[2] - 0.12);
  { const top = new THREE.CylinderGeometry(1.16, 1.16, 0.05, 48, 1, false, -0.95, 1.9); cab(new THREE.TorusGeometry(1.16, 0.045, 10, 60, 1.9), cabM, 0, E[1] - 0.29, E[2] - 0.12).rotation.set(Math.PI / 2, 0, Math.PI / 2 - 0.95); top.dispose(); }
  const charm = new THREE.Group(); charm.position.set(0.24, E[1] + 0.47, E[2] + 0.98); cabin.add(charm); { const ch = new THREE.Mesh(new THREE.CylinderGeometry(0.0035, 0.0035, 0.2, 5), cbrass); ch.position.y = -0.1; charm.add(ch); const mo = new THREE.Shape(); mo.absarc(0, 0, 0.055, 0.6, Math.PI * 2 - 0.6, false); mo.absarc(0.028, 0, 0.042, Math.PI * 2 - 0.95, 0.95, true); const mg = new THREE.ExtrudeGeometry(mo, { depth: 0.008, bevelEnabled: true, bevelSize: 0.004, bevelThickness: 0.004, bevelSegments: 2, curveSegments: 24 }); const mm = new THREE.Mesh(mg, cbrass); mm.position.y = -0.255; charm.add(mm); const gem = new THREE.Mesh(new THREE.SphereGeometry(0.013, 12, 8), new THREE.MeshBasicMaterial({ color: new THREE.Color(1.2, 3.2, 3.0) })); gem.position.set(0.012, -0.255, 0.004); charm.add(gem); }
  const cabLight = new THREE.PointLight(0xffa050, 0.55, 3.2, 1.6); cabLight.position.set(0, E[1] - 0.25, E[2] + 0.55); cabin.add(cabLight);
  const swing = { x: 0, z: 0, vx: 0, vz: 0 };

  // Landing legs (fold away in flight).
  const legs = new THREE.Group(); body.add(legs);
  for (const [x, z] of [[-1.5, 2.6], [1.5, 2.6], [-2.2, -3.2], [2.2, -3.2]]) {
    const l = new THREE.Mesh(new THREE.CylinderGeometry(0.14, 0.14, 1.9, 6), ironM); l.position.set(x * 0.8, -1.05, z); legs.add(l);
    const f = new THREE.Mesh(new THREE.CylinderGeometry(0.45, 0.5, 0.15, 10), ironM); f.position.set(x * 0.8, -1.95, z); legs.add(f);
  }

  // Engine flames (always part of the ship, model or stand-in).
  const fx = new THREE.Group(); root.add(fx);
  const flameU = { uT: { value: 0 }, uPower: { value: 0 }, uCore: { value: new THREE.Color(...ART.flame.core) }, uEdge: { value: new THREE.Color(...ART.flame.edge) } };
  const flameM = new THREE.ShaderMaterial({
    uniforms: flameU, transparent: true, depthWrite: false, blending: THREE.AdditiveBlending, side: THREE.DoubleSide,
    vertexShader: flameVS,
    fragmentShader: `#include <common>
      #include <logdepthbuf_pars_fragment>
      uniform float uT; uniform float uPower; uniform vec3 uCore; uniform vec3 uEdge;
      varying vec2 vUv; varying vec3 vN; varying vec3 vV;
      void main(){
        #include <logdepthbuf_fragment>
        float v = 1.0 - vUv.y; // 0 at the tip, 1 at the nozzle
        float rim = abs(dot(normalize(vN), normalize(vV)));
        float flick = 0.8 + 0.2 * sin(uT * 60.0 + v * 20.0) * sin(uT * 37.0);
        float diamonds = 0.75 + 0.25 * sin(v * 38.0 - uT * 30.0);
        vec3 c = mix(uEdge, uCore, pow(v, 1.5)) * pow(rim, 1.2) * pow(v, 0.9) * flick * diamonds;
        gl_FragColor = vec4(c * uPower * 2.6, 1.0);
      }`,
  });
  const flames = [];
  for (const s of [-1, 1]) {
    const cone = new THREE.Mesh(new THREE.ConeGeometry(0.5, 1, 20, 1, true), flameM);
    cone.geometry.translate(0, 0.5, 0); cone.geometry.rotateX(-Math.PI / 2);
    cone.position.set(s * 2.5, -0.35, -5.85);
    fx.add(cone); flames.push(cone);
  }
  // Heat plasma sheath for fast climbs and re-entry.
  const plasmaU = { uHeat: { value: 0 }, uT: { value: 0 } };
  const plasma = new THREE.Mesh(new THREE.SphereGeometry(1, 32, 20), new THREE.ShaderMaterial({
    uniforms: plasmaU, transparent: true, depthWrite: false, blending: THREE.AdditiveBlending,
    vertexShader: flameVS,
    fragmentShader: `#include <common>
      #include <logdepthbuf_pars_fragment>
      uniform float uHeat; uniform float uT;
      varying vec2 vUv; varying vec3 vN; varying vec3 vV;
      void main(){
        #include <logdepthbuf_fragment>
        float f = pow(1.0 - abs(dot(normalize(vN), normalize(vV))), 2.5);
        float front = smoothstep(0.2, 0.9, vUv.y);
        float wob = 0.7 + 0.3 * sin(vUv.x * 40.0 + uT * 25.0) * sin(vUv.y * 17.0 - uT * 13.0);
        vec3 c = mix(vec3(1.0, 0.35, 0.08), vec3(1.0, 0.8, 0.55), front) * f * wob * uHeat * 3.0;
        gl_FragColor = vec4(c, 1.0);
      }`,
  }));
  plasma.geometry.rotateX(Math.PI / 2);
  plasma.scale.set(3.0, 2.0, 7.4); plasma.position.z = 0.8;
  fx.add(plasma);

  const strobe = new THREE.Mesh(new THREE.SphereGeometry(0.2, 8, 6), new THREE.MeshBasicMaterial({ color: new THREE.Color(8, 8, 8) }));
  strobe.position.set(0, 3.0, -4.3); body.add(strobe);

  let model = null, legsOut = 1;
  const api = {
    root, cockpit: new THREE.Vector3(...E), lengthM: 11.3, shell: [hull, canopy, nose], // the parts setCabin looks after
    // Draw the cabin (from the pilot's eye) or the outside. st carries speed, altitude, throttle and turn rates.
    setCabin(on, st, t, dt) {
      cabin.visible = on; canopy.visible = hull.visible = !on; nose.visible = on; if (!on) return;
      const u = dash.material.uniforms; u.uT.value = t; u.uV.value.set(-2.2 + 4.4 * Math.min(1, st.speed / 4700), -2.2 + 4.4 * Math.min(1, st.thrust), -2.2 + 4.4 * Math.min(1, st.boost), -2.2 + 4.4 * Math.min(1, Math.log10(1 + Math.max(0, st.alt)) / 6));
      const k = Math.min(dt, 0.04); swing.vx += (-swing.x * 14 - swing.vx * 0.9 - st.av.p * 3.2) * k; swing.vz += (-swing.z * 14 - swing.vz * 0.9 + st.av.y * 3.6 + st.av.r * 1.2) * k; swing.x += swing.vx * k; swing.z += swing.vz * k; charm.rotation.set(Math.max(-0.7, Math.min(0.7, swing.x)), Math.sin(t * 0.3) * 0.5, Math.max(-0.8, Math.min(0.8, swing.z)));
    },
    setFlame(power, boost, t) {
      flameU.uT.value = t; flameU.uPower.value = power;
      const len = 1.0 + power * 4.5 + boost * 6;
      for (const f of flames) f.scale.set(0.9 + power * 0.25, 0.9 + power * 0.25, len);
    },
    setHeat(h, t) { plasmaU.uHeat.value = h; plasmaU.uT.value = t; plasma.visible = h > 0.01; },
    setLegs(out, dt) {
      legsOut += ((out ? 1 : 0) - legsOut) * Math.min(1, dt * 2.5);
      legs.scale.y = Math.max(0.02, legsOut); legs.position.y = (1 - legsOut) * 0.8; legs.visible = legsOut > 0.05;
    },
    tick(t) { strobe.visible = (t % 1.4) < 0.08; },
    // Swap in the real Rebethan from a .glb (ArrayBuffer).
    async loadModel(buffer, flip = false) {
      const gltf = await new Promise((res, rej) => new GLTFLoader().parse(buffer, '', res, rej));
      const m = gltf.scene;
      m.traverse((o) => { if (o.isMesh) { o.material.envMap = envMap; o.material.needsUpdate = true; o.frustumCulled = false; } });
      const holder = new THREE.Group(); holder.add(m);
      let box = new THREE.Box3().setFromObject(m); let size = box.getSize(new THREE.Vector3());
      if (size.y > Math.max(size.x, size.z)) { m.rotation.x = Math.PI / 2; box = new THREE.Box3().setFromObject(m); size = box.getSize(new THREE.Vector3()); }
      if (size.x > size.z) { m.rotation.y += Math.PI / 2; box = new THREE.Box3().setFromObject(m); size = box.getSize(new THREE.Vector3()); }
      const k = 14 / size.z; m.scale.multiplyScalar(k);
      box = new THREE.Box3().setFromObject(m); const ctr = box.getCenter(new THREE.Vector3());
      m.position.sub(ctr);
      if (flip) holder.rotation.y = Math.PI;
      if (model) root.remove(model);
      model = holder; root.add(holder); body.visible = false;
      return true;
    },
    flipModel() { if (model) model.rotation.y += Math.PI; },
    hasModel: () => !!model,
    // Per frame: the pilot breathes, reads his paper, and is hidden when the camera is in his seat.
    tickPilot(dt, show) {
      if (!pilot) return;
      pilot.root.visible = show && pilot.ready;
      if (pilot.ready) pilot.update(dt, { pose: 'ride' });
    },
    pilot,
  };
  root.traverse((o) => (o.frustumCulled = false));
  return api;
}
