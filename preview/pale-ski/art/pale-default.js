// Art pack: "Pale dusk" (Claude's first pass).
//
// Everything the Pale looks like lives in this one file: colours, fog, sky, materials and
// every model. The mechanics (world.js, rider.js, saucer.js, game.js) never pick a colour.
// To try another look, copy this file to art/<your-pack>.js, change what you like, and open
// index.html?art=<your-pack>. See ART-DIRECTION.md.
//
// House rules for Elsewhere: psychedelic low-poly dark fantasy. Faceted, never cubes,
// voxels, blocky terrain or pixel textures.

import * as THREE from '../vendor/three.module.min.js';
import { GLTFLoader } from '../vendor/GLTFLoader.js';

export const name = 'Pale dusk';

export const palette = {
  fog: 0x9a93b8,          // the whiteout: lavender grey
  fogFlipped: 0xb79ac4,   // a warmer haze once the world has turned over
  fogDensity: 0.0105,     // higher = less visible; ~0.0105 hides things past ~180 m (Will: "super foggy")
  skyTop: 0x241a3a,
  skyHorizon: 0xa59cc4,
  skyBelow: 0x6c6290,
  aurora1: 0x5cf2c8,
  aurora2: 0xd45cff,
  sun: 0xffc7d8,
  hemiSky: 0xcfc6ff,
  hemiGround: 0x2a2148,
  snow: [0.88, 0.9, 0.97],
  snowShade: [0.62, 0.6, 0.82],
  rock: [0.2, 0.15, 0.27],
  rockLight: [0.36, 0.28, 0.42],
  deep: [0.05, 0.07, 0.22],
  ice: 0x8fe3ff,
  iceGlow: 0x3a7bff,
  iceDeep: 0x2b3d8f,
  robe: 0x2b1838,
  robeTrim: 0xe0b04a,
  hat: 0x3a1f4d,
  eyes: 0x9effe6,
  skis: 0xd8364f,
  board: 0x18c0a8,
  boardTop: 0x2a1236,
  saucerHull: 0x5b5f78,
  saucerDome: 0x9fffe8,
  saucerLights: [0xff5cc8, 0x5cf2ff, 0xfff05c],
  beam: 0xbfffee,
  monolith: 0xe8e0f4,
  turnLight: 0xfff3c8,
  stone: 0x4a4058,
  windows: 0xffb866,
  flag: [0xff4d8d, 0x4dd6ff, 0xffe14d, 0x9d5cff, 0x5cff9d],
  avalanche: 0xf4f2ff,
};

// ---- Lights, fog and sky -----------------------------------------------------

export function makeAtmosphere(scene) {
  scene.fog = new THREE.FogExp2(palette.fog, palette.fogDensity);
  const hemi = new THREE.HemisphereLight(palette.hemiSky, palette.hemiGround, 1.1);
  scene.add(hemi);
  const sun = new THREE.DirectionalLight(palette.sun, 1.7);
  sun.position.set(-0.5, 0.45, -0.75);
  scene.add(sun);
  scene.add(sun.target);

  // Sky dome: gradient + aurora ribbons, drawn behind everything and coloured into the fog.
  const skyMat = new THREE.ShaderMaterial({
    side: THREE.BackSide,
    depthWrite: false,
    fog: false,
    uniforms: {
      uTime: { value: 0 },
      uTop: { value: new THREE.Color(palette.skyTop) },
      uHor: { value: new THREE.Color(palette.skyHorizon) },
      uBelow: { value: new THREE.Color(palette.skyBelow) },
      uFog: { value: new THREE.Color(palette.fog) },
      uA1: { value: new THREE.Color(palette.aurora1) },
      uA2: { value: new THREE.Color(palette.aurora2) },
      uFlip: { value: 0 },
      uPulse: { value: 0 },
    },
    vertexShader: `varying vec3 vDir; void main(){ vDir = normalize(position); gl_Position = projectionMatrix * modelViewMatrix * vec4(position,1.0); gl_Position.z = gl_Position.w; }`,
    fragmentShader: `
      varying vec3 vDir; uniform float uTime, uFlip, uPulse; uniform vec3 uTop,uHor,uBelow,uFog,uA1,uA2;
      float hash(vec2 p){ return fract(sin(dot(p, vec2(41.3, 289.1))) * 43758.5); }
      void main(){
        vec3 d = normalize(vDir);
        float h = d.y;
        vec3 col = mix(uHor, uTop, smoothstep(0.02, 0.65, h));
        col = mix(col, uBelow, smoothstep(0.0, -0.4, h));
        // Aurora: two slow ribbons high in the sky.
        float a = atan(d.z, d.x);
        float band1 = sin(a * 3.0 + uTime * 0.07 + sin(a * 7.0 + uTime * 0.11) * 0.6);
        float band2 = sin(a * 2.0 - uTime * 0.05 + 1.7 + cos(a * 5.0 - uTime * 0.09) * 0.8);
        float hb = smoothstep(0.18, 0.42, h) * (1.0 - smoothstep(0.55, 0.85, h));
        float r1 = smoothstep(0.55, 1.0, band1) * hb;
        float r2 = smoothstep(0.65, 1.0, band2) * hb * 0.8;
        float curtain = 0.6 + 0.4 * sin(a * 60.0 + uTime * 0.6);
        col += (uA1 * r1 * curtain * 0.55 + uA2 * r2 * curtain * 0.5) * (1.0 + uPulse * 1.6);
        // Faint stars up top.
        vec2 g = floor(vec2(a * 180.0, h * 180.0));
        float s = step(0.997, hash(g)) * smoothstep(0.45, 0.9, h);
        col += vec3(s) * 0.7;
        // Fog swallows the horizon.
        // Will wants it "super foggy": the sky is mostly whiteout, with the aurora only just showing through.
        col = mix(uFog, col, 0.32 * smoothstep(0.15, 0.85, abs(h)));
        gl_FragColor = vec4(col, 1.0);
        #include <colorspace_fragment>
      }`,
  });
  const sky = new THREE.Mesh(new THREE.SphereGeometry(900, 32, 20), skyMat);
  sky.renderOrder = -10;
  sky.frustumCulled = false;
  scene.add(sky);

  const fogA = new THREE.Color(palette.fog), fogB = new THREE.Color(palette.fogFlipped);
  return {
    sun, hemi, sky,
    update(t, camPos, flip, pulse = 0) {
      sky.position.copy(camPos);
      skyMat.uniforms.uPulse.value = pulse;
      skyMat.uniforms.uTime.value = t;
      skyMat.uniforms.uFlip.value = flip;
      scene.fog.color.copy(fogA).lerp(fogB, flip);
      skyMat.uniforms.uFog.value.copy(scene.fog.color);
      sun.target.position.copy(camPos);
      sun.position.copy(camPos).add(new THREE.Vector3(-0.5, 0.45, -0.75).multiplyScalar(100));
    },
    setDensity(d) { scene.fog.density = d; },
  };
}

