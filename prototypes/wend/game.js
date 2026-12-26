// ============================================================================
//  ELSEWHERE — A ROVE ON THE WEND (web prototype)
//  The rules: sailing, surfing, tricks, the seafarer, encounters. Looks live
//  in art.js, words in lines.js, the sea's shape in sea.js, the endless
//  archipelagos in world.js, shapes in models.js, sound in audio.js.
// ============================================================================
import * as THREE from 'three';
import { ART } from './art.js';
import { LINES } from './lines.js';
import { Sea, SCULPT } from './sea.js';
import { World } from './world.js';
import { Sound, MUSIC } from './audio.js';
import * as M from './models.js';

const W = window.Watch || null;                       // watch me play (preview/shared/watch.js); null in normal play
const TV = W ? await import('./tv.js') : null;         // its picture: real water, moonlight, mist

// ---------------------------------------------------------------- feel (gameplay tuning)
const FEEL = {
  ship: { cruise: 16, gale: 28, accel: 4, steerSlow: 0.16, steerFast: 0.55 },
  surf: { thrust: 13, boost: 24, cap: 20, boostCap: 31, slopeG: 9, airG: 17, carve: 5.5, turn: 2.6,
          popMin: 5, popMax: 10.5, crouchFull: 0.55, landSlack: 0.62 },
  hopRange: 22,
  sculptGap: 0.45
};

const TRICKS = {
  // I, J, K and L are kept for the camera (Will turns the view with them, not the mouse).
  // These keys are free in the Unity game too (C, V, F, T, H already mean something there).
  KeyZ: { id: 'kickflip', t: 0.5, roll: 1, pts: 100 },
  KeyX: { id: 'heelflip', t: 0.5, roll: -1, pts: 100 },
  KeyR: { id: 'treflip', t: 0.68, roll: 1, yaw: 1, pts: 260 },
  KeyU: { id: 'hardflip', t: 0.62, pitch: -1, yaw: 0.5, pts: 230 },
  KeyO: { id: 'impossible', t: 0.58, pitch: 1, pts: 200 },
  KeyG: { id: 'ghettobird', t: 0.8, pitch: -1, yaw: 0.5, body: 0.5, pts: 380 },
  KeyP: { id: 'bigspin', t: 0.62, yaw: 1, body: 0.5, pts: 220 },
  KeyN: { id: 'shuvit', t: 0.45, yaw: 0.5, pts: 80 },
};

const $ = (id) => document.getElementById(id);
const clamp = (x, a, b) => Math.max(a, Math.min(b, x));
const lerp = (a, b, k) => a + (b - a) * k;
const wrapPi = (a) => { a = (a + Math.PI) % (Math.PI * 2); if (a < 0) a += Math.PI * 2; return a - Math.PI; };
const pick = (arr) => arr[Math.floor(Math.random() * arr.length)];
const fill = (s) => s.replaceAll('{sea}', seaDef.name).replaceAll('{verb}', seaDef.verb).replaceAll('{verbLower}', seaDef.verb.toLowerCase());

// ---------------------------------------------------------------- renderer and scene
const canvas = $('c');
const renderer = new THREE.WebGLRenderer({ canvas, antialias: true, powerPreference: 'high-performance' });
renderer.setPixelRatio(Math.min(window.devicePixelRatio || 1, 1.75));
renderer.toneMapping = THREE.NoToneMapping;
const scene = new THREE.Scene();
const camera = new THREE.PerspectiveCamera(62, 1, 0.3, 4000);
scene.fog = new THREE.FogExp2(0x000000, 0.004);

function resize() {
  const w = window.innerWidth, h = window.innerHeight;
  renderer.setSize(w, h, false);
  camera.aspect = w / h; camera.updateProjectionMatrix();
}
addEventListener('resize', resize); resize();

// ---------------------------------------------------------------- sky
const skyMat = new THREE.ShaderMaterial({
  side: THREE.BackSide, depthWrite: false, fog: false,
  uniforms: {
    top: { value: new THREE.Color() }, mid: { value: new THREE.Color() }, hor: { value: new THREE.Color() },
    band: { value: new THREE.Color() }, fogc: { value: new THREE.Color() },
    a1: { value: new THREE.Color() }, a2: { value: new THREE.Color() }, a3: { value: new THREE.Color() }, time: { value: 0 }
  },
  vertexShader: `varying vec3 vDir; void main(){ vDir = position; gl_Position = projectionMatrix * modelViewMatrix * vec4(position,1.0); }`,
  fragmentShader: `
    uniform vec3 top, mid, hor, band, fogc, a1, a2, a3; uniform float time; varying vec3 vDir;
    float hash(vec3 p){ p = fract(p * 0.3183099 + 0.1); p *= 17.0; return fract(p.x * p.y * p.z * (p.x + p.y + p.z)); }
    void main(){
      vec3 d = normalize(vDir); float y = d.y;
      vec3 col = mix(hor, mid, smoothstep(0.0, 0.22, y));
      col = mix(col, top, smoothstep(0.22, 0.8, y));
      col += band * 0.5 * exp(-pow((y - 0.035) / 0.016, 2.0));
      float az = atan(d.z, d.x);
      float curtain = sin(az * 3.0 + time * 0.05 + sin(az * 7.0 + time * 0.11) * 0.8);
      float ah = smoothstep(0.14, 0.32, y) * smoothstep(0.78, 0.42, y);
      float a = ah * pow(0.5 + 0.5 * curtain, 3.0) * (0.55 + 0.45 * sin(y * 46.0 + az * 5.0 + time * 0.35));
      vec3 ac = mix(a1, a2, 0.5 + 0.5 * sin(az * 2.0 + time * 0.07)); ac = mix(ac, a3, smoothstep(0.3, 0.62, y));
      col += ac * a * 0.6;
      float s = hash(floor(d * 260.0));
      col += vec3(step(0.9965, s)) * smoothstep(0.06, 0.4, y) * (0.55 + 0.45 * sin(time * 2.3 + s * 60.0));
      gl_FragColor = vec4(col, 1.0);
      #include <colorspace_fragment>
      // Fog is added after the colour-space step in three's own shaders, so match it here.
      gl_FragColor.rgb = mix(fogc, gl_FragColor.rgb, smoothstep(-0.01, 0.07, y));
    }`
});
const sky = new THREE.Mesh(new THREE.SphereGeometry(3000, 40, 20), skyMat);
sky.renderOrder = -1;
scene.add(sky);
const moons = new THREE.Group(); scene.add(moons);
const moon1 = new THREE.Mesh(new THREE.CircleGeometry(80, 24), new THREE.MeshBasicMaterial({ fog: false }));
const moon2 = new THREE.Mesh(new THREE.CircleGeometry(36, 20), new THREE.MeshBasicMaterial({ fog: false }));
const m1g = M.glowSprite(0xffffff, 520, 0.5), m2g = M.glowSprite(0xffffff, 260, 0.5);
m1g.material.fog = false; m2g.material.fog = false;
moons.add(moon1, moon2, m1g, m2g);
const moonDir1 = new THREE.Vector3(-0.55, 0.32, 0.77).normalize(), moonDir2 = new THREE.Vector3(0.72, 0.42, 0.55).normalize();

const hemi = new THREE.HemisphereLight(0xffffff, 0x000000, 1);
const sun = new THREE.DirectionalLight(0xffffff, 1);
scene.add(hemi, sun, sun.target);

// ---------------------------------------------------------------- the sea surface
const sea = new Sea();
const GRID = 150, SIZE = 500, CELL = SIZE / GRID;
const seaGeo = new THREE.PlaneGeometry(SIZE, SIZE, GRID, GRID).rotateX(-Math.PI / 2);
seaGeo.deleteAttribute('uv');
const seaN = seaGeo.attributes.position.count;
const baseX = new Float32Array(seaN), baseZ = new Float32Array(seaN), edge = new Float32Array(seaN);
for (let i = 0; i < seaN; i++) {
  baseX[i] = seaGeo.attributes.position.getX(i); baseZ[i] = seaGeo.attributes.position.getZ(i);
  const r = Math.max(Math.abs(baseX[i]), Math.abs(baseZ[i])) / (SIZE / 2);
  edge[i] = 1 - M.hash3(0, 0, 0) * 0 - clamp((r - 0.78) / 0.22, 0, 1);
}
seaGeo.setAttribute('color', new THREE.BufferAttribute(new Float32Array(seaN * 3), 3));
const seaMat = M.selfLit(new THREE.MeshStandardMaterial({ vertexColors: true, flatShading: true, roughness: 0.62, metalness: 0.04, emissive: 0x000000, emissiveIntensity: 0.35 }), ART.look.seaSelfLight);
const seaMesh = new THREE.Mesh(seaGeo, seaMat);
seaMesh.frustumCulled = false;
scene.add(seaMesh);
const farSea = new THREE.Mesh(new THREE.PlaneGeometry(9000, 9000).rotateX(-Math.PI / 2), new THREE.MeshStandardMaterial({ color: 0, roughness: 0.4, metalness: 0.1 }));
farSea.position.y = -0.35;
scene.add(farSea);

