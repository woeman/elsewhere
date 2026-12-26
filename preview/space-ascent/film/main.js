// a burn through the Veil: the Rebethan lifts off the pad by the quarters, flies low over the sea and
// the cloud deck, or climbs through the ozone layer and the Veil into open space.
import * as THREE from 'three';
import { EffectComposer } from 'three/addons/postprocessing/EffectComposer.js';
import { RenderPass } from 'three/addons/postprocessing/RenderPass.js';
import { UnrealBloomPass } from 'three/addons/postprocessing/UnrealBloomPass.js';
import { ShaderPass } from 'three/addons/postprocessing/ShaderPass.js';
import { OutputPass } from 'three/addons/postprocessing/OutputPass.js';
import { ART } from '../art.js';
import { STATIONS, BAND } from '../stations.js';
import { Radio } from '../radio.js';
import { makePassView } from '../pass.js';
import { createRelay, PIRATE } from '../relay.js';
import { makeShip } from './ship.js';
import {
  U, R, C, toWorld, altitudeOf, upAt, planOf, groundHeight, PAD,
  makeSky, makePlanet, makeSea, makeClouds, makeOzone, makeAurora, makeGiant, makePuffs, makeIslands, makeQuarters,
  cloudAt, ozoneU, QUARTERS, ISLANDS,
} from './world.js';
import { paintCosmos, cosmosReady } from './cosmos.js';
import { makeSights } from './sights.js';

const $ = (id) => document.getElementById(id);
const smooth = (x, a, b) => { const t = Math.min(1, Math.max(0, (x - a) / (b - a))); return t * t * (3 - 2 * t); };
const lerp = (a, b, t) => a + (b - a) * t;
const params = new URLSearchParams(location.search);

const WATCH = window.Watch || null; // the game playing itself, see watch.js

// ---------- Renderer ----------
const canvas = $('c');
const renderer = new THREE.WebGLRenderer({ canvas, antialias: true, logarithmicDepthBuffer: true, powerPreference: 'high-performance', preserveDrawingBuffer: params.has('test') });
renderer.setPixelRatio(Math.min(devicePixelRatio, 1.75));
renderer.toneMapping = THREE.ACESFilmicToneMapping;
renderer.toneMappingExposure = 0.72;
const scene = new THREE.Scene();
const camera = new THREE.PerspectiveCamera(62, 1, 0.3, 1e8);
scene.add(camera);

// Sky reflections: a tiny cube map of the sky, re-rendered as the ship moves.
const skyScene = new THREE.Scene();
const cubeRT = new THREE.WebGLCubeRenderTarget(64, { type: THREE.HalfFloatType });
const cubeCam = new THREE.CubeCamera(1, 1e8, cubeRT);
skyScene.add(makeSky());
const envMap = cubeRT.texture;

const sky = makeSky(); scene.add(sky);
scene.add(makePlanet());
const sea = makeSea(); sea.uniforms.uEnv.value = envMap; scene.add(sea.mesh);
const islands = makeIslands(), quarters = makeQuarters(envMap); scene.add(islands, quarters);
const clouds = makeClouds(); clouds.forEach((c) => scene.add(c));
const ozone = makeOzone(); scene.add(ozone);
scene.add(makeAurora());
scene.add(makeGiant());
const puffs = makePuffs(); scene.add(puffs.mesh);

const sunLight = new THREE.DirectionalLight(0xffffff, 3);
const hemi = new THREE.HemisphereLight(0x8fb4ff, 0x203040, 0.6);
scene.add(sunLight, sunLight.target, hemi);

// The sights beyond the Veil, and the light they throw on the ship.
const sights = makeSights(scene, renderer, camera);
const sightLight = new THREE.DirectionalLight(0xffffff, 0);
scene.add(sightLight, sightLight.target);

const ship = makeShip(envMap, renderer);
scene.add(ship.root);
const relay = createRelay(scene,C,R);
const passView = makePassView();
let passLookSign = 0;
let tuned = false, guide = '', quiet = false;
const dialled = () => !!(radio && radio.on && Math.abs(radio.freq - PIRATE) < 0.11);

// Spray off the sea when skimming low.
const SPRAY = 600;
const sprayPos = new Float32Array(SPRAY * 3), sprayVel = new Float32Array(SPRAY * 3), sprayLife = new Float32Array(SPRAY);
const sprayG = new THREE.BufferGeometry();
sprayG.setAttribute('position', new THREE.BufferAttribute(sprayPos, 3));
sprayG.setAttribute('life', new THREE.BufferAttribute(sprayLife, 1));
const spray = new THREE.Points(sprayG, new THREE.ShaderMaterial({
  transparent: true, depthWrite: false, uniforms: { uScale: { value: 600 }, uLight: { value: new THREE.Color(1, 1, 1) } },
  vertexShader: `#include <common>
    #include <logdepthbuf_pars_vertex>
    attribute float life; uniform float uScale; varying float vL;
    void main(){ vL = life; vec4 mv = modelViewMatrix * vec4(position,1.0); gl_Position = projectionMatrix * mv;
      gl_PointSize = life > 0.0 ? uScale * (1.2 + (1.0 - life) * 2.5) / -mv.z : 0.0;
      #include <logdepthbuf_vertex>
    }`,
  fragmentShader: `#include <common>
    #include <logdepthbuf_pars_fragment>
    uniform vec3 uLight; varying float vL;
    void main(){
      #include <logdepthbuf_fragment>
      float d = length(gl_PointCoord - 0.5) * 2.0; float a = smoothstep(1.0, 0.0, d) * vL * 0.55;
      if (a < 0.01) discard; gl_FragColor = vec4(uLight, a);
    }`,
}));
spray.frustumCulled = false; scene.add(spray);
let sprayIdx = 0;

