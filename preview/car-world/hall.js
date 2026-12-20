// The Rally Hall: a long showroom behind the rally bay with sixteen real rally cars on plinths,
// oldest by the door, newest at the far end. Walk the aisle car by car, look round each one,
// read its placard, and take any of them out on the Braes.
// Layout and flow are mechanics; colours sit in HALL_LOOK below (art), cars in legends-art.js.
import * as THREE from 'three';
import { LEGENDS, HALL_WORDS } from './legends.js';
import { buildCar } from './carmodel.js';
import { rng } from './noise.js';

// ART: the hall's palette. Dark concrete, warm timber, one white-hot light per car.
export const HALL_LOOK = {
  floor: '#24262a', floorFleck: '#3a3d42', wall: '#2e2c2a', wallLow: '#1d1c1b', beam: '#4a3626', ceiling: '#141414',
  plinth: '#16171a', plinthEdge: '#f2c014', strip: '#fff1d6', key: '#fff4e2', fill: '#9fb0d0',
  placard: '#f4f1e6', placardInk: '#151515', accent: '#f2c014', door: '#2f6fd6',
};

const SLOT = 7.6, ROW_X = 5.4, FIRST_Z = -7, HALL_W = 19, N_SLOTS = Math.ceil(LEGENDS.length / 2);
const HALL_L = -FIRST_Z + SLOT * N_SLOTS + 4;
const R = rng(1985);
const std = (color, o = {}) => new THREE.MeshStandardMaterial({ color, roughness: 0.8, ...o });

function canvasTex(w, h, draw, repeat) {
  const c = document.createElement('canvas'); c.width = w; c.height = h;
  draw(c.getContext('2d'), w, h);
  const t = new THREE.CanvasTexture(c); t.colorSpace = THREE.SRGBColorSpace; t.anisotropy = 8;
  if (repeat) { t.wrapS = t.wrapT = THREE.RepeatWrapping; t.repeat.set(repeat[0], repeat[1]); }
  return t;
}

// where each car stands: zig-zag down the aisle, oldest first
export function slotOf(i) {
  const side = i % 2 === 0 ? -1 : 1, slot = Math.floor(i / 2);
  return { side, x: side * ROW_X, z: FIRST_Z - slot * SLOT, rot: side < 0 ? Math.PI / 2 - 0.62 : -Math.PI / 2 + 0.62 };
}

function wrapText(g, text, x, y, maxW, lh) {
  const words = text.split(' '); let line = '';
  for (const w of words) {
    const t = line ? line + ' ' + w : w;
    if (g.measureText(t).width > maxW && line) { g.fillText(line, x, y); y += lh; line = w; } else line = t;
  }
  if (line) g.fillText(line, x, y);
}

function placardTex(c, n) {
  const L = HALL_LOOK;
  return canvasTex(512, 340, (g, w, h) => {
    g.fillStyle = L.placard; g.fillRect(0, 0, w, h);
    g.fillStyle = L.accent; g.fillRect(0, 0, 14, h);
    g.fillStyle = L.placardInk;
    g.font = '800 64px "Barlow Condensed", Arial Narrow, sans-serif'; g.fillText(String(c.year), 36, 70);
    g.font = '600 22px "Barlow Condensed", Arial Narrow, sans-serif'; g.fillStyle = '#6a655c'; g.textAlign = 'right'; g.fillText(`${n + 1} / ${LEGENDS.length}`, w - 24, 44); g.textAlign = 'left';
    g.fillStyle = L.placardInk; g.font = '800 38px "Barlow Condensed", Arial Narrow, sans-serif'; wrapText(g, c.name, 36, 118, w - 60, 40);
    g.font = '600 24px "Barlow Condensed", Arial Narrow, sans-serif'; g.fillStyle = '#4a463f';
    g.fillText(c.team, 36, 196); g.fillText(c.crew, 36, 226);
    g.font = '400 22px Barlow, Arial, sans-serif'; g.fillStyle = L.placardInk; wrapText(g, c.feat, 36, 268, w - 60, 28);
  });
}

