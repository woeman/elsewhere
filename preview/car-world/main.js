// The game loop: title, garage, drive. Wires the world, cars, input, sound, HUD and activities.
import * as THREE from 'three';
import { WORDS } from './words.js';
import { CATALOG, BAYS, byId } from './catalog.js';
import { makeWorld, ground, roadAt, PORTAL, ACTIVITIES, drawMap, HALF, SIZE, seasonBlend, LOW } from './world.js';
import { buildCar } from './carmodel.js';
import { Car } from './physics.js';
import { input, usingPad } from './input.js';
import { Sound } from './audio.js';
import { makeGarage } from './garage.js';
import { makeHall } from './hall.js';
import { LEGENDS, HALL_WORDS } from './legends.js';
import { GLTFLoader } from './vendor/GLTFLoader.js';

const $ = id => document.getElementById(id);
const SEASON_LEN = 2400; // metres of driving per season

// ---------------------------------------------------------------------------------------------
const renderer = new THREE.WebGLRenderer({ antialias: !LOW, powerPreference: 'high-performance', preserveDrawingBuffer: true });
// The driver: The Commuter (Elsewhere's warlock, the same model as the Unity game). He sits in
// whichever car is out and waits beside it in the garage. See preview/shared/commuter.js.
const driver = window.ElsewhereCommuter ? window.ElsewhereCommuter.create(THREE, GLTFLoader, { height: 1, renderer }) : null;
if (driver) driver.root.visible = false;
function seatDriver(model) {
  if (!driver) return;
  model.driverSeat.add(driver.root); driver.root.position.set(0, 0, 0); driver.root.rotation.set(0, 0, 0);
  driver.root.scale.setScalar(model.driverHeight);
}
function standDriverInGarage() {
  if (!driver || !garage) return;
  const bay = garage.bays[garage.state.bay]; if (!bay) return;
  if (driver.root.parent !== bay.g) bay.g.add(driver.root);
  driver.root.position.set(2.15, 0, -7.4); driver.root.rotation.set(0, -0.15, 0); driver.root.scale.setScalar(1.75);
}
renderer.setPixelRatio(Math.min(devicePixelRatio, LOW ? 1 : 1.75));
renderer.shadowMap.enabled = true;
renderer.shadowMap.type = THREE.PCFSoftShadowMap;
renderer.toneMapping = THREE.ACESFilmicToneMapping;
renderer.outputColorSpace = THREE.SRGBColorSpace;
$('stage').appendChild(renderer.domElement);

const scene = new THREE.Scene();
const camera = new THREE.PerspectiveCamera(62, 1, 0.3, 7000);
const sound = new Sound();

function resize() {
  const w = innerWidth, h = innerHeight;
  renderer.setSize(w, h);
  camera.aspect = w / h; camera.updateProjectionMatrix();
  if (garage) { garage.camera.aspect = w / h; garage.camera.updateProjectionMatrix(); }
  if (hall) { // frame the car right of centre so the info card on the left doesn't cover it
    hall.camera.aspect = w / h;
    if (w > 760) hall.camera.setViewOffset(w, h, -w * 0.14, 0, w, h); else hall.camera.clearViewOffset();
    hall.camera.updateProjectionMatrix();
  }
}
addEventListener('resize', resize);

const say = t => { $('loadmsg').textContent = t; };
const frame = () => new Promise(r => requestAnimationFrame(() => setTimeout(r, 0)));

// ---------------------------------------------------------------------------------------------
let world, garage, hall = null, car = null, carSpec = null;
let mode = 'title';
const state = {
  seasonT: 0.05, seasonTarget: null, camMode: 0, lookYaw: 0, lookPitch: 0, camYaw: 0, camPos: new THREE.Vector3(), camInit: false,
  lights: false, lightsAuto: true, photo: false, map: false, leftPortal: false, distance: 0,
  chain: 0, chainKind: '', chainIdle: 0, total: 0, lastPlace: '', placeT: 0,
  trapCool: {}, jump: null, driftZone: null, lastSafe: null, safeT: 0,
};
let bests = {};
try { bests = JSON.parse(localStorage.getItem('braes.bests') || '{}'); } catch { bests = {}; }
const saveBests = () => { try { localStorage.setItem('braes.bests', JSON.stringify(bests)); } catch { /* */ } };
try { const s = JSON.parse(localStorage.getItem('braes.season') || 'null'); if (typeof s === 'number') state.seasonT = s; } catch { /* */ }