const cDeep = new THREE.Color(), cShal = new THREE.Color(), cCrest = new THREE.Color(), cFoam = new THREE.Color();
const cMagic = [new THREE.Color(ART.magic.ramp), new THREE.Color(ART.magic.bowl), new THREE.Color(ART.magic.roller), new THREE.Color(ART.magic.bowl)];

function drawSea(fx, fz, t) {
  if (TV) return;                                      // the graphics chip draws it (tv.js)
  const cx = Math.round(fx / CELL) * CELL, cz = Math.round(fz / CELL) * CELL;
  seaMesh.position.set(cx, 0, cz);
  const pos = seaGeo.attributes.position.array, col = seaGeo.attributes.color.array;
  const A = Math.max(0.3, sea.A);
  for (let i = 0; i < seaN; i++) {
    const e = edge[i];
    const h = sea.sample(cx + baseX[i], cz + baseZ[i], t, true);
    pos[i * 3 + 1] = h * e - 0.35 * (1 - e);
    let k = clamp((h + A) / (2.5 * A), 0, 1);
    let r = cDeep.r + (cShal.r - cDeep.r) * k, g = cDeep.g + (cShal.g - cDeep.g) * k, b = cDeep.b + (cShal.b - cDeep.b) * k;
    const crest = clamp((h - 0.7 * A) / (0.8 * A), 0, 1) * 0.75;
    r += (cCrest.r - r) * crest; g += (cCrest.g - g) * crest; b += (cCrest.b - b) * crest;
    if (sea.glow > 0) { const m = cMagic[sea.glowKind], q = Math.min(0.9, sea.glow); r += (m.r - r) * q; g += (m.g - g) * q; b += (m.b - b) * q; }
    if (sea.foam > 0) { const q = Math.min(1, sea.foam); r += (cFoam.r - r) * q; g += (cFoam.g - g) * q; b += (cFoam.b - b) * q; }
    col[i * 3] = r; col[i * 3 + 1] = g; col[i * 3 + 2] = b;
  }
  seaGeo.attributes.position.needsUpdate = true;
  seaGeo.attributes.color.needsUpdate = true;
  farSea.position.x = fx; farSea.position.z = fz;
}

// ---------------------------------------------------------------- world, folk and things
const world = new World(scene);
const sound = new Sound();

const shipObj = M.buildLongship(); scene.add(shipObj);
const warlock = M.buildWarlock(renderer);
const seafarer = M.buildSeafarer();
shipObj.add(seafarer); seafarer.position.set(1.3, 0.35, 3.2); seafarer.rotation.y = -0.6;
const board = new THREE.Group(); scene.add(board);          // position + heading
const boardTilt = new THREE.Group(); board.add(boardTilt);   // follows the water
const boardFlip = new THREE.Group(); boardTilt.add(boardFlip); // tricks
boardFlip.add(M.buildSurfboard());
const riderSpin = new THREE.Group(); boardTilt.add(riderSpin); riderSpin.position.y = 0.1;
board.visible = false;

const ship = { x: 0, z: 0, y: 0, yaw: 0, speed: 0, turn: 0, lean: 0, autopilot: false };
const surfer = { x: 0, y: 0, z: 0, vx: 0, vz: 0, vy: 0, yaw: 0, air: false, airT: 0, spin: 0, trick: null, trickT: 0, done: [],
                 crouch: 0, bail: 0, lastH: 0, switch: false, hop: 0, hopFrom: null };
let mode = 'ship';  // 'ship' | 'surf' | 'hop'

function seatWarlockOnShip() {
  shipObj.add(warlock);
  warlock.position.set(0, 0.42, -7.6); warlock.rotation.set(0, 0, 0); warlock.scale.setScalar(1);
}
seatWarlockOnShip();

// ---------------------------------------------------------------- particles
const PN = 1800;
const pGeo = new THREE.BufferGeometry();
const pPos = new Float32Array(PN * 3), pCol = new Float32Array(PN * 3), pVel = new Float32Array(PN * 3), pLife = new Float32Array(PN), pMax = new Float32Array(PN), pBase = new Float32Array(PN * 3);
pGeo.setAttribute('position', new THREE.BufferAttribute(pPos, 3));
pGeo.setAttribute('color', new THREE.BufferAttribute(pCol, 3));
const particles = new THREE.Points(pGeo, new THREE.PointsMaterial({ size: 0.55, vertexColors: true, transparent: true, blending: THREE.AdditiveBlending, depthWrite: false, map: M.glowTexture() }));
particles.frustumCulled = false;
scene.add(particles);
let pNext = 0;
const tmpC = new THREE.Color();
function emit(x, y, z, vx, vy, vz, color, life = 1) {
  if (TV && color === seaDef.foam) return;            // spray is tv.js's job
  const i = pNext; pNext = (pNext + 1) % PN;
  pPos[i * 3] = x; pPos[i * 3 + 1] = y; pPos[i * 3 + 2] = z;
  pVel[i * 3] = vx; pVel[i * 3 + 1] = vy; pVel[i * 3 + 2] = vz;
  tmpC.set(color); pBase[i * 3] = tmpC.r; pBase[i * 3 + 1] = tmpC.g; pBase[i * 3 + 2] = tmpC.b;
  pLife[i] = life; pMax[i] = life;
}
function burst(x, y, z, n, speed, color, up = 1, life = 1.2) {
  if (TV && (color === ART.seas[0].foam || color === ART.seas[seaIndex].foam || (Array.isArray(color) && color[0] === ART.seas[0].foam))) { TV.splash(x, y, z, n, speed, up, life); return; }
  for (let i = 0; i < n; i++) {
    const a = Math.random() * Math.PI * 2, s = speed * (0.3 + Math.random() * 0.7);
    emit(x, y, z, Math.cos(a) * s, (0.4 + Math.random()) * speed * up, Math.sin(a) * s, Array.isArray(color) ? pick(color) : color, life * (0.6 + Math.random() * 0.6));
  }
}
function stepParticles(dt) {
  for (let i = 0; i < PN; i++) {
    if (pLife[i] <= 0) { pCol[i * 3] = pCol[i * 3 + 1] = pCol[i * 3 + 2] = 0; continue; }
    pLife[i] -= dt;
    pVel[i * 3 + 1] -= 6 * dt;
    pPos[i * 3] += pVel[i * 3] * dt; pPos[i * 3 + 1] += pVel[i * 3 + 1] * dt; pPos[i * 3 + 2] += pVel[i * 3 + 2] * dt;
    const k = Math.max(0, pLife[i] / pMax[i]);
    pCol[i * 3] = pBase[i * 3] * k; pCol[i * 3 + 1] = pBase[i * 3 + 1] * k; pCol[i * 3 + 2] = pBase[i * 3 + 2] * k;
  }
  pGeo.attributes.position.needsUpdate = true; pGeo.attributes.color.needsUpdate = true;
}

// ---------------------------------------------------------------- pixies
const pixies = [];
for (let i = 0; i < ART.pixies.count; i++) {
  const p = M.buildPixie(ART.pixies.colours[i % ART.pixies.colours.length]);
  p.userData.color = ART.pixies.colours[i % ART.pixies.colours.length];
  p.userData.phase = Math.random() * 10;
  scene.add(p); pixies.push(p);
}
const trail = []; let trailDist = 0, lastTrail = null;

function stepPixies(dt, t, combo) {
  const surfing = mode === 'surf' || mode === 'hop';
  if (surfing) {
    const here = new THREE.Vector3(surfer.x, surfer.y + 1.1, surfer.z);
    if (!lastTrail) lastTrail = here.clone();
    trailDist += here.distanceTo(lastTrail); lastTrail.copy(here);
    if (trailDist > ART.pixies.trailSpacing || trail.length === 0) { trail.unshift(here.clone()); trailDist = 0; if (trail.length > 80) trail.pop(); }
  } else { trail.length = 0; lastTrail = null; }
  const active = surfing ? Math.min(pixies.length, 6 + combo * 2) : pixies.length;
  const mastTop = new THREE.Vector3(0, 11.5, 1.2).applyMatrix4(shipObj.matrixWorld);
  pixies.forEach((p, i) => {
    const ph = p.userData.phase + t;
    let target;
    if (surfing && i < active && trail.length > 2) {
      const idx = Math.min(trail.length - 1, 2 + i * 2);
      target = trail[idx].clone();
      target.x += Math.sin(ph * 2.3 + i) * (0.6 + i * 0.08);
      target.y += Math.sin(ph * 3.1) * 0.5 + i * 0.07;
      target.z += Math.cos(ph * 2.1 + i) * (0.6 + i * 0.08);
    } else {
      const a = ph * 0.7 + i * (Math.PI * 2 / pixies.length);
      target = mastTop.clone().add(new THREE.Vector3(Math.cos(a) * (3 + (i % 3)), Math.sin(ph * 1.7) * 1.5 - (i % 4), Math.sin(a) * (3 + (i % 3))));
    }
    p.position.lerp(target, 1 - Math.exp(-dt * (surfing ? 7 : 2.5)));
    const flap = Math.sin(t * 38 + i) * 0.9;
    p.userData.wl.rotation.y = flap; p.userData.wr.rotation.y = -flap;
    p.lookAt(camera.position);
    if (surfing && Math.random() < dt * 14) emit(p.position.x, p.position.y, p.position.z, (Math.random() - 0.5) * 0.6, 0.6, (Math.random() - 0.5) * 0.6, p.userData.color, 0.9);
  });
}