function bannerTex(c, colorA, colorB) {
  return canvasTex(256, 768, (g, w, h) => {
    g.fillStyle = '#121214'; g.fillRect(0, 0, w, h);
    g.fillStyle = colorA; g.fillRect(0, 0, w, h * 0.72);
    g.fillStyle = colorB; g.fillRect(0, h * 0.72, w, 18);
    g.save(); g.translate(w / 2, h * 0.36); g.rotate(-Math.PI / 2);
    g.fillStyle = colorB; g.font = '800 150px "Barlow Condensed", Arial Narrow, sans-serif'; g.textAlign = 'center'; g.textBaseline = 'middle';
    g.fillText(String(c.year), 0, 0); g.restore();
    g.fillStyle = '#f4f1e6'; g.font = '700 30px "Barlow Condensed", Arial Narrow, sans-serif'; g.textAlign = 'center';
    const short = c.name.split(' ').slice(0, 2).join(' ');
    g.fillText(short.toUpperCase(), w / 2, h * 0.82);
    g.font = '600 22px "Barlow Condensed", Arial Narrow, sans-serif'; g.fillStyle = 'rgba(244,241,230,.7)';
    g.fillText(c.crew.split(' · ')[0].toUpperCase(), w / 2, h * 0.88);
  });
}

function floorTex() {
  return canvasTex(512, 512, (g, w, h) => {
    g.fillStyle = HALL_LOOK.floor; g.fillRect(0, 0, w, h);
    for (let i = 0; i < 14000; i++) { g.fillStyle = `rgba(${R() < 0.5 ? '255,255,255' : '0,0,0'},${R() * 0.06})`; g.fillRect(R() * w, R() * h, 2, 2); }
    g.strokeStyle = 'rgba(0,0,0,0.45)'; g.lineWidth = 3; g.strokeRect(1, 1, w - 2, h - 2);
  }, [HALL_W / 4, HALL_L / 4]);
}

function stageMural() {
  return canvasTex(1024, 384, (g, w, h) => {
    g.fillStyle = '#e9e1cc'; g.fillRect(0, 0, w, h);
    g.strokeStyle = 'rgba(120,100,70,0.3)'; g.lineWidth = 1.5;
    for (let k = 0; k < 26; k++) { g.beginPath(); for (let x = 0; x <= w; x += 10) g.lineTo(x, 10 + k * 15 + Math.sin(x / 60 + k * 0.7) * 9); g.stroke(); }
    g.strokeStyle = '#c0322b'; g.lineWidth = 6; g.lineJoin = 'round'; g.beginPath(); g.moveTo(40, h - 40);
    for (let k = 0; k < 22; k++) g.lineTo(40 + k * 44 + R() * 20, 60 + R() * (h - 120));
    g.stroke();
    g.fillStyle = '#1b1b1b'; g.font = '800 64px "Barlow Condensed", Arial Narrow, sans-serif'; g.fillText(HALL_WORDS.sign, 40, 80);
    g.font = '600 28px "Barlow Condensed", Arial Narrow, sans-serif'; g.fillText('1964 – 2022 · sixteen cars that made the sport', 44, 118);
  });
}

// the two colours each banner uses, picked from the car's own livery spec
function bannerColours(model) {
  const c = model.spec.colors;
  const body = c.body || '#333', other = c.banner || c.roof || '#f2c014';
  return [body, other === body ? '#f4f1e6' : other];
}

export function makeHall(renderer) {
  const scene = new THREE.Scene();
  scene.background = new THREE.Color('#0c0c0d');
  const pmrem = new THREE.PMREMGenerator(renderer);
  return import('./vendor/RoomEnvironment.js').then(({ RoomEnvironment }) => {
    scene.environment = pmrem.fromScene(new RoomEnvironment(), 0.04).texture;
    scene.environmentIntensity = 0.7;
    return build(scene);
  });
}