async function boot() {
  $('title-name').textContent = WORDS.activity;
  $('title-tag').textContent = WORDS.tagline;
  say('Raising the Highlands, cutting the cliffs, laying the roads…');
  await frame();
  const t0 = performance.now();
  world = makeWorld(scene, renderer);
  world.applySeason(state.seasonT);
  say('Opening the garage…');
  await frame();
  garage = await makeGarage(renderer, sound);
  garage.state.onChange = renderGarageUI;
  resize();
  // warm up shaders so the first drive doesn't hitch
  camera.position.set(PORTAL.x, 120, PORTAL.z + 200); camera.lookAt(PORTAL.x, 40, PORTAL.z);
  renderer.compile(scene, camera);
  renderer.compile(garage.scene, garage.camera);
  console.log('world built in', Math.round(performance.now() - t0), 'ms');
  drawMap($('mapimg'));
  $('loading').classList.add('done');
  $('title').classList.add('show');
  mode = 'title';
  requestAnimationFrame(loop);
  window.__braes = { get car() { return car; }, get mode() { return mode; }, get hall() { return hall; }, enterHall, state, world, garage, input, startDrive, enterGarage, sim(seconds, inp) { // test hook: step physics at a fixed 60 Hz without the render loop
      const I = { steer: 0, throttle: 0, brake: 0, handbrake: false, analog: true, ...inp };
      for (let k = 0; k < Math.round(seconds * 60); k++) { car._thr = I.throttle; car.step(1 / 60, I, { frozen: world.isFrozen(), winter: winterness() }); }
      return { pos: car.pos.toArray().map(v => +v.toFixed(1)), mph: Math.round(mph(car.speed)), grounded: car.grounded, gear: car.gear, upY: +new THREE.Vector3(0, 1, 0).applyQuaternion(car.q).y.toFixed(2), drift: +car.drift.toFixed(2), heading: +car.heading().toFixed(2), comp: car.wheels.map(w => +w.comp.toFixed(2)) };
    }, view(road, f, season, cam = 0) { // test hook: put the car on a road and look
      const r = world.roads ? null : null;
      return import('./world.js').then(w => { const rd = w.roads.find(q => q.id === road); const i = Math.round(f * (rd.n - 1)); const j = Math.min(rd.n - 1, i + 1);
        const x = rd.xs[i], z = rd.zs[i]; const h = Math.atan2(rd.xs[j] - x, rd.zs[j] - z);
        car.place(x, ground(x, z).y, z, h); for (let k = 0; k < 30; k++) car.step(1 / 60, { steer: 0, throttle: 0, brake: 1, handbrake: true }, { frozen: world.isFrozen(), winter: winterness() });
        if (season != null) { state.seasonT = season; } state.camMode = cam; state.camInit = false; return [x, z]; });
    }, setSeason: (t) => { state.seasonT = t; world.applySeason(t); }, renderer, scene, camera };
}

// ---------------------------------------------------------------------------------------------
// Garage UI
// ---------------------------------------------------------------------------------------------
const STAT = {
  Speed: c => c.top / 345,
  Accel: c => Math.min(1, (c.power / c.mass) * 75),
  Grip: c => Math.min(1, c.grip * 0.62 + c.downforce * 0.25),
  Gravel: c => Math.min(1, c.dirtGrip * 0.95 + c.susp * 0.1 - 0.15),
  Drift: c => Math.min(1, c.slide * 0.75 + c.drive * 0.25),
};
function renderGarageUI() {
  if (!garage) return;
  const gs = garage.state, bay = garage.bays[gs.bay];
  const c = bay.cars[bay.index];
  $('tabs').innerHTML = BAYS.map((b, i) => `<button class="tab${i === gs.bay ? ' on' : ''}" data-bay="${i}">${WORDS.classes[b].name}</button>`).join('')
    + `<button class="tab hall" id="hall-tab">${HALL_WORDS.enter} →</button>`;
  $('tabs').querySelectorAll('button[data-bay]').forEach(b => b.onclick = () => { garage.selectBay(+b.dataset.bay); });
  $('hall-tab').onclick = () => { if (mode === 'garage') enterHall(); };
  $('car-name').textContent = c.name;
  $('car-meta').textContent = `${c.year} · ${WORDS.classes[c.bay].name} · ${bay.index + 1} of ${bay.cars.length}`;
  $('car-blurb').textContent = WORDS.classes[c.bay].blurb;
  $('stats').innerHTML = Object.entries(STAT).map(([k, f]) => `<div class="stat"><span>${k}</span><i><b style="width:${Math.round(Math.max(0.08, f(c)) * 100)}%"></b></i></div>`).join('');
  hints();
}
function hints() {
  const pad = usingPad;
  if (mode === 'garage') $('ghint').innerHTML = pad
    ? '<kbd>◀ ▶</kbd> bay &nbsp; <kbd>▲ ▼</kbd> swap car &nbsp; <kbd>A</kbd> drive out &nbsp; <kbd>Y</kbd> Rally Hall &nbsp; <kbd>R-stick</kbd> look'
    : '<kbd>A</kbd><kbd>D</kbd> bay &nbsp; <kbd>W</kbd><kbd>S</kbd> swap car &nbsp; <kbd>Enter</kbd> drive out &nbsp; <kbd>E</kbd> Rally Hall &nbsp; <kbd>I J K L</kbd> look';
  if (mode === 'hall') $('hhint').innerHTML = pad
    ? '<kbd>◀ ▶</kbd> next car &nbsp; <kbd>▲ ▼</kbd> skip two &nbsp; <kbd>R-stick</kbd> look round it &nbsp; <kbd>A</kbd> take it out &nbsp; <kbd>B</kbd> back to the garage'
    : '<kbd>A</kbd><kbd>D</kbd> next car &nbsp; <kbd>W</kbd><kbd>S</kbd> skip two &nbsp; <kbd>I J K L</kbd> look round it &nbsp; <kbd>Enter</kbd> take it out &nbsp; <kbd>Esc</kbd> back to the garage';
}
$('swap-up').onclick = () => garage?.swapCar(-1);
$('swap-down').onclick = () => garage?.swapCar(1);
$('drive-btn').onclick = () => { if (mode === 'garage') goDrive(); };

