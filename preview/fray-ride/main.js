// a ride on the Fray: the game loop. Riding, camera, spells, portal travel, HUD and menus.
import * as THREE from 'three';
import { LOOKS, LIVERIES, buildHorse, buildRider, buildPortal, FX } from './art.js';
import { NAMES, FIELDS, FIELD_ORDER, HOME, SPELLS, PACES, LINES, HELP } from './words.js';
import { makeField } from './fields.js';
import { World } from './world.js';
import { Army } from './army.js';
import { Crowd } from './crowd.js';
import { Effects } from './fx.js';
import { MusicDirector } from './music.js';
import { Sfx } from './sfx.js';
import { angDiff, clamp, lerp, smooth } from './noise.js';

const $ = (id) => document.getElementById(id);
const params = new URLSearchParams(location.search);
const WATCH = window.Watch || null; // watch me play: ../shared/watch.js and watch-run.js

// ------------------------------------------------------------------ renderer
const renderer = new THREE.WebGLRenderer({ antialias: true, powerPreference: 'high-performance', preserveDrawingBuffer: params.has('test') });
let pixelRatio = Math.min(window.devicePixelRatio || 1, 1.5);
renderer.setPixelRatio(pixelRatio);
renderer.setSize(innerWidth, innerHeight);
renderer.shadowMap.enabled = true; renderer.shadowMap.type = THREE.PCFSoftShadowMap;
renderer.toneMapping = THREE.ACESFilmicToneMapping; renderer.toneMappingExposure = 1.0;
renderer.outputColorSpace = THREE.SRGBColorSpace;
$('game').appendChild(renderer.domElement);
const scene = new THREE.Scene();
scene.fog = new THREE.FogExp2('#aab4b8', 0.0016);
const camera = new THREE.PerspectiveCamera(60, innerWidth / innerHeight, 0.3, 9000);
const hemi = new THREE.HemisphereLight('#ffffff', '#444444', 1); scene.add(hemi);
const sun = new THREE.DirectionalLight('#ffffff', 2); sun.castShadow = true;
sun.shadow.mapSize.set(2048, 2048); const sc = sun.shadow.camera; sc.left = sc.bottom = -70; sc.right = sc.top = 70; sc.near = 10; sc.far = 600; sun.shadow.bias = -0.0006; sun.shadow.normalBias = 0.6;
scene.add(sun, sun.target);
addEventListener('resize', () => { camera.aspect = innerWidth / innerHeight; camera.updateProjectionMatrix(); renderer.setSize(innerWidth, innerHeight); });

// ------------------------------------------------------------------ input (controller first, keyboard second, no mouse)
const keys = new Set(); const pressed = new Set();
addEventListener('keydown', (e) => {
  if (['Space', 'Tab', 'ArrowUp', 'ArrowDown', 'ArrowLeft', 'ArrowRight', 'Enter'].includes(e.code)) e.preventDefault();
  if (!keys.has(e.code)) pressed.add(e.code);
  keys.add(e.code); usingPad = false;
});
addEventListener('keyup', (e) => keys.delete(e.code));
addEventListener('blur', () => keys.clear());
let usingPad = false, padPrev = [], startDown = 0;
const input = { mx: 0, my: 0, lx: 0, ly: 0, gallop: false, rein: false, far: false, tap: {} };
const BTN = { A: 0, B: 1, X: 2, Y: 3, LB: 4, RB: 5, LT: 6, RT: 7, VIEW: 8, MENU: 9, LS: 10, RS: 11, UP: 12, DOWN: 13, LEFT: 14, RIGHT: 15 };
function readInput() {
  const t = input.tap; for (const k in t) delete t[k];
  const pads = navigator.getGamepads ? navigator.getGamepads() : [];
  const gp = [...pads].find((p) => p && p.connected);
  let mx = 0, my = 0, lx = 0, ly = 0, gal = false, rein = false, far = false;
  if (gp) {
    const dz = (v) => (Math.abs(v) < 0.14 ? 0 : (v - Math.sign(v) * 0.14) / 0.86);
    const ax = gp.axes;
    mx = dz(ax[0] || 0); my = -dz(ax[1] || 0); lx = dz(ax[2] || 0); ly = dz(ax[3] || 0);
    const b = (i) => gp.buttons[i] && (gp.buttons[i].pressed || gp.buttons[i].value > 0.35);
    gal = b(BTN.RT); rein = b(BTN.LT); far = b(BTN.RB);
    for (const [name, i] of Object.entries(BTN)) {
      const now = !!b(i);
      if (i === BTN.MENU) {
        // a quick tap of Start opens our menu; holding it (half a second) is Wander's "back to the cards"
        if (now && !padPrev[i]) startDown = performance.now();
        if (!now && padPrev[i] && performance.now() - startDown < 450) { t.MENU = true; usingPad = true; }
      } else if (now && !padPrev[i]) { t[name] = true; usingPad = true; }
      padPrev[i] = now;
    }
    if (Math.hypot(mx, my, lx, ly) > 0.2) usingPad = true;
  }
  const k = (c) => keys.has(c);
  if (k('KeyW')) my += 1; if (k('KeyS')) my -= 1; if (k('KeyA')) mx -= 1; if (k('KeyD')) mx += 1;
  if (k('KeyJ')) lx -= 1; if (k('KeyL')) lx += 1; if (k('KeyI')) ly -= 1; if (k('KeyK')) ly += 1;
  if (k('ShiftLeft') || k('ShiftRight')) gal = true; if (k('KeyC')) rein = true; if (k('KeyO')) far = true;
  const map = { Space: 'A', KeyQ: 'X', KeyE: 'Y', KeyR: 'B', KeyF: 'LB', KeyP: 'VIEW', Enter: 'MENU', Escape: 'MENU', KeyN: 'RS', ArrowUp: 'UP', ArrowDown: 'DOWN', ArrowLeft: 'LEFT', ArrowRight: 'RIGHT', Backquote: 'DEBUG', KeyH: 'HELP' };
  for (const c of pressed) { if (map[c]) t[map[c]] = true; if (c === 'Escape') t.BACK = true; if (c === 'ShiftLeft' || c === 'ShiftRight') t.RT = true; }
  if (t.B && usingPad) t.BACK = true;
  pressed.clear();
  const ml = Math.hypot(mx, my); if (ml > 1) { mx /= ml; my /= ml; }
  Object.assign(input, { mx, my, lx: clamp(lx, -1, 1), ly: clamp(ly, -1, 1), gallop: gal, rein, far });
  return gp;
}

