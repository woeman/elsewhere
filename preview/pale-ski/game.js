// A drop on the Pale (also: a schuss on the Rime, a shred on the Hoar).
// The warlock leaves the quarters, flies a small saucer over an endless foggy glacial range,
// drops out anywhere and skis or snowboards: ice tunnels to loop, crevasses and thin bridges,
// frozen waterfalls to grind, things frozen in the ice, avalanches to race. At each bottom the
// world slowly turns over, so the sky is beneath you and the peaks hang at the bottom of the view.

import * as THREE from './vendor/three.module.min.js';
import { Rider } from './rider.js';
import { Saucer } from './saucer.js';
import { Terrain } from './terrain.js';
import { PaleMusic } from './music.js';
import {
  height, normalAt, nextTurnZ, valleyFrame, valleyX, QUARTERS, crevasseInfo, hollowness, P,
} from './world.js';

const params = new URLSearchParams(location.search);
const TV = window.Watch || null;            // watch me play (../shared/watch.js); null in normal play
const ART = await import(`./art/${(params.get('art') || (TV ? 'pale-tv' : 'pale-default')).replace(/[^a-z0-9-]/gi, '')}.js`);

// ---- Names (Will: rotate between the three) -----------------------------------------
const NAMES = [
  { title: 'a drop on the Pale', place: 'the Pale', grab: 'Pale grab' },
  { title: 'a schuss on the Rime', place: 'the Rime', grab: 'Rime grab' },
  { title: 'a shred on the Hoar', place: 'the Hoar', grab: 'Hoar grab' },
];
let nameIdx = 0;
try { nameIdx = (parseInt(localStorage.getItem('pale.name') || '0', 10) || 0) % 3; localStorage.setItem('pale.name', String((nameIdx + 1) % 3)); } catch (e) { /* private mode */ }
if (params.has('name')) nameIdx = (parseInt(params.get('name'), 10) || 0) % 3;
const nameNow = () => NAMES[nameIdx];

// ---- Renderer, scene, camera ------------------------------------------------------
const canvas = document.getElementById('c');
const renderer = new THREE.WebGLRenderer({ canvas, antialias: true, preserveDrawingBuffer: params.has('test') });
renderer.setPixelRatio(Math.min(2, window.devicePixelRatio || 1));
renderer.outputColorSpace = THREE.SRGBColorSpace;
const scene = new THREE.Scene();
const camera = new THREE.PerspectiveCamera(70, 1, 0.3, 1400);
const atmos = ART.makeAtmosphere(scene);
const terrain = new (ART.Terrain || Terrain)(scene, ART);
if (TV) { camera.far = 5200; if (ART.powder) ART.powder.init(scene); }
const draw = TV && ART.makeRenderer ? ART.makeRenderer(renderer, scene, camera) : () => renderer.render(scene, camera);

function resize() {
  const w = window.innerWidth, h = window.innerHeight;
  renderer.setSize(w, h, false);
  camera.aspect = w / h;
  camera.updateProjectionMatrix();
}
addEventListener('resize', resize);
resize();

// ---- Actors -------------------------------------------------------------------------
const rider = new Rider();
const riderModel = ART.makeRider(renderer);
scene.add(riderModel);
scene.add(riderModel.userData.shadow);
const saucer = new Saucer();
const saucerModel = ART.makeSaucer();
scene.add(saucerModel);
const quarters = ART.makeQuarters(QUARTERS, height);
scene.add(quarters);

// ---- Creative extras: rime wisps and the Hoarwalker ----------------------------------------
const chainCount = new Map();
function wisps(dt) {
  for (const [id, w] of terrain.wisps) {
    ART.animateWisp(w.mesh, S.t);
    if (S.mode !== 'ride' || rider.mode === 'crash') continue;
    if (w.pos.distanceToSquared(rider.pos.clone().add(new THREE.Vector3(0, 1, 0))) < 2.4 * 2.4) {
      terrain.collected.add(id);
      w.mesh.parent && w.mesh.parent.remove(w.mesh);
      terrain.wisps.delete(id);
      S.score += 50 * S.combo;
      music.sfx('wisp', w.i);
      emitSpray(w.pos, rider.vel, 10, 3, 2);
      const c = (chainCount.get(w.chain) || 0) + 1;
      chainCount.set(w.chain, c);
      if (c === w.n) award('Wisp chain', 700, 'big');
    }
  }
}

const colossus = ART.makeColossus ? ART.makeColossus() : null;
if (colossus) { colossus.visible = false; scene.add(colossus); }
const walker = { on: false, t: 0, next: 50 + Math.random() * 40, side: 1 };
window.__paleWalker = walker;
function hoarwalker(dt) {
  if (!colossus) return;
  if (TV) TV.shoot(camera, dt);
  const focus = TV && TV.g.focus ? TV.g.focus : S.mode === 'ride' ? rider.pos : saucer.pos;
  walker.t += dt;
  if (!walker.on && walker.t > walker.next && (S.mode === 'ride' || S.mode === 'ufo')) {
    walker.on = true; walker.t = 0; walker.side = Math.random() < 0.5 ? -1 : 1;
    walker.z = focus.z + 60;
    pop('Something walks in the fog', 0, '');
  }
  if (!walker.on) { colossus.visible = false; return; }
  // It keeps pace beside you, about 120 m off, then turns away into the white.
  walker.z += Math.max(6, (S.mode === 'ride' ? rider.vel.z : saucer.vel.z) * 0.92) * dt;
  const { k } = valleyFrame(focus.x, walker.z);
  const off = (walker.off || 125) + Math.max(0, walker.t - 22) * 14;
  const x = valleyX(k, walker.side * off, walker.z);
  colossus.position.set(x, height(x, walker.z) - 2, walker.z);
  colossus.rotation.y = walker.side * -0.3;
  colossus.userData.walk(S.t);
  colossus.visible = true;
  if (walker.t > 32) { walker.on = false; walker.t = 0; walker.next = 70 + Math.random() * 60; colossus.visible = false; }
}