function enterGarage() {
  mode = 'garage';
  garage.enter();
  document.body.dataset.mode = 'garage';
  renderGarageUI();
  sound.setEngine(null);
  if (car) { scene.remove(car.model.group); car.model.dispose(); car = null; }
  sound.cue('garage');
}
function goDrive() {
  mode = 'leaving';
  document.body.dataset.mode = 'leaving';
  sound.setEngine(garage.current().sound);
  garage.driveOut((spec) => { flash(() => startDrive(spec.id)); });
}

// ---------------------------------------------------------------------------------------------
// The Rally Hall (hall.js): built the first time you walk in
// ---------------------------------------------------------------------------------------------
function renderHallUI() {
  if (!hall) return;
  const i = hall.state.index, c = LEGENDS[i];
  $('hall-name').textContent = c.name;
  $('hall-meta').textContent = `${c.year} · ${c.team}`;
  $('hall-crew').textContent = c.crew;
  $('hall-feat').textContent = c.feat;
  $('hall-stats').innerHTML = Object.entries(STAT).map(([k, f]) => `<div class="stat"><span>${k}</span><i><b style="width:${Math.round(Math.max(0.08, f(c)) * 100)}%"></b></i></div>`).join('');
  $('hall-strip').innerHTML = LEGENDS.map((l, k) => `<button class="${k === i ? 'on' : ''}" data-i="${k}" title="${l.year} ${l.name}">${String(l.year).slice(2)}</button>`).join('');
  $('hall-strip').querySelectorAll('button').forEach(b => b.onclick = () => hall.select(+b.dataset.i));
  hints();
}
$('hall-drive').onclick = () => { if (mode === 'hall') hallDrive(); };
$('hall-back').onclick = () => { if (mode === 'hall') leaveHall(); };

async function enterHall() {
  mode = 'entering';
  const f = $('flash'); f.classList.add('on');
  await new Promise(r => setTimeout(r, 380));
  if (!hall) {
    hall = await makeHall(renderer);
    hall.state.onChange = renderHallUI;
    resize();
    renderer.compile(hall.scene, hall.camera);
  }
  hall.enter();
  sound.recordPlayer(false);
  mode = 'hall'; document.body.dataset.mode = 'hall';
  renderHallUI();
  sound.cue('hall');
  setTimeout(() => f.classList.remove('on'), 120);
}
function leaveHall() { mode = 'entering'; flash(() => enterGarage()); }
function hallDrive() {
  const spec = hall.current();
  mode = 'entering';
  flash(() => startDrive(spec.id));
}

function flash(mid) {
  const f = $('flash'); f.classList.add('on');
  setTimeout(() => { mid(); setTimeout(() => f.classList.remove('on'), 120); }, 380);
}