// ------------------------------------------------------------------ the warlock's horse
const horse = buildHorse(); const rider = buildRider(renderer);
horse.body.add(rider.group); rider.group.position.set(0, 0.42, -0.05);
scene.add(horse.group);
const P = {
  pos: new THREE.Vector3(), yaw: 0, speed: 0, vy: 0, air: false, gait: 0, stamina: 1, flatOut: false, lastGallopTap: -9,
  phase: 0, lean: 0, pitch: 0, turnRate: 0, hitT: 0, castT: 0, idle: 0, inWater: false, swim: false,
};
const GAIT_SPEED = [0, 1.9, 4.3, 8.2, 13.5, 18.5];

// ------------------------------------------------------------------ state
let place = null, field = null, world = null, army = null, crowd = null, fx = null, portal = null, look = null;
let mode = 'title', time = 0, quality = Number(params.get('q')) || (WATCH && innerWidth > 1000 ? 2 : 1.3), portalArmed = false, travelling = false;
const FOLLOW_RAMP = 0.3; // Seconds to restore automatic camera follow after lateral steering.
let followElapsed = FOLLOW_RAMP;
let camYaw = 0, camPitch = 0.2, camIdle = 0, camShake = 0, cinematic = 0, photo = null;
const audio = { ctx: null, music: new MusicDirector(), sfx: null, on: true };
window.ElsewhereMusic = audio.music; // Cadence hook (see music.js)
// The Wander launcher (preview/wander) sends this before it takes the player back to the cards.
addEventListener('wander:leaving', () => { closeVisit(); audio.ctx?.suspend?.(); });
const cooldown = { fireball: 0, thunder: 0, gale: 0, hearten: 0 };
const COOL = { fireball: 1.1, thunder: 4, gale: 3, hearten: 22 };
let chronicle = loadChronicle(), visit = null, toastQ = [], intensity = 0, fightNear = 0;
const aim = new THREE.Vector3(); let aimReg = null;

function loadChronicle() { try { return JSON.parse(localStorage.getItem('fray-chronicle') || '[]'); } catch (e) { return []; } }
function saveChronicle() { try { localStorage.setItem('fray-chronicle', JSON.stringify(chronicle.slice(-30))); } catch (e) { /* private mode */ } }

// ------------------------------------------------------------------ places
// A watched ride changes places for hours: let go of every picture the old place used (shared ones load again when next seen).
function clearPictures(root) {
  root?.traverse((o) => { for (const m of [o.material].flat()) if (m) { for (const v of Object.values(m)) if (v?.isTexture) v.dispose(); for (const u of Object.values(m.uniforms || {})) if (u?.value?.isTexture) u.value.dispose(); } });
}
async function loadPlace(id) {
  travelling = true;
  $('fade').classList.add('on'); $('loading').textContent = id === 'home' ? 'Riding home…' : `Riding to ${FIELDS[id].place}…`;
  if (!WATCH) await new Promise((r) => setTimeout(r, 650)); // a watched ride travels behind its own fade
  closeVisit();
  if (WATCH) [world?.root, crowd?.root, fx?.root, portal?.group].forEach(clearPictures);
  if (world) world.dispose(); if (crowd) crowd.dispose(); if (fx) fx.dispose(); if (portal) { scene.remove(portal.group); portal.group.traverse((o) => { o.geometry?.dispose(); o.material?.dispose?.(); }); }
  army = null; crowd = null;
  place = id; look = LOOKS[id]; field = makeField(id, WATCH ? WATCH.g.men(id) : quality); if (WATCH) WATCH.g.muster(field);
  scene.fog.color.set(look.fog.color); scene.fog.density = look.fog.density;
  hemi.color.set(look.light.sky); hemi.groundColor.set(look.light.ground); hemi.intensity = look.light.hemiI;
  sun.color.set(look.light.sun); sun.intensity = look.light.sunI;
  renderer.toneMappingExposure = id === 'pass' ? 1.25 : 1.0;
  world = new World(scene, field, look, Math.min(1.2, quality));
  fx = new Effects(scene);
  if (field.hosts) {
    const max = field.maxMen || Math.round(5200 * Math.max(0.6, quality));
    army = new Army(field, max, { groundY: world.groundY, onEvent, onRegiment: () => {} });
    army.warmup(field.warmup || 15);
    crowd = new Crowd(renderer, scene, army, LIVERIES[id], look);
    fx.buildRavens(id === 'pass' ? 12 : 26);
  }
  // portal: at the stable in the home sketch, just behind the arrival point in a battle
  portal = buildPortal(); scene.add(portal.group);
  const s = field.spawn;
  if (field.portal) { portal.group.position.set(field.portal.x, world.groundY(field.portal.x, field.portal.z), field.portal.z); portal.group.rotation.y = field.portal.yaw; }
  else { const px = s.x - Math.sin(s.yaw) * 14, pz = s.z - Math.cos(s.yaw) * 14; portal.group.position.set(px, world.groundY(px, pz) - 0.3, pz); portal.group.rotation.y = s.yaw; }
  P.pos.set(s.x, world.groundY(s.x, s.z), s.z); P.yaw = s.yaw; P.speed = 0; P.vy = 0; P.air = false; P.stamina = 1;
  followElapsed = FOLLOW_RAMP;
  camYaw = s.yaw; camPitch = 0.12; portalArmed = false; cinematic = 0; camIdle = 0;
  for (const k in cooldown) cooldown[k] = 0;
  visit = { place: id, battle: id === 'home' ? null : FIELDS[id].battle, felled: [0, 0], heartened: null, outcome: null, at: new Date().toLocaleString() };
  audio.music.setPlace(id); audio.music.cue('arrive');
  audio.sfx?.portal();
  updateHudStatic();
  document.body.classList.remove('titling');
  $('fade').classList.remove('on');
  travelling = false; mode = 'ride';
  if (id === 'home') toast(HOME.blurb, 6); else { toast(FIELDS[id].opening, 6); setTimeout(() => toast(LINES.portalHint, 5), 6500); }
}