// ---------- Post: bloom, heat shimmer, whiteout, grain ----------
const composer = new EffectComposer(renderer);
composer.renderTarget2.samples = 4; // smooth edges: only the picture itself is multisampled, not the effects after it
composer.addPass(new RenderPass(scene, camera));
const bloom = new UnrealBloomPass(new THREE.Vector2(256, 256), 0.45, 0.55, 1.6);
// The stock blur stops dead at one sigma, so anything very bright glows as a square. Tighten the bell so it glows
// round, keep its strength, and cap how much a sun can pour in once the air is gone.
bloom.separableBlurMaterials.forEach((m) => {
  const c = m.uniforms.gaussianCoefficients.value, n = c.length, sum = (a) => a.reduce((x, y, i) => x + (i ? 2 : 1) * y, 0), was = sum(c), g = c.map((_, i) => Math.exp(-0.5 * Math.pow(i / (n / 2.5), 2))), k = was / sum(g);
  for (let i = 0; i < n; i++) c[i] = g[i] * k;
});
const bright = bloom.materialHighPassFilter; bright.uniforms.uMax = { value: 60 };
bright.fragmentShader = bright.fragmentShader.replace('uniform float smoothWidth;', 'uniform float smoothWidth; uniform float uMax;').replace('float v = dot(', 'if (isnan(texel.r + texel.g + texel.b) || isinf(texel.r + texel.g + texel.b)) texel = vec4(0.0); texel.rgb *= min(1.0, uMax / max(max(texel.r, max(texel.g, texel.b)), 1e-4)); float v = dot(');
composer.addPass(bloom);
const fx = new ShaderPass({
  uniforms: {
    tDiffuse: { value: null }, uTime: { value: 0 }, uHeat: { value: 0 }, uWhite: { value: 0 }, uWhiteCol: { value: new THREE.Color(1, 1, 1) },
    uFlash: { value: 0 }, uFlashCol: { value: new THREE.Color(1, 0.6, 0.9) }, uAber: { value: 0 },
  },
  vertexShader: `varying vec2 vUv; void main(){ vUv = uv; gl_Position = projectionMatrix * modelViewMatrix * vec4(position,1.0); }`,
  fragmentShader: `uniform sampler2D tDiffuse; uniform float uTime, uHeat, uWhite, uFlash, uAber; uniform vec3 uWhiteCol, uFlashCol; varying vec2 vUv;
    float h12(vec2 p){ vec3 p3 = fract(vec3(p.xyx) * 0.1031); p3 += dot(p3, p3.yzx + 33.33); return fract((p3.x + p3.y) * p3.z); }
    void main(){
      vec2 uv = vUv;
      float n1 = sin(uv.y * 70.0 + uTime * 31.0) * sin(uv.x * 41.0 - uTime * 19.0);
      float n2 = sin(uv.y * 27.0 - uTime * 14.0 + uv.x * 11.0) * sin(uv.x * 63.0 + uTime * 23.0);
      uv += vec2(n1, n2) * 0.0028 * uHeat * (0.4 + 0.6 * smoothstep(0.9, 0.2, uv.y));
      vec2 c = uv - 0.5; float ab = uAber * dot(c, c);
      vec3 col = vec3(texture2D(tDiffuse, uv - c * ab).r, texture2D(tDiffuse, uv).g, texture2D(tDiffuse, uv + c * ab).b); if (isnan(col.r + col.g + col.b)) col = vec3(0.0);
      col = mix(col, uWhiteCol, uWhite);
      col += uFlashCol * uFlash;
      col *= 1.0 - dot(c, c) * 0.5;
      col += (h12(vUv * 1931.0 + fract(uTime * 7.0) * 311.0) - 0.5) * 0.012;
      gl_FragColor = vec4(col, 1.0);
    }`,
});
composer.addPass(fx);
composer.addPass(new OutputPass());

// If a machine can't keep up, draw a little smaller rather than stutter (and put it back if that didn't help).
const pr0 = Math.min(devicePixelRatio, 1.75), easeOff = { k: 1, n: 0, t: 0, before: 0, done: params.has('sky') };
function pace(ms) {
  if (easeOff.done || ms > 250 || document.hidden) return;
  easeOff.t += ms; if (++easeOff.n < 100) return;
  const avg = easeOff.t / easeOff.n; easeOff.n = easeOff.t = 0;
  if (easeOff.before) { if (avg > easeOff.before * 0.94) { easeOff.k /= 0.84; easeOff.done = true; easeOff.before = 0; setPR(); return; } easeOff.before = 0; }
  if (avg > 23 && easeOff.k > 0.55) { easeOff.before = avg; easeOff.k *= 0.84; setPR(); }
}
function setPR() { renderer.setPixelRatio(pr0 * easeOff.k); composer.setPixelRatio(pr0 * easeOff.k); sights.ease(easeOff.k); resize(); }

function resize() {
  const w = innerWidth, h = innerHeight;
  renderer.setSize(w, h, false); composer.setSize(w, h);
  camera.aspect = w / h; camera.updateProjectionMatrix();
  U.uPix.value = (camera.fov * Math.PI / 180) / (h * renderer.getPixelRatio());
  spray.material.uniforms.uScale.value = h * renderer.getPixelRatio() * 0.9;
}
addEventListener('resize', resize); resize();

// ---------- Sun ----------
let sunHold = null; // watch.js may ask for its own light
let timeIdx = 0, sunEl = ART.times[0].elev, sunAz = ART.times[0].azim;
const sunDir = U.uSunDir.value;
function sunFromAngles(el, az) {
  const e = THREE.MathUtils.degToRad(el), a = THREE.MathUtils.degToRad(az);
  return sunDir.set(Math.sin(a) * Math.cos(e), Math.sin(e), -Math.cos(a) * Math.cos(e)).normalize();
}
// JS twin of the shader's sunTrans(): colour of sunlight reaching a point.
const BR = [5.8e-6 * 3.4, 13.5e-6 * 3.4, 33.1e-6 * 3.4], BM = 2.1e-5 * 1.6;
function sunColor(p, out) {
  const x = p.clone().sub(C);
  const b = x.dot(sunDir), c = x.lengthSq() - (R - 60) ** 2, h = b * b - c;
  if (h > 0 && -b - Math.sqrt(h) > 0) return out.setRGB(0, 0, 0);
  const ca = x.lengthSq() - (R + 16000) ** 2, T = -b + Math.sqrt(Math.max(0, b * b - ca));
  let odR = 0, odM = 0;
  for (let j = 0; j < 8; j++) {
    const u0 = j / 8, u1 = (j + 1) / 8, um = (u0 + u1) / 2, t = T * um * um, dt = T * (u1 * u1 - u0 * u0);
    const hh = Math.max(0, x.clone().addScaledVector(sunDir, t).length() - R);
    odR += Math.exp(-hh / 3000) * dt; odM += Math.exp(-hh / 900) * dt;
  }
  const art = 1 + 2.2 * Math.exp(-Math.max(0, x.length() - R) / 1800); odR *= art; odM *= art;
  return out.setRGB(Math.exp(-(BR[0] * odR + BM * 1.1 * odM)), Math.exp(-(BR[1] * odR + BM * 1.1 * odM)), Math.exp(-(BR[2] * odR + BM * 1.1 * odM)));
}

// ---------- Ship state ----------
const S = {
  state: 'parked', pos: new THREE.Vector3(), q: new THREE.Quaternion(), vel: new THREE.Vector3(), speed: 0,
  liftT: 0, av: { p: 0, y: 0, r: 0 }, heat: 0, shim: 0, rattle: 0, boost: 0, thrust: 0,
};
const padTop = toWorld(PAD.x, PAD.h + 0.9 + 1.95, PAD.z);
function padQuat() {
  const up = upAt(padTop);
  const fwd = new THREE.Vector3(0.25, 0, 1).projectOnPlane(up).normalize();
  const x = new THREE.Vector3().crossVectors(up, fwd);
  return new THREE.Quaternion().setFromRotationMatrix(new THREE.Matrix4().makeBasis(x, up, fwd));
}
function toPad() {
  S.state = 'parked'; S.pos.copy(padTop); S.q.copy(padQuat()); S.vel.set(0, 0, 0); S.speed = 0; S.liftT = 0; S.reached = 0;
  shown.clear();
  relay.reset();
  passView.reset();
  passLookSign = 0;
  quiet = false;
}
const shown = new Set(), met = new Set();
toPad();