// ---- Particles ----------------------------------------------------------------------
function makePoints(n, kind) {
  const geo = new THREE.BufferGeometry();
  const pos = new Float32Array(n * 3);
  geo.setAttribute('position', new THREE.BufferAttribute(pos, 3));
  const pts = new THREE.Points(geo, ART.particleMaterial(kind));
  pts.frustumCulled = false;
  scene.add(pts);
  return { pts, pos, n };
}
const snow = makePoints(1800, 'snow');
for (let i = 0; i < snow.n; i++) { snow.pos[i * 3] = (Math.random() - 0.5) * 140; snow.pos[i * 3 + 1] = (Math.random() - 0.5) * 70; snow.pos[i * 3 + 2] = (Math.random() - 0.5) * 140; }
const spray = makePoints(500, 'spray');
const sprayV = new Float32Array(500 * 3), sprayLife = new Float32Array(500);
let sprayNext = 0;
for (let i = 0; i < 500; i++) spray.pos[i * 3 + 1] = -1e5;
// The avalanche: a rolling wall of soft powder puffs.
const ava = { pts: new THREE.Group(), puffs: [] };
scene.add(ava.pts);
const avaSeed = [];
for (let i = 0; i < 110; i++) {
  const p = ART.makeAvalanchePuff();
  const size = 12 + Math.random() * 16;
  p.scale.set(size, size, 1);
  ava.pts.add(p); ava.puffs.push(p);
  avaSeed.push({ l: Math.random() * 2 - 1, dz: -Math.random() * 45, y: Math.pow(Math.random(), 1.4) * 30, ph: Math.random() * 6.28 });
}
ava.pts.visible = false;

function emitSpray(p, v, count, spread, up) {
  if (TV && ART.powder) return ART.powder.burst(p, v, count, spread, up);
  for (let c = 0; c < count; c++) {
    const i = sprayNext; sprayNext = (sprayNext + 1) % 500;
    spray.pos[i * 3] = p.x + (Math.random() - 0.5) * 0.6;
    spray.pos[i * 3 + 1] = p.y + 0.1;
    spray.pos[i * 3 + 2] = p.z + (Math.random() - 0.5) * 0.6;
    sprayV[i * 3] = v.x * 0.3 + (Math.random() - 0.5) * spread;
    sprayV[i * 3 + 1] = up * (0.5 + Math.random());
    sprayV[i * 3 + 2] = v.z * 0.3 + (Math.random() - 0.5) * spread;
    sprayLife[i] = 0.6 + Math.random() * 0.6;
  }
}

// ---- Input (keyboard and gamepad; camera on I J K L, no mouse needed) ------------------
const keys = new Set(), pressed = new Set();
addEventListener('keydown', (e) => {
  if (['Space', 'ArrowUp', 'ArrowDown', 'ArrowLeft', 'ArrowRight', 'Tab'].includes(e.code)) e.preventDefault();
  if (!keys.has(e.code)) pressed.add(e.code);
  keys.add(e.code);
});
addEventListener('keyup', (e) => keys.delete(e.code));
addEventListener('blur', () => keys.clear());
const k = (...c) => c.some((x) => keys.has(x)) ? 1 : 0;
const kp = (...c) => c.some((x) => pressed.has(x));
let padPrev = [];
function readPad() {
  const pads = navigator.getGamepads ? navigator.getGamepads() : [];
  const gp = [...pads].find((p) => p && p.connected);
  if (!gp) return null;
  const b = gp.buttons.map((x) => x.value);
  const was = padPrev; padPrev = b;
  const dz = (v) => Math.abs(v) < 0.15 ? 0 : v;
  return { lx: dz(gp.axes[0]), ly: dz(gp.axes[1]), rx: dz(gp.axes[2] || 0), ry: dz(gp.axes[3] || 0), b, tap: (i) => b[i] > 0.5 && !(was[i] > 0.5) };
}

function gatherInput() {
  const g = readPad();
  const steerKb = k('KeyD', 'ArrowRight') - k('KeyA', 'ArrowLeft');
  const fwdKb = k('KeyW', 'ArrowUp') - k('KeyS', 'ArrowDown');
  const inp = {
    steer: steerKb + (g ? g.lx : 0),
    fwd: fwdKb + (g ? -g.ly : 0),
    tuck: Math.max(k('KeyW', 'ArrowUp'), g ? g.b[7] : 0, g ? Math.max(0, -g.ly) : 0),
    brake: Math.max(k('KeyS', 'ArrowDown'), g ? g.b[6] : 0),
    lift: k('KeyR') - k('KeyF') + (g ? (g.b[5] - g.b[4]) + (g.b[12] - g.b[13]) : 0),
    boost: k('ShiftLeft', 'ShiftRight') || (g && g.b[7] > 0.5) ? 1 : 0,
    grab: k('ShiftLeft', 'ShiftRight') || (g && (g.b[5] > 0.5 || g.b[4] > 0.5)) ? 1 : 0,
    jump: kp('Space') || (g && g.tap(0)),
    recall: kp('KeyE') || (g && g.tap(1)),
    gear: kp('KeyB') || (g && g.tap(2)),
    reset: kp('KeyR', 'Backspace') || (g && g.tap(3)),
    camYaw: k('KeyL') - k('KeyJ') + (g ? g.rx : 0),
    camPitch: k('KeyI') - k('KeyK') + (g ? -g.ry : 0),
    help: kp('KeyH'),
    mute: kp('KeyN'),
    pause: kp('KeyP', 'Escape') || (g && g.tap(9)),
    skip: kp('Enter', 'Space') || (g && g.tap(0)),
  };
  inp.steer = Math.max(-1, Math.min(1, inp.steer));
  inp.fwd = Math.max(-1, Math.min(1, inp.fwd));
  inp.lift = Math.max(-1, Math.min(1, inp.lift));
  return inp;
}