function closeVisit() {
  if (!visit || visit.place === 'home') return;
  const total = visit.felled[0] + visit.felled[1];
  if (total || visit.heartened != null || visit.outcome) { chronicle.push(visit); saveChronicle(); }
  visit = null;
}

// ------------------------------------------------------------------ battle events
let lastToastKey = {}, volleyT = 0;
function onEvent(type, d) {
  const hosts = FIELDS[place]?.hosts || ['', ''];
  const near = (x, z, r) => Math.hypot(x - P.pos.x, z - P.pos.z) < r;
  if (type === 'rout') { if (rateOk('rout' + d.side, 8)) toast(LINES.rout(cap(hosts[d.side]))); audio.music.cue('rout', d); }
  else if (type === 'reinforce') { if (rateOk('reinf' + d.side, 15)) toast(LINES.reinforce(hosts[d.side])); audio.music.cue('reinforce', d); }
  else if (type === 'charge') { if (near(d.reg.cx, d.reg.cz, 260)) { audio.music.cue('charge', d); audio.sfx?.roar(0.5); } }
  else if (type === 'volley') { if (volleyT <= 0) { volleyT = 1.5; audio.sfx?.volley(Math.hypot(d.x - P.pos.x, d.z - P.pos.z)); audio.music.cue('volley', d); } }
  else if (type === 'eye') { toast(LINES.drawEye(hosts[d.side])); audio.music.cue('eye', d); }
  else if (type === 'playerHit') { P.hitT = 0.5; P.speed *= 0.7; camShake = 0.5; audio.sfx?.thud(); $('hurt').classList.add('on'); setTimeout(() => $('hurt').classList.remove('on'), 220); if (Math.random() < 0.3) audio.sfx?.neigh(); }
  else if (type === 'victory') { toast(LINES.victory(cap(hosts[d.side])), 7); audio.music.cue('victory', d); if (visit) visit.outcome = hosts[d.side]; }
  else if (type === 'renew') { toast('The horns sound again. Fresh hosts take the field.', 6); audio.music.cue('renew', d); }
}
const cap = (s) => s.charAt(0).toUpperCase() + s.slice(1);
function rateOk(key, sec) { if ((lastToastKey[key] || -99) > time - sec) return false; lastToastKey[key] = time; return true; }

// ------------------------------------------------------------------ riding
function ride(dt) {
  const f = field, G = world.groundY;
  // gallop / flat out (double tap)
  if (input.tap.RT) { if (time - P.lastGallopTap < 0.35 && P.stamina > 0.2) { P.flatOut = true; audio.sfx?.neigh(); } P.lastGallopTap = time; }
  if (!input.gallop || P.stamina <= 0) P.flatOut = false;
  const mag = Math.hypot(input.mx, input.my);
  let want = 0;
  if (mag > 0.12) {
    const desired = camYaw - Math.atan2(input.mx, input.my); // D / stick right turns right
    const diff = angDiff(P.yaw, desired);
    const rate = lerp(2.8, 1.05, clamp(P.speed / 18, 0, 1)) * (P.air ? 0.3 : 1);
    const turn = clamp(diff, -rate * dt, rate * dt);
    P.yaw += turn; P.turnRate = turn / dt;
    let g = mag < 0.5 ? 1 : mag < 0.88 ? 2 : 3;
    if (input.gallop) g = P.flatOut ? 5 : 4;
    want = GAIT_SPEED[g];
    if (Math.abs(diff) > 1.4) want *= 0.35;
  } else { P.turnRate *= 0.9; if (input.gallop) want = GAIT_SPEED[P.flatOut ? 5 : 4]; }
  if (input.rein) want = 0;
  P.stamina = clamp(P.stamina + (P.flatOut && P.speed > 15 ? -0.11 : 0.07) * dt, 0, 1);
  // slope and water
  const fx = Math.sin(P.yaw), fz = Math.cos(P.yaw);
  const hHere = G(P.pos.x, P.pos.z), hAhead = G(P.pos.x + fx * 2, P.pos.z + fz * 2);
  const grade = (hAhead - hHere) / 2;
  if (grade > 0.25) want *= clamp(1 - (grade - 0.25) * 1.6, 0.15, 1);
  const depth = world.waterDepth(P.pos.x, P.pos.z);
  P.inWater = depth > 0.15; P.swim = depth > 1.4;
  if (P.swim) want = Math.min(want, 3.2); else if (depth > 0.4) want *= 0.6;
  const acc = want > P.speed ? 5.5 : input.rein ? 16 : 8;
  if (!P.air) P.speed += clamp(want - P.speed, -acc * dt, acc * dt);
  if (P.hitT > 0) P.hitT -= dt;
  // jump
  if (input.tap.A && !P.air && !P.swim) { P.vy = 6.4 + P.speed * 0.06; P.air = true; }
  // move
  let nx = P.pos.x + fx * P.speed * dt, nz = P.pos.z + fz * P.speed * dt;
  if (grade > 0.85 && !P.air) { nx = P.pos.x - fx * 0.05; nz = P.pos.z - fz * 0.05; P.speed *= 0.5; }
  const lim = f.size * 0.47; if (Math.abs(nx) > lim || Math.abs(nz) > lim) { nx = clamp(nx, -lim, lim); nz = clamp(nz, -lim, lim); P.speed *= 0.9; }
  if (f.wall) { const W = f.wall; if (nx > W.x0 - 6 && nx < W.x1 + 6 && Math.abs(nz - W.z) < W.thick / 2 + 3) { nz = P.pos.z >= W.z ? W.z + W.thick / 2 + 3 : W.z - W.thick / 2 - 3; P.speed *= 0.6; } }
  if (f.wagons && !P.air) { const r = Math.hypot(nx, nz), W = f.wagons; const a = Math.atan2(nx, nz); const gap = Math.abs(((a / (Math.PI * 2) * W.n) % 8 + 8) % 8) < 0.6; if (!gap && Math.abs(r - W.r) < 2.6) { const nr = Math.hypot(P.pos.x, P.pos.z) > W.r ? W.r + 2.6 : W.r - 2.6; nx *= nr / r; nz *= nr / r; P.speed *= 0.5; } }
  P.pos.x = nx; P.pos.z = nz;
  let gy = G(nx, nz);
  if (P.swim) gy = f.water - 1.25;
  if (P.air) { P.vy -= 18 * dt; P.pos.y += P.vy * dt; if (P.pos.y <= gy) { P.pos.y = gy; P.air = false; P.vy = 0; camShake = Math.max(camShake, 0.15); audio.sfx?.thud(); } }
  else P.pos.y = lerp(P.pos.y, gy, Math.min(1, dt * 20));
  P.gait = P.speed < 0.3 ? 0 : P.speed < 3 ? 1 : P.speed < 6.2 ? 2 : P.speed < 10.5 ? 3 : P.speed < 16 ? 4 : 5;
  // the battle notices you
  if (army) {
    army.player.x = P.pos.x; army.player.z = P.pos.z; army.player.vx = fx * P.speed; army.player.vz = fz * P.speed; army.player.speed = P.speed; army.player.active = true;
    if (P.speed > 1 && !P.air) { const h = army.trample(P.pos.x + fx * 1.2, P.pos.z + fz * 1.2, fx * P.speed, fz * P.speed, P.speed); if (visit) { visit.felled[0] += h[0] * 0.3; visit.felled[1] += h[1] * 0.3; } }
  }
  // portal
  const pd = Math.hypot(P.pos.x - portal.group.position.x, P.pos.z - portal.group.position.z);
  if (pd > 16) portalArmed = true;
  if (portalArmed && pd < 3.4 && !travelling) { portalArmed = false; if (WATCH) WATCH.g.throughPortal(); else openMenu('travel'); audio.sfx?.portal(); }
  // dust & splashes
  if (!P.air && P.speed > 4 && Math.random() < P.speed * dt * 0.8) {
    const back = new THREE.Vector3(P.pos.x - fx * 1.2, P.pos.y, P.pos.z - fz * 1.2);
    if (P.inWater) fx_.splash(back); else { const g = field.ground(back.x, back.z, P.pos.y, 0); fx_.hoofDust(back, (g.mud || 0) > 0.3, new THREE.Color(look.ground.dry)); }
  }
}
const fx_ = { splash: (p) => fx.splash(p), hoofDust: (p, m, c) => fx.hoofDust(p, m, c) };