// ---- Terrain -----------------------------------------------------------------

export const terrainMaterial = new THREE.MeshLambertMaterial({ vertexColors: true, flatShading: true });

// Colour for one terrain face. ny = how flat it is (1 = flat), depth = metres below the snow
// line (crevasses), wx/wz = world position (for slow iridescent tints).
export function terrainColor(wx, wy, wz, ny, depth, out) {
  const p = palette;
  const steep = 1 - smoothstep01(0.62, 0.8, ny);
  // Slow psychedelic shimmer across the snow: cyan, magenta and gold, very faint.
  const s1 = Math.sin(wx * 0.013 + wz * 0.007), s2 = Math.sin(wz * 0.011 - wx * 0.005 + 2.0);
  const shade = 0.5 + 0.5 * ny;
  let r = p.snow[0] * shade + p.snowShade[0] * (1 - shade);
  let g = p.snow[1] * shade + p.snowShade[1] * (1 - shade);
  let b = p.snow[2] * shade + p.snowShade[2] * (1 - shade);
  r += 0.05 * s1 + 0.03 * s2; g += 0.035 * s2 - 0.02 * s1; b += 0.03 * s1;
  // Rock on the steeps, a little lighter on high crests.
  const hi = smoothstep01(40, 200, wy - (-0.3 * wz)) ;
  const rr = p.rock[0] + (p.rockLight[0] - p.rock[0]) * hi;
  const rg = p.rock[1] + (p.rockLight[1] - p.rock[1]) * hi;
  const rb = p.rock[2] + (p.rockLight[2] - p.rock[2]) * hi;
  r = r * (1 - steep) + rr * steep; g = g * (1 - steep) + rg * steep; b = b * (1 - steep) + rb * steep;
  // Crevasses fall into a deep blue glow.
  if (depth > 0.5) {
    const d = Math.min(1, depth / 14);
    r = r * (1 - d) + p.deep[0] * d; g = g * (1 - d) + p.deep[1] * d; b = b * (1 - d) + (p.deep[2] + 0.15 * (1 - d)) * d;
  }
  out[0] = r; out[1] = g; out[2] = b;
  return out;
}

function smoothstep01(a, b, x) { const t = Math.min(1, Math.max(0, (x - a) / (b - a))); return t * t * (3 - 2 * t); }

// ---- Shared materials -------------------------------------------------------

const iceMat = new THREE.MeshStandardMaterial({
  color: palette.ice, emissive: palette.iceGlow, emissiveIntensity: 0.35, roughness: 0.18, metalness: 0.05,
  flatShading: true, transparent: true, opacity: 0.72, side: THREE.DoubleSide,
});
const iceSolid = new THREE.MeshStandardMaterial({ color: palette.ice, emissive: palette.iceGlow, emissiveIntensity: 0.4, roughness: 0.25, flatShading: true });
const darkMat = new THREE.MeshLambertMaterial({ color: palette.iceDeep, flatShading: true });
const stoneMat = new THREE.MeshLambertMaterial({ color: palette.stone, flatShading: true });
const glowMat = (c) => new THREE.MeshBasicMaterial({ color: c, fog: true });

let shimmerT = 0;
export function update(t) {
  shimmerT = t;
  // Psychedelic breathing in the ice: the glow drifts through blue, violet and teal.
  const hue = 0.6 + 0.08 * Math.sin(t * 0.21);
  iceMat.emissive.setHSL(hue, 0.85, 0.32 + 0.06 * Math.sin(t * 0.9));
  iceSolid.emissive.setHSL(hue + 0.03, 0.8, 0.3);
}

// A faceted "jagged prism" (never a box): n sides, tapered, with a crooked tip.
function shardGeometry(radius, height, seed, sides = 6) {
  const rnd = mulberry(seed);
  const pts = [];
  const top = new THREE.Vector3((rnd() - 0.5) * radius * 0.8, height, (rnd() - 0.5) * radius * 0.8);
  const ring0 = [], ring1 = [];
  for (let i = 0; i < sides; i++) {
    const a = (i / sides) * Math.PI * 2 + rnd() * 0.4;
    const r0 = radius * (0.75 + rnd() * 0.45), r1 = r0 * (0.35 + rnd() * 0.3);
    ring0.push(new THREE.Vector3(Math.cos(a) * r0, 0, Math.sin(a) * r0));
    ring1.push(new THREE.Vector3(Math.cos(a) * r1 + top.x * 0.4, height * (0.55 + rnd() * 0.2), Math.sin(a) * r1 + top.z * 0.4));
  }
  const tri = (a, b, c) => pts.push(a.x, a.y, a.z, b.x, b.y, b.z, c.x, c.y, c.z);
  for (let i = 0; i < sides; i++) {
    const j = (i + 1) % sides;
    tri(ring0[i], ring1[i], ring0[j]);
    tri(ring0[j], ring1[i], ring1[j]);
    tri(ring1[i], top, ring1[j]);
  }
  const g = new THREE.BufferGeometry();
  g.setAttribute('position', new THREE.Float32BufferAttribute(pts, 3));
  g.computeVertexNormals();
  return g;
}