// ---- HUD ----------------------------------------------------------------------------
const $ = (id) => document.getElementById(id);
const hud = { place: $('place'), speed: $('speed'), alt: $('alt'), turn: $('turn'), score: $('score'), combo: $('combo'), feed: $('feed'), music: $('music'), warn: $('warn'), hint: $('hint'), flip: $('flipmsg'), gear: $('gear') };
function setText(el, t) { if (el && el.textContent !== t) el.textContent = t; }
function pop(text, pts, kind = '') {
  const d = document.createElement('div');
  d.className = 'pop ' + kind;
  d.textContent = pts ? `${text}  +${pts.toLocaleString()}` : text;
  hud.feed.prepend(d);
  setTimeout(() => d.classList.add('out'), 1800);
  setTimeout(() => d.remove(), 2600);
  while (hud.feed.children.length > 5) hud.feed.lastChild.remove();
}
const HINTS = {
  intro: 'Enter or Space to skip',
  ufo: 'W S fly · A D turn · R F climb and sink · Shift boost · Space drop out · B skis or board · I J K L look',
  ride: 'A D carve · W tuck · S brake · Space jump · in the air A D spin, W S flip, Shift grab · E call the saucer · I J K L look',
  pickup: 'Beaming up…',
};

// ---- Music ----------------------------------------------------------------------------
const music = new PaleMusic();
music.onChange((style, src) => setText(hud.music, src === 'cadence' ? `♪ Cadence: ${style}` : `♪ ${{ ufo: 'liquid drum and bass (chilled)', dnb: 'liquid drum and bass', metal: 'progressive metal' }[style]}`));

// ---- Game state -----------------------------------------------------------------------
const S = {
  mode: 'title',             // title, intro, ufo, ride, pickup
  t: 0, modeT: 0,
  paused: false,
  score: 0, combo: 1, comboT: 0,
  flipTarget: 0, flipAngle: 0, flipSecs: 7,
  cam: { yaw: 0, pitch: 0, idle: 0, dir: new THREE.Vector3(0, 0, 1) },
  av: null, avClock: 0, avNext: 40 + Math.random() * 30,
  gapFeature: null, bridgeSeen: new Set(), lastZ: 0,
  pickupT: 0,
};
window.__pale = { S, rider, saucer, music };

function setMode(m) {
  S.mode = m; S.modeT = 0;
  setText(hud.hint, HINTS[m] || '');
  document.body.dataset.mode = m;
}

// ---- Title screen -------------------------------------------------------------------
$('title-name').textContent = nameNow().title;
document.title = nameNow().title[0].toUpperCase() + nameNow().title.slice(1);
let chosenGear = 'ski';
for (const b of document.querySelectorAll('[data-gear]')) {
  b.addEventListener('click', () => { chosenGear = b.dataset.gear; for (const x of document.querySelectorAll('[data-gear]')) x.setAttribute('aria-pressed', String(x === b)); });
}
$('comfort').addEventListener('change', (e) => { S.flipSecs = { slow: 10, normal: 7, off: 0 }[e.target.value]; });
$('start').addEventListener('click', begin);
$('vol').addEventListener('input', (e) => music.setVolume(Number(e.target.value)));
function begin() {
  if (S.mode !== 'title') return;
  $('title').hidden = true;
  rider.setGear(chosenGear);
  riderModel.userData.setGear(chosenGear);
  music.start().catch(() => {});
  setMode('intro');
}

// ---- Start: the quarters ---------------------------------------------------------------
const Q = new THREE.Vector3(QUARTERS.x, QUARTERS.y, QUARTERS.z);
const padTop = Q.y + 1.0;
const door = new THREE.Vector3(Q.x - 1.4, padTop, Q.z);
const parked = new THREE.Vector3(Q.x + 4.5, padTop + 1.6, Q.z);
saucer.pos.copy(parked);
// The saucer lifts off and swings out over the first valley, ready to drop.
const launchTo = new THREE.Vector3(valleyX(0, 0, Q.z + 60), 0, Q.z + 60);
saucer.yaw = 0;
rider.pos.copy(door);
riderModel.visible = true;
saucerModel.userData.pilot.visible = false;