// Procedural gaits: leg phase offsets per gait (FL, FR, HL, HR as fractions of the stride).
const GAITS = {
  1: { off: [0.25, 0.75, 0, 0.5], swing: 0.35, knee: 0.5, hz: 0.95, bob: 0.03 },
  2: { off: [0, 0.5, 0.5, 0], swing: 0.5, knee: 0.8, hz: 1.45, bob: 0.07 },
  3: { off: [0.33, 0.66, 0, 0.33], swing: 0.7, knee: 1.0, hz: 1.75, bob: 0.12 },
  4: { off: [0.5, 0.6, 0, 0.1], swing: 0.9, knee: 1.2, hz: 2.2, bob: 0.14 },
  5: { off: [0.5, 0.6, 0, 0.1], swing: 1.05, knee: 1.3, hz: 2.6, bob: 0.16 },
};
function animateHorse(dt) {
  const g = GAITS[Math.max(1, P.gait)];
  const moving = P.speed > 0.25;
  P.phase += dt * (moving ? g.hz * (0.75 + 0.25 * P.speed / Math.max(1, GAIT_SPEED[Math.max(1, P.gait)])) : 0);
  const ph = P.phase * Math.PI * 2;
  horse.legs.forEach((L, i) => {
    if (P.air) { L.hip.rotation.x = lerp(L.hip.rotation.x, L.front ? -0.7 : 0.6, dt * 10); L.knee.rotation.x = lerp(L.knee.rotation.x, L.front ? 1.4 : -0.9, dt * 10); return; }
    const a = ph + g.off[i] * Math.PI * 2;
    const amt = moving ? 1 : 0;
    L.hip.rotation.x = lerp(L.hip.rotation.x, Math.sin(a) * g.swing * amt, dt * 14);
    const bend = Math.max(0, Math.sin(a + Math.PI / 2)) * g.knee * amt;
    L.knee.rotation.x = lerp(L.knee.rotation.x, L.front ? bend : -bend * 0.7, dt * 14);
  });
  // terrain pitch, turn lean, stride bob
  const G = world.groundY, hx = Math.sin(P.yaw), hz = Math.cos(P.yaw);
  const pitchTarget = P.swim ? -0.1 : -Math.atan2(G(P.pos.x + hx, P.pos.z + hz) - G(P.pos.x - hx, P.pos.z - hz), 2) + (P.air ? -P.vy * 0.03 : 0);
  P.pitch = lerp(P.pitch, pitchTarget, dt * 8);
  P.lean = lerp(P.lean, clamp(-P.turnRate * P.speed * 0.025, -0.3, 0.3), dt * 5);
  horse.group.position.copy(P.pos);
  horse.group.rotation.set(0, P.yaw, 0);
  horse.body.rotation.set(P.pitch + (moving && P.gait >= 3 ? Math.sin(ph * 2) * 0.05 : 0), 0, P.lean);
  horse.body.position.y = 1.45 + (moving ? Math.abs(Math.sin(ph * (P.gait === 2 ? 2 : 1))) * g.bob : 0) + (P.swim ? -0.6 : 0);
  horse.neckPivot.rotation.x = (moving ? Math.sin(ph * 2) * 0.08 * (P.gait >= 3 ? 1.5 : 1) : Math.sin(time * 0.6) * 0.06) + (P.gait >= 4 ? 0.25 : 0) - (P.speed < 0.2 ? 0.25 + Math.max(0, Math.sin(time * 0.17)) * 0.5 : 0);
  horse.tail.rotation.set(-0.3 - P.speed * 0.04, Math.sin(time * 2.2) * 0.25, 0);
  // rider
  rider.group.position.y = 0.42 + (P.gait === 2 ? Math.max(0, Math.sin(ph * 2)) * 0.08 : 0);
  rider.group.rotation.x = P.gait >= 4 ? 0.35 : 0.05;
  if (rider.commuter) { if (P.castT > 0 && !rider.commuter.casting) rider.commuter.cast(); rider.commuter.update(dt, { pose: 'ride' }); }
  P.castT = Math.max(0, P.castT - dt);
  rider.armR.rotation.x = lerp(rider.armR.rotation.x, P.castT > 0 ? -2.2 : -0.4, dt * 14);
  rider.armL.rotation.x = -0.5 + Math.sin(ph) * 0.05;
  if (Math.random() < 0.3) { const p = new THREE.Vector3(); rider.hand.getWorldPosition(p); fx.handSpark(p); }
}