function mulberry(seed) {
  let a = seed >>> 0 || 1;
  return () => { a = (a + 0x6D2B79F5) >>> 0; let t = a; t = Math.imul(t ^ (t >>> 15), t | 1); t ^= t + Math.imul(t ^ (t >>> 7), t | 61); return ((t ^ (t >>> 14)) >>> 0) / 4294967296; };
}

// ---- The saucer --------------------------------------------------------------

export function makeSaucer() {
  // Small, one-person, conventional flying saucer (Will: "only really fit one person, so quite small").
  const g = new THREE.Group();
  const outer = new THREE.Group();
  outer.add(g);
  g.scale.setScalar(0.5);
  const hull = new THREE.MeshStandardMaterial({ color: palette.saucerHull, roughness: 0.35, metalness: 0.7, flatShading: true });
  // Lathe profile: a classic flying disc with a lip and an underside bowl.
  const prof = [
    [0, -1.6], [2.2, -1.5], [4.2, -0.9], [6.2, -0.25], [7.0, 0], [6.4, 0.35], [4.6, 0.8], [2.6, 1.05], [0, 1.1],
  ].map(([x, y]) => new THREE.Vector2(x, y));
  const body = new THREE.Mesh(new THREE.LatheGeometry(prof, 18), hull);
  g.add(body);
  const dome = new THREE.Mesh(new THREE.SphereGeometry(2.4, 12, 6, 0, Math.PI * 2, 0, Math.PI / 2),
    new THREE.MeshStandardMaterial({ color: palette.saucerDome, emissive: palette.saucerDome, emissiveIntensity: 0.45, transparent: true, opacity: 0.6, roughness: 0.1, flatShading: true }));
  dome.position.y = 1.0;
  g.add(dome);
  // A tiny warlock silhouette in the dome (hidden when the rider is out).
  const pilot = new THREE.Mesh(new THREE.ConeGeometry(0.55, 2.0, 6), new THREE.MeshLambertMaterial({ color: palette.hat, flatShading: true }));
  pilot.position.y = 1.9;
  g.add(pilot);
  // Rim lights that chase round.
  const lights = [];
  for (let i = 0; i < 16; i++) {
    const a = (i / 16) * Math.PI * 2;
    const m = new THREE.Mesh(new THREE.OctahedronGeometry(0.28), glowMat(palette.saucerLights[i % 3]));
    m.position.set(Math.cos(a) * 6.6, 0.05, Math.sin(a) * 6.6);
    g.add(m);
    lights.push(m);
  }
  // Underside glow ring.
  const ring = new THREE.Mesh(new THREE.TorusGeometry(2.4, 0.25, 6, 18), glowMat(palette.beam));
  ring.rotation.x = Math.PI / 2;
  ring.position.y = -1.45;
  g.add(ring);
  // Tractor beam: an open cone, additive.
  const beamMat = new THREE.MeshBasicMaterial({ color: palette.beam, transparent: true, opacity: 0.0, blending: THREE.AdditiveBlending, depthWrite: false, side: THREE.DoubleSide, fog: false });
  const beam = new THREE.Mesh(new THREE.CylinderGeometry(1.1, 3.2, 1, 18, 1, true), beamMat);
  beam.position.y = -1.5;
  outer.add(beam);
  const light = new THREE.PointLight(palette.beam, 0, 60, 1.6);
  light.position.y = -2;
  outer.add(light);

  outer.userData = {
    pilot,
    update(t, beamOn, beamLength) {
      for (let i = 0; i < lights.length; i++) {
        const on = (Math.floor(t * 12) + i) % 4 === 0;
        lights[i].scale.setScalar(on ? 1.5 : 0.8);
      }
      body.rotation.y = t * 0.6;
      beamMat.opacity += ((beamOn ? 0.28 : 0) - beamMat.opacity) * 0.1;
      beam.visible = beamMat.opacity > 0.01;
      const L = Math.max(1, beamLength);
      beam.scale.set(1, L, 1);
      beam.position.y = -0.75 - L / 2;
      light.intensity = beamOn ? 40 : 6;
    },
  };
  return outer;
}

// ---- The warlock rider ---------------------------------------------------------
// Faces +z. Feet at y = 0. Gear is swapped with setGear('ski' | 'board').