// ---------------------------------------------------------------------------------------------
// Driving
// ---------------------------------------------------------------------------------------------
function startDrive(id) {
  carSpec = byId[id];
  if (car) { scene.remove(car.model.group); car.model.dispose(); }
  const model = buildCar(id);
  scene.add(model.group);
  seatDriver(model);
  car = new Car(model, carSpec);
  // start on the road beside the portal lay-by, pointing along the road
  const q = roadAt(PORTAL.x, PORTAL.z, 80);
  const x = q.road.xs[q.i], z = q.road.zs[q.i];
  const h = Math.atan2(q.tx, q.tz);
  car.place(x, ground(x, z).y, z, h);
  state.camInit = false; state.leftPortal = false; state.lookYaw = 0; state.lookPitch = 0;
  state.lastSafe = { x, z, h };
  mode = 'drive'; document.body.dataset.mode = 'drive';
  sound.setEngine(carSpec.sound);
  toast(WORDS.world.replace(/^the /, 'The '), `${carSpec.name} · ${WORDS.seasons[seasonBlend(state.seasonT).index]}`);
  sound.cue('drive', { season: WORDS.seasons[seasonBlend(state.seasonT).index] });
  updateLightsAuto();
}

function resetToRoad(msg = WORDS.hud.reset) {
  const p = car.pos;
  const q = roadAt(p.x, p.z, 200);
  let x, z, h;
  if (q.road) {
    const r = q.road, i = q.i;
    x = r.xs[i]; z = r.zs[i];
    h = Math.atan2(q.tx, q.tz);
    const f = car.forward(new THREE.Vector3());
    if (Math.sin(h) * f.x + Math.cos(h) * f.z < 0) h += Math.PI;
  } else ({ x, z, h } = state.lastSafe);
  car.place(x, ground(x, z).y, z, h);
  breakChain();
  toast(msg, '');
}

function updateLightsAuto() {
  if (!state.lightsAuto) return;
  const { A, B, f } = seasonBlend(state.seasonT);
  state.lights = (A.sun.elev * (1 - f) + B.sun.elev * f) < 0.36;
}

const tmpV = new THREE.Vector3(), tmpF = new THREE.Vector3(), camTarget = new THREE.Vector3(), lookAt = new THREE.Vector3();
const CAMS = [
  { name: 'Chase', dist: 6.2, height: 1.9, look: 1.0, fov: 62 },
  { name: 'Far chase', dist: 9.5, height: 3.0, look: 1.1, fov: 60 },
  { name: 'Hood', hood: true, fov: 72 },
  { name: 'Bumper', bumper: true, fov: 74 },
];

function driveCamera(dt) {
  const cam = CAMS[state.camMode];
  const p = car.model.group.position;
  const heading = car.heading();
  const sp = car.speed;
  // follow the heading with a little lag; when sliding, follow the velocity a little
  let target = heading;
  if (sp > 6) {
    const vh = Math.atan2(car.vel.x, car.vel.z);
    const d = Math.atan2(Math.sin(vh - heading), Math.cos(vh - heading));
    if (Math.abs(d) < 1.6) target = heading + d * 0.35;
  }
  if (!state.camInit) { state.camYaw = target; }
  const dy = Math.atan2(Math.sin(target - state.camYaw), Math.cos(target - state.camYaw));
  state.camYaw += dy * Math.min(1, dt * (car.air > 0.2 ? 1.5 : 5));
  // look around with I/J/K/L or the right stick, springs back when released (photo mode keeps it)
  const lx = input.lookX, ly = input.lookY;
  if (lx || ly) { state.lookYaw -= lx * dt * 2.4; state.lookPitch = Math.max(-0.35, Math.min(1.1, state.lookPitch + ly * dt * 1.6)); } // I / stick up looks up
  else if (!state.photo) { state.lookYaw *= 1 - Math.min(1, dt * 3); state.lookPitch *= 1 - Math.min(1, dt * 3); }
  const back = input.lookBack ? Math.PI : 0;
  const yaw = state.camYaw + state.lookYaw + back;
  camera.fov += ((cam.fov + Math.min(14, sp * 0.16)) - camera.fov) * Math.min(1, dt * 3);
  camera.updateProjectionMatrix();
  if (cam.hood || cam.bumper) {
    const off = cam.hood ? new THREE.Vector3(0, 1.32, 0.2) : new THREE.Vector3(0, 0.62, car.model.spec.length / 2 + 0.1);
    camera.position.copy(off).applyQuaternion(car.q).add(p);
    tmpF.set(Math.sin(state.lookYaw + back), -0.04 - state.lookPitch * 0.3, Math.cos(state.lookYaw + back)).applyQuaternion(car.q);
    camera.up.set(0, 1, 0).applyQuaternion(car.q).lerp(new THREE.Vector3(0, 1, 0), 0.6);
    camera.lookAt(lookAt.copy(camera.position).add(tmpF));
    state.camInit = true;
    return;
  }
  camera.up.set(0, 1, 0);
  const dist = cam.dist * (state.photo ? 1.3 : 1) + Math.min(2.5, sp * 0.03);
  const pitch = 0.18 + state.lookPitch;
  camTarget.set(p.x - Math.sin(yaw) * dist * Math.cos(pitch), p.y + cam.height + Math.sin(pitch) * dist * 0.6, p.z - Math.cos(yaw) * dist * Math.cos(pitch));
  const gy = ground(camTarget.x, camTarget.z).y + 0.7;
  if (camTarget.y < gy) camTarget.y = gy;
  if (!state.camInit) { state.camPos.copy(camTarget); state.camInit = true; }
  state.camPos.lerp(camTarget, Math.min(1, dt * 10));
  camera.position.copy(state.camPos);
  // a whisper of shake at high speed and on rough ground
  const shake = Math.max(0, sp - 45) * 0.0009 + (car.wheels.some(w => w.contact && w.surface === 'gravel') ? sp * 0.0004 : 0);
  if (shake && !state.photo) camera.position.add(tmpV.set((Math.random() - 0.5) * shake, (Math.random() - 0.5) * shake, 0));
  lookAt.set(p.x, p.y + cam.look + Math.max(0, -state.lookPitch) * 10, p.z);
  camera.lookAt(lookAt);
}