// ---------------------------------------------------------------- albatrosses
const birds = [];
for (let i = 0; i < 7; i++) {
  const b = M.buildAlbatross(); b.scale.setScalar(1.6);
  b.userData.orbit = { r: 35 + Math.random() * 55, h: 16 + Math.random() * 24, w: (0.16 + Math.random() * 0.12) * (i % 2 ? 1 : -1), a: Math.random() * 7, flapAt: Math.random() * 5 };
  scene.add(b); birds.push(b);
}
function stepBirds(dt, t, fx, fz) {
  birds.forEach((b, i) => {
    const o = b.userData.orbit;
    o.a += o.w * dt;
    const x = fx + Math.cos(o.a) * o.r, z = fz + Math.sin(o.a) * o.r, y = o.h + Math.sin(t * 0.4 + i) * 3;
    const nx = fx + Math.cos(o.a + o.w * 0.5) * o.r, nz = fz + Math.sin(o.a + o.w * 0.5) * o.r;
    b.position.lerp(new THREE.Vector3(x, y, z), 1 - Math.exp(-dt * 1.5));
    b.rotation.order = 'YXZ';
    b.rotation.y = Math.atan2(nx - x, nz - z);
    b.rotation.z = -Math.sign(o.w) * 0.35;
    // Albatrosses mostly glide; now and then a few slow beats.
    const beat = (t + o.flapAt) % 9 < 1.6 ? Math.sin(t * 6 + i) * 0.55 : Math.sin(t * 0.8 + i) * 0.05;
    for (const w of b.userData.wings) { w.inner.rotation.z = w.s * beat; w.outer.rotation.z = w.s * beat * 0.6; }
  });
}

// ---------------------------------------------------------------- encounters with enormous sea creatures
const encounter = { next: 22, kind: 0, live: null };
const KINDS = ['serpent', 'whale', 'kraken'];

function startEncounter(fx, fz, fwdx, fwdz, speed = 0) {
  const kind = KINDS[encounter.kind++ % KINDS.length];
  // Meet them ahead of where you'll be in a few seconds.
  fx += fwdx * speed * 3; fz += fwdz * speed * 3;
  const side = Math.random() < 0.5 ? -1 : 1, px = -fwdz * side, pz = fwdx * side;
  const e = { kind, t: 0, group: new THREE.Group() };
  scene.add(e.group);
  if (TV) setTimeout(() => TV.shadows(e.group), 0);
  if (kind === 'serpent') {
    const s = M.buildSerpent(30); e.group.add(s); e.obj = s;
    e.bx = fx + fwdx * 75 + px * 55; e.bz = fz + fwdz * 75 + pz * 55;
    e.dx = -px; e.dz = -pz; e.s = -70; e.life = 32;
  } else if (kind === 'whale') {
    const w = M.buildWhale(); w.scale.setScalar(1.3); e.group.add(w); e.obj = w;
    e.cx = fx + fwdx * 80 + px * 26; e.cz = fz + fwdz * 80 + pz * 26;
    e.dx = fwdx; e.dz = fwdz; e.life = 27; e.splashed = [];
  } else {
    e.cx = fx + fwdx * 55 + px * 16; e.cz = fz + fwdz * 55 + pz * 16;
    e.arms = [];
    for (let i = 0; i < 8; i++) {
      const a = i / 8 * Math.PI * 2, arm = M.buildTentacle(14 + Math.random() * 6);
      arm.position.set(e.cx + Math.cos(a) * 16, -16, e.cz + Math.sin(a) * 16);
      arm.rotation.y = -a + Math.PI / 2;
      arm.userData.ph = Math.random() * 6; arm.userData.slam = 4 + Math.random() * 10;
      e.group.add(arm); e.arms.push(arm);
    }
    const eye = M.glowSprite(ART.creatures.kraken.glow, 26, 0.7); eye.position.set(e.cx, -3, e.cz); e.group.add(eye);
    e.life = 26;
  }
  encounter.live = e;
  bark(pick(LINES.creature[kind]), 5, true);
  if (kind === 'whale') sound.moan();
}

function stepEncounter(dt, t) {
  const e = encounter.live;
  if (!e) return;
  e.t += dt;
  if (e.kind === 'serpent') {
    e.s += 9 * dt;
    const pathAt = (s) => {
      const qx = -e.dz, qz = e.dx, w = Math.sin(s * 0.045) * 14;
      return [e.bx + e.dx * s + qx * w, Math.sin(s * 0.11 + 1) * 7.5 - 2.2, e.bz + e.dz * s + qz * w];
    };
    const segs = e.obj.userData.segs;
    for (let k = 0; k < segs.length; k++) {
      const s = e.s - (k + 1) * 5.4, [x, y, z] = pathAt(s), [x2, y2, z2] = pathAt(s + 1);
      segs[k].position.set(x, y, z);
      segs[k].lookAt(x2, y2, z2);
      if (Math.abs(y - sea.sample(x, z)) < 1.2 && Math.random() < dt * 6) burst(x, y + 1, z, 3, 3, ART.seas[0].foam, 1, 1);
    }
    const [hx, hy, hz] = pathAt(e.s), [hx2, hy2, hz2] = pathAt(e.s + 1);
    e.obj.userData.head.position.set(hx, hy + 1, hz); e.obj.userData.head.lookAt(hx2, hy2 + 1, hz2);
  } else if (e.kind === 'whale') {
    const cycle = 9, n = Math.floor((e.t + 1.5) / cycle), p = ((e.t + 1.5) % cycle) / cycle;
    const cx = e.cx + e.dx * n * 35, cz = e.cz + e.dz * n * 35;
    const along = (p - 0.5) * 60, y = -22 + Math.sin(Math.PI * clamp((p - 0.1) / 0.8, 0, 1)) * 36;
    const dy = Math.cos(Math.PI * clamp((p - 0.1) / 0.8, 0, 1)) * 36 * Math.PI / 0.8 / 60;
    e.obj.position.set(cx + e.dx * along, y, cz + e.dz * along);
    e.obj.rotation.order = 'YXZ';
    e.obj.rotation.set(-Math.atan(dy) * 0.9, Math.atan2(e.dx, e.dz), p * Math.PI * 0.9);
    for (const at of [0.24, 0.82]) {
      const key = n + ':' + at;
      if (p > at && !e.splashed.includes(key)) {
        e.splashed.push(key);
        const sx = cx + e.dx * (at - 0.5) * 60, sz = cz + e.dz * (at - 0.5) * 60;
        burst(sx, 1, sz, 120, 14, [ART.seas[0].foam, ART.creatures.whale.glow], 1.4, 2.2);
        sea.shape('splash', sx, sz, 0, 1, sea.t);
        sound.splash(0.5);
        if (at < 0.5 && n > 0) sound.moan();
      }
    }
  } else {
    const rise = clamp(e.t / 3, 0, 1) * clamp((e.life - e.t) / 3, 0, 1);
    e.arms.forEach((arm, i) => {
      const ud = arm.userData;
      arm.position.y = lerp(-20, -3, rise);
      const slamPhase = (e.t + ud.ph) % ud.slam;
      const slam = slamPhase < 1.2 ? Math.sin(slamPhase / 1.2 * Math.PI) : 0;
      ud.joints.forEach((j, k) => {
        j.rotation.x = Math.sin(t * 1.3 + ud.ph + k * 0.55) * 0.22 + 0.05 * k + slam * 0.18;
        j.rotation.z = Math.cos(t * 1.1 + ud.ph * 1.7 + k * 0.4) * 0.16;
      });
      if (slamPhase > 1.0 && slamPhase < 1.0 + dt && rise > 0.8) {
        const tip = new THREE.Vector3(); ud.joints[ud.joints.length - 1].getWorldPosition(tip);
        sea.shape('splash', tip.x, tip.z, 0, 1, sea.t);
        burst(tip.x, 0.5, tip.z, 50, 10, [ART.seas[0].foam, ART.creatures.kraken.glow], 1, 1.6);
        sound.splash(0.3);
      }
    });
  }
  if (e.t > e.life) {
    scene.remove(e.group);
    e.group.traverse(o => { if (o.geometry && !o.isSprite) o.geometry.dispose(); });
    encounter.live = null; encounter.next = W ? 1e9 : 45 + Math.random() * 35;
  }
}