export function makeRider(renderer) {
  const g = new THREE.Group();
  const robe = new THREE.MeshLambertMaterial({ color: palette.robe, flatShading: true });
  const trim = new THREE.MeshLambertMaterial({ color: palette.robeTrim, flatShading: true });
  const hatM = new THREE.MeshLambertMaterial({ color: palette.hat, flatShading: true });
  const body = new THREE.Group();
  g.add(body);
  // Robe: a lathe bell, slightly open at the hem.
  const robeProf = [[0.0, 0.25], [0.55, 0.3], [0.48, 0.7], [0.36, 1.15], [0.3, 1.45], [0.0, 1.5]].map(([x, y]) => new THREE.Vector2(x, y));
  const robeMesh = new THREE.Mesh(new THREE.LatheGeometry(robeProf, 7), robe);
  body.add(robeMesh);
  const hem = new THREE.Mesh(new THREE.TorusGeometry(0.53, 0.05, 4, 7), trim);
  hem.rotation.x = Math.PI / 2; hem.position.y = 0.33;
  body.add(hem);
  // Head in a deep hood (face never visible, just two eyes).
  const hood = new THREE.Mesh(new THREE.SphereGeometry(0.3, 7, 5), hatM);
  hood.position.y = 1.68;
  body.add(hood);
  const eyeM = glowMat(palette.eyes);
  for (const s of [-1, 1]) {
    const e = new THREE.Mesh(new THREE.OctahedronGeometry(0.045), eyeM);
    e.position.set(s * 0.1, 1.7, 0.26);
    body.add(e);
  }
  // A tall crooked hat.
  const hat = new THREE.Group();
  const brim = new THREE.Mesh(new THREE.CylinderGeometry(0.55, 0.6, 0.05, 9), hatM);
  hat.add(brim);
  const c1 = new THREE.Mesh(new THREE.CylinderGeometry(0.2, 0.3, 0.5, 7), hatM); c1.position.y = 0.27; hat.add(c1);
  const c2 = new THREE.Mesh(new THREE.ConeGeometry(0.2, 0.7, 7), hatM); c2.position.set(0.06, 0.82, -0.04); c2.rotation.z = -0.35; hat.add(c2);
  const band = new THREE.Mesh(new THREE.TorusGeometry(0.29, 0.035, 4, 9), trim); band.rotation.x = Math.PI / 2; band.position.y = 0.08; hat.add(band);
  hat.position.y = 1.86;
  body.add(hat);
  // Arms with poles (skis only).
  const arms = [];
  const poleM = new THREE.MeshLambertMaterial({ color: palette.robeTrim, flatShading: true });
  for (const s of [-1, 1]) {
    const arm = new THREE.Group();
    const sleeve = new THREE.Mesh(new THREE.ConeGeometry(0.13, 0.65, 5), robe);
    sleeve.rotation.x = Math.PI; sleeve.position.y = -0.3;
    arm.add(sleeve);
    const pole = new THREE.Mesh(new THREE.CylinderGeometry(0.02, 0.02, 1.3, 4), poleM);
    pole.position.set(0, -0.75, 0.15); pole.rotation.x = 0.25;
    arm.add(pole);
    arm.userData.pole = pole;
    arm.position.set(s * 0.42, 1.35, 0.05);
    arm.rotation.z = s * 0.35;
    body.add(arm);
    arms.push(arm);
  }
  // Skis: two long, thin, pointed slats with upturned tips.
  const skis = new THREE.Group();
  const skiM = new THREE.MeshLambertMaterial({ color: palette.skis, flatShading: true });
  for (const s of [-1, 1]) {
    const shape = new THREE.Shape();
    shape.moveTo(-0.055, -0.85); shape.lineTo(0.055, -0.85); shape.lineTo(0.06, 0.8); shape.lineTo(0, 0.98); shape.lineTo(-0.06, 0.8); shape.closePath();
    const geo = new THREE.ExtrudeGeometry(shape, { depth: 0.035, bevelEnabled: false });
    geo.rotateX(Math.PI / 2);
    const ski = new THREE.Mesh(geo, skiM);
    ski.position.set(s * 0.17, 0.04, 0);
    // Rotate shape so its long axis is z.
    ski.rotation.y = 0;
    skis.add(ski);
  }
  skis.rotation.y = Math.PI; // shape's +y became -z after rotateX; flip so the tip points +z
  g.add(skis);
  // Board: a rounded deck with a bright base.
  const board = new THREE.Group();
  const bs = new THREE.Shape();
  bs.absellipse(0, 0, 0.17, 0.78, 0, Math.PI * 2, false, 0);
  const bgeo = new THREE.ExtrudeGeometry(bs, { depth: 0.04, bevelEnabled: false, curveSegments: 10 });
  bgeo.rotateX(Math.PI / 2);
  const deck = new THREE.Mesh(bgeo, [new THREE.MeshLambertMaterial({ color: palette.boardTop, flatShading: true }), new THREE.MeshLambertMaterial({ color: palette.board, flatShading: true })]);
  deck.position.y = 0.05;
  board.add(deck);
  g.add(board);
  // Blob shadow.
  const shadow = new THREE.Mesh(new THREE.CircleGeometry(0.75, 10), new THREE.MeshBasicMaterial({ color: 0x1a1030, transparent: true, opacity: 0.35, depthWrite: false }));
  shadow.rotation.x = -Math.PI / 2;
  shadow.renderOrder = 2;

  let gear = 'ski';
  function setGear(k) {
    gear = k;
    skis.visible = k === 'ski';
    board.visible = k === 'board';
    for (const a of arms) a.userData.pole.visible = k === 'ski';
    // Board riders stand sideways on the deck.
    body.rotation.y = k === 'board' ? Math.PI / 2 * 0.85 : 0;
  }
  setGear('ski');

  // The Commuter (Elsewhere's warlock, the same model as the Unity game) takes the place of the
  // hooded stand-in above as soon as his model loads; the stand-in stays if it can't.
  const commuter = window.ElsewhereCommuter
    ? window.ElsewhereCommuter.create(THREE, GLTFLoader, { height: 1.85, renderer, onReady: () => {
      for (const o of [robeMesh, hem, hood, hat]) o.visible = false;
      for (const e of body.children) if (e.geometry && e.geometry.type === 'OctahedronGeometry') e.visible = false;
      for (const a of arms) a.children[0].visible = false;   // sleeves; the poles stay in his hands
    } })
    : null;
  if (commuter) { commuter.root.visible = false; commuter.whenReady.then((c) => { c.root.visible = c.ready; }); body.add(commuter.root); }
  let lastT = null;

  g.userData = {
    shadow,
    setGear,
    commuter,
    // crouch 0..1, grab 0..1, t = seconds; walking = on foot (speed in m/s), else on the gear
    animate(t, crouch, grab, speed, walking) {
      const c = Math.max(crouch, grab);
      const dt = lastT === null ? 0 : Math.min(0.1, Math.max(0, t - lastT)); lastT = t;
      if (commuter && commuter.ready) {
        commuter.root.scale.set(1, 1 - c * 0.28, 1);
        commuter.root.rotation.x = gear === 'ski' && !walking ? Math.min(0.35, speed / 90) : 0;  // tuck into speed
        commuter.update(dt, walking ? { speed } : { pose: 'ride' });
        arms.forEach((a, i) => {
          const s = i ? 1 : -1;
          a.position.set(s * 0.3, 1.0 - c * 0.3, 0.12);
          a.rotation.x = gear === 'ski' ? -0.25 + Math.sin(t * 3 + i) * 0.05 : 0;
          a.rotation.z = s * 0.15;
        });
        return;
      }
      robeMesh.scale.y = 1 - c * 0.22;
      robeMesh.position.y = -c * 0.05;
      hood.position.y = 1.68 - c * 0.36;
      hat.position.y = 1.86 - c * 0.36;
      for (const e of body.children) if (e.geometry && e.geometry.type === 'OctahedronGeometry') e.position.y = 1.7 - c * 0.36;
      hat.rotation.z = Math.sin(t * 9) * 0.04 * Math.min(1, speed / 20) - 0.1;
      hat.rotation.x = -Math.min(0.5, speed / 70);
      arms.forEach((a, i) => {
        const s = i ? 1 : -1;
        a.position.y = 1.35 - c * 0.36;
        a.rotation.x = gear === 'ski' ? -0.4 + Math.sin(t * 3 + i) * 0.05 : (grab > 0.5 ? 1.1 : 0.2);
        a.rotation.z = s * (gear === 'board' ? 0.9 : 0.35);
      });
    },
  };
  return g;
}