// ------------------------------------------------------------------ camera
function updateCamera(dt) {
  const look = input.lx || input.ly;
  if (look) { camYaw -= input.lx * 2.3 * dt; camPitch = clamp(camPitch + input.ly * 1.6 * dt, -0.35, 1.1); camIdle = 0; }
  else camIdle += dt;
  // Steering is camera-relative. Following a sideways turn would keep moving its target.
  // Use the same post-dead-zone stick and movement threshold as ride().
  const lateral = input.mx !== 0 && Math.hypot(input.mx, input.my) > 0.12;
  followElapsed = lateral ? 0 : Math.min(FOLLOW_RAMP, followElapsed + dt);
  if (!look && !lateral && P.speed > 1.5 && camIdle > 1.0) {
    const gain = smooth(0, FOLLOW_RAMP, followElapsed);
    camYaw += angDiff(camYaw, P.yaw) * Math.min(1, dt * (0.6 + P.speed * 0.08)) * gain;
  }
  const anyInput = look || Math.hypot(input.mx, input.my) > 0.1 || input.gallop || Object.keys(input.tap).length;
  cinematic = anyInput ? 0 : cinematic + dt;
  const speedK = clamp(P.speed / 18, 0, 1);
  let dist = 7.6 + speedK * 3.4, height = 3.0;
  let yaw = camYaw, pitch = camPitch;
  // over the shoulder: the horse sits a little left so the aim ring and the battle stay visible
  const shoulder = 1.5 * (1 - clamp((cinematic - 18) / 6, 0, 1));
  const target = new THREE.Vector3(P.pos.x - Math.cos(camYaw) * shoulder, P.pos.y + height, P.pos.z + Math.sin(camYaw) * shoulder);
  // Bard's eye: left alone for a while, the camera drifts out into a slow sweep of the battle
  const cin = clamp((cinematic - 18) / 6, 0, 1);
  if (cin > 0 && army) {
    const c = army.hostCentre(0), d = army.hostCentre(1), mid = new THREE.Vector3((c.x + d.x) / 2, 0, (c.z + d.z) / 2); mid.y = world.groundY(mid.x, mid.z) + 4;
    target.lerp(mid, cin * 0.6); dist = lerp(dist, 70, cin); pitch = lerp(pitch, 0.38, cin); yaw = camYaw + (cinematic - 18) * 0.04 * cin;
    $('bard').classList.toggle('on', cin > 0.5);
  } else $('bard').classList.remove('on');
  const dir = new THREE.Vector3(Math.sin(yaw) * Math.cos(pitch), -Math.sin(pitch), Math.cos(yaw) * Math.cos(pitch)); // pitch > 0: camera above, looking down. I / stick up looks up
  const want = target.clone().addScaledVector(dir, -dist);
  const minY = Math.max(world.groundY(want.x, want.z), field.water ?? -999) + 0.9;
  if (want.y < minY) want.y = minY;
  camera.position.lerp(want, Math.min(1, dt * 7));
  if (camShake > 0) { camShake -= dt; camera.position.x += (Math.random() - 0.5) * camShake * 0.6; camera.position.y += (Math.random() - 0.5) * camShake * 0.6; }
  if (P.gait >= 4 && !cin) camera.position.y += Math.sin(P.phase * Math.PI * 4) * 0.04 * speedK;
  camera.lookAt(target.x, target.y - 0.4 + Math.min(0, pitch) * 2, target.z);
  camera.fov = lerp(camera.fov, 58 + speedK * 16 + (P.flatOut ? 4 : 0), dt * 3); camera.updateProjectionMatrix();
}

function updatePhoto(dt) {
  const ph = photo;
  ph.yaw -= input.lx * 1.6 * dt; ph.pitch = clamp(ph.pitch - input.ly * 1.2 * dt, -1.2, 1.2);
  const f = new THREE.Vector3(Math.sin(ph.yaw) * Math.cos(ph.pitch), Math.sin(ph.pitch), Math.cos(ph.yaw) * Math.cos(ph.pitch));
  const r = new THREE.Vector3(Math.cos(ph.yaw), 0, -Math.sin(ph.yaw));
  const sp = (input.gallop ? 30 : 9) * dt;
  ph.pos.addScaledVector(f, input.my * sp).addScaledVector(r, -input.mx * sp);
  if (input.tap.UP) ph.pos.y += 2; if (input.tap.DOWN) ph.pos.y -= 2;
  ph.pos.y = Math.max(ph.pos.y, world.groundY(ph.pos.x, ph.pos.z) + 0.5);
  camera.position.copy(ph.pos); camera.lookAt(ph.pos.clone().add(f));
}