// ---------------------------------------------------------------------------------------------
// Activities: speed traps, danger signs, drift zones, skill chains, places
// ---------------------------------------------------------------------------------------------
const mph = v => v * 2.23694;
function toast(title, sub, kind = '') {
  const el = document.createElement('div'); el.className = `toast ${kind}`;
  el.innerHTML = `<b></b><span></span>`; el.querySelector('b').textContent = title; el.querySelector('span').textContent = sub;
  $('toasts').appendChild(el);
  setTimeout(() => el.classList.add('out'), 3200);
  setTimeout(() => el.remove(), 3900);
  while ($('toasts').children.length > 3) $('toasts').firstChild.remove();
}
function addSkill(kind, pts) {
  state.chain += pts; state.chainIdle = 0;
  if (!state.chainKind.includes(kind)) state.chainKind = state.chainKind ? `${state.chainKind} + ${kind}` : kind;
}
function bankChain() {
  if (state.chain > 150) {
    state.total += Math.round(state.chain);
    toast(`+${Math.round(state.chain).toLocaleString()} skill`, state.chainKind, 'skill');
    sound.chime(true);
  }
  state.chain = 0; state.chainKind = '';
}
function breakChain() { if (state.chain > 150) toast('Chain broken', `${Math.round(state.chain).toLocaleString()} lost`, 'bad'); state.chain = 0; state.chainKind = ''; }