// ---------------------------------------------------------------- the seafarer's barks
let sayTimer = 0, idleIn = 9, eventGap = 0;
function bark(text, secs = 4.5, force = false) {
  if (!force && eventGap > 0) return;
  const el = $('say');
  el.innerHTML = '';
  const who = document.createElement('i'); who.textContent = LINES.seafarerName + ':';
  el.append(who, document.createTextNode(' ' + fill(text)));
  el.classList.add('on');
  sayTimer = secs; eventGap = 6; idleIn = 16 + Math.random() * 12;
}
function stepBarks(dt) {
  if (sayTimer > 0) { sayTimer -= dt; if (sayTimer <= 0) $('say').classList.remove('on'); }
  eventGap -= dt; idleIn -= dt;
  if (idleIn <= 0) bark(pick(LINES.idle), 5.5, true);
}

// ---------------------------------------------------------------- input
const keys = new Set(), pressed = new Set(), released = new Set();
const isGame = (c) => /^(Key|Digit|Space|Shift|Arrow)/.test(c);
addEventListener('keydown', (e) => {
  if (e.code === 'Slash') { $('help').classList.toggle('min'); return; }
  if (isGame(e.code) && started) e.preventDefault();
  if (!keys.has(e.code)) pressed.add(e.code);
  keys.add(e.code);
});
addEventListener('keyup', (e) => { keys.delete(e.code); released.add(e.code); });
addEventListener('blur', () => keys.clear());
const stick = { x: 0, y: 0 };
let look = { yaw: 0, pitch: 0, drag: null, idle: 0 };
canvas.addEventListener('pointerdown', (e) => { look.drag = { x: e.clientX, y: e.clientY }; canvas.setPointerCapture(e.pointerId); });
canvas.addEventListener('pointermove', (e) => {
  if (!look.drag) return;
  look.yaw -= (e.clientX - look.drag.x) * 0.006; look.pitch = clamp(look.pitch + (e.clientY - look.drag.y) * 0.004, -0.4, 0.8);
  look.drag = { x: e.clientX, y: e.clientY }; look.idle = 0;
});
canvas.addEventListener('pointerup', () => { look.drag = null; });
let zoom = 1;
canvas.addEventListener('wheel', (e) => { zoom = clamp(zoom * (1 + e.deltaY * 0.001), 0.55, 2.2); }, { passive: true });

if ('ontouchstart' in window || navigator.maxTouchPoints > 0) {
  document.body.classList.add('touch');
  const st = $('stick'), kn = $('knob');
  const move = (e) => {
    const r = st.getBoundingClientRect(), t = e.touches ? e.touches[0] : e;
    let x = (t.clientX - r.left - r.width / 2) / (r.width / 2), y = (t.clientY - r.top - r.height / 2) / (r.height / 2);
    const m = Math.hypot(x, y); if (m > 1) { x /= m; y /= m; }
    stick.x = x; stick.y = -y; kn.style.transform = `translate(${x * 45}px, ${y * 45}px)`;
  };
  st.addEventListener('pointerdown', (e) => { st.setPointerCapture(e.pointerId); move(e); });
  st.addEventListener('pointermove', (e) => { if (e.buttons || e.pressure) move(e); });
  st.addEventListener('pointerup', () => { stick.x = stick.y = 0; kn.style.transform = ''; });
  document.querySelectorAll('#btns button').forEach((b) => {
    const k = b.dataset.k;
    b.addEventListener('pointerdown', (e) => { e.preventDefault(); pressed.add(k); keys.add(k); });
    b.addEventListener('pointerup', () => { keys.delete(k); released.add(k); });
    b.addEventListener('pointerleave', () => { if (keys.has(k)) { keys.delete(k); released.add(k); } });
  });
}
function axes() {
  let x = stick.x, y = stick.y;
  if (keys.has('KeyA') || keys.has('ArrowLeft')) x -= 1;
  if (keys.has('KeyD') || keys.has('ArrowRight')) x += 1;
  if (keys.has('KeyW') || keys.has('ArrowUp')) y += 1;
  if (keys.has('KeyS') || keys.has('ArrowDown')) y -= 1;
  return { x: clamp(x, -1, 1), y: clamp(y, -1, 1), boost: keys.has('ShiftLeft') || keys.has('ShiftRight') || stick.y > 0.95 };
}

// ---------------------------------------------------------------- the seas: a rove, a drift, a reave
let seaIndex = 0, seaDef = ART.seas[0], score = 0, best = 0;
function applySea(i) {
  seaIndex = (i + ART.seas.length) % ART.seas.length;
  seaDef = ART.seas[seaIndex];
  const S = seaDef;
  skyMat.uniforms.top.value.set(S.skyTop); skyMat.uniforms.mid.value.set(S.skyMid); skyMat.uniforms.hor.value.set(S.skyHorizon);
  skyMat.uniforms.band.value.set(S.skyBand); skyMat.uniforms.fogc.value.setHex(S.fog, THREE.LinearSRGBColorSpace);
  skyMat.uniforms.a1.value.set(S.aurora[0]); skyMat.uniforms.a2.value.set(S.aurora[1]); skyMat.uniforms.a3.value.set(S.aurora[2]);
  // three adds fog after its colour-space step, so give it the art file's numbers as they are.
  scene.fog.color.setHex(S.fog, THREE.LinearSRGBColorSpace); scene.fog.density = S.fogDensity;
  renderer.setClearColor(new THREE.Color().setHex(S.fog, THREE.LinearSRGBColorSpace));
  cDeep.set(S.waterDeep); cShal.set(S.waterShallow); cCrest.set(S.waterCrest); cFoam.set(S.foam);
  seaMat.emissive.set(S.waterGlow);
  farSea.material.color.set(S.waterDeep);
  hemi.color.set(S.skyMid).lerp(new THREE.Color(S.ambient), 0.5); hemi.groundColor.set(S.waterDeep); hemi.intensity = S.ambientIntensity;
  sun.color.set(S.sun); sun.intensity = S.sunIntensity;
  moon1.material.color.set(S.moon); moon2.material.color.set(S.moon2); m1g.material.color.set(S.moon); m2g.material.color.set(S.moon2);
  sea.setSwell(S.swell, S.windYaw);
  $('seaName').textContent = S.name.replace(/^the /, 'The ');
  world.reset(W ? W.g.nextSeed || 1 : 1 + seaIndex * 1000 + Math.floor(Math.random() * 999));
  try { localStorage.setItem('wend.sea', String(seaIndex)); } catch (e) {}
}

function newRove() {
  $('fade').style.opacity = 1;
  setTimeout(() => {
    applySea(seaIndex + 1);
    if (mode !== 'ship') hopAboard(true);
    ship.x = 0; ship.z = 0; ship.speed = 0;
    sea.sculpts.length = 0;
    if (encounter.live) { encounter.live.t = 1e9; stepEncounter(0, 0); }
    encounter.next = 20;
    $('fade').style.opacity = 0;
    feed(fill('{verb} on {sea}'), seaDef.blurb);
    bark(pick(LINES.idle), 5, true);
  }, 900);
}

// ---------------------------------------------------------------- HUD bits
function feed(text, small = '', cls = '') {
  const d = document.createElement('div');
  d.className = 'trick ' + cls;
  d.textContent = text;
  if (small) { const s = document.createElement('small'); s.textContent = small; d.append(s); }
  const f = $('feed'); f.innerHTML = ''; f.append(d);
}
let promptText = '';
function prompt(s) { if (s !== promptText) { promptText = s; $('prompt').textContent = s; } }
const mapCtx = $('map').getContext('2d');
function drawMap(fx, fz, heading) {
  const g = mapCtx, W = 264, R = W / 2, sc = R / 420;
  g.clearRect(0, 0, W, W);
  g.save(); g.beginPath(); g.arc(R, R, R - 2, 0, Math.PI * 2); g.clip();
  g.translate(R, R); g.rotate(heading);
  const P = (x, z) => [(x - fx) * sc, -(z - fz) * sc];
  const toMap = (x, z) => { const [a, b] = P(x, z); return [-a, b]; };
  g.fillStyle = ART.hud.panel;
  for (const k of world.rocks) { const [x, y] = toMap(k.x, k.z); g.fillStyle = '#c8a8ff'; g.beginPath(); g.arc(x, y, Math.max(1.5, k.r * sc), 0, 7); g.fill(); }
  for (const w of world.whirls) { const [x, y] = toMap(w.x, w.z); g.strokeStyle = '#9a7aff'; g.lineWidth = 2; g.beginPath(); g.arc(x, y, Math.max(3, w.r * sc), 0, 5.5); g.stroke(); }
  for (const s of sea.sculpts) { const [x, y] = toMap(s.x, s.z); g.fillStyle = '#' + cMagic[s.kindIndex].getHexString(); g.globalAlpha = 0.7; g.beginPath(); g.arc(x, y, 4, 0, 7); g.fill(); g.globalAlpha = 1; }
  if (encounter.live) { const e = encounter.live; const ex = e.cx ?? (e.bx + e.dx * e.s), ez = e.cz ?? (e.bz + e.dz * e.s); const [x, y] = toMap(ex, ez); g.fillStyle = '#ff4a5a'; g.beginPath(); g.arc(x, y, 6, 0, 7); g.fill(); }
  { const [x, y] = toMap(ship.x, ship.z); g.fillStyle = '#ffc860'; g.beginPath(); g.arc(x, y, 5, 0, 7); g.fill(); }
  g.restore();
  g.fillStyle = mode === 'ship' ? '#ffc860' : '#3ff2e0';
  g.beginPath(); g.moveTo(R, R - 9); g.lineTo(R + 6, R + 7); g.lineTo(R - 6, R + 7); g.fill();
  g.strokeStyle = '#3ff2e055'; g.lineWidth = 2; g.beginPath(); g.arc(R, R, R - 2, 0, 7); g.stroke();
}