// ---------- Input ----------
const keys = new Set();
let invert = false;
addEventListener('keydown', (e) => {
  if (e.repeat && !['Comma', 'Period'].includes(e.code)) { keys.add(e.code); return; }
  keys.add(e.code);
  onPress(e.code);
  if (['Space', 'ArrowUp', 'ArrowDown', 'ArrowLeft', 'ArrowRight'].includes(e.code)) e.preventDefault();
});
addEventListener('keyup', (e) => keys.delete(e.code));
addEventListener('blur', () => keys.clear());
const K = (...c) => c.some((k) => keys.has(k));

let pad = null, padPrev = [];
function readPad() {
  const ps = navigator.getGamepads ? navigator.getGamepads() : [];
  pad = null;
  for (const p of ps) if (p && p.connected) { pad = p; break; }
  if (!pad) return;
  const now = pad.buttons.map((b) => b.pressed);
  now.forEach((v, i) => { if (v && !padPrev[i]) onPress('pad' + i); });
  padPrev = now;
  $('padhint').textContent = 'Controller connected';
}
const dz = (v, d = 0.14) => (Math.abs(v) < d ? 0 : (v - Math.sign(v) * d) / (1 - d));
const btn = (i) => (pad && pad.buttons[i] ? pad.buttons[i].value : 0);
const axis = (i) => (pad && pad.axes[i] !== undefined ? dz(pad.axes[i]) : 0);

let camMode = 0; // 0 chase, 1 cockpit
const cabinS = { speed: 0, thrust: 0, boost: 0, alt: 0, av: null };
let hudOff = false;
function onPress(code) {
  started || (code !== 'pad9' && code !== 'KeyM' && code !== 'Escape' && start());
  switch (code) {
    case 'KeyC': case 'pad2': camMode = (camMode + 1) % 2; break;
    case 'KeyR': case 'pad8': toPad(); caption('Back on the pad'); break;
    case 'KeyT': case 'pad10': timeIdx = (timeIdx + 1) % ART.times.length; caption(ART.times[timeIdx].name); break;
    case 'KeyN': case 'pad3': radio && (radio.toggle(), caption(radio.on ? 'Radio on' : 'Radio off')); break;
    case 'BracketRight': case 'pad13': radio && radio.seek(1); break;
    case 'BracketLeft': case 'pad12': radio && radio.seek(-1); break;
    case 'Minus': radio && radio.volume(-0.1); break;
    case 'Equal': radio && radio.volume(0.1); break;
    case 'KeyH': $('help').classList.toggle('show'); break;
    case 'KeyV': invert = !invert; caption(invert ? 'Flight-style pitch (push to dive)' : 'Up is up'); break;
    case 'KeyF': ship.flipModel(); break;
    case 'KeyP': case 'pad11': hudOff = !hudOff; document.body.classList.toggle('photo', hudOff); break;
  }
}

// ---------- Audio ----------
let actx = null, radio = null, sfx = null, started = false;
function start() {
  if (started) return;
  started = true;
  $('title').classList.add('gone'); document.body.classList.remove('pre');
  if (!(window.Watch && Watch.tv)) try {
    actx = new (window.AudioContext || window.webkitAudioContext)();
    const master = actx.createGain(); master.gain.value = 0.9; master.connect(actx.destination);
    radio = new Radio(actx, master);
    sfx = makeSfx(actx, master);
  } catch (e) { console.warn('audio unavailable', e); }
  caption(ART.times[timeIdx].name + ' at the quarters. Hold Space or RT to lift off.');
}
$('go').addEventListener('click', start);
// Leaving for the Wander cards (M, or hold Start): stop the radio and engines.
addEventListener('wander:leaving', () => { try { actx && actx.close(); } catch (e) {} });
canvas.addEventListener('pointerdown', () => { start(); actx && actx.resume(); });

function makeSfx(ctx, out) {
  const nb = ctx.createBuffer(1, ctx.sampleRate * 2, ctx.sampleRate), d = nb.getChannelData(0);
  let b = 0; for (let i = 0; i < d.length; i++) { b = (b + 0.02 * (Math.random() * 2 - 1)) / 1.02; d[i] = b * 3.5; }
  const wn = ctx.createBuffer(1, ctx.sampleRate * 2, ctx.sampleRate), w = wn.getChannelData(0);
  for (let i = 0; i < w.length; i++) w[i] = Math.random() * 2 - 1;
  const src = (buf) => { const s = ctx.createBufferSource(); s.buffer = buf; s.loop = true; s.start(); return s; };
  const g = (v) => { const n = ctx.createGain(); n.gain.value = v; return n; };
  const f = (t, fr, q = 0.7) => { const n = ctx.createBiquadFilter(); n.type = t; n.frequency.value = fr; n.Q.value = q; return n; };
  const rumbleF = f('lowpass', 120), rumble = g(0); src(nb).connect(rumbleF).connect(rumble).connect(out);
  const windF = f('bandpass', 600, 0.5), wind = g(0); src(wn).connect(windF).connect(wind).connect(out);
  const rattleF = f('bandpass', 90, 3), rattle = g(0); src(wn).connect(rattleF).connect(rattle).connect(out);
  return {
    update(thr, boost, speed, density, rat, cloud, space) {
      const T = ctx.currentTime;
      rumbleF.frequency.setTargetAtTime(90 + thr * 260 + boost * 300, T, 0.1);
      rumble.gain.setTargetAtTime((0.06 + thr * 0.32 + boost * 0.2) * (1 - space * 0.6), T, 0.1);
      windF.frequency.setTargetAtTime(300 + Math.min(speed, 900) * 2.2, T, 0.1);
      wind.gain.setTargetAtTime(Math.min(1, speed / 500) * Math.min(1, density * 1.6) * 0.22 + cloud * 0.15, T, 0.1);
      rattle.gain.setTargetAtTime(rat * 0.5, T, 0.05);
    },
    chime(notes) {
      const T = ctx.currentTime;
      notes.forEach((m, i) => {
        const o = ctx.createOscillator(); o.frequency.value = 440 * Math.pow(2, (m - 69) / 12);
        const gg = g(0); gg.gain.setValueAtTime(0, T + i * 0.12); gg.gain.linearRampToValueAtTime(0.06, T + i * 0.12 + 0.01); gg.gain.setTargetAtTime(0, T + i * 0.12 + 0.02, 0.9);
        o.connect(gg).connect(out); o.start(T + i * 0.12); o.stop(T + i * 0.12 + 5);
      });
    },
  };
}