// ---- Ice and the things in it ------------------------------------------------

export function makeTunnel(f) {
  // An open faceted ice tube from a to b, with a ragged mouth and a glow inside.
  const g = new THREE.Group();
  const geo = new THREE.CylinderGeometry(f.R + f.shell * 0.5, f.R + f.shell * 0.5, f.len, 12, Math.max(4, Math.round(f.len / 6)), true);
  // Jitter the facets so it reads as ice, not a pipe.
  const pos = geo.attributes.position;
  const rnd = mulberry((f.k * 7919 + f.j) | 0);
  for (let i = 0; i < pos.count; i++) {
    const x = pos.getX(i), y = pos.getY(i), z = pos.getZ(i);
    const k = 1 + (rnd() - 0.5) * 0.07;
    pos.setXYZ(i, x * k, y + (Math.abs(y) < f.len / 2 - 0.1 ? (rnd() - 0.5) * 0.8 : 0), z * k);
  }
  geo.computeVertexNormals();
  const tube = new THREE.Mesh(geo, iceMat);
  g.add(tube);
  // Ribs of darker ice every few metres.
  const ribs = Math.floor(f.len / 9);
  for (let i = 1; i < ribs; i++) {
    const rib = new THREE.Mesh(new THREE.TorusGeometry(f.R + f.shell * 0.6, 0.35, 4, 12), darkMat);
    rib.rotation.x = Math.PI / 2;
    rib.position.y = -f.len / 2 + (i / ribs) * f.len;
    g.add(rib);
  }
  // Icicle fringe round each mouth.
  for (const end of [-1, 1]) {
    for (let i = 0; i < 10; i++) {
      const a = (i / 10) * Math.PI + Math.PI * 0.5 + (rnd() - 0.5) * 0.2;
      const ic = new THREE.Mesh(new THREE.ConeGeometry(0.25, 1.4 + rnd() * 1.8, 4), iceSolid);
      ic.position.set(Math.cos(a) * f.R * 0.98, end * (f.len / 2), Math.sin(a) * f.R * 0.98);
      ic.lookAt(0, end * (f.len / 2), 0);
      ic.rotateX(Math.PI / 2);
      g.add(ic);
    }
  }
  const l = new THREE.PointLight(palette.iceGlow, 30, f.R * 6, 1.5);
  g.add(l);
  // Orient: cylinder axis is +y; turn it to dir and sit it at the midpoint.
  g.quaternion.setFromUnitVectors(new THREE.Vector3(0, 1, 0), new THREE.Vector3(...f.dir));
  g.position.set((f.a[0] + f.b[0]) / 2, (f.a[1] + f.b[1]) / 2, (f.a[2] + f.b[2]) / 2);
  return g;
}

export function makeSerac(s) {
  const m = new THREE.Mesh(shardGeometry(s.r, s.h + 1.2, s.seed + 11, 6), (s.seed & 3) ? iceSolid : iceMat);
  m.position.set(s.x, s.y, s.z);
  m.rotation.y = (s.seed % 17) * 0.37;
  return m;
}