// ---------------------------------------------------------------- sailing
function sail(dt, a, autopilot) {
  const F = FEEL.ship;
  let target, steer;
  if (autopilot) {
    // The seafarer keeps her near you, roughly. He's had a few.
    // Aim for a spot trailing behind and beside him, not at him: nobody wants a longship up the back.
    const ty = headingOfTravel(), tx = surfer.x - Math.sin(ty) * 30 + Math.cos(ty) * 14, tz = surfer.z - Math.cos(ty) * 30 - Math.sin(ty) * 14;
    const dx = tx - ship.x, dz = tz - ship.z, d = Math.hypot(dx, dz);
    const close = Math.hypot(surfer.x - ship.x, surfer.z - ship.z) < 16;
    const want = Math.atan2(dx, dz) + Math.sin(sea.t * 0.3) * 0.15 * (1 + drunk * 3);
    steer = clamp(wrapPi(want - ship.yaw) * 1.6, -1, 1);
    target = close ? 0 : d > 140 ? F.gale + 4 : d > 30 ? clamp(d * 0.3, 6, F.gale) : d > 10 ? 5 : 0;
    const ahead = world.hit(ship.x + Math.sin(ship.yaw) * 30, ship.z + Math.cos(ship.yaw) * 30, 6);
    if (ahead) steer = wrapPi(Math.atan2(ahead.x - ship.x, ahead.z - ship.z) - ship.yaw) > 0 ? -1 : 1;
  } else {
    target = a.y > 0.1 ? (a.boost ? F.gale : F.cruise) * a.y : a.y < -0.1 ? -4 : 0;
    // Heading grows anticlockwise seen from above (three.js), so D (+x) turns right by lowering it.
    steer = -a.x;
  }
  ship.speed += clamp(target - ship.speed, -F.accel * dt, F.accel * dt * (target > ship.speed ? 1 : 0.7));
  const rate = lerp(F.steerSlow, F.steerFast, clamp(Math.abs(ship.speed) / F.cruise, 0, 1));
  ship.turn = lerp(ship.turn, steer * rate, 1 - Math.exp(-dt * 2.5));
  ship.yaw += ship.turn * dt;
  ship.lean = lerp(ship.lean, -ship.turn * 0.35, 1 - Math.exp(-dt * 2));
  let nx = ship.x + Math.sin(ship.yaw) * ship.speed * dt, nz = ship.z + Math.cos(ship.yaw) * ship.speed * dt;
  const [fx, fz, ws] = sea.whirlFlow(nx, nz);
  if (ws > 0 || fx || fz) {
    nx += fx * dt * 0.45; nz += fz * dt * 0.45; ship.yaw += Math.hypot(fx, fz) * 0.012 * dt * 10;
    if (ws > 0.25) { bark(pick(LINES.whirlpool)); if (!autopilot) prompt('The whirlpool has you! Call a gale (Shift) to break free.'); }
  }
  const f = [Math.sin(ship.yaw), Math.cos(ship.yaw)];
  if (world.hit(nx + f[0] * 10, nz + f[1] * 10, 1.5) || world.hit(nx, nz, 2.8) || world.hit(nx - f[0] * 9, nz - f[1] * 9, 1.5)) {
    ship.speed = -ship.speed * 0.3; nx = ship.x; nz = ship.z;
    if (!autopilot) bark("Thud! That's a rock. Rocks are the sea's elbows.");
  }
  ship.x = nx; ship.z = nz;
  floatShip(dt);
}

function floatShip() {
  const t = sea.t, f = [Math.sin(ship.yaw), Math.cos(ship.yaw)], r = [f[1], -f[0]];
  const hc = sea.sample(ship.x, ship.z, t), hb = sea.sample(ship.x + f[0] * 9, ship.z + f[1] * 9, t), hs = sea.sample(ship.x - f[0] * 9, ship.z - f[1] * 9, t);
  const hl = sea.sample(ship.x - r[0] * 2.4, ship.z - r[1] * 2.4, t), hr = sea.sample(ship.x + r[0] * 2.4, ship.z + r[1] * 2.4, t);
  const pitch = Math.atan2(hb - hs, 18), roll = Math.atan2(hl - hr, 4.8);
  ship.y = (hc + hb + hs) / 3 - 0.15;
  shipObj.position.set(ship.x, ship.y, ship.z);
  shipObj.rotation.order = 'YXZ';
  shipObj.rotation.set(-pitch, ship.yaw, roll + ship.lean);
}

function animateShip(dt, t) {
  const go = clamp(Math.abs(ship.speed) / FEEL.ship.cruise, 0, 1.6);
  M.billowSail(shipObj.userData.sail, go, t);
  shipObj.userData.oars.forEach((o) => {
    const ph = t * (1.2 + 2.4 * go) + o.userData.k * 0.12, s = o.userData.side;
    o.rotation.y = s * Math.sin(ph) * 0.45 * Math.max(0.25, go);
    o.rotation.z = s * (Math.cos(ph) * 0.14 + 0.07) * Math.max(0.3, go);
  });
  shipObj.userData.lamp.intensity = 4 + go * 5 + Math.sin(t * 9) * 0.6;
  // The seafarer sways. He'd sway on dry land too.
  seafarer.rotation.z = Math.sin(t * 1.3) * 0.12 * (1 + drunk * 2); seafarer.rotation.x = Math.sin(t * 0.9) * 0.06 * (1 + drunk * 2);
  seafarer.userData.arm.rotation.x = -0.6 + Math.sin(t * 0.7) * 0.5;
  // Rune wake and bow spray.
  if (Math.abs(ship.speed) > 3 && Math.random() < dt * (8 + go * 18)) {
    const f = [Math.sin(ship.yaw), Math.cos(ship.yaw)], s = Math.random() < 0.5 ? -1 : 1;
    emit(ship.x + f[0] * 11 + f[1] * s * 1.5, ship.y + 0.6, ship.z + f[1] * 11 - f[0] * s * 1.5, f[1] * s * 3, 2 + go * 2, -f[0] * s * 3, ART.seas[seaIndex].foam, 1);
    emit(ship.x - f[0] * 12, ship.y + 0.3, ship.z - f[1] * 12, 0, 0.6, 0, ART.longship.runes, 2.2);
  }
  const orb = warlock.userData.orb;
  orb.position.y = 1.2 + Math.sin(t * 2.7) * 0.07;
  warlock.userData.light.intensity = 2.5 + go * 2 + Math.sin(t * 11) * 0.4;
}

// ---------------------------------------------------------------- shaping the sea
let lastShape = -9;
function shapeSea(kind) {
  if (sea.t - lastShape < FEEL.sculptGap) return;
  if (warlock.userData.commuter) warlock.userData.commuter.cast();   // the sea bends to his spell
  lastShape = sea.t;
  const onBoard = mode !== 'ship';
  const x = onBoard ? surfer.x : ship.x, z = onBoard ? surfer.z : ship.z, yaw = onBoard ? headingOfTravel() : ship.yaw;
  const dx = Math.sin(yaw), dz = Math.cos(yaw), sp = onBoard ? Math.hypot(surfer.vx, surfer.vz) : ship.speed;
  if (kind === 'ramp') {
    const d = SCULPT.ramp.L + (onBoard ? 12 + sp * 0.6 : 34);
    sea.shape('ramp', x + dx * d, z + dz * d, dx, dz, sea.t);
    bark(pick(LINES.ramp));
  } else if (kind === 'bowl') {
    const d = SCULPT.bowl.R + (onBoard ? 14 : 40);
    sea.shape('bowl', x + dx * d, z + dz * d, dx, dz, sea.t);
    bark(pick(LINES.bowl));
  } else {
    sea.shape('roller', x - dx * 32, z - dz * 32, dx, dz, sea.t);
    bark(pick(LINES.roller));
  }
  sound.whoosh();
  const c = ART.magic[kind === 'roller' ? 'roller' : kind];
  const ox = onBoard ? surfer.x : ship.x, oy = onBoard ? surfer.y + 1.3 : ship.y + 2, oz = onBoard ? surfer.z : ship.z;
  for (let i = 0; i < 40; i++) emit(ox, oy, oz, dx * (8 + Math.random() * 14) + (Math.random() - 0.5) * 4, 2 + Math.random() * 3, dz * (8 + Math.random() * 14) + (Math.random() - 0.5) * 4, c, 1.4);
}
function headingOfTravel() {
  const sp = Math.hypot(surfer.vx, surfer.vz);
  return sp > 2 ? Math.atan2(surfer.vx, surfer.vz) : surfer.yaw;
}