// ---------- Drag and drop: the real Rebethan, or tracks for the radio ----------
addEventListener('dragover', (e) => { e.preventDefault(); document.body.classList.add('drop'); });
addEventListener('dragleave', () => document.body.classList.remove('drop'));
addEventListener('drop', async (e) => {
  e.preventDefault(); document.body.classList.remove('drop');
  const files = [...e.dataTransfer.files];
  const glb = files.find((f) => /\.(glb|gltf)$/i.test(f.name));
  const audio = files.filter((f) => f.type.startsWith('audio/') || /\.(mp3|ogg|wav|m4a|flac)$/i.test(f.name));
  if (glb) { caption('Loading ' + glb.name + '…'); try { await ship.loadModel(await glb.arrayBuffer()); caption('The Rebethan is aboard. F flips it if it faces backwards.'); } catch (err) { caption('That model would not load: ' + err.message); } }
  if (audio.length) { start(); radio && radio.addFiles(audio); caption(audio.length + ' new station' + (audio.length > 1 ? 's' : '') + ' on the dial'); }
});
$('loadglb').addEventListener('change', async (e) => {
  const f = e.target.files[0]; if (!f) return;
  try { await ship.loadModel(await f.arrayBuffer()); caption('The Rebethan is aboard.'); } catch (err) { caption('That model would not load.'); }
});
fetch('../models/Rebethan.glb').then((r) => (r.ok ? r.arrayBuffer() : null)).then((b) => b && ship.loadModel(b)).catch(() => {});

// ---------- Captions ----------
let capT = 0;
function caption(text,duration=4.5) { if (WATCH) return; $('cap').textContent = text; $('cap').classList.add('on'); capT = duration; }

// ---------- Simulation ----------
const tmp = new THREE.Vector3(), tmp2 = new THREE.Vector3(), up = new THREE.Vector3(), fwd = new THREE.Vector3();
const qa = new THREE.Quaternion();
const X = new THREE.Vector3(1, 0, 0), Y = new THREE.Vector3(0, 1, 0), Z = new THREE.Vector3(0, 0, 1);
const camQ = new THREE.Quaternion();
let camYaw = 0, camPitch = 0, camIdle = 0, lookBack = 0, t = 0, ozFlash = 0, lastAlt = 0, tuneHold = 0;
const sunCol = new THREE.Color(), puffSun = new THREE.Color();
let orbitT = 0, climbW = 0;
const climbM = new THREE.Matrix4(), climbQ = new THREE.Quaternion();