// ------------------------------------------------------------------ spells
function computeAim() {
  const fwdYaw = cinematic > 18 ? P.yaw : camYaw;
  const dx = Math.sin(fwdYaw), dz = Math.cos(fwdYaw);
  const D = input.far ? 75 : 36;
  aimReg = army ? army.aimAssist(P.pos.x, P.pos.z, dx, dz, D + 25) : null;
  let ax = P.pos.x + dx * D, az = P.pos.z + dz * D;
  if (aimReg) { ax = lerp(ax, aimReg.cx, 0.85); az = lerp(az, aimReg.cz, 0.85); }
  aim.set(ax, world.groundY(ax, az), az);
  if (field.wall && Math.abs(az - field.wall.z) < field.wall.thick / 2 && ax > field.wall.x0 && ax < field.wall.x1) aim.y = field.wall.top;
  fx.aim.position.set(aim.x, aim.y + 0.25, aim.z); fx.aim.scale.setScalar(aimReg ? 6 + Math.sin(time * 6) * 0.4 : 4);
  fx.aim.visible = mode === 'ride' && cinematic < 18 && !WATCH;
}
function handPos() { const p = new THREE.Vector3(); rider.hand.getWorldPosition(p); return p; }
function credit(hit) { if (visit) { visit.felled[0] += hit[0]; visit.felled[1] += hit[1]; } }
function cast(dt) {
  for (const k in cooldown) cooldown[k] = Math.max(0, cooldown[k] - dt);
  const t = input.tap;
  if (t.X && cooldown.fireball <= 0) {
    cooldown.fireball = COOL.fireball; P.castT = 0.35; audio.sfx?.fireball();
    const target = aim.clone();
    fx.fireball(handPos(), target, (p) => {
      fx.explosion(p); audio.sfx?.boom(p.distanceTo(P.pos)); camShake = Math.max(camShake, clamp(1.2 - p.distanceTo(P.pos) / 60, 0, 0.6));
      if (army) credit(army.explode(p.x, p.z, 7.5, 13, 0.55));
      burning.push({ p, t: 6 });
      audio.music.cue('spell', { spell: 'fireball' });
    });
  }
  if (t.Y && cooldown.thunder <= 0) {
    cooldown.thunder = COOL.thunder; P.castT = 0.5;
    const p = aim.clone();
    fx.lightning(p, () => { world.sky.material.uniforms.uFlash.value = 0.9; });
    audio.sfx?.thunder(p.distanceTo(P.pos)); camShake = 0.35;
    if (army) credit(army.explode(p.x, p.z, 6, 9, 0.85));
    burning.push({ p, t: 4 });
    audio.music.cue('spell', { spell: 'thunder' });
  }
  if (t.B && !usingPadMenuBack() && cooldown.gale <= 0) {
    cooldown.gale = COOL.gale; P.castT = 0.4;
    const yaw = camYaw, d = new THREE.Vector3(Math.sin(yaw), 0, Math.cos(yaw));
    fx.gale(P.pos.clone().addScaledVector(d, 2), d); audio.sfx?.gale();
    if (army) credit(army.gale(P.pos.x + d.x * 2, P.pos.z + d.z * 2, d.x, d.z, 40, 24, 15));
    audio.music.cue('spell', { spell: 'gale' });
  }
  if (t.LB && cooldown.hearten <= 0 && army) {
    cooldown.hearten = COOL.hearten; P.castT = 0.6;
    const side = army.hearten(aim.x, aim.z);
    if (side >= 0) {
      const c = army.hostCentre(side); fx.hearten(new THREE.Vector3(c.x, world.groundY(c.x, c.z), c.z)); audio.sfx?.hearten();
      toast(LINES.hearten(cap(FIELDS[place].hosts[side]))); if (visit) visit.heartened = FIELDS[place].hosts[side];
      audio.music.cue('spell', { spell: 'hearten', side });
    }
  }
}
function usingPadMenuBack() { return false; }
const burning = [];

// ------------------------------------------------------------------ HUD
function updateHudStatic() {
  $('activity').textContent = NAMES.activity;
  if (place === 'home') { $('place').textContent = HOME.place; $('battle').classList.add('hide'); }
  else { const F = FIELDS[place]; $('place').textContent = cap(F.place); $('battle').classList.remove('hide'); $('hostA').textContent = cap(F.hosts[0]); $('hostB').textContent = cap(F.hosts[1]); $('battleName').textContent = F.battle;
    const L = LIVERIES[place]; document.documentElement.style.setProperty('--hostA', L[0][0]); document.documentElement.style.setProperty('--hostB', L[1][0]); }
  const glyph = usingPad ? { X: 'X', Y: 'Y', B: 'B', LB: 'LB' } : { X: 'Q', Y: 'E', B: 'R', LB: 'F' };
  $('spells').innerHTML = [['fireball', glyph.X, 'x'], ['thunder', glyph.Y, 'y'], ['gale', glyph.B, 'b'], ['hearten', glyph.LB, 'lb']]
    .map(([k, g, c]) => `<div class="spell" id="sp-${k}"><span class="key k-${c}">${g}</span><span class="nm">${SPELLS[k].name}</span><i></i></div>`).join('');
  $('hint').textContent = usingPad ? 'Left stick ride · RT gallop · A jump · Right stick look · Menu for battles' : 'W A S D ride · Shift gallop · Space jump · I J K L look · Enter for battles';
  hudPad = usingPad;
}
let hudPad = null, hudT = 0;
function updateHud(dt) {
  if (hudPad !== usingPad) updateHudStatic();
  hudT -= dt; if (hudT > 0) return; hudT = 0.12;
  $('pace').textContent = PACES[P.gait] + (P.swim ? ' · swimming' : '');
  $('stam').style.width = (P.stamina * 100).toFixed(0) + '%';
  for (const k in cooldown) { const el = $('sp-' + k); if (!el) continue; const f = cooldown[k] / COOL[k]; el.querySelector('i').style.height = (f * 100).toFixed(0) + '%'; el.classList.toggle('ready', f <= 0); }
  if (army) {
    const a = army.strength(0), b = army.strength(1), t = a / Math.max(1, a + b);
    $('tideA').style.width = (t * 100).toFixed(1) + '%';
    $('countA').textContent = a.toLocaleString(); $('countB').textContent = b.toLocaleString();
    $('eye').classList.toggle('on', army.eye[0] > 0 || army.eye[1] > 0);
  }
  if (showDebug) $('debug').textContent = `${(1 / Math.max(0.001, fpsAvg)).toFixed(0)} fps · soldiers near ${crowd?.stats?.near ?? 0} · far ${crowd?.stats?.far ?? 0} · arrows ${crowd?.arrows.count ?? 0} · px ${pixelRatio.toFixed(2)}`;
}
function toast(text, sec = 4) {
  const el = document.createElement('div'); el.className = 'toast'; el.textContent = text; $('toasts').appendChild(el);
  requestAnimationFrame(() => el.classList.add('on'));
  setTimeout(() => { el.classList.remove('on'); setTimeout(() => el.remove(), 600); }, sec * 1000);
  while ($('toasts').children.length > 3) $('toasts').firstChild.remove();
}
let showDebug = params.has('debug'), fpsAvg = 1 / 60;

