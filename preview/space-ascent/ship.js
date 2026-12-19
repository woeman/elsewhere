// The Rebethan: a drawn stand-in for Meshy's "Rustwave Courier" (Bitslayer, CC0) with the same
// proportions as the Unity stand-in on the warlock branch. Nose along +Z, about 11 m long.
// Drop the real Rebethan.glb on the page (or put it at models/Rebethan.glb) to fly the real model.
import * as THREE from 'three';
import { GLTFLoader } from 'three/addons/loaders/GLTFLoader.js';
import { ART } from './art.js';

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
  g.font = 'bold 54px sans-serif'; g.fillStyle = 'rgba(235,225,200,0.75)';
  g.fillText('RW-7  REBETHAN', 300, 232);
  const t = new THREE.CanvasTexture(c);
  t.colorSpace = THREE.SRGBColorSpace; t.wrapS = t.wrapT = THREE.RepeatWrapping; t.anisotropy = 8;
  return t;
}

const flameVS = `#include <common>
#include <logdepthbuf_pars_vertex>
varying vec2 vUv; varying vec3 vN; varying vec3 vV;
void main(){ vUv = uv; vec4 w = modelMatrix * vec4(position,1.0); vN = normalize(mat3(modelMatrix)*normal); vV = normalize(cameraPosition - w.xyz);
  gl_Position = projectionMatrix * viewMatrix * w;
  #include <logdepthbuf_vertex>
}`;

export function makeShip(envMap, renderer) {
  const root = new THREE.Group();
  const body = new THREE.Group(); // the stand-in look, hidden when the real model loads
  root.add(body);
  const tex = rustTexture();
  const hullM = new THREE.MeshStandardMaterial({ map: tex, metalness: 0.55, roughness: 0.55, envMap, envMapIntensity: 0.9 });
  const ironM = new THREE.MeshStandardMaterial({ color: 0x3a3634, metalness: 0.8, roughness: 0.4, envMap });
  // See-through enough to show the pilot, still a dark mirror at a glance.
  const glassM = new THREE.MeshStandardMaterial({ color: 0x0a1418, metalness: 1.0, roughness: 0.04, envMap, emissive: new THREE.Color(ART.hull.canopy), emissiveIntensity: 0.12, transparent: true, opacity: 0.42, depthWrite: false });
  const trimM = new THREE.MeshBasicMaterial({ color: new THREE.Color(ART.hull.trim).multiplyScalar(3.2) });

  const hullG = new THREE.LatheGeometry([
    [0, -5.6], [0.7, -5.5], [1.15, -4.6], [1.3, -2.6], [1.32, -0.6], [1.12, 1.6], [0.8, 3.3], [0.42, 4.7], [0.12, 5.5], [0, 5.65],
  ].map(([x, y]) => new THREE.Vector2(x, y)), 28);
  hullG.rotateX(Math.PI / 2);
  hullG.scale(1, 0.82, 1);
  const hull = new THREE.Mesh(hullG, hullM); body.add(hull);

  const canopy = new THREE.Mesh(new THREE.SphereGeometry(1, 24, 14), glassM);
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
    const g = new THREE.ExtrudeGeometry(sh, { depth: 0.2, bevelEnabled: true, bevelThickness: 0.06, bevelSize: 0.08, bevelSegments: 1 });
    g.rotateX(Math.PI / 2); g.translate(0, -0.05, 0);
    return g;
  };
  for (const s of [-1, 1]) {
    const w = new THREE.Mesh(wingShape(s), hullM); w.rotation.z = s * -0.06; body.add(w);
    const fin = new THREE.Mesh(new THREE.BoxGeometry(0.14, 1.5, 1.4), ironM);
    fin.position.set(s * 6.5, 0.55, -4.1); fin.rotation.x = -0.35; body.add(fin);
    const tipL = new THREE.Mesh(new THREE.SphereGeometry(0.16, 8, 6), new THREE.MeshBasicMaterial({ color: s > 0 ? new THREE.Color(6, 0.3, 0.2) : new THREE.Color(0.3, 6, 0.6) }));
    tipL.position.set(s * 6.6, 0.0, -4.0); body.add(tipL);
    const strip = new THREE.Mesh(new THREE.BoxGeometry(0.08, 0.08, 7.5), trimM);
    strip.position.set(s * 1.31 * 0.98, 0.05, -0.6); body.add(strip);
    const pod = new THREE.Mesh(new THREE.LatheGeometry([[0.5, 0], [0.72, 0.4], [0.68, 4.0], [0.35, 5.0], [0, 5.25]].map(([x, y]) => new THREE.Vector2(x, y)), 16), ironM);
    pod.geometry.rotateX(Math.PI / 2); pod.position.set(s * 2.5, -0.35, -5.8); body.add(pod);
    const nozzle = new THREE.Mesh(new THREE.TorusGeometry(0.52, 0.09, 8, 24), new THREE.MeshBasicMaterial({ color: new THREE.Color(0.8, 2.5, 3.0) }));
    nozzle.position.set(s * 2.5, -0.35, -5.78); body.add(nozzle);
  }
  const tail = new THREE.Shape(); tail.moveTo(0, 0); tail.lineTo(-3.4, 2.4); tail.lineTo(-4.4, 2.5); tail.lineTo(-3.8, 0); tail.closePath();
  const tailG = new THREE.ExtrudeGeometry(tail, { depth: 0.16, bevelEnabled: false });
  tailG.rotateY(-Math.PI / 2); tailG.translate(-0.08, 0.7, -1.2);
  body.add(new THREE.Mesh(tailG, hullM));
  // Courier cargo pods on the spine.
  for (let i = 0; i < 3; i++) {
    const c = new THREE.Mesh(new THREE.BoxGeometry(1.2, 0.55, 1.1), ironM);
    c.position.set(0, 1.05, -0.6 - i * 1.25); body.add(c);
  }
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
    root, cockpit: new THREE.Vector3(0, 0.95, 2.3), lengthM: 11.3,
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