// Frozen waterfall with a grindable lip: the lip is a thin ice rail; under it hangs a curtain.
export function makeFalls(rail, heightAt) {
  const g = new THREE.Group();
  const a = new THREE.Vector3(...rail.a), b = new THREE.Vector3(...rail.b);
  const len = a.distanceTo(b);
  const lip = new THREE.Mesh(new THREE.CylinderGeometry(0.16, 0.16, len, 6), new THREE.MeshStandardMaterial({ color: 0xe9fbff, emissive: 0x7fdcff, emissiveIntensity: 0.6, roughness: 0.1, flatShading: true }));
  lip.quaternion.setFromUnitVectors(new THREE.Vector3(0, 1, 0), b.clone().sub(a).normalize());
  lip.position.copy(a).add(b).multiplyScalar(0.5);
  g.add(lip);
  // Curtain of frozen water: columns of icicles from the lip down to the snow, on the far side.
  const n = Math.floor(len / 0.9);
  const side = new THREE.Vector3().subVectors(b, a).cross(new THREE.Vector3(0, 1, 0)).normalize();
  const rnd = mulberry(Math.floor(a.x * 13 + a.z * 7));
  for (let i = 0; i <= n; i++) {
    const p = a.clone().lerp(b, i / n).addScaledVector(side, 0.35);
    const ground = heightAt(p.x, p.z);
    const hgt = Math.max(0.4, p.y - ground + 0.5);
    const ic = new THREE.Mesh(new THREE.ConeGeometry(0.28 + rnd() * 0.25, hgt, 4), i % 3 ? iceSolid : iceMat);
    ic.rotation.x = Math.PI;
    ic.position.set(p.x, p.y - hgt / 2 + 0.05, p.z);
    g.add(ic);
  }
  // A frozen spill fanning out behind, so it reads as a waterfall.
  for (let i = 0; i < n; i += 3) {
    const p = a.clone().lerp(b, i / n).addScaledVector(side, 2.2);
    const sh = new THREE.Mesh(shardGeometry(1.1, 0.9 + rnd() * 1.4, i + 3, 5), iceMat);
    sh.position.set(p.x, heightAt(p.x, p.z) - 0.4, p.z);
    g.add(sh);
  }
  return g;
}

// Ice boulder with something frozen inside it. kind: mammoth, longship, hand, eye, serpent, bell.
export function makeFrozen(block) {
  const g = new THREE.Group();
  const geo = new THREE.IcosahedronGeometry(1, 1);
  const pos = geo.attributes.position;
  const rnd = mulberry(block.seed * 97 + 5);
  for (let i = 0; i < pos.count; i++) {
    const k = 0.85 + rnd() * 0.3;
    pos.setXYZ(i, pos.getX(i) * k, pos.getY(i) * k, pos.getZ(i) * k);
  }
  geo.computeVertexNormals();
  const shell = new THREE.Mesh(geo, new THREE.MeshStandardMaterial({ color: 0xbff0ff, emissive: 0x3060ff, emissiveIntensity: 0.25, transparent: true, opacity: 0.45, roughness: 0.05, flatShading: true, depthWrite: false }));
  shell.scale.set(block.r, block.h / 2, block.r);
  shell.position.y = block.h / 2;
  shell.renderOrder = 3;
  g.add(shell);
  const inner = new THREE.MeshLambertMaterial({ color: 0x1b1430, flatShading: true });
  const glowEye = glowMat(0xff6a3d);
  const thing = new THREE.Group();
  const S = block.r * 0.55;
  const add = (geom, x, y, z, rx = 0, ry = 0, rz = 0, mat = inner) => { const m = new THREE.Mesh(geom, mat); m.position.set(x, y, z); m.rotation.set(rx, ry, rz); thing.add(m); return m; };
  switch (block.kind) {
    case 'mammoth':
      add(new THREE.SphereGeometry(1, 7, 5), 0, 0.1, 0).scale.set(1.2, 0.85, 0.8);
      add(new THREE.SphereGeometry(0.5, 6, 4), 1.2, 0.3, 0);
      add(new THREE.TorusGeometry(0.6, 0.06, 4, 8, Math.PI), 1.55, -0.1, 0.25, 0, 0, -1.2, glowMat(0xf6eedc));
      add(new THREE.TorusGeometry(0.6, 0.06, 4, 8, Math.PI), 1.55, -0.1, -0.25, 0, 0, -1.2, glowMat(0xf6eedc));
      for (const [x, z] of [[-0.6, 0.4], [-0.6, -0.4], [0.6, 0.4], [0.6, -0.4]]) add(new THREE.CylinderGeometry(0.18, 0.2, 0.9, 5), x, -0.7, z);
      break;
    case 'longship':
      add(new THREE.CylinderGeometry(0.5, 0.2, 3.2, 6, 1, false, 0, Math.PI), 0, 0, 0, 0, 0, Math.PI / 2);
      add(new THREE.ConeGeometry(0.12, 1.2, 4), 1.7, 0.6, 0, 0, 0, -0.5);
      add(new THREE.CylinderGeometry(0.05, 0.05, 2.2, 4), 0, 1.1, 0);
      add(new THREE.PlaneGeometry(1.4, 1.1), 0, 1.3, 0.05, 0, 0, 0, new THREE.MeshLambertMaterial({ color: 0x6b1f2e, side: THREE.DoubleSide }));
      break;
    case 'hand':
      add(new THREE.CylinderGeometry(0.45, 0.55, 1.0, 6), 0, -0.4, 0);
      for (let i = 0; i < 4; i++) add(new THREE.CylinderGeometry(0.1, 0.12, 1.0, 5), -0.33 + i * 0.22, 0.45, 0, 0, 0, (i - 1.5) * 0.08);
      add(new THREE.CylinderGeometry(0.11, 0.13, 0.7, 5), 0.5, 0.0, 0, 0, 0, -0.9);
      break;
    case 'eye':
      add(new THREE.SphereGeometry(0.9, 8, 6), 0, 0, 0, 0, 0, 0, glowMat(0xf2e9ff));
      add(new THREE.SphereGeometry(0.42, 8, 6), 0, 0, 0.62, 0, 0, 0, glowEye);
      add(new THREE.SphereGeometry(0.2, 6, 4), 0, 0, 0.92, 0, 0, 0, inner);
      break;
    case 'serpent':
      for (let i = 0; i < 9; i++) add(new THREE.SphereGeometry(0.32 - i * 0.015, 6, 4), Math.cos(i * 0.8) * 0.9, -0.6 + i * 0.16, Math.sin(i * 0.8) * 0.9);
      add(new THREE.ConeGeometry(0.28, 0.6, 5), Math.cos(9 * 0.8) * 0.9, 0.9, Math.sin(9 * 0.8) * 0.9, 0.8, 0, 0);
      break;
    case 'bell':
      add(new THREE.LatheGeometry([[0, 0.9], [0.3, 0.85], [0.45, 0.4], [0.6, -0.2], [0.85, -0.6], [0.0, -0.6]].map(([x, y]) => new THREE.Vector2(x, y)), 8), 0, 0, 0, 0.3, 0, 0.2, new THREE.MeshLambertMaterial({ color: 0x8a6a2a, flatShading: true }));
      break;
  }
  thing.scale.setScalar(S);
  thing.position.y = block.h / 2;
  thing.rotation.y = rnd() * Math.PI * 2;
  g.add(thing);
  const glow = new THREE.PointLight(0x6fa8ff, 12, block.r * 4, 1.5);
  glow.position.set(0, block.h / 2, 0);
  g.add(glow);
  g.position.set(block.x, block.y, block.z);
  return g;
}