function build(scene) {
  const L = HALL_LOOK;
  const zEnd = -HALL_L + 2;
  const midZ = (2 + zEnd) / 2;

  // shell
  const floor = new THREE.Mesh(new THREE.PlaneGeometry(HALL_W, HALL_L), new THREE.MeshStandardMaterial({ map: floorTex(), roughness: 0.28, metalness: 0.2 }));
  floor.rotation.x = -Math.PI / 2; floor.position.set(0, 0, midZ); floor.receiveShadow = true; scene.add(floor);
  const wallTex = canvasTex(256, 256, (g, w, h) => {
    g.fillStyle = L.wall; g.fillRect(0, 0, w, h);
    for (let i = 0; i < 3000; i++) { g.fillStyle = `rgba(${R() < 0.5 ? '255,255,255' : '0,0,0'},${R() * 0.05})`; g.fillRect(R() * w, R() * h, 3, 3); }
    g.fillStyle = 'rgba(0,0,0,0.25)'; g.fillRect(0, h - 4, w, 4); g.fillRect(w - 3, 0, 3, h);
  }, [HALL_L / 3, 2]);
  const WALL_H = 6.5;
  for (const sx of [-1, 1]) {
    const wall = new THREE.Mesh(new THREE.PlaneGeometry(HALL_L, WALL_H), new THREE.MeshStandardMaterial({ map: wallTex, roughness: 0.9 }));
    wall.rotation.y = -sx * Math.PI / 2; wall.position.set(sx * HALL_W / 2, WALL_H / 2, midZ); scene.add(wall);
    const skirt = new THREE.Mesh(new THREE.BoxGeometry(0.1, 0.9, HALL_L), std(L.wallLow)); skirt.position.set(sx * (HALL_W / 2 - 0.05), 0.45, midZ); scene.add(skirt);
  }
  const ceil = new THREE.Mesh(new THREE.PlaneGeometry(HALL_W, HALL_L), std(L.ceiling)); ceil.rotation.x = Math.PI / 2; ceil.position.set(0, WALL_H, midZ); scene.add(ceil);
  for (let z = 1; z > zEnd; z -= SLOT / 2) {
    const beam = new THREE.Mesh(new THREE.BoxGeometry(HALL_W, 0.45, 0.3), std(L.beam, { roughness: 0.7 })); beam.position.set(0, WALL_H - 0.25, z); scene.add(beam);
  }
  // light strips down the aisle
  for (const sx of [-1.6, 1.6]) {
    const strip = new THREE.Mesh(new THREE.BoxGeometry(0.12, 0.05, HALL_L - 4), new THREE.MeshBasicMaterial({ color: L.strip })); strip.position.set(sx, WALL_H - 0.5, midZ); scene.add(strip);
  }
  // aisle runner on the floor
  const runner = new THREE.Mesh(new THREE.PlaneGeometry(2.4, HALL_L - 3), std('#3a2a20', { roughness: 0.95 })); runner.rotation.x = -Math.PI / 2; runner.position.set(0, 0.005, midZ + 0.5); scene.add(runner);
  for (const sx of [-1.2, 1.2]) { const edge = new THREE.Mesh(new THREE.PlaneGeometry(0.06, HALL_L - 3), new THREE.MeshBasicMaterial({ color: L.accent })); edge.rotation.x = -Math.PI / 2; edge.position.set(sx, 0.007, midZ + 0.5); scene.add(edge); }

  // end wall with the stage mural, entrance wall with the door back to the garage
  const endWall = new THREE.Mesh(new THREE.PlaneGeometry(HALL_W, WALL_H), new THREE.MeshStandardMaterial({ map: wallTex.clone(), roughness: 0.9 }));
  endWall.position.set(0, WALL_H / 2, zEnd); scene.add(endWall);
  const mural = new THREE.Mesh(new THREE.PlaneGeometry(9, 3.4), new THREE.MeshStandardMaterial({ map: stageMural(), roughness: 0.7 })); mural.position.set(0, 3.3, zEnd + 0.03); scene.add(mural);
  const muralLight = new THREE.SpotLight(L.key, 80, 20, 0.6, 0.5, 1.4); muralLight.position.set(0, WALL_H - 0.4, zEnd + 6); muralLight.target.position.set(0, 3, zEnd); scene.add(muralLight, muralLight.target);
  const front = new THREE.Mesh(new THREE.PlaneGeometry(HALL_W, WALL_H), std(L.wall, { roughness: 0.9 })); front.rotation.y = Math.PI; front.position.set(0, WALL_H / 2, 2); scene.add(front);
  const doorGlow = new THREE.Mesh(new THREE.PlaneGeometry(2.4, 3.0), new THREE.MeshBasicMaterial({ color: '#ffcf8a' })); doorGlow.rotation.y = Math.PI; doorGlow.position.set(0, 1.5, 1.98); scene.add(doorGlow);

  // fill light: soft sky through the roof plus a cool bounce, one key spot follows the chosen car
  scene.add(new THREE.HemisphereLight('#d8dcea', '#2a2420', 0.55));
  const fill = new THREE.DirectionalLight(L.fill, 0.5); fill.position.set(-10, 20, 10); scene.add(fill);
  const key = new THREE.SpotLight(L.key, 220, 22, 0.55, 0.55, 1.3);
  key.castShadow = true; key.shadow.mapSize.set(2048, 2048); key.shadow.bias = -0.0004; key.shadow.camera.near = 2; key.shadow.camera.far = 20;
  scene.add(key, key.target);

  // ---- the cars ----
  const exhibits = LEGENDS.map((spec, i) => {
    const s = slotOf(i);
    const g = new THREE.Group(); g.position.set(s.x, 0, s.z); scene.add(g);
    const plinth = new THREE.Mesh(new THREE.CylinderGeometry(3.0, 3.1, 0.22, 64), std(L.plinth, { roughness: 0.35, metalness: 0.4 })); plinth.position.y = 0.11; plinth.receiveShadow = true; g.add(plinth);
    const edge = new THREE.Mesh(new THREE.TorusGeometry(3.04, 0.025, 6, 96), new THREE.MeshBasicMaterial({ color: L.plinthEdge })); edge.rotation.x = Math.PI / 2; edge.position.y = 0.2; g.add(edge);
    const model = buildCar(spec.id);
    model.group.position.y = 0.22; model.group.rotation.y = s.rot;
    g.add(model.group);
    // a soft contact shadow so the car sits down on the plinth even out of the key light
    const blob = new THREE.Mesh(new THREE.PlaneGeometry(2.4, 4.6), new THREE.MeshBasicMaterial({ map: canvasTex(64, 128, (cg, w, h) => { const gr = cg.createRadialGradient(w / 2, h / 2, 4, w / 2, h / 2, h / 2); gr.addColorStop(0, 'rgba(0,0,0,0.7)'); gr.addColorStop(1, 'rgba(0,0,0,0)'); cg.fillStyle = gr; cg.fillRect(0, 0, w, h); }), transparent: true, depthWrite: false }));
    blob.rotation.x = -Math.PI / 2; blob.rotation.z = s.rot; blob.position.y = 0.226; g.add(blob);
    // placard on a stand at the aisle edge of the plinth
    const stand = new THREE.Group();
    const post = new THREE.Mesh(new THREE.CylinderGeometry(0.03, 0.03, 0.95, 8), std('#2a2c30', { metalness: 0.8, roughness: 0.3 })); post.position.y = 0.47; stand.add(post);
    const card = new THREE.Mesh(new THREE.PlaneGeometry(0.9, 0.6), new THREE.MeshStandardMaterial({ map: placardTex(spec, i), roughness: 0.6 }));
    card.position.y = 1.08; card.rotation.x = -0.45; stand.add(card);
    // stands at the aisle edge on the far side, so it's beside the car in view rather than in front of it
    const pa = -s.side * 2.35;
    stand.position.set(Math.sin(pa) * 3.25, 0, Math.cos(pa) * 3.25); stand.rotation.y = pa - s.side * 0.5; g.add(stand);
    // tall banner on the wall behind
    const [ca, cb] = bannerColours(model);
    const banner = new THREE.Mesh(new THREE.PlaneGeometry(1.4, 4.2), new THREE.MeshStandardMaterial({ map: bannerTex(spec, ca, cb), roughness: 0.85 }));
    banner.position.set(s.side * (HALL_W / 2 - 0.04), 3.6, s.z); banner.rotation.y = -s.side * Math.PI / 2; scene.add(banner);
    // a small down-light so cars you're not looking at aren't in the dark
    const glowDisc = new THREE.Mesh(new THREE.CircleGeometry(0.5, 24).rotateX(Math.PI / 2), new THREE.MeshBasicMaterial({ color: L.strip })); glowDisc.position.set(s.x, WALL_H - 0.02, s.z); scene.add(glowDisc);
    return { spec, model, g, slot: s };
  });
  scene.traverse(o => { if (o.isMesh && o.material && !o.material.transparent) o.receiveShadow = true; });
  // a few warm pools of light shared by pairs of plinths (cheap: one light per two cars)
  for (let k = 0; k < N_SLOTS; k += 2) {
    const p = new THREE.PointLight('#ffe6c4', 45, 18, 1.6); p.position.set(0, WALL_H - 1, FIRST_Z - (k + 0.5) * SLOT); scene.add(p);
  }

  // ---- state & flow ----
  const camera = new THREE.PerspectiveCamera(50, 1, 0.1, 400);
  const state = { index: 0, yaw: 0, height: 0, t: 0, camPos: new THREE.Vector3(), camLook: new THREE.Vector3(), onChange: null, fresh: true };
  try { const v = +localStorage.getItem('braes.hall'); if (v >= 0 && v < LEGENDS.length) state.index = v; } catch { /* fresh */ }

  function select(i) {
    state.index = (i + LEGENDS.length) % LEGENDS.length;
    state.yaw = 0; state.height = 0;
    try { localStorage.setItem('braes.hall', String(state.index)); } catch { /* no storage */ }
    state.onChange?.();
  }
  const current = () => LEGENDS[state.index];
  function enter() { state.fresh = true; state.yaw = 0; state.height = 0; }

  const tmp = new THREE.Vector3();
  function update(dt, inp, browsing = true) {
    state.t += dt;
    if (browsing) {
      const e = inp.stickEdge();
      if (inp.pressed('left') || e.x < 0) select(state.index - 1);
      if (inp.pressed('right') || e.x > 0) select(state.index + 1);
      if (inp.pressed('up') || e.y < 0) select(state.index + 2);
      if (inp.pressed('down') || e.y > 0) select(state.index - 2);
      // I/J/K/L or the right stick: L swings the camera right round the car, J left;
      // I looks up (the camera dips and tilts up), K looks down. Never inverted.
      state.yaw = Math.max(-1.05, Math.min(1.05, state.yaw + inp.lookX * dt * 1.4));
      state.height = Math.max(-1.0, Math.min(2.2, state.height + inp.lookY * dt * 1.6));
    }
    const ex = exhibits[state.index], s = ex.slot;
    // the key light sits above and in front of the chosen car
    key.position.set(s.x * 0.35, 6.0, s.z + 3.2); key.target.position.set(s.x, 0.5, s.z);
    // camera: front three-quarter from the aisle, orbiting with the look keys
    const yaw0 = s.side < 0 ? 1.62 : -1.62; // from the aisle, a little ahead of the nose
    const yaw = yaw0 + state.yaw + Math.sin(state.t * 0.25) * 0.05;
    const r = 6.2;
    const desired = tmp.set(s.x + Math.sin(yaw) * r, 1.55 + state.height, s.z + Math.cos(yaw) * r);
    desired.x = Math.max(-HALL_W / 2 + 0.6, Math.min(HALL_W / 2 - 0.6, desired.x));
    const look = new THREE.Vector3(s.x, 0.85 - state.height * 0.25, s.z);
    if (state.fresh) { state.camPos.copy(desired).add(new THREE.Vector3(0, 0.4, 4)); state.camLook.copy(look); state.fresh = false; }
    const k = state.snap ? 1 : Math.min(1, dt * 2.6); // snap: test hook, jump straight there
    state.camPos.lerp(desired, k); state.camLook.lerp(look, k);
    camera.position.copy(state.camPos); camera.lookAt(state.camLook);
  }

  return { scene, camera, update, select, current, enter, state, exhibits };
}