function intro(dt, inp) {
  const t = S.modeT;
  const walkEnd = 2.6, beamEnd = 4.2, liftEnd = 6.2;
  if (t < walkEnd) {
    const u = t / walkEnd;
    rider.pos.lerpVectors(door, new THREE.Vector3(parked.x, padTop, parked.z), u * 0.92);
    riderModel.position.copy(rider.pos);
    riderModel.quaternion.setFromAxisAngle(new THREE.Vector3(0, 1, 0), Math.PI / 2);
    riderModel.userData.animate(S.t, 0, 0, 3, true);
    riderModel.position.y += Math.abs(Math.sin(t * 9)) * 0.08;
    saucerModel.userData.update(S.t, false, 0);
  } else if (t < beamEnd) {
    const u = (t - walkEnd) / (beamEnd - walkEnd);
    riderModel.position.y = padTop + u * 1.4;
    riderModel.scale.setScalar(1 - u * 0.6);
    saucerModel.userData.update(S.t, true, 2);
    if (u > 0.95) { riderModel.visible = false; saucerModel.userData.pilot.visible = true; riderModel.scale.setScalar(1); }
  } else {
    const u = Math.min(1, (t - beamEnd) / (liftEnd - beamEnd));
    const e = u * u * (3 - 2 * u);
    saucer.pos.set(parked.x + (launchTo.x - parked.x) * e, parked.y + e * 30, parked.z + (launchTo.z - parked.z) * e);
    saucerModel.userData.update(S.t, false, 0);
  }
  saucer.apply(saucerModel);
  // Camera: start on the ledge looking at the door, then swing behind the saucer.
  const camA = new THREE.Vector3(Q.x + 14, padTop + 4, Q.z - 12);
  const camB = saucer.pos.clone().add(new THREE.Vector3(0, 7, -18));
  const swing = Math.min(1, Math.max(0, (t - 3.6) / 2.6));
  camera.position.lerpVectors(camA, camB, swing * swing * (3 - 2 * swing));
  camera.up.set(0, 1, 0);
  camera.lookAt(t < beamEnd ? rider.pos.clone().add(new THREE.Vector3(0, 1.5, 0)) : saucer.pos);
  if (t > liftEnd || (inp.skip && t > 0.3)) {
    riderModel.visible = false;
    saucerModel.userData.pilot.visible = true;
    riderModel.scale.setScalar(1);
    if (t <= liftEnd) saucer.pos.set(launchTo.x, parked.y + 30, launchTo.z);
    saucer.hoverAlt = saucer.pos.y - height(saucer.pos.x, saucer.pos.z);
    setMode('ufo');
    pop(`Welcome to ${nameNow().place}`, 0, 'big');
  }
}

// ---- Flight -----------------------------------------------------------------------------
function flipSign() { return Math.cos(S.flipAngle) < 0 ? -1 : 1; }

function ufo(dt, inp) {
  saucer.fly(dt, { throttle: inp.fwd, turn: inp.steer * flipSign(), lift: inp.lift, boost: inp.boost });
  saucer.apply(saucerModel);
  saucerModel.userData.update(S.t, false, 0);
  if (inp.gear) { chosenGear = chosenGear === 'ski' ? 'board' : 'ski'; rider.setGear(chosenGear); riderModel.userData.setGear(chosenGear); pop(`Now on ${rider.gear.name}`); }
  if (inp.jump && S.modeT > 0.4) {
    const fwd = saucer.forward;
    rider.dropFrom(saucer.pos.clone().add(new THREE.Vector3(0, -1.6, 0)), saucer.vel.clone().multiplyScalar(0.7), fwd);
    riderModel.visible = true;
    saucerModel.userData.pilot.visible = false;
    music.sfx('drop');
    S.lastZ = rider.pos.z;
    setMode('ride');
  }
  chaseCam(dt, saucer.pos, saucer.forward, 15, 5.5, inp, null);
}

// ---- Riding ------------------------------------------------------------------------------
function ride(dt, inp) {
  const sign = flipSign();
  const air = rider.mode === 'air';
  rider.step(dt, {
    steer: air ? 0 : inp.steer * sign,
    spin: air ? inp.steer * sign : 0,
    flip: air ? -inp.fwd : 0,
    tuck: air ? 0 : Math.max(0, inp.tuck),
    brake: air ? 0 : inp.brake,
    jump: inp.jump,
    grab: air && inp.grab,
  });
  if (inp.gear && rider.mode === 'ground') { rider.setGear(rider.gearKey === 'ski' ? 'board' : 'ski'); riderModel.userData.setGear(rider.gearKey); chosenGear = rider.gearKey; pop(`Now on ${rider.gear.name}`); }
  if (inp.reset && rider.mode !== 'crash') rider.respawn();
  handleEvents();
  checkTurn();
  avalanche(dt);
  gapsAndBridges();

  // Pose and model.
  const q = new THREE.Quaternion();
  rider.pose(q);
  riderModel.quaternion.copy(q);
  riderModel.position.copy(rider.pos);
  const crouch = rider.mode === 'air' ? 0.35 : Math.max(inp.tuck * 0.8, rider.carve * 0.25);
  riderModel.userData.animate(S.t, crouch, rider.mode === 'air' && inp.grab ? 1 : 0, rider.speed);
  placeShadow();

  // Spray from carving edges.
  if (TV && ART.powder) { ART.powder.ride(rider, dt); if (TV.g.pose) TV.g.pose(riderModel, rider, inp, dt); }
  else if (rider.mode === 'ground' && rider.surfaceKind === 'snow' && rider.speed > 4) {
    const n = Math.floor(rider.carve * Math.min(1, rider.speed / 15) * 6 + Math.random());
    if (n > 0) emitSpray(rider.pos, rider.vel, n, 3, 2.2);
  }

  // The saucer shadows you from above; E calls it down for a pickup.
  saucer.follow(dt, rider.pos, rider.vel);
  saucer.apply(saucerModel);
  saucerModel.userData.update(S.t, false, 0);
  if (inp.recall && rider.mode !== 'crash') { setMode('pickup'); music.sfx('beam'); }

  const inTube = rider.c.kind === 'tunnel' && rider.mode === 'ground';
  rideCam(dt, inp, inTube);
}