// ---------------------------------------------------------------- hopping off and on
function hopOff() {
  mode = 'surf';
  const f = [Math.sin(ship.yaw), Math.cos(ship.yaw)], r = [f[1], -f[0]];
  Object.assign(surfer, { x: ship.x + r[0] * 6, z: ship.z + r[1] * 6, y: ship.y + 1.6, vx: f[0] * (ship.speed + 3) + r[0] * 7, vz: f[1] * (ship.speed + 3) + r[1] * 7,
    vy: 5, yaw: ship.yaw, air: true, airT: 0, spin: 0, trick: null, done: [], crouch: 0, bail: 0, switch: false });
  surfer.lastH = sea.sample(surfer.x, surfer.z);
  board.visible = true;
  riderSpin.add(warlock); warlock.position.set(0, 0, 0); warlock.rotation.set(0, Math.PI / 2, 0); warlock.scale.setScalar(0.85);
  bark(pick(LINES.boardOff), 4.5, true);
  sound.sparkleRun();
  burst(surfer.x, surfer.y, surfer.z, 30, 4, ART.pixies.colours, 1, 1.3);
}
function hopAboard(instant = false) {
  if (instant) { mode = 'ship'; board.visible = false; seatWarlockOnShip(); return; }
  mode = 'hop'; surfer.hop = 0; surfer.hopFrom = new THREE.Vector3(surfer.x, surfer.y, surfer.z);
}
function stepHop(dt) {
  surfer.hop += dt / 0.75;
  const seat = new THREE.Vector3(0, 0.42, -7.6).applyMatrix4(shipObj.matrixWorld);
  const k = clamp(surfer.hop, 0, 1), p = surfer.hopFrom.clone().lerp(seat, k);
  p.y += Math.sin(k * Math.PI) * 6;
  board.position.copy(p);
  surfer.x = p.x; surfer.y = p.y; surfer.z = p.z;
  if (surfer.hop >= 1) {
    mode = 'ship'; board.visible = false; seatWarlockOnShip();
    bark(pick(LINES.boardOn), 4, true);
    bankCombo();
  }
}

// ---------------------------------------------------------------- surfing and tricks
const combo = { pts: 0, names: [], timer: 0 };
function bankCombo() {
  if (!combo.names.length) return;
  const total = Math.round(combo.pts * combo.names.length);
  score += total; best = Math.max(best, total);
  $('pts').textContent = score.toLocaleString(); $('best').textContent = 'best combo ' + best.toLocaleString();
  $('combo').textContent = '+' + total.toLocaleString() + (combo.names.length > 1 ? '  (' + combo.names.length + ' tricks)' : '');
  setTimeout(() => { if (!combo.names.length) $('combo').textContent = ''; }, 1800);
  combo.pts = 0; combo.names = []; combo.timer = 0;
  try { localStorage.setItem('wend.best', String(best)); } catch (e) {}
}

function surf(dt, a) {
  const F = FEEL.surf, s = surfer;
  if (s.bail > 0) {
    s.bail -= dt;
    s.vx *= Math.exp(-dt * 2); s.vz *= Math.exp(-dt * 2);
    s.x += s.vx * dt; s.z += s.vz * dt;
    s.y = sea.sample(s.x, s.z) - 0.9;
    boardFlip.rotation.x += dt * 9; boardFlip.rotation.z += dt * 6;
    prompt('In the drink!');
    if (s.bail <= 0) { boardFlip.rotation.set(0, 0, 0); s.y = sea.sample(s.x, s.z); s.air = false; s.vy = 0; s.spin = 0; }
    placeBoard(dt, 0, 0);
    return;
  }
  const fwd = [Math.sin(s.yaw), Math.cos(s.yaw)];
  let pop = 0, sp = 0;
  if (!s.air) {
    const [gx, gz] = sea.slope(s.x, s.z);
    let ax = -F.slopeG * gx, az = -F.slopeG * gz;
    const vf = s.vx * fwd[0] + s.vz * fwd[1];
    const cap = a.boost ? F.boostCap : F.cap;
    if (a.y > 0.1 && vf < cap) { const th = (a.boost ? F.boost : F.thrust) * a.y; ax += fwd[0] * th; az += fwd[1] * th; }
    const [wx, wz, ws] = sea.whirlFlow(s.x, s.z);
    ax += wx * 0.8; az += wz * 0.8;
    if (ws > 0.3) bark(pick(LINES.whirlpool));
    s.vx += ax * dt; s.vz += az * dt;
    // Carve: the rail bites, sideways slip turns into forward speed.
    let f2 = s.vx * fwd[0] + s.vz * fwd[1], l = s.vx * fwd[1] - s.vz * fwd[0];
    const keep = Math.exp(-dt * F.carve), lost = Math.abs(l) * (1 - keep);
    l *= keep; f2 += Math.sign(f2 || 1) * lost * 0.55;
    f2 *= Math.exp(-dt * (0.16 + (a.y < -0.1 ? 1.4 : 0)));
    s.vx = fwd[0] * f2 + fwd[1] * l; s.vz = fwd[1] * f2 - fwd[0] * l;
    sp = Math.abs(f2);
    s.yaw -= a.x * lerp(F.turn, F.turn * 0.55, clamp(sp / 30, 0, 1)) * dt;   // D turns right
    // Ollie: hold Space to crouch, let go to pop.
    if (keys.has('Space')) s.crouch = Math.min(F.crouchFull, s.crouch + dt);
    if (released.has('Space')) pop = lerp(F.popMin, F.popMax, s.crouch / F.crouchFull);
    if (!keys.has('Space')) s.crouch = Math.max(0, s.crouch - dt * 4);
  }
  s.x += s.vx * dt; s.z += s.vz * dt;
  // Rocks.
  const k = world.hit(s.x, s.z, 0.8);
  if (k) {
    const dx = s.x - k.x, dz = s.z - k.z, d = Math.hypot(dx, dz) || 1;
    s.x = k.x + dx / d * (k.r + 0.9); s.z = k.z + dz / d * (k.r + 0.9);
    const vn = (s.vx * dx + s.vz * dz) / d;
    if (vn < 0) { s.vx -= 1.6 * vn * dx / d; s.vz -= 1.6 * vn * dz / d; }
    if (Math.abs(vn) > 9) { bail('Rock!'); return; }
  }
  const h = sea.sample(s.x, s.z);
  if (!s.air) {
    // Ride the surface; leave it when it falls away faster than you do.
    const surfVy = clamp((h - s.y) / Math.max(dt, 1e-3), -25, 30);
    const predicted = s.y + s.vy * dt - F.airG * dt * dt;
    if (pop > 0) { s.vy = Math.max(surfVy, 0) + pop; s.air = true; s.airT = 0; s.crouch = 0; s.y = h; sound.chime(520, 0.05); }
    else if (predicted > h + 0.22 && s.vy > 2) { s.air = true; s.airT = 0; s.vy -= F.airG * dt; s.y = predicted; }
    else { s.y = h; s.vy = surfVy; }
    if (sp > 6 && Math.random() < dt * sp * 1.6) {
      const r = [fwd[1], -fwd[0]], side = a.x >= 0 ? -1 : 1;
      emit(s.x - fwd[0] * 0.8, s.y + 0.15, s.z - fwd[1] * 0.8, r[0] * side * 3 - fwd[0] * 2, 1.5 + sp * 0.12, r[1] * side * 3 - fwd[1] * 2, ART.seas[seaIndex].foam, 0.8);
    }
  } else {
    s.airT += dt;
    s.vy -= F.airG * dt;
    s.y += s.vy * dt;
    // Spins and tricks.
    s.spin -= a.x * 6.5 * dt;   // D spins right
    if (!s.trick) for (const key in TRICKS) if (pressed.has(key)) { s.trick = TRICKS[key]; s.trickT = 0; sound.chime(700 + Math.random() * 300, 0.07); break; }
    if (s.trick) {
      s.trickT += dt;
      if (s.trickT >= s.trick.t) { s.done.push(s.trick); s.trick = null; s.trickT = 0; boardFlip.quaternion.identity(); riderSpin.rotation.y = 0; }
    }
    if (s.y <= h) land(h);
    if (s.bail > 0) return;
  }
  if (combo.names.length && !s.air) { combo.timer -= dt; if (combo.timer <= 0) bankCombo(); }
  placeBoard(dt, ...(s.air ? [0, 0] : sea.slope(s.x, s.z)));
}