function step(dt) {
  ship.tickPilot(dt, camMode !== 1);
  t += dt; U.uTime.value = t;
  readPad();

  // Sun eases toward the chosen time of day.
  const tgt = sunHold || ART.times[timeIdx];
  sunEl += (tgt.elev - sunEl) * Math.min(1, dt * 0.8);
  sunAz += (tgt.azim - sunAz) * Math.min(1, dt * 0.8);
  sunFromAngles(sunEl, sunAz);

  // Controls.
  // Up is up: W, the up arrow and the left stick pushed up all raise the nose (V switches to flight-style).
  let pitchIn = (K('KeyW', 'ArrowUp') ? 1 : 0) - (K('KeyS', 'ArrowDown') ? 1 : 0) - axis(1);
  if (invert) pitchIn = -pitchIn;
  const steer = (K('KeyD', 'ArrowRight') ? 1 : 0) - (K('KeyA', 'ArrowLeft') ? 1 : 0) + axis(0);
  const rollIn = (K('KeyE') ? 1 : 0) - (K('KeyQ') ? 1 : 0) + btn(5) - btn(4);
  const thrust = Math.min(1, (K('Space') ? 1 : 0) + btn(7));
  const brake = Math.min(1, (K('KeyX', 'ControlLeft', 'ControlRight') ? 1 : 0) + btn(6));
  const boost = Math.min(1, (K('ShiftLeft', 'ShiftRight') ? 1 : 0) + btn(0));
  const camX = (K('KeyL') ? 1 : 0) - (K('KeyJ') ? 1 : 0) + axis(2);
  const camY = (K('KeyI') ? 1 : 0) - (K('KeyK') ? 1 : 0) - axis(3);
  const lb = K('KeyB') || btn(1) > 0.5;

  // Radio tuning: tap for a small step, hold to sweep.
  if (radio) {
    const tuneDir = (K('Period') || btn(15) > 0.5 ? 1 : 0) - (K('Comma') || btn(14) > 0.5 ? 1 : 0);
    if (tuneDir) { if (tuneHold === 0) radio.tune(tuneDir * 0.1); tuneHold += dt; if (tuneHold > 0.3) radio.tune(tuneDir * dt * 2.4); }
    else tuneHold = 0;
  }

  let alt = altitudeOf(S.pos);
  upAt(S.pos, up);
  const space = smooth(alt, 3000, 22000);
  const density = Math.exp(-Math.max(alt, 0) / 3000);
  const heatDensity = Math.exp(-Math.max(alt, 0) / 5200);
  fwd.copy(Z).applyQuaternion(S.q);

  S.thrust += ((S.state === 'flying' || S.state === 'lifting' ? Math.max(thrust, S.state === 'lifting' ? 0.6 : 0.12) : 0) - S.thrust) * Math.min(1, dt * 5);
  S.boost += ((S.state === 'flying' ? boost * Math.max(thrust, 0.3) : 0) - S.boost) * Math.min(1, dt * 4);

  const wasLifting = S.state === 'lifting';
  if (S.state === 'parked') {
    if (thrust > 0.2 && started) { S.state = 'lifting'; S.liftT = 0; caption('Lift-off'); }
  } else if (S.state === 'lifting') {
    S.liftT += dt;
    const v = Math.min(S.liftT, 2.4) * 10;
    S.pos.addScaledVector(up, v * dt);
    // Ease the nose up a touch as she rises.
    qa.setFromAxisAngle(X, -0.08 * dt); S.q.multiply(qa);
    if (S.liftT > 3.4) { S.state = 'flying'; S.speed = 50; S.vel.copy(fwd).multiplyScalar(30).addScaledVector(up, 20); }
  } else {
    // Rotation, with a little weight.
    const k = Math.min(1, dt * 5);
    S.av.p += (pitchIn * 1.2 - S.av.p) * k;
    S.av.y += (steer * lerp(0.8, 1.0, space) - S.av.y) * k;
    const rightW = tmp.set(-1, 0, 0).applyQuaternion(S.q), shipUp = tmp2.copy(Y).applyQuaternion(S.q);
    const bank = Math.atan2(-rightW.dot(up), shipUp.dot(up));
    const level = (1 - Math.pow(Math.abs(fwd.dot(up)), 4)) * (Math.abs(rollIn) > 0.1 ? 0 : 1) * lerp(1, 0.12, space);
    const bankTarget = steer * 0.6 * (1 - space * 0.8);
    S.av.r += (rollIn * 2.3 + (bankTarget - bank) * 2.6 * level - S.av.r) * k;
    qa.setFromAxisAngle(X, -S.av.p * dt); S.q.multiply(qa);
    const upLocal = tmp.copy(up).applyQuaternion(qa.copy(S.q).invert());
    const yawAxis = upLocal.lerp(Y, space).normalize();
    qa.setFromAxisAngle(yawAxis, -S.av.y * dt); S.q.multiply(qa);
    qa.setFromAxisAngle(Z, S.av.r * dt); S.q.multiply(qa);
    S.q.normalize();
    fwd.copy(Z).applyQuaternion(S.q);

    // Speed.
    // Top speed opens up only as the air thins, so the climb through the layers takes its time.
    const sp = smooth(alt, 7000, 32000);
    const maxS = lerp(230, 2600, sp) * (1 + S.boost * 0.8);
    const acc = lerp(40, 300, sp) * (1 + S.boost * 1.2);
    if (thrust > 0.05) { if (S.speed < maxS) S.speed += acc * thrust * dt; }
    else if (brake > 0.05) S.speed -= lerp(90, 420, space) * brake * dt;
    else S.speed += (lerp(80, S.speed, space) - S.speed) * 0.4 * dt;
    if (S.speed > maxS) S.speed += (maxS - S.speed) * Math.min(1, dt * (0.25 + heatDensity * 1.5));
    S.speed -= 9.8 * fwd.dot(up) * dt * (1 - space) * 0.5;
    S.speed = Math.max(S.speed, space > 0.5 ? 0 : lerp(20, 0, space * 2));
    tmp.copy(fwd).multiplyScalar(S.speed);
    // Slow ships answer sooner, so she can be flown close in among the sights.
    S.vel.lerp(tmp, 1 - Math.exp(-dt * lerp(3.5, lerp(1.8, 0.5, smooth(S.speed, 250, 1300)), space)));
    S.pos.addScaledVector(S.vel, dt);
    if (sights.bump(S.pos, S.vel)) { S.speed *= 1 - Math.min(0.6, dt * 1.2); S.rattleHit = 1; }
  }

  // Ground and sea.
  alt = altitudeOf(S.pos); upAt(S.pos, up);
  const plan = planOf(S.pos);
  const gh = plan ? groundHeight(plan.x, plan.z) : -30;
  const floor = Math.max(gh, 0) + 2.4;
  if (S.state === 'flying' && alt < floor) {
    S.pos.addScaledVector(up, floor - alt);
    const vd = S.vel.dot(up); if (vd < 0) S.vel.addScaledVector(up, -vd);
    if (fwd.dot(up) < 0.05) { qa.setFromAxisAngle(X, -0.9 * dt); S.q.multiply(qa); }
    if (gh > 0) S.speed *= 1 - Math.min(0.5, dt * 1.5);
    alt = floor;
  }
  const overSea = gh < 0;
  if (wasLifting && S.state === 'flying') caption('You have control', 3.1);
  if (S.state === 'flying' && lastAlt < ART.veil && alt >= ART.veil) relay.place(S);
  relay.measure(S,t,alt);
  tuned=dialled();
  if(radio) radio.pirateReception = relay.reception;
  if (S.state === 'flying' && overSea && alt < 16 && S.speed > 35) emitSpray(Math.min(1, (16 - alt) / 12) * Math.min(1, S.speed / 200), dt);
  updateSpray(dt);

  // Heat, rattle, clouds, layers.
  S.heat += (smooth(S.speed, 480, 1500) * Math.min(1, heatDensity * 4.5) - S.heat) * Math.min(1, dt * 2);
  // Climbing hard through the thick air: heat shimmer and a rattle in the frame.
  const climbing = smooth(fwd.dot(up), 0.15, 0.6) * smooth(S.speed, 220, 480) * smooth(alt, 200, 1500) * (1 - smooth(alt, 11000, 17000));
  S.shim += (climbing - S.shim) * Math.min(1, dt * 1.5);
  const cloud = Math.min(1, cloudAt(S.pos, t) * 9);
  const transonic = Math.exp(-(((S.speed - 340) / 70) ** 2)) * density;
  S.rattle = Math.min(1, S.heat * 0.9 + S.shim * 0.45 + transonic * 0.6 + cloud * 0.35 + S.boost * density * 0.15 + (S.state === 'lifting' ? 0.35 : 0));
  if (radio) radio.interference = cloud * 0.8 + S.heat * 0.4;

  if (S.state === 'flying') {
    if (alt < 300) shown.clear();
    for (const L of ART.layers) {
      if (L.say && lastAlt < L.alt && alt >= L.alt && !shown.has(L.alt)) {
        shown.add(L.alt);
        if (L.alt===ART.veil && tuned) caption('The Veil',3.6);
        else if(L.alt!==30000 || !tuned) caption(L.say);
        if (L.alt === ART.ozone) { ozFlash = 1; sfx && sfx.chime([76, 83, 88, 95]); }
        else if (L.alt === ART.veil) sfx && sfx.chime([64, 71, 76, 83]);
        else if (L.alt === ART.cloudTop) sfx && sfx.chime([72, 79]);
      }
    }
  }
  if (lastAlt > ART.ozone && alt <= ART.ozone && S.state === 'flying') ozFlash = 0.7;
  lastAlt = alt;
  ozFlash = Math.max(0, ozFlash - dt * 0.9);
  ozoneU.uFlash.value = ozFlash;
  U.uCamAlt.value = alt;

  // Ship visuals.
  ship.root.position.copy(S.pos); ship.root.quaternion.copy(S.q);
  ship.setFlame(S.state === 'parked' ? 0 : S.thrust, S.boost, t);
  ship.setHeat(S.heat, t);
  ship.setLegs(S.state === 'parked' || (S.state === 'lifting' && S.liftT < 1.2), dt);
  ship.tick(t);
  cabinS.speed = S.speed; cabinS.thrust = S.thrust; cabinS.boost = S.boost; cabinS.alt = alt; cabinS.av = S.av;
  ship.setCabin(camMode === 1, cabinS, t, dt);

  // Camera. The only changes are to the chase view. The pilot owns all flight inputs.
  const manual = Math.abs(camX) + Math.abs(camY) > 0.05;
  const hand=passView.update(dt,S,relay,tuned,{manual,reverse:lb,cockpit:camMode===1,
    turning:Math.abs(steer)+Math.abs(pitchIn)+Math.abs(rollIn)>.16,camIdle});
  camYaw+=hand.handYaw; camPitch+=hand.handPitch;
  if (manual) { camYaw -= camX * 2.4 * dt; camPitch += camY * 1.7 * dt; camIdle = 0; }
  else { camIdle += dt; if (camIdle > 1.8) { camYaw = Math.atan2(Math.sin(camYaw), Math.cos(camYaw)) * Math.exp(-dt * 1.4); camPitch *= Math.exp(-dt * 1.4); } }
  camPitch = Math.max(-1.3, Math.min(1.3, camPitch));
  // Keep the same direction throughout a look-back gesture, including its release.
  if(lb && !passLookSign && passView.weight>.001)passLookSign=passView.yaw<0?-1:1;
  if(!lb && lookBack<.001)passLookSign=0;
  lookBack += ((lb ? 1 : 0) - lookBack) * Math.min(1, dt * 4);

  if (!started || (S.state === 'parked' && camIdle > 25)) {
    // Idle: a slow orbit around the ship on the pad, framing the sunset.
    orbitT += dt * 0.06;
    const a = orbitT + 2.6;
    const pos = tmp.set(Math.sin(a) * 46, 13, Math.cos(a) * 46).applyQuaternion(padQuat()).add(S.pos);
    camera.position.copy(pos);
    camera.up.copy(upAt(S.pos));
    camera.lookAt(tmp2.copy(S.pos).addScaledVector(camera.up, 4));
    camQ.copy(S.q);
  } else {
    camQ.slerp(S.q, 1 - Math.exp(-dt * lerp(5, 2.5, space)));
    const yaw=camYaw+(passLookSign ? lerp(passView.yaw,passLookSign*Math.PI,lookBack) : passView.yaw+Math.PI*lookBack);
    const view = qa.copy(camMode === 1 ? S.q : camQ)
      .multiply(new THREE.Quaternion().setFromAxisAngle(Y, yaw))
      .multiply(new THREE.Quaternion().setFromAxisAngle(X, -camPitch - passView.pitch - (camMode === 0 ? 0.1 : 0)));
    if (camMode === 0) {
      const dist = 19 + Math.min(S.speed, 700) * 0.012 + S.boost * 5;
      camera.position.copy(tmp.set(-passView.side*4.55*passView.weight, 3.2+5.65*passView.weight, -dist-11.5*passView.weight).applyQuaternion(view).add(S.pos));
    } else {
      camera.position.copy(tmp.copy(ship.cockpit).applyQuaternion(S.q).add(S.pos));
    }
    camera.quaternion.copy(view).multiply(new THREE.Quaternion().setFromAxisAngle(Y, Math.PI));
    // Climb cam: in a steep climb with the camera left alone, swing out beside the ship so the
    // horizon, the falling cloud deck and the darkening sky stay in the frame.
    // When receiving the relay use the normal forward chase view beyond the Veil.
    const easeForward = tuned && relay.placed ? smooth(alt,ART.veil,ART.veil + 2000) : 0;
    const steep = camMode === 0 ? (1-easeForward) * smooth(fwd.dot(up), 0.5, 0.85) * smooth(camIdle, 0.5, 2.5) * (1 - lookBack) * (1 - smooth(alt, 30000, 60000)) : 0;
    climbW += (steep - climbW) * Math.min(1, dt * 1.2);
    if (climbW > 0.001) {
      const side = tmp.set(-1, 0, 0).applyQuaternion(S.q).projectOnPlane(up);
      if (side.lengthSq() < 1e-4) side.set(1, 0, 0).projectOnPlane(up);
      side.normalize();
      const dist = 26 + Math.min(S.speed, 700) * 0.02;
      const cp = tmp2.copy(S.pos).addScaledVector(side, dist).addScaledVector(up, -dist * 0.12).addScaledVector(fwd, dist * 0.1);
      climbM.lookAt(cp, S.pos, up);
      camera.position.lerp(cp, climbW);
      camera.quaternion.slerp(climbQ.setFromRotationMatrix(climbM), climbW);
    }
    // Keep the chase camera out of the sea and the hills.
    const cplan = planOf(camera.position);
    if (cplan) {
      const cg = Math.max(groundHeight(cplan.x, cplan.z), 0) + 1.5, ca = altitudeOf(camera.position);
      if (ca < cg) camera.position.addScaledVector(upAt(camera.position, tmp2), cg - ca);
    }
  }
  const shake = S.rattle * (camMode ? 0.05 : 0.22) + ozFlash * 0.05;
  if (shake > 0.001) {
    camera.position.x += (Math.sin(t * 47) + Math.sin(t * 91.3)) * shake * 0.5;
    camera.position.y += (Math.sin(t * 53.7) + Math.sin(t * 77.1)) * shake * 0.5;
    camera.rotateZ(Math.sin(t * 41) * shake * 0.01);
  }
  camera.fov = 62 + (9 + (camera.aspect<1.3?7:0))*passView.weight*(1-smooth(relay.distance,235,520)) + S.boost * 8 * (1 - space * 0.5) + Math.min(S.speed, 400) * 0.006;
  camera.updateProjectionMatrix();

  if (WATCH) WATCH.shoot(camera, dt); // the run's own camera, before everything that follows it

  // Sky follows the camera; the near-planet discs follow the point under the camera.
  sky.position.copy(camera.position);
  const camUp = upAt(camera.position, tmp);
  const foot = tmp2.copy(C).addScaledVector(camUp, R);
  qa.setFromUnitVectors(Y, camUp);
  for (const m of [sea.mesh, ozone, ...clouds]) { m.position.copy(foot); m.quaternion.copy(qa); }
  const camAlt = altitudeOf(camera.position);
  U.uCamAlt.value = camAlt;
  U.uSpaceK.value = smooth(camAlt, 9000, 24000);
  // Nothing that hugs the planet is drawn from far off.
  sea.mesh.visible = camAlt < 26500; islands.visible = camAlt < 160000; quarters.visible = camAlt < 26000; ozone.visible = camAlt < 16000;
  const deck = camAlt < 40500; for (const m of clouds) m.visible = deck;
  // Draw cloud layers back to front.
  const below = camAlt < (ART.cloudBase + ART.cloudTop) / 2;
  clouds.forEach((m, i) => (m.renderOrder = 2 + (below ? clouds.length - i : i)));
  puffs.update(camera.position, t);

  // Lights for the ship (from the same atmosphere).
  sunColor(S.pos, sunCol);
  sunLight.color.copy(sunCol); sunLight.intensity = 3.2;
  sunLight.position.copy(S.pos).addScaledVector(sunDir, 100); sunLight.target.position.copy(S.pos);
  const day = smooth(up.dot(sunDir), -0.2, 0.3);
  hemi.color.setRGB(0.35 + 0.2 * day, 0.5 + 0.25 * day, 0.9).multiplyScalar(lerp(0.05, 0.7, day) * (1 - space * 0.85) + 0.03);
  hemi.groundColor.setRGB(0.1, 0.16, 0.2).multiplyScalar(lerp(0.05, 0.5, day) * (1 - space));
  sunColor(tmp.copy(C).addScaledVector(up, R + (ART.cloudBase + ART.cloudTop) / 2), puffSun);
  puffs.mesh.material.uniforms.uPuffSun.value.copy(puffSun).multiplyScalar(U.uSunI.value * 0.3 * Math.max(0.05, up.dot(sunDir) + 0.15)).add(new THREE.Color(0.04, 0.05, 0.08));
  puffs.mesh.material.uniforms.uPuffAmb.value.setRGB(0.25, 0.3, 0.42).multiplyScalar(lerp(0.08, 1.4, day));
  spray.material.uniforms.uLight.value.copy(sunCol).multiplyScalar(1.6 * day).add(new THREE.Color(0.15, 0.18, 0.22).multiplyScalar(0.3 + day));

  sights.update(t, dt, S, S.thrust + S.boost * 0.8);
  sightLight.position.copy(S.pos).addScaledVector(sights.light.dir, 100); sightLight.target.position.copy(S.pos);
  sightLight.color.copy(sights.light.col); sightLight.intensity = 4.5 * sights.light.k;
  { const k = U.uSpaceK.value; hemi.color.r += 0.34 * k; hemi.color.g += 0.4 * k; hemi.color.b += 0.75 * k; hemi.groundColor.r += 0.42 * k; hemi.groundColor.g += 0.16 * k; hemi.groundColor.b += 0.36 * k; } // starlight and cloudlight, so she never goes quite black

  // Post.
  fx.uniforms.uTime.value = t;
  fx.uniforms.uHeat.value = Math.min(1, S.heat * 1.2 + S.shim * 0.7 + (S.state === 'lifting' ? 0.5 : 0) + S.boost * density * 0.4);
  const white = Math.min(0.92, cloudAt(camera.position, t) * 8);
  fx.uniforms.uWhite.value = white;
  fx.uniforms.uWhiteCol.value.copy(puffSun).multiplyScalar(lerp(0.3, 2.0, day)).add(new THREE.Color(0.22, 0.25, 0.3).multiplyScalar(0.15 + day));
  fx.uniforms.uFlash.value = ozFlash * 0.25;
  fx.uniforms.uAber.value = 0.004 + S.boost * lerp(0.02, 0.007, space) + S.heat * 0.03;
  bloom.strength = 0.4 + space * 0.2; bright.uniforms.uMax.value = lerp(60, 7, space);
  // A camera's auto-exposure: stop down in the glare of orbit.
  const sunUp = up.dot(sunDir);
  renderer.toneMappingExposure = lerp(0.72, 0.4, smooth(camAlt, 8000, 40000)) * lerp(1, 0.6, smooth(sunUp, 0.1, 0.8) * (1 - space)) * lerp(1, 2.2, smooth(-sunUp, 0.05, 0.4) * (1 - space));

  if (window.Watch && Watch.air) Watch.air(dt, t);
  if (sfx) sfx.update(S.state === 'parked' ? 0 : S.thrust, S.boost, S.speed, density, S.rattle, white, space);
  if (radio) radio.update(dt);
  if (WATCH) return;
  if (sights.current && !met.has(sights.current.key)) { met.add(sights.current.key); caption(sights.current.name, 5); }
  guide=relay.guide(S,camera,alt,tuned);
  hud(alt, dt, white, brake);
}