function pickup(dt, inp) {
  rider.vel.multiplyScalar(Math.exp(-3 * dt));
  if (rider.mode === 'ground' || rider.mode === 'air') rider.step(dt, { steer: 0, spin: 0, flip: 0, tuck: 0, brake: 1, jump: false, grab: false });
  rider.events.length = 0;
  const there = saucer.swoop(dt, rider.pos);
  saucer.apply(saucerModel);
  S.pickupT = there ? S.pickupT + dt : 0;
  const u = Math.min(1, S.pickupT / 1.3);
  saucerModel.userData.update(S.t, true, 9);
  const q = new THREE.Quaternion(); rider.pose(q);
  riderModel.quaternion.copy(q);
  riderModel.position.copy(rider.pos).add(new THREE.Vector3(0, u * 7.5, 0));
  riderModel.scale.setScalar(1 - u * 0.5);
  riderModel.userData.shadow.visible = u < 0.5;
  if (u >= 1) {
    riderModel.visible = false; riderModel.scale.setScalar(1);
    saucerModel.userData.pilot.visible = true;
    saucer.hoverAlt = 30;
    saucer.vel.set(0, 0, 0);
    S.av = null; ava.pts.visible = false;
    setMode('ufo');
  }
  chaseCam(dt, rider.pos.clone().add(new THREE.Vector3(0, 3, 0)), S.cam.dir, 14, 6, inp, null);
}

function placeShadow() {
  const sh = riderModel.userData.shadow;
  sh.visible = rider.mode !== 'rail';
  const c = rider.c;
  if (c.kind === 'tunnel' && rider.mode === 'ground') {
    sh.position.copy(rider.pos).addScaledVector(rider.n, 0.05);
    sh.quaternion.setFromUnitVectors(new THREE.Vector3(0, 0, 1), rider.n);
  } else {
    const h = height(rider.pos.x, rider.pos.z);
    const n = normalAt(rider.pos.x, rider.pos.z);
    sh.position.set(rider.pos.x, h + 0.06, rider.pos.z);
    sh.quaternion.setFromUnitVectors(new THREE.Vector3(0, 0, 1), new THREE.Vector3(...n));
    const above = rider.pos.y - h;
    sh.scale.setScalar(Math.max(0.3, 1 - above / 25));
    sh.material.opacity = Math.max(0.08, 0.38 - above / 60);
  }
}

// ---- Scoring ---------------------------------------------------------------------------------
function award(text, pts, kind) {
  const total = Math.round(pts * S.combo);
  S.score += total;
  pop(S.combo > 1 ? `${text} ×${S.combo}` : text, total, kind);
  S.combo = Math.min(8, S.combo + 1);
  S.comboT = 4;
}

function handleEvents() {
  for (const e of rider.events) {
    if (e.type === 'land') {
      const halfTurns = Math.round(e.spin / Math.PI);
      const flips = Math.round(Math.abs(e.flip) / (Math.PI * 2));
      const parts = [];
      let pts = 0;
      if (e.dropping) { parts.push('Saucer drop'); pts += 300; }
      if (halfTurns >= 1) { parts.push(String(halfTurns * 180)); pts += halfTurns * 180 * 2.2; }
      if (flips >= 1) { parts.push((flips > 1 ? ['', '', 'Double ', 'Triple '][Math.min(3, flips)] : '') + (e.flip > 0 ? 'Backflip' : 'Frontflip')); pts += flips * 650; }
      if (e.grab > 0.3) { parts.push(nameNow().grab); pts += 120 + e.grab * 250; }
      if (e.airTime > 1.6 && !e.dropping) { parts.push('Big air'); }
      pts += Math.max(0, e.airTime - 0.4) * (e.dropping ? 40 : 140);
      if (S.gapFeature && !crevasseInfo(rider.pos.x, rider.pos.z)) { parts.push('Crevasse gap'); pts += 500; }
      S.gapFeature = null;
      if (parts.length) {
        if (!e.clean) parts.push('(sketchy)');
        award(parts.join(' + '), pts * (e.clean ? 1.3 : 0.7), pts > 1400 ? 'big' : '');
        music.sfx(pts > 1400 ? 'big' : 'trick');
        if (pts > 1400) S.hype = 1;
      }
      music.sfx('land', Math.min(1, e.impact / 15));
      emitSpray(rider.pos, rider.vel, Math.min(40, 6 + Math.floor(e.impact * 1.5)), 5, 3.5);
    } else if (e.type === 'crash') {
      const why = { crevasse: 'Swallowed by the crevasse', avalanche: 'Buried by the avalanche', ice: 'Iced', impact: 'Wiped out', landing: 'Wiped out' }[e.why] || 'Wiped out';
      pop(why, 0, 'bad');
      S.combo = 1; S.gapFeature = null;
      music.sfx('crash');
      emitSpray(rider.pos, rider.vel, 40, 6, 4);
    } else if (e.type === 'rail-on') {
      music.sfx('grind');
    } else if (e.type === 'rail-off') {
      if (e.time > 0.25) award('Frozen falls grind', e.time * 450, '');
    } else if (e.type === 'tube-360') {
      award('Tunnel 360', 900, 'big'); music.sfx('big'); S.hype = 1;
    } else if (e.type === 'tube-out') {
      if (e.max > 2.2 && e.max < Math.PI * 2) award('Tunnel wallride', 250 + e.max * 60, '');
    } else if (e.type === 'respawn') {
      S.av = null; ava.pts.visible = false;
    }
  }
  rider.events.length = 0;
  S.comboT -= 1 / 60;
  if (S.comboT <= 0 && rider.mode === 'ground') S.combo = 1;
}