// ------------------------------------------------------------------ menus (controller navigable)
let menu = null;
function openMenu(kind) {
  mode = 'menu'; menu = { kind, items: [], idx: 0 };
  const items = [];
  const here = place;
  for (const id of FIELD_ORDER) items.push({ label: cap(FIELDS[id].place), sub: `${FIELDS[id].battle}. ${FIELDS[id].blurb}`, act: () => go(id), cur: id === here });
  items.push({ label: 'Home to the stable', sub: HOME.blurb, act: () => go('home'), cur: here === 'home' });
  if (kind !== 'title') {
    items.push({ label: `Music: ${audio.music.enabled ? 'on' : 'off'}`, sub: 'Placeholder pipe band until Cadence plugs in.', act: () => { audio.music.setEnabled(!audio.music.enabled); openMenu(kind); menu.idx = items.length - 3; render(); } });
    items.push({ label: `Soldiers: ${quality < 1 ? 'fewer' : quality > 1.5 ? 'vast' : 'many'}`, sub: 'How big the hosts are. Takes effect on your next ride.', act: () => { quality = quality < 1 ? 1.3 : quality > 1.5 ? 0.7 : 2; openMenu(kind); menu.idx = items.length - 2; render(); } });
    items.push({ label: 'Resume', sub: kind === 'travel' ? 'Stay on this field.' : '', act: () => closeMenu() });
  }
  menu.items = items;
  menu.idx = Math.max(0, items.findIndex((i) => i.cur) + (kind === 'travel' ? 1 : 0)) % items.length;
  if (kind === 'title') menu.idx = 0;
  function render() {
    $('menuList').innerHTML = menu.items.map((it, i) => `<li class="${i === menu.idx ? 'sel' : ''}${it.cur ? ' cur' : ''}"><b>${it.label}</b>${it.cur ? '<em>you are here</em>' : ''}<span>${it.sub}</span></li>`).join('');
  }
  menu.render = render; render();
  $('menuTitle').textContent = kind === 'travel' ? 'The Hoofstone' : kind === 'title' ? 'Where to?' : NAMES.activity;
  $('help').innerHTML = (usingPad ? HELP.pad : HELP.keys).map(([k, v]) => `<tr><td>${k}</td><td>${v}</td></tr>`).join('');
  $('chron').innerHTML = chronicle.length ? chronicle.slice(-5).reverse().map((c) => `<li>${c.battle} · ${FIELDS[c.place]?.place || ''}: you felled ${Math.round(c.felled[0] + c.felled[1])}${c.heartened ? `, heartened ${c.heartened}` : ''}${c.outcome ? `; ${c.outcome} held the field` : ''}.</li>`).join('') : '<li>No deeds yet. The chronicle fills as you meddle.</li>';
  $('menu').classList.add('on');
}
function closeMenu() { $('menu').classList.remove('on'); menu = null; mode = place ? 'ride' : 'title'; }
function go(id) { $('menu').classList.remove('on'); $('title').classList.remove('on'); menu = null; mode = 'loading'; startAudio(); loadPlace(id); }
function menuInput() {
  if (!menu) return;
  const t = input.tap;
  const ny = (t.DOWN ? 1 : 0) - (t.UP ? 1 : 0) + (keys.has('KeyS') && !menu.hold ? 0 : 0);
  if (ny) { menu.idx = (menu.idx + ny + menu.items.length) % menu.items.length; menu.render(); }
  // left stick / W S as up-down with repeat
  const sy = input.my;
  if (Math.abs(sy) > 0.6) { if (!menu.stick) { menu.idx = (menu.idx + (sy < 0 ? 1 : -1) + menu.items.length) % menu.items.length; menu.render(); menu.stick = 0.28; } else menu.stick = Math.max(0, menu.stick - 1 / 60) || 0; }
  else menu.stick = 0;
  if (t.A || (keys.has('Enter') && false)) { menu.items[menu.idx].act(); return; }
  if (t.MENU && menu.kind !== 'title' && !t.BACK) { closeMenu(); return; }
  if ((t.BACK || (usingPad && t.B)) && menu.kind !== 'title') closeMenu();
}

// ------------------------------------------------------------------ audio
function startAudio() {
  if (audio.ctx) return;
  try {
    const ctx = new (window.AudioContext || window.webkitAudioContext)();
    const master = ctx.createDynamicsCompressor(); master.threshold.value = -14; master.ratio.value = 4; master.connect(ctx.destination);
    audio.ctx = ctx; audio.music.attach(ctx, master); audio.sfx = new Sfx(ctx, master);
    ctx.resume?.();
  } catch (e) { console.warn('audio unavailable', e); }
}