const sprayV = new THREE.Vector3();
function emitSpray(amount, dt) {
  const n = Math.floor(amount * 220 * dt + Math.random());
  const right = tmp2.set(-1, 0, 0).applyQuaternion(S.q);
  for (let i = 0; i < n; i++) {
    const k = sprayIdx = (sprayIdx + 1) % SPRAY;
    const side = Math.random() < 0.5 ? -1 : 1;
    sprayV.copy(S.pos).addScaledVector(up, -altitudeOf(S.pos) + 0.5).addScaledVector(right, side * (2 + Math.random() * 3)).addScaledVector(fwd, -4 - Math.random() * 6);
    sprayPos[k * 3] = sprayV.x; sprayPos[k * 3 + 1] = sprayV.y; sprayPos[k * 3 + 2] = sprayV.z;
    sprayV.copy(up).multiplyScalar(4 + Math.random() * 9).addScaledVector(right, side * (3 + Math.random() * 5)).addScaledVector(S.vel, 0.25);
    sprayVel[k * 3] = sprayV.x; sprayVel[k * 3 + 1] = sprayV.y; sprayVel[k * 3 + 2] = sprayV.z;
    sprayLife[k] = 1;
  }
}
function updateSpray(dt) {
  for (let k = 0; k < SPRAY; k++) {
    if (sprayLife[k] <= 0) continue;
    sprayLife[k] -= dt * 0.9;
    sprayVel[k * 3] += up.x * -9.8 * dt; sprayVel[k * 3 + 1] += up.y * -9.8 * dt; sprayVel[k * 3 + 2] += up.z * -9.8 * dt;
    sprayPos[k * 3] += sprayVel[k * 3] * dt; sprayPos[k * 3 + 1] += sprayVel[k * 3 + 1] * dt; sprayPos[k * 3 + 2] += sprayVel[k * 3 + 2] * dt;
  }
  sprayG.attributes.position.needsUpdate = true; sprayG.attributes.life.needsUpdate = true;
}