function gapsAndBridges() {
  const info = crevasseInfo(rider.pos.x, rider.pos.z);
  if (!info) return;
  if (rider.mode === 'air' && !info.bridged) S.gapFeature = info.f.id;
  if (rider.mode === 'ground' && info.bridged && !S.bridgeSeen.has(info.f.id)) {
    S.bridgeSeen.add(info.f.id);
    award('Ice bridge', 350, '');
  }
}

// ---- The Turn: at each bottom, the world slowly turns over ---------------------------------
function checkTurn() {
  const zt = nextTurnZ(S.lastZ);
  if (S.lastZ < zt && rider.pos.z >= zt) {
    nameIdx = (nameIdx + 1) % 3;
    if (S.flipSecs > 0) {
      S.flipTarget = S.flipTarget ? 0 : 1;
      setText(hud.flip, S.flipTarget ? `${capital(nameNow().place)} turns over` : `${capital(nameNow().place)} rights itself`);
      hud.flip.classList.add('on');
      setTimeout(() => hud.flip.classList.remove('on'), S.flipSecs * 1000);
    }
    award(`The Turn: welcome to ${nameNow().place}`, 1500, 'big');
    music.sfx('turn');
    setText(hud.place, nameNow().title);
  }
  S.lastZ = rider.pos.z;
}
const capital = (s) => s[0].toUpperCase() + s.slice(1);

function updateFlip(dt) {
  if (S.flipSecs <= 0) { S.flipTarget = 0; }
  const target = S.flipTarget * Math.PI;
  const rate = S.flipSecs > 0 ? Math.PI / S.flipSecs : Math.PI;
  // Ease in and out: speed follows a sine of progress so it starts and ends gently.
  const d = target - S.flipAngle;
  if (Math.abs(d) > 1e-4) {
    const prog = S.flipAngle / Math.PI;
    const ease = 0.25 + 1.5 * Math.sin(Math.PI * Math.min(1, Math.max(0, prog)));
    const stepA = Math.min(Math.abs(d), rate * ease * dt);
    S.flipAngle += Math.sign(d) * stepA;
  }
}

// ---- Avalanche -------------------------------------------------------------------------------
function avalanche(dt) {
  if (rider.mode === 'ground' && rider.speed > 8) S.avClock += dt;
  if (!S.av && S.avClock > S.avNext && hollowness(rider.pos.z + 200) < 0.01 && rider.mode !== 'crash') {
    const { k } = valleyFrame(rider.pos.x, rider.pos.z);
    S.av = { k, front: rider.pos.z - 110, speed: Math.max(16, rider.speed * 0.8), t: 0 };
    S.avClock = 0; S.avNext = 50 + Math.random() * 50;
    ava.pts.visible = true;
    music.sfx('warn');
    pop('Avalanche!', 0, 'bad');
  }
  const av = S.av;
  if (!av) { hud.warn.classList.remove('on'); return; }
  av.t += dt;
  av.speed = Math.min(44, av.speed + 1.25 * dt);
  av.front += av.speed * dt;
  const gap = rider.pos.z - av.front;
  setText(hud.warn, `Avalanche ${Math.max(0, Math.round(gap))} m behind`);
  hud.warn.classList.add('on');
  if (gap < 0 && rider.mode !== 'crash') { rider.crash('avalanche'); S.av = null; ava.pts.visible = false; return; }
  if (av.t > 34 || hollowness(rider.pos.z) > 0.3) {
    award('Outran the avalanche', 2500, 'big'); music.sfx('big');
    S.av = null; ava.pts.visible = false; return;
  }
  if (TV && ART.powder) return;
  // Draw the powder wall: puffs roll forward and boil upward.
  for (let i = 0; i < ava.puffs.length; i++) {
    const s = avaSeed[i];
    const z = av.front + s.dz + Math.sin(S.t * 2 + s.ph) * 2;
    const x = valleyX(av.k, s.l * 110, z);
    ava.puffs[i].position.set(x + Math.cos(S.t * 1.3 + s.ph) * 3,
      height(x, z) + 4 + s.y * (0.6 + 0.4 * Math.min(1, av.t / 3)) + Math.sin(S.t * 3 + s.ph) * 1.5, z);
    ava.puffs[i].material.rotation = S.t * 0.2;
  }
}

// ---- Cameras ---------------------------------------------------------------------------------
const tmpUp = new THREE.Vector3();
function lookCam(inp, dt) {
  const c = S.cam;
  if (inp.camYaw || inp.camPitch) {
    // Not inverted (Will: no inverted controls anywhere): L / stick right looks right, I / stick up
    // looks up. Once the world has turned over the screen is upside down, so both follow the screen.
    const s = flipSign();
    c.yaw -= inp.camYaw * s * 1.8 * dt;
    c.pitch = Math.max(-0.6, Math.min(1.1, c.pitch - inp.camPitch * s * 1.2 * dt));
    c.idle = 0;
  } else {
    c.idle += dt;
    if (c.idle > 1.6) { c.yaw *= Math.exp(-1.5 * dt); c.pitch *= Math.exp(-1.5 * dt); }
  }
}