let prevHits = 0;
function activities(dt) {
  const p = car.pos, sp = car.speed;
  // skill: drifts and air
  if (car.grounded >= 2 && Math.abs(car.drift) > 0.3 && sp > 9) addSkill('Drift', dt * sp * Math.abs(car.drift) * 14);
  else if (car.air > 0.45) addSkill('Air', dt * 260);
  else state.chainIdle += dt;
  if (state.chainIdle > 1.6 && state.chain > 0) bankChain();
  if (car.hits !== prevHits) { if (car.lastHit > 5) { breakChain(); input.rumble(Math.min(1, car.lastHit / 15), 180); sound.thump(car.lastHit / 10); } prevHits = car.hits; }
  if (car.landed) { if (car.landed > 0.5) { input.rumble(0.5, 140); sound.thump(0.6); } car.landed = 0; }

  for (const a of ACTIVITIES) {
    const d = Math.hypot(p.x - a.x, p.z - a.z);
    if (a.kind === 'trap') {
      const cool = state.trapCool[a.name] || 0;
      if (d < 11 && performance.now() > cool) {
        state.trapCool[a.name] = performance.now() + 6000;
        const v = Math.round(mph(sp));
        const best = bests['trap:' + a.name] || 0;
        if (v > best) { bests['trap:' + a.name] = v; saveBests(); }
        toast(`${WORDS.hud.speedTrap} · ${v} mph`, `${a.name} · ${WORDS.hud.best} ${Math.max(v, best)} mph${v > best && best ? ' · new best' : ''}`, 'trap');
        sound.chime(v > best);
      }
    } else if (a.kind === 'danger') {
      if (!state.jump && car.air > 0.05 && car.air < 0.2 && d < 70) state.jump = { a, x: p.x, z: p.z };
    } else if (a.kind === 'drift') {
      const q = roadAt(p.x, p.z, 12);
      const inside = q.road === a.r && q.i >= a.i0 && q.i <= a.i1;
      if (inside && !state.driftZone) { state.driftZone = { a, pts: 0 }; toast(`${WORDS.hud.driftZone}`, a.name, 'trap'); }
      if (state.driftZone?.a === a) {
        if (Math.abs(car.drift) > 0.25 && sp > 8 && car.grounded >= 2) state.driftZone.pts += dt * sp * Math.abs(car.drift) * 20;
        if (!inside && q.road) {
          const pts = Math.round(state.driftZone.pts);
          const best = bests['drift:' + a.name] || 0;
          if (pts > best) { bests['drift:' + a.name] = pts; saveBests(); }
          toast(`${WORDS.hud.driftZone} · ${pts.toLocaleString()} pts`, `${a.name} · ${WORDS.hud.best} ${Math.max(pts, best).toLocaleString()}`, 'trap');
          state.driftZone = null;
        }
      }
    }
  }
  if (state.jump && car.grounded >= 3 && car.air === 0) {
    const j = state.jump; state.jump = null;
    const m = Math.round(Math.hypot(p.x - j.x, p.z - j.z));
    if (m > 12) {
      const best = bests['danger:' + j.a.name] || 0;
      if (m > best) { bests['danger:' + j.a.name] = m; saveBests(); }
      toast(`${WORDS.hud.dangerSign} · ${m} m`, `${j.a.name} · ${WORDS.hud.best} ${Math.max(m, best)} m`, 'trap');
      sound.chime(m > best);
    }
  }
  if (state.jump && car.air === 0 && car.grounded >= 3) state.jump = null;

  // place names
  state.placeT -= dt;
  if (state.placeT <= 0) {
    state.placeT = 1;
    for (const pl of WORDS.places) {
      if (Math.hypot(p.x - pl.x, p.z - pl.z) < 220 && state.lastPlace !== pl.name) { state.lastPlace = pl.name; toast(pl.name, '', 'place'); break; }
    }
  }
  // remember a safe spot on the road
  state.safeT -= dt;
  if (state.safeT <= 0 && car.grounded === 4) {
    state.safeT = 1;
    const q = roadAt(p.x, p.z, 8);
    if (q.road && q.d < q.road.half) state.lastSafe = { x: p.x, z: p.z, h: car.heading() };
  }
  // back through the portal to the garage
  const dp = Math.hypot(p.x - PORTAL.x, p.z - PORTAL.z);
  if (dp > 40) state.leftPortal = true;
  if (state.leftPortal && dp < 4.5) { state.leftPortal = false; flash(() => enterGarage()); }
}