// ---------- HUD ----------
const fmtAlt = (a) => (a < 10000 ? Math.round(a).toLocaleString() + ' m' : (a / 1000).toFixed(a < 100000 ? 1 : 0) + ' km');
function hud(alt, dt, white, brake=0) {
  let layer = ART.layers[0].name;
  for (const L of ART.layers) if (alt >= L.alt) layer = L.name;
  if (S.state === 'parked') layer = ART.layers[0].name;
  else if (alt < 40) layer = 'Skimming the sea';
  if (white > 0.05) layer = 'In the cloud';
  $('layer').textContent = layer;
  $('alt').textContent = fmtAlt(Math.max(0, alt));
  $('spd').textContent = Math.round(S.speed * 3.6).toLocaleString() + ' km/h';
  $('meter').style.setProperty('--a', Math.min(1, Math.log10(Math.max(1, alt)) / Math.log10(200000)));
  if (capT > 0) { capT -= dt; if (capT <= 0) $('cap').classList.remove('on'); }
  const handover = capT > 0 && $('cap').textContent === 'You have control';
  const contact = relay.placed && alt>=ART.veil && relay.distance<40000;
  let hint = '';
  if (S.state==='parked') hint = 'Hold Space or RT to lift off';
  else if (handover) hint = (pad ? 'Tip the left stick ' : 'Tap ')+(pad?(invert?'down':'up'):(invert?'S':'W'))+(pad?' to climb  ·  A to boost':' to climb  ·  Shift to boost');
  else if (tuned && relay.distance<1500 && relay.ahead(S) && S.speed<20 && S.vel.length()<60)
    hint=pad?'Feather RT to drift past':'Tap Space to drift past';
  else if (tuned && relay.distance<1800 && brake>.05 && S.speed<100) hint=pad?'Release LT to coast':'Release X to coast';
  else if (guide==='brake' && S.speed>60) hint = pad?'Feather LT  ·  aim for 175 km/h':'Tap X  ·  aim for 175 km/h';
  else if (guide==='back' && !passView.watching && lookBack<.15) hint='Hold B to look back';
  else if (tuned && contact && relay.ahead(S) && alt<19500 && S.thrust>.35) hint=pad?'Release RT to coast':'Release thrust to coast';
  if(tuned && contact) quiet=true;
  if (radio && actx.state==='suspended' && radio.on && !hint) hint='Click the flight view for sound';
  $('hint').textContent=hint;
  $('hint').classList.toggle('lit',!!hint);
  const invite=contact && relay.ahead(S) && !quiet && radio && radio.on && alt<28500;
  $('listen').hidden=!invite;
  $('listen').textContent = '99.3 FM  ·  '+(pad?'D-pad ↓':'Press ]')+
      (radio && Math.abs(radio.freq-90.1)<.05?' twice':' to seek');
  $('radio').classList.toggle('faint',!!invite);
  if (radio) {
    const st = radio.locked || (radio.bestStr > 0.25 ? radio.best : null);
    $('rfreq').textContent = radio.freq.toFixed(1);
    $('rname').textContent = !radio.on ? 'Off' : st ? st.name : 'Static';
    $('rgenre').textContent = !radio.on ? 'N or Y to switch on' : st ? st.genre : 'Tune with , and . or the d-pad';
    $('needle').style.left = ((radio.freq - BAND[0]) / (BAND[1] - BAND[0]) * 100) + '%';
    $('radio').classList.toggle('locked', !!radio.locked && radio.on);
    if(tuned && relay.placed){
      $('rname').textContent='Low Orbit Bossa';
      $('rgenre').textContent='Pirate relay   ·   '+relay.range+'   ·   '+Math.round(radio.bestStr*100)+'% signal';
    }
    $('sig').style.width = (radio.on ? radio.bestStr * 100 : 0) + '%';
  }
}
// Dial markings.
$('dial').insertAdjacentHTML('beforeend', STATIONS.map((s) => `<i style="left:${((s.freq - BAND[0]) / (BAND[1] - BAND[0])) * 100}%"></i>`).join('') +
  [88, 92, 96, 100, 104, 108].map((f) => `<b style="left:${((f - BAND[0]) / (BAND[1] - BAND[0])) * 100}%">${f}</b>`).join(''));