// Thin ice bridge over a crevasse: an arched faceted slab.
export function makeBridge(x, y, z, half, spanDir, width) {
  const len = width + 2.2;
  const geo = new THREE.CylinderGeometry(half, half * 1.1, len, 5, 4, false);
  const pos = geo.attributes.position;
  for (let i = 0; i < pos.count; i++) {
    const yy = pos.getY(i);
    const t = yy / len;
    pos.setX(i, pos.getX(i));
    pos.setZ(i, pos.getZ(i) * 0.18 - (1 - 4 * t * t) * 0.35);
  }
  geo.computeVertexNormals();
  const m = new THREE.Mesh(geo, iceMat);
  m.rotation.x = Math.PI / 2;
  const g = new THREE.Group();
  g.add(m);
  g.position.set(x, y - 0.12, z);
  g.rotation.y = Math.atan2(spanDir[0], spanDir[1]);
  return g;
}

// Prayer-flag pennants by a kicker so you can read it in the fog.
export function makeKickerFlags(lipL, lipR) {
  const g = new THREE.Group();
  const a = new THREE.Vector3(...lipL), b = new THREE.Vector3(...lipR);
  for (const p of [a, b]) {
    const pole = new THREE.Mesh(new THREE.CylinderGeometry(0.05, 0.05, 3.2, 4), stoneMat);
    pole.position.copy(p).add(new THREE.Vector3(0, 1.6, 0));
    g.add(pole);
  }
  const n = 9;
  for (let i = 1; i < n; i++) {
    const t = i / n;
    const p = a.clone().lerp(b, t);
    p.y += 3.1 - Math.sin(t * Math.PI) * 0.7;
    const f = new THREE.Mesh(new THREE.ConeGeometry(0.2, 0.55, 3), glowMat(palette.flag[i % palette.flag.length]));
    f.position.copy(p);
    f.rotation.x = Math.PI;
    g.add(f);
  }
  return g;
}

// Scenery shards up the valley walls (no collision): bigger and paler.
export function makeWallShard(x, y, z, r, h, seed) {
  const m = new THREE.Mesh(shardGeometry(r, h, seed, 5), seed % 3 ? stoneMat : iceSolid);
  m.position.set(x, y, z);
  m.rotation.y = seed * 0.71;
  return m;
}

// ---- Places -----------------------------------------------------------------

// The warlock's quarters: a slim gothic tower on a rock spire, with a landing ledge.
export function makeQuarters(q, groundAt) {
  const g = new THREE.Group();
  const ground = groundAt(q.x, q.z) - 6;
  const spireH = q.y - ground;
  const spire = new THREE.Mesh(shardGeometry(9, spireH + 2, 4242, 7), stoneMat);
  spire.position.set(0, ground - q.y, 0);
  g.add(spire);
  const ledge = new THREE.Mesh(new THREE.CylinderGeometry(9, 7.5, 1.2, 9), stoneMat);
  ledge.position.y = 0.4;
  g.add(ledge);
  const tower = new THREE.Mesh(new THREE.CylinderGeometry(2.6, 3.0, 11, 8), stoneMat);
  tower.position.set(-4, 6.4, 0);
  g.add(tower);
  const roof = new THREE.Mesh(new THREE.ConeGeometry(3.4, 7, 8), new THREE.MeshLambertMaterial({ color: palette.hat, flatShading: true }));
  roof.position.set(-4, 15.4, 0);
  g.add(roof);
  const win = glowMat(palette.windows);
  for (let i = 0; i < 4; i++) {
    const w = new THREE.Mesh(new THREE.ConeGeometry(0.4, 1.4, 3), win);
    const a = i * Math.PI / 2;
    w.position.set(-4 + Math.cos(a) * 2.75, 5 + (i % 2) * 3.5, Math.sin(a) * 2.75);
    g.add(w);
  }
  // The door the warlock steps out of.
  const door = new THREE.Mesh(new THREE.ConeGeometry(0.9, 3.2, 4, 1, true), win);
  door.position.set(-1.4, 2.4, 0);
  door.rotation.z = Math.PI / 2 * 0;
  g.add(door);
  const lamp = new THREE.PointLight(palette.windows, 30, 30, 1.5);
  lamp.position.set(-1, 4, 0);
  g.add(lamp);
  g.position.set(q.x, q.y, q.z);
  return g;
}