// ---------------------------------------------------------------------------------------------
// HUD
// ---------------------------------------------------------------------------------------------
const mini = $('minimap'), mctx = mini.getContext('2d'), mapImg = $('mapimg');
function hud() {
  const v = Math.round(mph(car.speed));
  $('spd').textContent = v;
  $('gear').textContent = car.reverse ? 'R' : car.speed < 0.5 && car._thr < 0.05 ? 'N' : car.gear;
  $('rpm').style.width = `${Math.min(100, (car.rpm / 8000) * 100)}%`;
  $('rpm').classList.toggle('red', car.rpm > 7000);
  const { A, B, f, index } = seasonBlend(state.seasonT);
  const frac = state.seasonT - Math.floor(state.seasonT);
  $('season-name').textContent = WORDS.seasons[index];
  $('season-bar').style.width = `${Math.round(frac * 100)}%`;
  $('season-next').textContent = WORDS.seasons[(Math.floor(state.seasonT) + 1) % 4];
  $('chain').classList.toggle('on', state.chain > 60);
  $('chain-n').textContent = Math.round(state.chain).toLocaleString();
  $('chain-k').textContent = state.chainKind;
  $('total').textContent = state.total.toLocaleString();
  // minimap: north-up relief, rotated to the car's heading
  const S = mini.width, h = car.heading();
  const px = (car.pos.x + HALF) / SIZE * mapImg.width, pz = (car.pos.z + HALF) / SIZE * mapImg.height;
  const zoom = 2.2;
  mctx.save();
  mctx.clearRect(0, 0, S, S);
  mctx.beginPath(); mctx.arc(S / 2, S / 2, S / 2 - 2, 0, 7); mctx.clip();
  mctx.translate(S / 2, S / 2); mctx.rotate(h + Math.PI); mctx.scale(zoom, zoom);
  mctx.drawImage(mapImg, -px, -pz);
  for (const a of ACTIVITIES) {
    const ax = (a.x + HALF) / SIZE * mapImg.width - px, az = (a.z + HALF) / SIZE * mapImg.height - pz;
    mctx.fillStyle = a.kind === 'trap' ? '#ffd23a' : a.kind === 'danger' ? '#ff7a2a' : '#c77dff';
    mctx.beginPath(); mctx.arc(ax, az, 3.2 / zoom * 1.6, 0, 7); mctx.fill();
  }
  const gx = (PORTAL.x + HALF) / SIZE * mapImg.width - px, gz = (PORTAL.z + HALF) / SIZE * mapImg.height - pz;
  mctx.fillStyle = '#7cf3ff'; mctx.beginPath(); mctx.arc(gx, gz, 5.5 / zoom, 0, 7); mctx.fill();
  mctx.restore();
  mctx.fillStyle = '#fff'; mctx.beginPath(); mctx.moveTo(S / 2, S / 2 - 8); mctx.lineTo(S / 2 + 6, S / 2 + 6); mctx.lineTo(S / 2, S / 2 + 2); mctx.lineTo(S / 2 - 6, S / 2 + 6); mctx.closePath(); mctx.fill();
  if (state.map) {
    const big = $('bigmap'), bc = big.getContext('2d');
    bc.drawImage(mapImg, 0, 0, big.width, big.height);
    const sx = big.width / SIZE;
    for (const a of ACTIVITIES) { bc.fillStyle = a.kind === 'trap' ? '#ffd23a' : a.kind === 'danger' ? '#ff7a2a' : '#c77dff'; bc.beginPath(); bc.arc((a.x + HALF) * sx, (a.z + HALF) * sx, 6, 0, 7); bc.fill(); }
    bc.fillStyle = '#7cf3ff'; bc.beginPath(); bc.arc((PORTAL.x + HALF) * sx, (PORTAL.z + HALF) * sx, 8, 0, 7); bc.fill();
    bc.save(); bc.translate((car.pos.x + HALF) * sx, (car.pos.z + HALF) * sx); bc.rotate(-h + Math.PI);
    bc.fillStyle = '#fff'; bc.strokeStyle = '#111'; bc.lineWidth = 2; bc.beginPath(); bc.moveTo(0, -12); bc.lineTo(9, 9); bc.lineTo(0, 4); bc.lineTo(-9, 9); bc.closePath(); bc.fill(); bc.stroke(); bc.restore();
    bc.font = '600 15px "Barlow Condensed", sans-serif'; bc.fillStyle = '#fff'; bc.textAlign = 'center';
    for (const pl of WORDS.places) { const x = (pl.x + HALF) * sx, y = (pl.z + HALF) * sx; bc.lineWidth = 3; bc.strokeStyle = 'rgba(0,0,0,0.6)'; bc.strokeText(pl.name, x, y - 10); bc.fillText(pl.name, x, y - 10); }
  }
}

// ---------------------------------------------------------------------------------------------
// Pause menu
// ---------------------------------------------------------------------------------------------
const PAUSE = [
  { label: 'Keep driving', act: () => closePause() },
  { label: 'Turn the season', act: () => { turnSeason(); closePause(); } },
  { label: 'Back to the garage', act: () => { closePause(); flash(() => enterGarage()); } },
  { label: 'Back on the road', act: () => { closePause(); resetToRoad(); } },
  { label: 'Photo mode', act: () => { closePause(); togglePhoto(); } },
];
let pauseSel = 0;
function openPause() { mode = 'pause'; document.body.dataset.mode = 'pause'; pauseSel = 0; drawPause(); }
function closePause() { mode = 'drive'; document.body.dataset.mode = 'drive'; }
function drawPause() {
  $('pause-list').innerHTML = PAUSE.map((p, i) => `<button class="${i === pauseSel ? 'on' : ''}" data-i="${i}">${p.label}</button>`).join('');
  $('pause-list').querySelectorAll('button').forEach(b => b.onclick = () => PAUSE[+b.dataset.i].act());
}
function turnSeason() {
  state.seasonTarget = Math.floor(state.seasonT) + 1.0;
  toast(WORDS.hud.seasonTurns, WORDS.seasons[Math.floor(state.seasonTarget) % 4]);
}
function togglePhoto() { state.photo = !state.photo; document.body.classList.toggle('photo', state.photo); }