// ---------- Loop ----------
let last = performance.now(), frame = 0;
function render() {
  if (cosmosReady()) sights.build(1); else paintCosmos(renderer);
  if (frame % (U.uSpaceK.value > 0.99 ? 24 : 3) === 0) {
    cubeCam.position.copy(camera.position);
    cubeCam.update(renderer, skyScene);
    envMap.needsPMREMUpdate = true;
  }
  frame++;
  sights.paint();
  composer.render();
}
function loop(now) {
  if (frame > 150) pace(now - last);
  const dt = Math.min(0.05, (now - last) / 1000); last = now;
  if (!window.__pause) { step(dt); render(); }
  if (WATCH && !window.WATCH_PLANET && !WATCH.begun && cosmosReady() && sights.ready && frame > 30) WATCH.begin();
  requestAnimationFrame(loop);
}

// Test hooks (used by the headless check; harmless otherwise).
window.__dbg = {
  S, start, toPad, cloudAt, toWorld, camera, sights, renderer, scene, U, ART, ship,
  place(alt, pitchDeg = 0, yawDeg = 0, speed = 200) {
    started = true; $('title').classList.add('gone'); document.body.classList.remove('pre');
    S.state = 'flying'; S.speed = speed;
    S.pos.copy(toWorld(PAD.x, alt, PAD.z + 400));
    const q = padQuat();
    q.multiply(new THREE.Quaternion().setFromAxisAngle(Y, THREE.MathUtils.degToRad(yawDeg)));
    q.multiply(new THREE.Quaternion().setFromAxisAngle(X, THREE.MathUtils.degToRad(-pitchDeg)));
    S.q.copy(q); S.vel.copy(Z).applyQuaternion(q).multiplyScalar(speed); camQ.copy(q); lastAlt = alt;
  },
  cam(yaw, pitch, mode = 0, back = 0) { camYaw = yaw; camPitch = pitch; camMode = mode; lookBack = back; camIdle = -1e9; },
  time(i) { timeIdx = i; sunEl = ART.times[i].elev; sunAz = ART.times[i].azim; },
  frames(n, dt = 1 / 30) { for (let i = 0; i < n; i++) { step(dt); } render(); },
  keys,
};

// Watch me play: hand the flight over to the run in watch.js.
if (WATCH && !window.WATCH_PLANET) {
  started = true; document.body.classList.remove('pre'); document.body.classList.add('photo'); $('title').classList.add('gone');
  WATCH.expose({
    THREE, S, camera, sights, ship, envMap, ART, R, C, PAD, altitudeOf, upAt, toWorld, groundHeight, toPad, cloudAt, relay,
    get sunDir() { return sunDir; }, get t() { return t; }, get inside() { return camMode === 1; },
    // Set the scene, in the dark between fades.
    put(pos, dir, upv, speed) {
      const z = tmp.copy(dir).normalize(), x = tmp2.crossVectors(upv, z).normalize(), y = new THREE.Vector3().crossVectors(z, x);
      S.state = 'flying'; S.pos.copy(pos); S.q.setFromRotationMatrix(climbM.makeBasis(x, y, z)); S.vel.copy(z).multiplyScalar(speed); S.speed = speed; S.av.p = S.av.y = S.av.r = 0; S.thrust = 0.6; S.heat = S.shim = 0;
      camQ.copy(S.q); camYaw = camPitch = 0; climbW = 0; lastAlt = altitudeOf(pos); ART.layers.forEach((l) => shown.add(l.alt)); sights.trailReset(pos); ozFlash = 0;
    },
    sun(el, az, now) { sunHold = el === null ? null : { elev: el, azim: az }; if (now && el !== null) { sunEl = el; sunAz = az; } },
    time(i) { sunHold = null; timeIdx = i; sunEl = ART.times[i].elev; sunAz = ART.times[i].azim; },
    view(mode) { camMode = mode; },
  });
}
// Watch me play (watch-run.js): hand over the world, then the run flies it with the virtual controller.
if (WATCH && window.WATCH_PLANET) WATCH.expose({ THREE, S, U, R, C, ART, PAD, QUARTERS, ISLANDS, scene, camera, renderer, composer, bloom, fx, ship, relay, sky, sea, clouds, puffs, ozone, ozoneU, spray, sunDir, sunLight, hemi, envMap, sunColor, toWorld, altitudeOf, upAt, planOf, groundHeight, cloudAt, padQuat, toPad, start, resize,
  setTime(i) { timeIdx = i; sunEl = ART.times[i].elev; sunAz = ART.times[i].azim; sunFromAngles(sunEl, sunAz); }, setSun(el, az) { ART.times[timeIdx].elev = sunEl = el; ART.times[timeIdx].azim = sunAz = az; sunFromAngles(el, az); },
  settle() { camQ.copy(S.q); lastAlt = altitudeOf(S.pos); ozFlash = 0; climbW = 0; S.av.p = S.av.y = S.av.r = 0; sprayLife.fill(0); }, freshEnv() { cubeCam.position.copy(camera.position); cubeCam.update(renderer, skyScene); envMap.needsPMREMUpdate = true; }, get t() { return t; } });

// Keep the flight across a page update.
const hot = window.claude?.hot;
function boot(d) {
  if (d && d.pos) { S.pos.fromArray(d.pos); S.q.fromArray(d.q); S.speed = d.speed; S.state = d.state === 'parked' ? 'parked' : 'flying'; timeIdx = d.timeIdx || 0; }
  requestAnimationFrame(loop);
}
hot?.snapshot?.(() => ({ pos: S.pos.toArray(), q: S.q.toArray(), speed: S.speed, state: S.state, timeIdx }));
hot?.ready ? hot.ready(boot) : boot(hot?.data ?? {});