function chaseCam(dt, target, dir, dist, hgt, inp, normal) {
  lookCam(inp, dt);
  const c = S.cam;
  const d = dir.clone().setY(0);
  if (d.lengthSq() < 1e-4) d.copy(c.dir);
  d.normalize();
  c.dir.lerp(d, Math.min(1, dt * 3)).normalize();
  const back = c.dir.clone().applyAxisAngle(new THREE.Vector3(0, 1, 0), c.yaw).multiplyScalar(-dist * Math.cos(c.pitch * 0.6));
  const want = target.clone().add(back).add(new THREE.Vector3(0, hgt + Math.sin(c.pitch) * dist * 0.7, 0));
  const g = height(want.x, want.z) + 1.5;
  if (want.y < g) want.y = g;
  camera.position.lerp(want, 1 - Math.exp(-dt * 5));
  const look = target.clone().addScaledVector(c.dir, 6);
  setCamUp(normal, look);
  camera.lookAt(look);
}

function rideCam(dt, inp, inTube) {
  lookCam(inp, dt);
  const c = S.cam;
  const v = rider.vel.clone();
  const horiz = v.clone().setY(0);
  const dir = horiz.lengthSq() > 4 ? horiz.normalize() : rider.fwd.clone().setY(0).normalize();
  c.dir.lerp(dir, Math.min(1, dt * (inTube ? 6 : 3))).normalize();
  const spd = rider.speed;
  let dist = inTube ? 5.5 : 7.5 + Math.min(6, spd * 0.12);
  let hgt = inTube ? 1.6 : 2.6 + Math.min(2.5, spd * 0.04);
  const back = c.dir.clone().applyAxisAngle(new THREE.Vector3(0, 1, 0), c.yaw).multiplyScalar(-dist * Math.cos(c.pitch * 0.6));
  const want = rider.pos.clone().add(back).add(new THREE.Vector3(0, hgt + Math.sin(c.pitch) * dist * 0.8, 0));
  if (inTube) {
    // Stay inside the ice tube.
    const f = rider.c.tunnel;
    const ax = new THREE.Vector3(...f.dir), a = new THREE.Vector3(...f.a);
    const s = want.clone().sub(a).dot(ax);
    const onAxis = a.clone().addScaledVector(ax, s);
    const r = want.clone().sub(onAxis);
    if (r.length() > f.R - 1.2) want.copy(onAxis).addScaledVector(r.normalize(), f.R - 1.2);
  } else {
    const g = height(want.x, want.z) + 1.3;
    if (want.y < g) want.y = g;
  }
  camera.position.lerp(want, 1 - Math.exp(-dt * (inTube ? 9 : 6)));
  // Shake near the avalanche.
  if (S.av) {
    const close = Math.max(0, 1 - (rider.pos.z - S.av.front) / 120);
    camera.position.x += (Math.random() - 0.5) * close * 0.5;
    camera.position.y += (Math.random() - 0.5) * close * 0.5;
  }
  const look = rider.pos.clone().add(new THREE.Vector3(0, 1.2, 0)).addScaledVector(c.dir, 5);
  setCamUp(inTube ? rider.n : null, look);
  camera.lookAt(look);
  camera.fov += ((70 + Math.min(24, spd * 0.5)) - camera.fov) * Math.min(1, dt * 2);
  camera.updateProjectionMatrix();
}

// Camera up: world up, leaning toward the tube wall you ride (for the 360 feel), then rolled by the Turn.
function setCamUp(normal, look) {
  tmpUp.set(0, 1, 0);
  if (normal) tmpUp.lerp(normal, 0.65).normalize();
  const fwd = look.clone().sub(camera.position).normalize();
  if (S.flipAngle > 1e-4) tmpUp.applyAxisAngle(fwd, S.flipAngle);
  camera.up.copy(tmpUp);
}

// ---- Frame -----------------------------------------------------------------------------------
let last = performance.now();
function frame(now) {
  const dt = Math.min(1 / 20, (now - last) / 1000);
  last = now;
  tick(dt);
  if (!params.has('test')) requestAnimationFrame(frame);
}

function tick(dt) {
  const inp = gatherInput();
  pressed.clear();
  if (inp.pause && S.mode !== 'title') { S.paused = !S.paused; $('paused').hidden = !S.paused; }
  if (inp.help) $('help').hidden = !$('help').hidden;
  if (inp.mute) { music.setEnabled(!music.enabled); pop(music.enabled ? 'Music on' : 'Music off'); }
  if (S.mode === 'title' && (inp.skip)) { begin(); return; }
  if (S.paused) { renderer.render(scene, camera); return; }
  if (TV) dt *= TV.g.slow === undefined ? 1 : TV.g.slow;       // slow motion, for the picture only
  S.t += dt; S.modeT += dt;
  S.hype = Math.max(0, (S.hype || 0) - dt * 0.15);

  if (S.mode === 'title') titleCam(dt);
  else if (S.mode === 'intro') intro(dt, inp);
  else if (S.mode === 'ufo') ufo(dt, inp);
  else if (S.mode === 'ride') ride(dt, inp);
  else if (S.mode === 'pickup') pickup(dt, inp);

  updateFlip(dt);
  wisps(dt);
  hoarwalker(dt);
  music.pulse = (music.pulse || 0) * Math.exp(-dt * 7);
  const focus = S.mode === 'ride' || S.mode === 'pickup' ? rider.pos : S.mode === 'ufo' ? saucer.pos : camera.position;
  terrain.update(focus);
  ART.update(S.t);
  atmos.update(S.t, camera.position, S.flipAngle / Math.PI, music.pulse || 0);
  if (TV && ART.powder) { ART.powder.avalanche(S.av, S.t, 0, valleyX); ART.powder.step(dt, camera, canvas.height); }
  else updateParticles(dt);
  updateHud();
  // Music director.
  music.setScene({ mode: S.mode === 'ride' ? 'ride' : S.mode === 'title' ? 'title' : 'ufo', speed: rider.speed, air: rider.mode === 'air' && rider.airTime > 0.35, avalanche: !!S.av, hype: S.hype || 0 });
  music.updateBeds({
    speed: S.mode === 'ride' ? rider.speed : S.mode === 'ufo' ? saucer.vel.length() * 0.4 : 0,
    carve: S.mode === 'ride' && rider.mode === 'ground' ? rider.carve : 0,
    rumble: S.av ? Math.max(0, 1 - (rider.pos.z - S.av.front) / 150) : 0,
    hum: S.mode === 'ufo' || S.mode === 'intro' || S.mode === 'pickup' ? 1 : 0.2,
  });
  draw(S.t);
}