// ---------------------------------------------------------------------------------------------
let last = performance.now();
let seasonIdx = -1;
function loop(now) {
  const dt = Math.min(1 / 30, (now - last) / 1000); last = now;
  input.poll(dt);
  if (input.pressed('help')) document.body.classList.toggle('help');

  if (mode === 'title') {
    if (input.pressed('ok') || input.pressed('pause') || anyKey) { anyKey = false; sound.start(); $('title').classList.remove('show'); enterGarage(); }
    garage.update(dt, input);
    renderer.render(garage.scene, garage.camera);
  } else if (mode === 'garage' || mode === 'leaving') {
    if (mode === 'garage' && input.pressed('ok')) goDrive();
    else if (mode === 'garage' && input.pressed('hall')) enterHall();
    garage.update(dt, input);
    if (driver) { standDriverInGarage(); driver.root.visible = driver.ready && mode === 'garage'; driver.update(dt, { speed: 0 }); }
    sound.update(null, dt, false);
    renderer.render(garage.scene, garage.camera);
  } else if (mode === 'hall' || (mode === 'entering' && hall && document.body.dataset.mode === 'hall')) {
    if (mode === 'hall') {
      if (input.pressed('ok')) hallDrive();
      else if (input.pressed('back') || input.pressed('pause')) leaveHall();
    }
    hall.update(dt, input, mode === 'hall');
    sound.update(null, dt, false);
    renderer.render(hall.scene, hall.camera);
  } else if (mode === 'entering' && garage && document.body.dataset.mode === 'garage') {
    garage.update(dt, input);
    renderer.render(garage.scene, garage.camera);
  } else if (mode === 'drive' || mode === 'pause') {
    if (driver && car && driver.root.parent === car.model.driverSeat) {
      const c = CAMS[state.camMode]; driver.root.visible = driver.ready && !c.hood && !c.bumper;
      driver.update(dt, { pose: 'ride' });
    }
    if (mode === 'pause') {
      const e = input.stickEdge();
      if (input.pressed('down') || e.y > 0) { pauseSel = (pauseSel + 1) % PAUSE.length; drawPause(); }
      if (input.pressed('up') || e.y < 0) { pauseSel = (pauseSel + PAUSE.length - 1) % PAUSE.length; drawPause(); }
      if (input.pressed('ok')) PAUSE[pauseSel].act();
      else if (input.pressed('back') || input.pressed('pause')) closePause();
    } else {
      if (input.pressed('pause')) { if (state.photo) togglePhoto(); else openPause(); }
      if (input.pressed('photo')) togglePhoto();
      if (input.pressed('camera')) { state.camMode = (state.camMode + 1) % CAMS.length; state.camInit = false; toast(CAMS[state.camMode].name, 'camera'); }
      if (input.pressed('reset')) resetToRoad();
      if (input.pressed('season')) turnSeason();
      if (input.pressed('horn')) sound.horn(carSpec.bay);
      if (input.pressed('lights')) { state.lightsAuto = false; state.lights = !state.lights; }
      if (input.pressed('map')) { state.map = !state.map; document.body.classList.toggle('map', state.map); }
    }
    const running = mode === 'drive' && !state.photo;
    if (running) {
      car._thr = car.reverse ? input.brake : input.throttle;
      car.step(dt, input, { frozen: world.isFrozen(), winter: winterness() });
      // seasons turn as you drive
      const moved = car.grounded ? car.speed * dt : 0;
      state.distance += moved;
      if (state.seasonTarget != null) {
        state.seasonT = Math.min(state.seasonTarget, state.seasonT + dt * 0.45);
        if (state.seasonT >= state.seasonTarget - 1e-4) state.seasonTarget = null;
      } else state.seasonT += moved / SEASON_LEN;
      if (state.seasonT > 400) state.seasonT -= 400;
      activities(dt);
      if (car.inWater > 1.4) { sound.splash(); resetToRoad(WORDS.hud.splash); }
      if (car.upsideT > 1.6) resetToRoad();
      if (Math.abs(car.pos.x) > HALF - 20 || Math.abs(car.pos.z) > HALF - 20 || car.pos.y < -30) resetToRoad();
    }
    world.applySeason(state.seasonT);
    const si = seasonBlend(state.seasonT).index;
    if (si !== seasonIdx) { if (seasonIdx >= 0) { toast(WORDS.seasons[si], WORDS.hud.seasonTurns, 'season'); sound.cue('season', { season: WORDS.seasons[si] }); } seasonIdx = si; updateLightsAuto(); }
    try { localStorage.setItem('braes.season', JSON.stringify(state.seasonT)); } catch { /* */ }
    car.model.setHeadlights(state.lights ? 1 : 0);
    driveCamera(dt);
    world.update(dt, car.pos, camera);
    sound.update(car, dt, mode === 'drive');
    hud();
    renderer.render(scene, camera);
  }
  input.endFrame();
  requestAnimationFrame(loop);
}
function winterness() { const { A, B, f } = seasonBlend(state.seasonT); return (A === B ? 0 : 0) + (A.weather === 'snow' ? 1 - f : 0) + (B.weather === 'snow' ? f : 0); }

let anyKey = false;
addEventListener('keydown', () => { anyKey = true; sound.start(); }, { capture: true });
addEventListener('pointerdown', () => { anyKey = true; sound.start(); });

boot().catch(e => { console.error(e); say('Something went wrong building the world: ' + e.message); });