// ------------------------------------------------------------------ main loop
let last = performance.now(), slowT = 0, fightT = 0;
function frame(now) {
  const dt = params.has('fixed') ? 1 / 30 : Math.min(0.05, (now - last) / 1000) * (WATCH?.g.slow || 1); last = now;
  fpsAvg = lerp(fpsAvg, dt, 0.05);
  time += dt; volleyT -= dt;
  readInput();
  if (input.tap.DEBUG) showDebug = !showDebug, $('debug').classList.toggle('on', showDebug);
  if (mode === 'title') {
    if (input.tap.A || input.tap.MENU) { if (!menu) { startAudio(); openMenu('title'); input.tap.A = false; } }
    if (menu) menuInput();
    if (!place) { renderer.render(scene, camera); requestAnimationFrame(frame); return; }
  } else if (mode === 'menu') { menuInput(); }
  else if (mode === 'photo') {
    if (input.tap.VIEW || input.tap.BACK || input.tap.MENU) { mode = 'ride'; photo = null; document.body.classList.remove('photo'); }
    else updatePhoto(dt);
  } else if (mode === 'ride' && !travelling) {
    if (input.tap.MENU) openMenu('pause');
    else if (input.tap.VIEW) { mode = 'photo'; photo = { pos: camera.position.clone(), yaw: camYaw + Math.PI, pitch: -0.1 }; const d = new THREE.Vector3(); camera.getWorldDirection(d); photo.yaw = Math.atan2(d.x, d.z); photo.pitch = Math.asin(d.y); document.body.classList.add('photo'); toast(LINES.photo, 5); }
    else {
      if (input.tap.RS) audio.sfx?.neigh();
      ride(dt); updateCamera(dt); computeAim(); cast(dt);
    }
  }
  if (world) {
    // simulation keeps running except while composing a photograph
    if (army && mode !== 'photo') {
      army.step(dt);
      fightT -= dt;
      if (fightT <= 0) {
        fightT = 0.25; let n = 0;
        army.near(P.pos.x, P.pos.z, 70, (j) => { if (army.atk[j] > 0 || army.tgt[j] >= 0) n++; return false; });
        fightNear = clamp(n / 90, 0, 1);
        const c = army.hostCentre(0), d = army.hostCentre(1);
        const dc = Math.hypot((c.x + d.x) / 2 - P.pos.x, (c.z + d.z) / 2 - P.pos.z);
        intensity = clamp(Math.max(fightNear, 0.55 - dc / 900) + (army.eye[0] || army.eye[1] ? 0.25 : 0), 0, 1);
        audio.music.setIntensity(intensity);
      }
    } else if (!army) audio.music.setIntensity(0);
    if (mode !== 'photo') animateHorse(dt);
    if (WATCH) WATCH.shoot(camera, dt); // before the crowd and the grass, which draw for this camera
    for (let i = burning.length - 1; i >= 0; i--) { const b = burning[i]; b.t -= dt; if (Math.random() < 0.6) fx.fireSmoke(b.p); if (b.t <= 0) burning.splice(i, 1); }
    world.update(dt, camera, time, P.pos);
    const sky = world.sky.material.uniforms.uFlash; sky.value = Math.max(0, sky.value - dt * 3);
    if (place === 'pass' && Math.random() < dt * 0.06) { sky.value = 0.6; setTimeout(() => audio.sfx?.thunder(900), 1500 + Math.random() * 2000); }
    let ravenC = null;
    if (army) { const c = army.hostCentre(0), d = army.hostCentre(1); ravenC = new THREE.Vector3((c.x + d.x) / 2, 0, (c.z + d.z) / 2); ravenC.y = world.groundY(ravenC.x, ravenC.z); }
    fx.update(dt, time, camera, ravenC);
    if (crowd) crowd.update(camera, time, world.groundY);
    portal.veil.material.uniforms.uTime.value = time;
    sun.position.copy(P.pos).addScaledVector(world.sunDir, 300); sun.target.position.copy(P.pos);
    audio.sfx?.update(dt, fightNear, place === 'steppe' || place === 'pass' ? 0.8 : 0.4, P.gait, P.speed, P.inWater);
    updateHud(dt);
    // keep the frame rate: drop resolution a step if we stay slow
    if (fpsAvg > 1 / 38) slowT += dt; else slowT = Math.max(0, slowT - dt);
    if (slowT > 3 && pixelRatio > 0.75) { pixelRatio = Math.max(0.75, pixelRatio - 0.25); renderer.setPixelRatio(pixelRatio); slowT = 0; }
  }
  if (WATCH) WATCH.g.draw(renderer, scene, camera, dt); else renderer.render(scene, camera);
  if (window.__testHook) window.__testHook({ time, P, army, crowd, place, mode, input });
  requestAnimationFrame(frame);
}

let titleWorld = null;
// title backdrop: a quiet look at the stable while the title is up
$('titleName').textContent = NAMES.activity;
$('tagline').textContent = NAMES.tagline;
$('titleStart').addEventListener('click', () => { startAudio(); openMenu('title'); });
(async () => {
  place = null;
  if (WATCH) { requestAnimationFrame(frame); return; } // no title: watch-run.js chooses where to go
  const fieldPreview = makeField('ford', 0.4); look = LOOKS.ford;
  scene.fog.color.set(look.fog.color); scene.fog.density = look.fog.density; hemi.color.set(look.light.sky); hemi.groundColor.set(look.light.ground); hemi.intensity = look.light.hemiI; sun.color.set(look.light.sun); sun.intensity = look.light.sunI;
  const w = new World(scene, fieldPreview, look, 0.5);
  camera.position.set(-260, w.groundY(-260, -200) + 30, -200); camera.lookAt(0, 10, 0);
  sun.position.set(-200, 300, -300);
  world = null; titleWorld = w;
  w.update(0, camera, 0, null);
  if (params.get('go')) { startAudio(); titleWorld.dispose(); titleWorld = null; go(params.get('go')); }
  requestAnimationFrame(frame);
})();
const _load = loadPlace;
// remove the title backdrop when the first place loads
loadPlace = async function (id) { if (titleWorld) { titleWorld.dispose(); titleWorld = null; } return _load(id); };
window.__fray = { go: (id) => go(id), get army() { return army; }, P, get place() { return place; }, get fx() { return fx; }, look(y, p) { camYaw = y; if (p != null) camPitch = p; }, get crowd() { return crowd; }, camera, renderer };

// Watch me play: hand the run the things it needs to see and aim.
if (WATCH) WATCH.expose({
  THREE, scene, camera, renderer, P, sun, hemi, horse, rider, load: (id) => loadPlace(id), throughPortal() {}, shape() {}, muster() {}, men: () => quality, soldier: null, draw: (r, s, c) => r.render(s, c),
  get place() { return place; }, get field() { return field; }, get world() { return world; }, get army() { return army; }, get crowd() { return crowd; },
  get fx() { return fx; }, get portal() { return portal; }, get look() { return look; }, get camYaw() { return camYaw; }, set camYaw(v) { camYaw = v; }, set camPitch(v) { camPitch = v; },
});