function titleCam(dt) {
  const a = S.t * 0.05;
  camera.position.set(Q.x + Math.cos(a) * 60, Q.y + 18, Q.z + Math.sin(a) * 60);
  camera.up.set(0, 1, 0);
  camera.lookAt(Q.x, Q.y + 4, Q.z);
  saucer.apply(saucerModel);
  saucerModel.userData.update(S.t, false, 0);
  riderModel.visible = false;
}

function updateParticles(dt) {
  // Falling snow, wrapped into a box round the camera so it never runs out.
  const cp = camera.position;
  for (let i = 0; i < snow.n; i++) {
    let x = snow.pos[i * 3], y = snow.pos[i * 3 + 1], z = snow.pos[i * 3 + 2];
    y -= (2.5 + (i % 7) * 0.3) * dt; x += Math.sin(S.t * 0.3 + i) * 0.6 * dt;
    if (x - cp.x > 70) x -= 140; else if (x - cp.x < -70) x += 140;
    if (y - cp.y > 35) y -= 70; else if (y - cp.y < -35) y += 70;
    if (z - cp.z > 70) z -= 140; else if (z - cp.z < -70) z += 140;
    snow.pos[i * 3] = x; snow.pos[i * 3 + 1] = y; snow.pos[i * 3 + 2] = z;
  }
  snow.pts.geometry.attributes.position.needsUpdate = true;
  // Spray.
  for (let i = 0; i < 500; i++) {
    if (sprayLife[i] <= 0) continue;
    sprayLife[i] -= dt;
    sprayV[i * 3 + 1] -= 9 * dt;
    spray.pos[i * 3] += sprayV[i * 3] * dt;
    spray.pos[i * 3 + 1] += sprayV[i * 3 + 1] * dt;
    spray.pos[i * 3 + 2] += sprayV[i * 3 + 2] * dt;
    if (sprayLife[i] <= 0) spray.pos[i * 3 + 1] = -1e5;
  }
  spray.pts.geometry.attributes.position.needsUpdate = true;
}

function updateHud() {
  if (S.mode === 'title') return;
  const ridePos = S.mode === 'ride' || S.mode === 'pickup' ? rider.pos : saucer.pos;
  const spd = S.mode === 'ride' ? rider.speed : saucer.vel.length();
  setText(hud.place, nameNow().title);
  setText(hud.speed, `${Math.round(spd * 3.6)} km/h`);
  const above = Math.round(ridePos.y - height(ridePos.x, ridePos.z));
  setText(hud.alt, S.mode === 'ufo' ? `${above} m up` : rider.mode === 'air' ? `${Math.max(0, above)} m air` : rider.mode === 'rail' ? 'grinding' : rider.c.kind === 'tunnel' ? 'in the ice' : '');
  const toTurn = Math.round(nextTurnZ(ridePos.z) - ridePos.z);
  setText(hud.turn, `The Turn in ${toTurn >= 1000 ? (toTurn / 1000).toFixed(1) + ' km' : toTurn + ' m'}`);
  setText(hud.score, S.score.toLocaleString());
  setText(hud.combo, S.combo > 1 ? `×${S.combo}` : '');
  setText(hud.gear, S.mode === 'ride' || S.mode === 'ufo' ? (chosenGear === 'ski' ? 'Skis' : 'Snowboard') : '');
}

// Test hooks for headless checks: step the clock by hand.
window.__paleStep = (n = 1, dt = 1 / 60) => { for (let i = 0; i < n; i++) tick(dt); };
window.__paleKeys = { down: (c) => { pressed.add(c); keys.add(c); }, up: (c) => keys.delete(c) };
window.__paleCam = camera;
window.__paleRender = () => renderer.render(scene, camera);

// The Wander launcher's back key (M, or hold Start) leaves this world: quiet the music first.
addEventListener('wander:leaving', () => music.setEnabled(false));

setText(hud.place, nameNow().title);
if (TV) {
  // The run (watch-run.js) starts here instead of the title screen.
  snow.pts.visible = spray.pts.visible = false; ava.pts.visible = false; ava.pts.removeFromParent();
  $('title').hidden = true;
  TV.expose({
    THREE, S, ART, rider, riderModel, saucer, saucerModel, quarters, terrain, camera, scene, renderer, atmos, walker, Q, pad: { padTop, door, parked },
    setMode, begin, flipSign,
    gear(k) { chosenGear = k; rider.setGear(k); riderModel.userData.setGear(k); },
  });
  (window.__watchReady || (window.__watchReady = {})).go = true;
  dispatchEvent(new Event('pale:ready'));
}
requestAnimationFrame(frame);