function land(h) {
  const s = surfer, F = FEEL.surf;
  s.air = false; s.y = h; s.vy = 0;
  const airT = s.airT;
  if (s.trick && s.trickT / s.trick.t < 0.82) return bail('Bailed');
  if (s.trick) { s.done.push(s.trick); s.trick = null; }
  const turns = s.spin / Math.PI, half = Math.round(turns), off = Math.abs(turns - half) * Math.PI;
  if (off > F.landSlack) return bail('Bailed');
  boardFlip.quaternion.identity(); riderSpin.rotation.y = 0;
  const bodyHalf = s.done.reduce((n, t) => n + (t.body ? 1 : 0), 0);
  if ((half + bodyHalf) % 2) s.switch = !s.switch;
  // Ride away along the way you're travelling.
  const sp = Math.hypot(s.vx, s.vz);
  if (sp > 2) s.yaw = Math.atan2(s.vx, s.vz);
  const deg = Math.abs(half) * 180;
  if (airT < 0.35 && !s.done.length && deg < 180) { s.spin = 0; return; }
  const names = s.done.map(t => LINES.tricks[t.id]);
  if (deg >= 180) names.unshift((deg === 180 ? (half > 0 ? 'Frontside 180' : 'Backside 180') : LINES.spins[Math.min(900, deg)] || deg + ''));
  let pts = s.done.reduce((n, t) => n + t.pts, 0) + deg * 0.6 + Math.round(airT * 50);
  if (names.length === 0) names.push(airT > 1.2 ? 'Big air' : 'Air');
  if (s.done.length >= 2) pts *= 1.25;
  combo.pts += pts; combo.names.push(...names); combo.timer = 2.6;
  const lvl = Math.min(LINES.combo.length - 1, combo.names.length - 1);
  feed((s.switch ? 'Switch ' : '') + names.join(' + '), LINES.combo[lvl] + '  +' + Math.round(pts));
  $('combo').textContent = combo.names.length > 1 ? 'Combo x' + combo.names.length + '  ' + Math.round(combo.pts * combo.names.length).toLocaleString() : '';
  if (pts > 280) {
    // He drinks to every big trick, and it shows: he sways more, steers worse, the accordion speeds up.
    drunk = Math.min(1, drunk + 0.14);
    bark(Math.random() < 0.4 ? pick(LINES.toast) : pick(LINES.trickBig).replaceAll('{trick}', names[names.length - 1]));
  }
  sound.sparkleRun();
  for (const p of pixies) burst(p.position.x, p.position.y, p.position.z, 6, 4, p.userData.color, 1, 1);
  burst(s.x, s.y + 0.2, s.z, 40, 6, ART.seas[seaIndex].foam, 0.8, 1);
  s.done = []; s.spin = 0;
}

function bail(why) {
  const s = surfer;
  s.bail = 1.6; s.air = false; s.trick = null; s.done = []; s.spin = 0;
  combo.pts = 0; combo.names = []; combo.timer = 0; $('combo').textContent = '';
  feed(why, 'combo lost', 'bail');
  bark(pick(LINES.bail));
  sound.splash(0.45);
  burst(s.x, s.y, s.z, 70, 8, ART.seas[seaIndex].foam, 1, 1.4);
}

const qa = new THREE.Quaternion(), qb = new THREE.Quaternion(), qc = new THREE.Quaternion(), X = new THREE.Vector3(1, 0, 0), Y = new THREE.Vector3(0, 1, 0), Z = new THREE.Vector3(0, 0, 1);
let tiltX = 0, tiltZ = 0;
function placeBoard(dt, gx, gz) {
  const s = surfer;
  board.position.set(s.x, s.y + 0.05, s.z);
  board.rotation.y = s.yaw + s.spin;
  // Lean with the water's slope and into turns.
  const h = s.yaw + s.spin, f = [Math.sin(h), Math.cos(h)];
  const along = gx * f[0] + gz * f[1], across = gx * f[1] - gz * f[0];
  tiltX = lerp(tiltX, -Math.atan(along), 1 - Math.exp(-dt * 10));
  tiltZ = lerp(tiltZ, Math.atan(across) + (s.air ? 0 : axes().x * 0.35), 1 - Math.exp(-dt * 8));
  boardTilt.rotation.set(tiltX, 0, tiltZ);
  const crouch = s.crouch / FEEL.surf.crouchFull;
  warlock.scale.set(0.85, 0.85 * (1 - crouch * 0.25), 0.85);
  if (s.trick) {
    const k = s.trickT / s.trick.t, e = k < 0.5 ? 2 * k * k : 1 - Math.pow(-2 * k + 2, 2) / 2, T = s.trick;
    qa.setFromAxisAngle(Y, (T.yaw || 0) * Math.PI * 2 * e);
    qb.setFromAxisAngle(X, (T.pitch || 0) * Math.PI * 2 * e);
    qc.setFromAxisAngle(Z, (T.roll || 0) * Math.PI * 2 * e);
    boardFlip.quaternion.copy(qa).multiply(qb).multiply(qc);
    boardFlip.position.y = Math.sin(k * Math.PI) * 0.5;
    riderSpin.position.y = 0.1 + Math.sin(k * Math.PI) * 0.9;
    riderSpin.rotation.y = (T.body || 0) * Math.PI * 2 * e;
  } else if (s.bail <= 0) { boardFlip.position.y = 0; riderSpin.position.y = 0.1; }
  riderSpin.visible = s.bail <= 0;
}

// ---------------------------------------------------------------- camera
const camPos = new THREE.Vector3(0, 12, -30), camLook = new THREE.Vector3();
function stepCamera(dt, titleUp) {
  let target, back, up, ahead, yaw;
  if (mode === 'ship') { target = new THREE.Vector3(ship.x, ship.y + 3, ship.z); back = 30; up = 10; ahead = 10; yaw = ship.yaw; }
  else { target = new THREE.Vector3(surfer.x, surfer.y + 1.4, surfer.z); back = 10.5; up = 3.6; ahead = 7; yaw = surfer.air ? camYawHold : headingOfTravel(); }
  if (titleUp) { yaw = sea.t * 0.08; back = 42; up = 14; }
  if (mode !== 'ship' && !surfer.air) camYawHold = yaw;
  // I, J, K, L turn the camera (no mouse needed); dragging works too.
  const kx = (keys.has('KeyL') ? 1 : 0) - (keys.has('KeyJ') ? 1 : 0), ky = (keys.has('KeyK') ? 1 : 0) - (keys.has('KeyI') ? 1 : 0);
  if (kx || ky) { look.yaw -= kx * 1.8 * dt; look.pitch = clamp(look.pitch + ky * 0.9 * dt, -0.4, 0.8); look.idle = 0; }
  else if (!look.drag) { look.idle += dt; if (look.idle > 2.5) { look.yaw *= Math.exp(-dt * 1.2); look.pitch *= Math.exp(-dt * 1.2); } }
  const cy = yaw + look.yaw;
  const want = target.clone().add(new THREE.Vector3(-Math.sin(cy) * back * zoom, (up + look.pitch * back) * zoom, -Math.cos(cy) * back * zoom));
  if (mode !== 'ship') {
    // Don't put the camera inside the longship.
    const sx = want.x - ship.x, sz = want.z - ship.z, sd = Math.hypot(sx, sz);
    if (sd < 15) { want.x = ship.x + sx / (sd || 1) * 15; want.z = ship.z + sz / (sd || 1) * 15; want.y = Math.max(want.y, ship.y + 6); }
  }
  const ground = sea.sample(want.x, want.z) + 1.5;
  if (want.y < ground) want.y = ground;
  camPos.lerp(want, 1 - Math.exp(-dt * (mode === 'ship' ? 2.5 : 5)));
  const lookAt = target.clone().add(new THREE.Vector3(Math.sin(yaw) * ahead, 0, Math.cos(yaw) * ahead));
  camLook.lerp(lookAt, 1 - Math.exp(-dt * 6));
  camera.position.copy(camPos);
  camera.lookAt(camLook);
  sky.position.copy(camera.position);
  moon1.position.copy(camera.position).addScaledVector(moonDir1, 2400); moon1.lookAt(camera.position);
  moon2.position.copy(camera.position).addScaledVector(moonDir2, 2400); moon2.lookAt(camera.position);
  m1g.position.copy(moon1.position); m2g.position.copy(moon2.position);
  sun.position.copy(camLook).addScaledVector(moonDir1, 100); sun.target.position.copy(camLook);
}
let camYawHold = 0;