// The Turn: a ring of pale monoliths in the hollow and a column of light.
export function makeTurnMarker(x, y, z) {
  const g = new THREE.Group();
  const mono = new THREE.MeshLambertMaterial({ color: palette.monolith, emissive: 0x3a2a5a, flatShading: true });
  for (let i = 0; i < 9; i++) {
    const a = (i / 9) * Math.PI * 2;
    const m = new THREE.Mesh(shardGeometry(1.4, 9 + (i % 3) * 3, 900 + i, 4), mono);
    m.position.set(Math.cos(a) * 34, -1, Math.sin(a) * 34);
    g.add(m);
  }
  const col = new THREE.Mesh(new THREE.CylinderGeometry(5, 5, 600, 12, 1, true), new THREE.MeshBasicMaterial({ color: palette.turnLight, transparent: true, opacity: 0.12, blending: THREE.AdditiveBlending, depthWrite: false, side: THREE.DoubleSide, fog: false }));
  col.position.y = 300;
  g.add(col);
  g.position.set(x, y, z);
  return g;
}

// ---- Creative extras -----------------------------------------------------------

// Rime wisps: little frost spirits strung along good lines. Collect them.
const wispMat = new THREE.MeshBasicMaterial({ color: 0xbfffee, fog: true });
const wispHalo = new THREE.MeshBasicMaterial({ color: 0x9effe6, transparent: true, opacity: 0.25, blending: THREE.AdditiveBlending, depthWrite: false });
const wispGeo = new THREE.OctahedronGeometry(0.32);
const haloGeo = new THREE.IcosahedronGeometry(0.75, 0);
export function makeWisp() {
  const g = new THREE.Group();
  g.add(new THREE.Mesh(wispGeo, wispMat));
  g.add(new THREE.Mesh(haloGeo, wispHalo));
  g.userData.spin = Math.random() * 6;
  return g;
}
export function animateWisp(w, t) {
  w.rotation.y = t * 2 + w.userData.spin;
  w.children[1].scale.setScalar(1 + 0.25 * Math.sin(t * 5 + w.userData.spin));
}

// The Hoarwalker: a colossal horned figure that sometimes walks the ridges, only ever seen
// as a shape in the fog. Harmless. Probably.
export function makeColossus() {
  const g = new THREE.Group();
  const m = new THREE.MeshLambertMaterial({ color: 0x5a5274, flatShading: true });
  const eyes = new THREE.MeshBasicMaterial({ color: 0x9effe6, fog: true });
  const body = new THREE.Mesh(shardGeometry(9, 34, 77, 7), m); body.position.y = 18; g.add(body);
  const head = new THREE.Mesh(new THREE.IcosahedronGeometry(6, 0), m); head.position.y = 55; g.add(head);
  for (const s of [-1, 1]) {
    const horn = new THREE.Mesh(new THREE.ConeGeometry(1.6, 16, 5), m);
    horn.position.set(s * 6, 63, 0); horn.rotation.z = -s * 0.6; g.add(horn);
    const eye = new THREE.Mesh(new THREE.OctahedronGeometry(1.1), eyes); eye.position.set(s * 2.4, 56, 5.2); g.add(eye);
    const leg = new THREE.Mesh(new THREE.CylinderGeometry(2.2, 3.2, 22, 6), m); leg.position.set(s * 4.5, 8, 0); leg.name = 'leg' + s; g.add(leg);
    const arm = new THREE.Mesh(new THREE.CylinderGeometry(1.4, 2.0, 30, 6), m); arm.position.set(s * 11, 34, 0); arm.rotation.z = s * 0.15; arm.name = 'arm' + s; g.add(arm);
  }
  g.userData.walk = (t) => {
    for (const s of [-1, 1]) {
      g.getObjectByName('leg' + s).rotation.x = Math.sin(t * 0.8 + (s > 0 ? Math.PI : 0)) * 0.35;
      g.getObjectByName('arm' + s).rotation.x = Math.sin(t * 0.8 + (s > 0 ? 0 : Math.PI)) * 0.25;
    }
  };
  return g;
}

// ---- Particles ---------------------------------------------------------------

function dotTexture() {
  const c = document.createElement('canvas');
  c.width = c.height = 32;
  const x = c.getContext('2d');
  const gr = x.createRadialGradient(16, 16, 0, 16, 16, 16);
  gr.addColorStop(0, 'rgba(255,255,255,1)');
  gr.addColorStop(1, 'rgba(255,255,255,0)');
  x.fillStyle = gr;
  x.fillRect(0, 0, 32, 32);
  return new THREE.CanvasTexture(c);
}
const DOT = typeof document !== 'undefined' ? dotTexture() : null;

// One billowing puff of the avalanche's powder cloud (a soft sprite).
const puffMat = typeof document !== 'undefined' ? new THREE.SpriteMaterial({ map: DOT, color: palette.avalanche, transparent: true, opacity: 0.8, depthWrite: false, fog: true }) : null;
export function makeAvalanchePuff() {
  return new THREE.Sprite(puffMat);
}

export function particleMaterial(kind) {
  const color = { snow: 0xffffff, spray: 0xe8eeff, avalanche: palette.avalanche, pixie: 0x9effe6 }[kind] || 0xffffff;
  const size = { snow: 0.35, spray: 0.6, avalanche: 7, pixie: 0.4 }[kind] || 0.4;
  return new THREE.PointsMaterial({ color, size, map: DOT, transparent: true, depthWrite: false, opacity: kind === 'avalanche' ? 0.85 : 0.9, sizeAttenuation: true });
}