// ---------------------------------------------------------------- the loop
let draw = null;
let started = false, last = performance.now(), clock = 0, isleBarkAt = 0, bottlesRead = 0, drunk = 0;
function frame(now) {
  let dt = Math.min(0.05, (now - last) / 1000); last = now;
  if (W && W.g.slow !== undefined) dt *= W.g.slow;     // slow motion, for the picture only
  if (warlock.userData.commuter) warlock.userData.commuter.update(dt, { pose: 'ride' });
  clock += dt;
  sea.update(clock);
  const a = started ? axes() : { x: 0, y: 0, boost: false };

  if (started) {
    if (pressed.has('KeyE')) {
      if (mode === 'ship') hopOff();
      else if (mode === 'surf' && surfer.bail <= 0) {
        if (Math.hypot(surfer.x - ship.x, surfer.z - ship.z) < FEEL.hopRange) hopAboard();
        else { feed('Too far from the ship', 'the seafarer is bringing her round'); }
      }
    }
    if (pressed.has('Digit1')) shapeSea('ramp');
    if (pressed.has('Digit2')) shapeSea('bowl');
    if (pressed.has('Digit3')) shapeSea('roller');
    if (pressed.has('KeyY')) newRove();
    if (pressed.has('Digit0')) feed(sound.toggle() ? 'Sound on' : 'Sound off');   // M is the Wander back key
  }

  if (mode === 'ship') { sail(dt, a, false); }
  else {
    sail(dt, a, true);
    if (mode === 'surf') surf(dt, a); else stepHop(dt);
  }
  animateShip(dt, clock);
  const fx = mode === 'ship' ? ship.x : surfer.x, fz = mode === 'ship' ? ship.z : surfer.z;
  world.update(fx, fz, clock);
  sea.whirls = world.whirls.filter(w => Math.abs(w.x - fx) < 420 && Math.abs(w.z - fz) < 420);
  drawSea(fx, fz, clock);

  // Prompts.
  if (started && !(mode === 'surf' && surfer.bail > 0)) {
    if (mode === 'ship') prompt('W wind, Shift gale, A/D steer. E to hop off and surf. 1 ramp, 2 bowl, 3 rolling wave. Y for another sea.');
    else if (mode === 'surf') {
      const near = Math.hypot(surfer.x - ship.x, surfer.z - ship.z) < FEEL.hopRange;
      prompt(surfer.air ? 'Tricks: Z X R U O G P N, A/D to spin. Land straight!' : (near ? 'E: hop back aboard. ' : '') + 'Hold and let go of Space to ollie. 1 ramp, 2 bowl, 3 wave to ride.');
    }
  }
  // Messages in bottles.
  for (const b of world.bottles) {
    b.obj.position.y = sea.sample(b.x, b.z) + 0.15 + Math.sin(clock * 2 + b.bob) * 0.1;
    b.obj.rotation.x = Math.sin(clock * 1.3 + b.bob) * 0.25;
    if (started && !b.taken && Math.hypot(b.x - fx, b.z - fz) < (mode === 'ship' ? 9 : 4)) {
      b.taken = true; b.obj.visible = false;
      bottlesRead++;
      feed('A message in a bottle', '"' + pick(LINES.bottles) + '"');
      sound.sparkleRun();
      burst(b.x, b.obj.position.y + 0.5, b.z, 30, 3, ART.bottle.glow, 1, 1.2);
    }
  }
  // The seafarer sobers up, slowly.
  drunk = Math.max(0, drunk - dt * 0.004);
  MUSIC.tempo = 132 + drunk * 22;

  // Land ho.
  if (started && clock > isleBarkAt) {
    for (const i of world.isles) if (Math.hypot(i.x - fx, i.z - fz) < 230) { bark(pick(LINES.isle)); isleBarkAt = clock + 70; break; }
  }
  // Encounters.
  if (started) {
    encounter.next -= dt;
    if (!encounter.live && encounter.next <= 0) {
      const yaw = mode === 'ship' ? ship.yaw : headingOfTravel();
      startEncounter(fx, fz, Math.sin(yaw), Math.cos(yaw), mode === 'ship' ? ship.speed : Math.hypot(surfer.vx, surfer.vz));
    }
  }
  stepEncounter(dt, clock);
  stepBirds(dt, clock, fx, fz);
  stepPixies(dt, clock, combo.names.length);
  stepParticles(dt);
  stepBarks(dt);
  sound.setMotion(mode === 'ship' ? ship.speed : Math.hypot(surfer.vx, surfer.vz), mode === 'surf' && surfer.air);
  $('drunk').textContent = 'Seafarer: ' + LINES.drunk[Math.min(LINES.drunk.length - 1, Math.floor(drunk * LINES.drunk.length))] + (bottlesRead ? '  ·  bottles read: ' + bottlesRead : '');
  $('mode').textContent = mode === 'ship' ? 'aboard the longship' : surfer.bail > 0 ? 'in the drink' : surfer.air ? 'airborne!' : 'surfing' + (surfer.switch ? ' (switch)' : '');
  stepCamera(dt, !started);
  skyMat.uniforms.time.value = clock;
  if (frameCount++ % 3 === 0) drawMap(fx, fz, mode === 'ship' ? ship.yaw : headingOfTravel());
  if (TV) {
    W.shoot(camera, dt);
    const p = mode === 'ship' ? ship : surfer;
    TV.update(dt, clock, { sea, world, ship, surfer, mode, cam: camera.position, focus: W.g.focus || p, steer: a.x, h: canvas.height, fov: camera.fov });
    draw(clock);
  } else renderer.render(scene, camera);
  pressed.clear(); released.clear();
  if (!window.__wendManual) requestAnimationFrame(frame);
}
let frameCount = 0;

// ---------------------------------------------------------------- start
function boot(data = {}) {
  let prev = -1;
  try { prev = parseInt(localStorage.getItem('wend.sea') ?? '-1', 10); best = parseInt(localStorage.getItem('wend.best') ?? '0', 10) || 0; } catch (e) {}
  if (Number.isFinite(data.seaIndex)) prev = data.seaIndex - 1;
  applySea(prev + 1);
  if (best) $('best').textContent = 'best combo ' + best.toLocaleString();
  $('tTitle').innerHTML = '';
  $('tTitle').append(document.createTextNode(seaDef.verb + ' on '));
  const sp = document.createElement('span'); sp.textContent = seaDef.name; $('tTitle').append(sp);
  $('tIntro').textContent = fill(pick(LINES.intro));
  $('tBlurb').textContent = seaDef.blurb;
  $('go').addEventListener('click', () => {
    started = true; $('title').classList.add('gone');
    try { sound.start(); } catch (e) {}
    bark(pick(LINES.idle), 5.5, true);
    feed(fill('{verb} on {sea}'), seaDef.blurb);
  });
  window.claude?.hot?.snapshot?.(() => ({ seaIndex, best }));
  if (W) {
    // The run (watch-run.js) starts here instead of the title card.
    started = true; $('title').classList.add('gone'); encounter.next = 1e9;
    seaMesh.visible = farSea.visible = sky.visible = moons.visible = false;
    TV.init(scene, renderer, { sun, hemi }); for (const o of [shipObj, board, warlock]) TV.shadows(o); for (const b of birds) TV.shadows(b);
    draw = TV.makeRenderer(renderer, scene, camera);
    W.expose({ THREE, TV, ART, ship, surfer, shipObj, board, warlock, seafarer, birds, pixies, sea, world, camera, encounter, renderer, startEncounter, stepEncounter, hopOff, hopAboard, floatShip, combo, SCULPT,
      get mode() { return mode; }, get clock() { return clock; }, hush() { if (encounter.live) { encounter.live.t = 1e9; stepEncounter(0, 0); } encounter.next = 1e9; }, applySea,
      shadeWorld() { for (const c of world.chunks.values()) if (!c.shaded) { c.shaded = true; TV.shadows(c.group); for (const w of c.whirls) w.fx.visible = false; } } });
    window.__watchReady = true; dispatchEvent(new Event('wend:ready'));
  }
  floatShip();
  requestAnimationFrame((t) => { last = t; frame(t); });
}
// Test hooks (used by the headless check; harmless in play).
window.__wend = { get mode() { return mode; }, ship, surfer, sea, world, shapeSea, hopOff, hopAboard, keys, pressed, released,
  start: () => $('go').click(), step: (n = 1, dt = 1 / 60) => { for (let i = 0; i < n; i++) { last -= dt * 1000; frame(performance.now()); } }, encounter, startEncounter };
const hot = window.claude?.hot;
if (hot?.ready) hot.ready(boot); else boot(hot?.data ?? {});

// Wander launcher: hush the accordion before the page goes back to the cards.
addEventListener('wander:leaving', () => { if (sound.ctx) sound.ctx.close(); });
