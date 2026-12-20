// The garage: an add-on to the boat shed with four bays, one per class. Each bay has a turntable on a
// lift: cars swap by sinking into the floor and rising again. The big door rolls up onto the car portal.
// Layout and flow are mechanics; every colour and prop choice comes from art.js (GARAGE).
import * as THREE from 'three';
import { GARAGE, PROPS } from 'art';
import { BAYS, carsInBay } from './catalog.js';
import { buildCar } from './carmodel.js';
import { rng } from './noise.js';

export const BAY_W = 5.8, BAY_D = 11, WALL_H = 4.6;
const PD = 8.5; // prop layout depth (props sit against the back wall)
const R = rng(404);

const std = (color, o = {}) => new THREE.MeshStandardMaterial({ color, roughness: 0.8, ...o });

function canvasTex(w, h, draw, repeat) {
  const c = document.createElement('canvas'); c.width = w; c.height = h;
  draw(c.getContext('2d'), w, h);
  const t = new THREE.CanvasTexture(c); t.colorSpace = THREE.SRGBColorSpace; t.anisotropy = 8;
  if (repeat) { t.wrapS = t.wrapT = THREE.RepeatWrapping; t.repeat.set(repeat[0], repeat[1]); }
  return t;
}

function floorTexture(look) {
  return canvasTex(512, 512, (g, w, h) => {
    g.fillStyle = look.floor; g.fillRect(0, 0, w, h);
    if (look.wood) {
      for (let y = 0; y < h; y += 32) {
        const shade = 0.85 + R() * 0.3;
        g.fillStyle = `rgba(${shade > 1 ? '255,220,180' : '30,15,5'},${Math.abs(1 - shade) * 0.6})`; g.fillRect(0, y, w, 32);
        g.fillStyle = 'rgba(20,10,4,0.6)'; g.fillRect(0, y, w, 2);
        const off = R() * w; g.fillRect(off, y, 2, 32);
        for (let k = 0; k < 18; k++) { g.strokeStyle = 'rgba(40,20,8,0.18)'; g.beginPath(); const yy = y + 4 + R() * 24; g.moveTo(0, yy); g.bezierCurveTo(w * 0.3, yy + R() * 6 - 3, w * 0.6, yy + R() * 6 - 3, w, yy); g.stroke(); }
      }
    } else {
      for (let i = 0; i < 9000; i++) { g.fillStyle = `rgba(${R() < 0.5 ? '255,255,255' : '0,0,0'},${R() * 0.05})`; g.fillRect(R() * w, R() * h, 2, 2); }
      g.strokeStyle = 'rgba(0,0,0,0.25)'; g.lineWidth = 2; g.strokeRect(1, 1, w - 2, h - 2);
      if (look.mudAmount) {
        for (let i = 0; i < 70 * look.mudAmount; i++) {
          const x = R() * w, y = R() * h, r = 6 + R() * 40;
          const gr = g.createRadialGradient(x, y, 0, x, y, r); gr.addColorStop(0, look.mud); gr.addColorStop(1, 'rgba(0,0,0,0)');
          g.globalAlpha = 0.35 + R() * 0.4; g.fillStyle = gr; g.beginPath(); g.arc(x, y, r, 0, 7); g.fill();
        }
        // tyre tracks in the mud
        g.globalAlpha = 0.5; g.fillStyle = look.mud;
        for (const x of [150, 362]) for (let y = 0; y < h; y += 10) g.fillRect(x + Math.sin(y / 40) * 6, y, 46, 5);
        g.globalAlpha = 1;
      }
    }
  });
}

function signTex(lines, bg, ink, w = 512, h = 160) {
  return canvasTex(w, h, (g) => {
    g.fillStyle = bg; g.beginPath(); g.roundRect(6, 6, w - 12, h - 12, 22); g.fill();
    g.strokeStyle = ink; g.lineWidth = 6; g.stroke();
    g.fillStyle = ink; g.textAlign = 'center';
    g.font = `bold ${lines[1] ? 56 : 70}px "Barlow Condensed", sans-serif`; g.fillText(lines[0], w / 2, lines[1] ? 78 : 102);
    if (lines[1]) { g.font = '32px "Barlow Condensed", sans-serif'; g.fillText(lines[1], w / 2, 124); }
  });
}

function pegboardTex(look) {
  return canvasTex(512, 256, (g, w, h) => {
    g.fillStyle = '#b08a5a'; g.fillRect(0, 0, w, h);
    g.fillStyle = 'rgba(40,25,10,0.55)';
    for (let y = 8; y < h; y += 16) for (let x = 8; x < w; x += 16) { g.beginPath(); g.arc(x, y, 2.4, 0, 7); g.fill(); }
    // tool silhouettes
    g.fillStyle = '#2a2a2a';
    const tool = (x, y, kind) => {
      g.save(); g.translate(x, y);
      if (kind === 0) { g.fillRect(-4, 0, 8, 70); g.beginPath(); g.arc(0, 0, 14, Math.PI, 0); g.fill(); } // spanner
      if (kind === 1) { g.fillRect(-3, 0, 6, 60); g.fillStyle = look.accent2; g.fillRect(-7, 60, 14, 36); g.fillStyle = '#2a2a2a'; } // screwdriver
      if (kind === 2) { g.fillRect(-3, 10, 6, 70); g.fillRect(-18, 0, 36, 14); } // hammer
      if (kind === 3) { g.beginPath(); g.arc(0, 30, 26, 0, 7); g.lineWidth = 6; g.strokeStyle = '#2a2a2a'; g.stroke(); } // coil
      g.restore();
    };
    for (let k = 0; k < 14; k++) tool(26 + k * 35, 30 + (k % 2) * 40, k % 4);
  });
}

function stageMapTex() {
  return canvasTex(256, 256, (g, w, h) => {
    g.fillStyle = '#efe8d6'; g.fillRect(0, 0, w, h);
    g.strokeStyle = 'rgba(120,100,70,0.35)'; g.lineWidth = 1;
    for (let k = 0; k < 14; k++) { g.beginPath(); for (let x = 0; x <= w; x += 8) g.lineTo(x, 20 + k * 17 + Math.sin(x / 30 + k) * 6); g.stroke(); }
    g.strokeStyle = '#c0322b'; g.lineWidth = 4; g.beginPath(); g.moveTo(30, 220);
    for (let k = 0; k < 9; k++) g.lineTo(30 + R() * 200, 30 + R() * 190);
    g.stroke();
    g.fillStyle = '#1b1b1b'; g.font = 'bold 22px sans-serif'; g.fillText('SS3 COILLE MHOR', 18, 28);
  });
}

function addTyreStack(parent, x, z, n, r = 0.34) {
  const m = std('#151618', { roughness: 0.95 });
  for (let k = 0; k < n; k++) {
    const t = new THREE.Mesh(new THREE.TorusGeometry(r, 0.12, 8, 18), m);
    t.rotation.x = Math.PI / 2; t.position.set(x + (R() - 0.5) * 0.05, 0.12 + k * 0.24, z); parent.add(t);
  }
}

function roundedBox(w, h, d, r = 0.05, color = '#888', o = {}) {
  const shape = new THREE.Shape();
  const x = -w / 2, y = -h / 2;
  shape.moveTo(x + r, y); shape.lineTo(x + w - r, y); shape.quadraticCurveTo(x + w, y, x + w, y + r);
  shape.lineTo(x + w, y + h - r); shape.quadraticCurveTo(x + w, y + h, x + w - r, y + h);
  shape.lineTo(x + r, y + h); shape.quadraticCurveTo(x, y + h, x, y + h - r); shape.lineTo(x, y + r); shape.quadraticCurveTo(x, y, x + r, y);
  const g = new THREE.ExtrudeGeometry(shape, { depth: d - r * 2, bevelEnabled: true, bevelSize: r, bevelThickness: r, bevelSegments: 3 });
  g.translate(0, 0, -(d - r * 2) / 2);
  return new THREE.Mesh(g, std(color, o));
}

function workbench(parent, x, z, rot, top = '#6b4a2e') {
  const g = new THREE.Group();
  const tb = roundedBox(2.2, 0.08, 0.8, 0.02, top); tb.position.y = 0.95; g.add(tb);
  for (const [a, b] of [[-1, -1], [-1, 1], [1, -1], [1, 1]]) { const l = new THREE.Mesh(new THREE.CylinderGeometry(0.04, 0.04, 0.95, 6), std('#2b2b2b')); l.position.set(a * 1.0, 0.47, b * 0.33); g.add(l); }
  const vice = roundedBox(0.25, 0.18, 0.2, 0.03, '#3a5a8a'); vice.position.set(0.8, 1.08, 0); g.add(vice);
  g.position.set(x, 0, z); g.rotation.y = rot; parent.add(g);
  return g;
}

function toolChest(parent, x, z, color) {
  const g = new THREE.Group();
  const body = roundedBox(1.1, 1.0, 0.55, 0.04, color, { roughness: 0.35, metalness: 0.4 }); body.position.y = 0.6; g.add(body);
  for (let k = 0; k < 5; k++) { const h = new THREE.Mesh(new THREE.BoxGeometry(0.7, 0.02, 0.02), std('#c9cdd2', { metalness: 1, roughness: 0.2 })); h.position.set(0, 0.25 + k * 0.18, 0.29); g.add(h); }
  for (const sx of [-0.45, 0.45]) for (const sz of [-0.2, 0.2]) { const w = new THREE.Mesh(new THREE.SphereGeometry(0.05, 8, 6), std('#111')); w.position.set(sx, 0.05, sz); g.add(w); }
  g.position.set(x, 0, z); parent.add(g);
}

// --- a rowing boat for the boat-shed glimpse
function rowingBoat(color) {
  const pts = [];
  for (let k = 0; k <= 10; k++) { const t = k / 10; pts.push(new THREE.Vector2(Math.sin(t * Math.PI) * 0.75 + 0.02, t * 4 - 2)); }
  const g = new THREE.LatheGeometry(pts, 16, Math.PI, Math.PI);
  g.rotateX(Math.PI / 2); g.rotateY(Math.PI / 2);
  const m = new THREE.Mesh(g, std(color, { side: THREE.DoubleSide, flatShading: true }));
  return m;
}

export function makeGarage(renderer, sound) {
  const scene = new THREE.Scene();
  // dusk over the water outside the doors
  const sky = document.createElement('canvas'); sky.width = 4; sky.height = 256;
  const sg0 = sky.getContext('2d'); const gr = sg0.createLinearGradient(0, 0, 0, 256);
  gr.addColorStop(0, GARAGE.shell.skyTop || '#0b1020'); gr.addColorStop(0.62, GARAGE.shell.skyMid || '#23304f'); gr.addColorStop(1, GARAGE.shell.skyLow || '#6a5a6e');
  sg0.fillStyle = gr; sg0.fillRect(0, 0, 4, 256);
  scene.background = new THREE.CanvasTexture(sky); scene.background.colorSpace = THREE.SRGBColorSpace;
  const pmrem = new THREE.PMREMGenerator(renderer);
  return import('./vendor/RoomEnvironment.js').then(({ RoomEnvironment }) => {
    scene.environment = pmrem.fromScene(new RoomEnvironment(), 0.04).texture;
    scene.environmentIntensity = 0.55;
    return build(scene, renderer, sound);
  });
}

function build(scene, renderer, sound) {
  const S = GARAGE.shell;
  const totalW = BAY_W * BAYS.length;
  const x0 = -totalW / 2;
  const bayX = i => x0 + BAY_W * (i + 0.5);

  // shell: back wall, roof with trusses, end walls, front wall with doors
  const wallMat = std(S.wall, { roughness: 0.9 });
  const back = new THREE.Mesh(new THREE.PlaneGeometry(totalW + 0.4, WALL_H + 1.4), wallMat); back.position.set(0, (WALL_H + 1.4) / 2, -BAY_D); scene.add(back);
  const roof = new THREE.Mesh(new THREE.PlaneGeometry(totalW + 0.4, BAY_D + 1), std(S.roof)); roof.rotation.x = Math.PI / 2; roof.position.set(0, WALL_H + 1.3, -BAY_D / 2 + 0.3); scene.add(roof);
  for (let k = 0; k <= BAYS.length * 2; k++) {
    const t = new THREE.Mesh(new THREE.BoxGeometry(0.16, 0.3, BAY_D + 0.6), std(S.beam)); t.position.set(x0 + k * BAY_W / 2, WALL_H + 1.0, -BAY_D / 2); scene.add(t);
  }
  const westWall = new THREE.Mesh(new THREE.PlaneGeometry(BAY_D, WALL_H + 1.4), wallMat); westWall.rotation.y = Math.PI / 2; westWall.position.set(x0, (WALL_H + 1.4) / 2, -BAY_D / 2); scene.add(westWall);
  // the door at the back of the rally bay into the Rally Hall (hall.js)
  {
    const hz = -3.2;
    const glow = new THREE.Mesh(new THREE.PlaneGeometry(1.7, 2.6), new THREE.MeshBasicMaterial({ color: '#ffd9a0' }));
    glow.rotation.y = Math.PI / 2; glow.position.set(x0 + 0.02, 1.3, hz); scene.add(glow);
    for (const dz of [-0.92, 0.92]) { const jamb = new THREE.Mesh(new THREE.BoxGeometry(0.16, 2.8, 0.16), std(S.beam)); jamb.position.set(x0 + 0.08, 1.4, hz + dz); scene.add(jamb); }
    const lintel = new THREE.Mesh(new THREE.BoxGeometry(0.16, 0.16, 2.0), std(S.beam)); lintel.position.set(x0 + 0.08, 2.8, hz); scene.add(lintel);
    const st = signTex(['RALLY HALL', 'sixteen legends · E / Y'], '#101114', '#f2c014');
    const sign = new THREE.Mesh(new THREE.PlaneGeometry(2.2, 0.62), new THREE.MeshStandardMaterial({ map: st, emissiveMap: st, emissive: '#ffffff', emissiveIntensity: 0.7, roughness: 0.6 }));
    sign.rotation.y = Math.PI / 2; sign.position.set(x0 + 0.04, 3.35, hz); scene.add(sign);
    const hallLight = new THREE.PointLight('#ffcf8a', 8, 7, 2); hallLight.position.set(x0 + 0.8, 2.2, hz); scene.add(hallLight);
  }
  // front wall above the doors and between them
  const header = new THREE.Mesh(new THREE.BoxGeometry(totalW, 1.4, 0.3), wallMat); header.position.set(0, WALL_H + 0.7, 0.15); scene.add(header);
  for (let k = 0; k <= BAYS.length; k++) { const p = new THREE.Mesh(new THREE.BoxGeometry(0.4, WALL_H, 0.4), std(S.beam)); p.position.set(x0 + k * BAY_W, WALL_H / 2, 0.15); scene.add(p); }

  // east wall shared with the boat shed, with an open doorway to it
  const eastX = -x0;
  const ew1 = new THREE.Mesh(new THREE.PlaneGeometry(BAY_D - 3.2, WALL_H + 1.4), wallMat); ew1.rotation.y = -Math.PI / 2; ew1.position.set(eastX, (WALL_H + 1.4) / 2, -BAY_D / 2 - 1.6); scene.add(ew1);
  const ew2 = new THREE.Mesh(new THREE.PlaneGeometry(3.2, WALL_H + 1.4 - 2.6), wallMat); ew2.rotation.y = -Math.PI / 2; ew2.position.set(eastX, 2.6 + (WALL_H + 1.4 - 2.6) / 2, -1.6); scene.add(ew2);
  // the boat shed beyond: dim, wooden, a boat on dark water
  const B = GARAGE.boatShed;
  const shedFloor = new THREE.Mesh(new THREE.PlaneGeometry(10, 12), std(B.wood)); shedFloor.rotation.x = -Math.PI / 2; shedFloor.position.set(eastX + 5, 0.01, -4); scene.add(shedFloor);
  const slip = new THREE.Mesh(new THREE.PlaneGeometry(3.4, 12), std(B.water, { roughness: 0.1, metalness: 0.3 })); slip.rotation.x = -Math.PI / 2; slip.position.set(eastX + 5.5, 0.03, -4); scene.add(slip);
  const boat = rowingBoat(B.boat); boat.position.set(eastX + 5.5, 0.35, -4); scene.add(boat);
  const shedWall = new THREE.Mesh(new THREE.PlaneGeometry(12, 6), std(B.wood)); shedWall.rotation.y = -Math.PI / 2; shedWall.position.set(eastX + 9, 3, -4); scene.add(shedWall);
  for (let k = 0; k < 4; k++) { const coil = new THREE.Mesh(new THREE.TorusGeometry(0.3, 0.05, 6, 16), std(B.rope)); coil.position.set(eastX + 8.9, 1.4 + k * 0.12, -6 + k * 0.6); coil.rotation.y = Math.PI / 2; scene.add(coil); }
  const shedLamp = new THREE.PointLight('#ffb870', 6, 12, 2); shedLamp.position.set(eastX + 5, 3.5, -4); scene.add(shedLamp);

  // ---- bays ----
  const bays = BAYS.map((id, i) => {
    const look = GARAGE.bays[id];
    const g = new THREE.Group(); g.position.x = bayX(i); scene.add(g);
    const floorMat = new THREE.MeshStandardMaterial({ map: floorTexture(look), roughness: look.polish ?? 0.85, metalness: look.polish ? 0.15 : 0 });
    const floor = new THREE.Mesh(new THREE.PlaneGeometry(BAY_W, BAY_D + 6), floorMat); floor.rotation.x = -Math.PI / 2; floor.position.set(0, 0, -BAY_D / 2 + 3); floor.receiveShadow = true; g.add(floor);
    // bay back wall panel
    const panel = new THREE.Mesh(new THREE.PlaneGeometry(BAY_W - 0.3, WALL_H), std(look.wall, { roughness: 0.85 })); panel.position.set(0, WALL_H / 2, -BAY_D + 0.02); g.add(panel);
    // partition fins between bays
    if (i > 0) { const fin = roundedBox(0.12, 2.4, 3.2, 0.04, S.beam); fin.position.set(-BAY_W / 2, 1.2, -BAY_D + 1.6); g.add(fin); }
    // accent light strip on the back wall
    const strip = new THREE.Mesh(new THREE.BoxGeometry(BAY_W - 1, 0.05, 0.05), std(look.accent, { emissive: look.accent, emissiveIntensity: 1.6 })); strip.position.set(0, WALL_H - 0.4, -BAY_D + 0.1); g.add(strip);
    // bay name sign
    const words = { rally: 'RALLY', super: 'HYPERCAR', sedan: 'SPORTS SALOON', vintage: 'VINTAGE' }[id];
    const sign = new THREE.Mesh(new THREE.PlaneGeometry(2.4, 0.75), new THREE.MeshStandardMaterial({ map: signTex([words], look.wood ? '#e9dcc0' : '#101114', look.wood ? '#3b2a1a' : look.accent), roughness: 0.6 }));
    sign.position.set(0, WALL_H - 1.0, -BAY_D + 0.06); g.add(sign);
    // overhead light
    const spot = new THREE.SpotLight(look.light, 60, 14, 0.75, 0.6, 1.6); spot.position.set(0, WALL_H + 0.8, -4.8); spot.target.position.set(0, 0, -5.0);
    g.add(spot, spot.target);
    const fixture = new THREE.Mesh(new THREE.CylinderGeometry(0.5, 0.6, 0.12, 20), std('#202226', { emissive: look.light, emissiveIntensity: 0.0 })); fixture.position.copy(spot.position); g.add(fixture);
    const glow = new THREE.Mesh(new THREE.CircleGeometry(0.46, 20).rotateX(Math.PI / 2), new THREE.MeshBasicMaterial({ color: look.light })); glow.position.set(0, WALL_H + 0.73, -4.8); g.add(glow);

    // turntable on a lift
    const T = GARAGE.turntable;
    const pit = new THREE.Mesh(new THREE.RingGeometry(2.55, 2.75, 48).rotateX(-Math.PI / 2), std(T.ring, { metalness: 0.6, roughness: 0.3 })); pit.position.set(0, 0.012, -5.0); g.add(pit);
    const led = new THREE.Mesh(new THREE.RingGeometry(2.48, 2.55, 64).rotateX(-Math.PI / 2), new THREE.MeshBasicMaterial({ color: id === 'vintage' ? look.accent : T.led })); led.position.set(0, 0.014, -5.0); g.add(led);
    const lift = new THREE.Group(); lift.position.set(0, 0, -5.0); g.add(lift);
    const top = new THREE.Mesh(new THREE.CylinderGeometry(2.5, 2.5, 0.06, 64), new THREE.MeshStandardMaterial({ map: look.wood ? floorMat.map : null, color: look.wood ? '#ffffff' : T.top, roughness: look.polish ?? 0.6, metalness: 0.3 }));
    top.position.y = -0.02; top.receiveShadow = true; lift.add(top);
    const shaft = new THREE.Mesh(new THREE.CylinderGeometry(2.48, 2.48, 2.0, 48, 1, true), std('#15161a', { side: THREE.DoubleSide })); shaft.position.y = -1.05; lift.add(shaft);
    const carHolder = new THREE.Group(); lift.add(carHolder);

    // props
    const P = new THREE.Group(); P.position.z = -(BAY_D - PD); g.add(P);
    if (id === 'rally') {
      addTyreStack(P, -2.1, -7.4, 5); addTyreStack(P, -2.1, -6.6, 3); addTyreStack(P, 2.3, -6.0, 4);
      for (let k = 0; k < 3; k++) { const c = roundedBox(0.35, 0.48, 0.18, 0.04, k === 1 ? '#2f6fd6' : '#c0322b', { roughness: 0.5 }); c.position.set(2.2 - k * 0.42, 0.24, -7.6); P.add(c); }
      workbench(P, 1.3, -7.7, 0);
      const pile = new THREE.Mesh(new THREE.ConeGeometry(0.9, 0.5, 12), std('#7d6a52', { flatShading: true })); pile.position.set(-2.2, 0.25, -5.2); P.add(pile);
      const map = new THREE.Mesh(new THREE.PlaneGeometry(1.1, 1.1), new THREE.MeshStandardMaterial({ map: stageMapTex() })); map.position.set(-1.3, 2.1, -PD + 0.05); map.rotation.z = 0.04; P.add(map);
      const pod = new THREE.Group();
      for (let k = 0; k < 4; k++) { const l = new THREE.Mesh(new THREE.CylinderGeometry(0.11, 0.11, 0.08, 16).rotateX(Math.PI / 2), std('#fff7e0', { emissive: '#fff2c0', emissiveIntensity: 0.4 })); l.position.x = (k - 1.5) * 0.28; pod.add(l); }
      pod.position.set(1.3, 2.3, -PD + 0.1); P.add(pod);
      // mud splatter on the wall
      const splat = new THREE.Mesh(new THREE.PlaneGeometry(BAY_W - 0.4, 1.1), new THREE.MeshStandardMaterial({ map: canvasTex(256, 64, (gg, w, h) => { for (let k = 0; k < 120; k++) { gg.fillStyle = `rgba(74,58,42,${0.2 + R() * 0.6})`; gg.beginPath(); gg.arc(R() * w, h - R() ** 2 * h, 1 + R() * 5, 0, 7); gg.fill(); } }), transparent: true }));
      splat.position.set(0, 0.55, -PD + 0.04); P.add(splat);
    } else if (id === 'super') {
      toolChest(P, 2.2, -7.6, look.accent2);
      for (let k = 0; k < 4; k++) { const t = new THREE.Mesh(new THREE.TorusGeometry(0.33, 0.14, 8, 20), std('#121214', { roughness: 0.8 })); t.position.set(-2.3, 0.6 + k * 0.6, -6.4 + (k % 2) * 0.1); t.rotation.y = Math.PI / 2; P.add(t); }
      const rack = new THREE.Mesh(new THREE.BoxGeometry(0.06, 2.6, 1.0), std('#2a2c30', { metalness: 0.8, roughness: 0.3 })); rack.position.set(-2.55, 1.3, -6.4); P.add(rack);
      for (const sx of [-1, 1]) { const ls = new THREE.Mesh(new THREE.BoxGeometry(0.05, 3.2, 0.05), std(look.accent, { emissive: look.accent, emissiveIntensity: 1.8 })); ls.position.set(sx * 2.7, 2.0, -PD + 0.12); P.add(ls); }
    } else if (id === 'sedan') {
      toolChest(P, 2.2, -7.6, '#2b2d31');
      const charger = roundedBox(0.5, 0.8, 0.2, 0.05, '#e8ecef', { roughness: 0.3 }); charger.position.set(-2.3, 1.5, -PD + 0.2); P.add(charger);
      const ring = new THREE.Mesh(new THREE.RingGeometry(0.1, 0.14, 24), new THREE.MeshBasicMaterial({ color: look.accent })); ring.position.set(-2.3, 1.65, -PD + 0.31); P.add(ring);
      const cable = new THREE.Mesh(new THREE.TubeGeometry(new THREE.CatmullRomCurve3([new THREE.Vector3(-2.3, 1.2, -PD + 0.3), new THREE.Vector3(-2.4, 0.2, -7.4), new THREE.Vector3(-1.9, 0.05, -6.8), new THREE.Vector3(-2.3, 0.6, -6.7)]), 30, 0.03, 6), std('#1b1c1f')); P.add(cable);
      for (let k = 0; k < 3; k++) { const t = new THREE.Mesh(new THREE.TorusGeometry(0.33, 0.13, 8, 20), std('#121214')); t.position.set(2.3, 0.45, -5.6 + k * 0.32); t.rotation.y = 0; P.add(t); }
    } else if (id === 'vintage') {
      const peg = new THREE.Mesh(new THREE.PlaneGeometry(3.2, 1.6), new THREE.MeshStandardMaterial({ map: pegboardTex(look), roughness: 0.9 })); peg.position.set(0.6, 2.2, -PD + 0.05); P.add(peg);
      workbench(P, 0.8, -7.7, 0, '#5a3b22');
      // record player on a crate
      const crate = roundedBox(0.7, 0.6, 0.6, 0.02, '#8a6a42'); crate.position.set(-2.2, 0.3, -7.4); P.add(crate);
      const deck = roundedBox(0.5, 0.12, 0.42, 0.03, '#3a2a1a', { roughness: 0.4 }); deck.position.set(-2.2, 0.66, -7.4); P.add(deck);
      const vinyl = new THREE.Mesh(new THREE.CylinderGeometry(0.17, 0.17, 0.01, 32), std('#111', { roughness: 0.25 })); vinyl.position.set(-2.24, 0.73, -7.4); P.add(vinyl);
      const label = new THREE.Mesh(new THREE.CylinderGeometry(0.05, 0.05, 0.012, 16), std(look.accent2)); label.position.set(-2.24, 0.731, -7.4); P.add(label);
      const arm = new THREE.Mesh(new THREE.BoxGeometry(0.02, 0.02, 0.22), std('#c9cdd2', { metalness: 1, roughness: 0.2 })); arm.position.set(-2.05, 0.75, -7.36); arm.rotation.y = 0.5; P.add(arm);
      P.userData.vinyl = vinyl;
      // armchair
      const chair = new THREE.Group();
      const seat = roundedBox(0.9, 0.35, 0.8, 0.12, look.accent2); seat.position.y = 0.35; chair.add(seat);
      const backr = roundedBox(0.9, 0.8, 0.2, 0.1, look.accent2); backr.position.set(0, 0.75, -0.35); chair.add(backr);
      for (const sx of [-1, 1]) { const arm2 = roundedBox(0.18, 0.5, 0.8, 0.08, look.accent2); arm2.position.set(sx * 0.45, 0.5, 0); chair.add(arm2); }
      chair.position.set(2.1, 0, -6.6); chair.rotation.y = -0.6; P.add(chair);
      for (let k = 0; k < 4; k++) { const can = new THREE.Mesh(new THREE.CylinderGeometry(0.08, 0.08, 0.22, 12), std(['#a8322b', '#2a5a8a', '#c9a25a', '#3d6a3a'][k], { metalness: 0.5, roughness: 0.4 })); can.position.set(0.2 + k * 0.2, 1.1, -7.75); P.add(can); }
      const enamel = new THREE.Mesh(new THREE.PlaneGeometry(1.4, 0.45), new THREE.MeshStandardMaterial({ map: signTex(['BRAES MOTOR OIL', 'est. 1931'], '#1f4d33', '#e9dcc0'), roughness: 0.4 })); enamel.position.set(-1.6, 3.2, -PD + 0.06); P.add(enamel);
      const lamp = new THREE.PointLight('#ffb35a', 4, 6, 2); lamp.position.set(-2.1, 1.6, -7.2); P.add(lamp);
    }

    // roller door
    const doorG = new THREE.Group(); doorG.position.set(0, 0, 0.32); g.add(doorG);
    const ribTex = canvasTex(64, 256, (gg, w, h) => { gg.fillStyle = S.door; gg.fillRect(0, 0, w, h); for (let y = 0; y < h; y += 16) { gg.fillStyle = S.doorRib; gg.fillRect(0, y, w, 3); gg.fillStyle = 'rgba(0,0,0,0.35)'; gg.fillRect(0, y + 3, w, 2); } });
    ribTex.wrapS = ribTex.wrapT = THREE.RepeatWrapping; ribTex.repeat.set(6, 3);
    const door = new THREE.Mesh(new THREE.PlaneGeometry(BAY_W - 0.4, WALL_H), new THREE.MeshStandardMaterial({ map: ribTex, roughness: 0.5, metalness: 0.5, side: THREE.DoubleSide }));
    door.position.y = WALL_H / 2; doorG.add(door);

    return { id, i, g, lift, carHolder, door, doorOpen: 0, look, props: P, cars: carsInBay(id), index: 0, model: null, swap: null };
  });

  // forecourt and portal outside the doors
  const fore = new THREE.Mesh(new THREE.PlaneGeometry(totalW + 30, 40), std('#3a3c3e', { roughness: 0.55, metalness: 0.1 })); fore.rotation.x = -Math.PI / 2; fore.position.set(0, -0.01, 20); scene.add(fore);
  const water = new THREE.Mesh(new THREE.PlaneGeometry(200, 200), std('#0f2633', { roughness: 0.05, metalness: 0.6 })); water.rotation.x = -Math.PI / 2; water.position.set(110, -0.5, 10); scene.add(water);
  const portal = new THREE.Group();
  const stone = std(PROPS.portal.stone, { flatShading: true });
  const arch = new THREE.Mesh(new THREE.TorusGeometry(4.2, 0.7, 8, 28, Math.PI), stone); arch.position.y = 0.6; portal.add(arch);
  const swirlU = { uTime: { value: 0 }, uA: { value: new THREE.Color(PROPS.portal.glowA) }, uB: { value: new THREE.Color(PROPS.portal.glowB) }, uC: { value: new THREE.Color(PROPS.portal.core) } };
  const swirl = new THREE.Mesh(new THREE.CircleGeometry(3.7, 48), new THREE.ShaderMaterial({
    uniforms: swirlU, transparent: true, side: THREE.DoubleSide, depthWrite: false,
    vertexShader: 'varying vec2 vUv; void main(){ vUv = uv; gl_Position = projectionMatrix*modelViewMatrix*vec4(position,1.0); }',
    fragmentShader: `uniform float uTime; uniform vec3 uA, uB, uC; varying vec2 vUv;
      void main(){ vec2 p = vUv*2.0-1.0; float r = length(p); float a = atan(p.y,p.x);
        float s = sin(a*5.0 + r*14.0 - uTime*3.0)*0.5+0.5; float s2 = sin(a*3.0 - r*9.0 + uTime*2.0)*0.5+0.5;
        vec3 col = mix(uC, mix(uA, uB, s2), smoothstep(0.0, 1.0, r) * (0.55 + 0.45*s));
        gl_FragColor = vec4(col * 1.7, smoothstep(1.0, 0.85, r)); }`,
  }));
  swirl.position.y = 0.6; portal.add(swirl);
  const portalLight = new THREE.PointLight(PROPS.portal.glowA, 30, 30, 1.6); portalLight.position.set(0, 2.5, 1); portal.add(portalLight);
  portal.position.set(0, 0, 18); scene.add(portal);
  // shore lamp posts and a hint of the jetty
  for (const x of [-14, 14]) {
    const post = new THREE.Mesh(new THREE.CylinderGeometry(0.08, 0.1, 4, 8), std('#222')); post.position.set(x, 2, 9); scene.add(post);
    const l = new THREE.PointLight('#ffd49a', 10, 16, 2); l.position.set(x, 4, 9); scene.add(l);
    const bulb = new THREE.Mesh(new THREE.SphereGeometry(0.18, 10, 8), new THREE.MeshBasicMaterial({ color: '#ffd49a' })); bulb.position.copy(l.position); scene.add(bulb);
  }
  const hemi = new THREE.HemisphereLight('#8aa0c8', '#1a1410', 0.6); scene.add(hemi);
  const moon = new THREE.DirectionalLight('#9fb4e0', 0.9); moon.position.set(-30, 40, 60); scene.add(moon);
  // stars outside
  const sg = new THREE.BufferGeometry(); const sp = [];
  for (let k = 0; k < 600; k++) { const a = R() * Math.PI, e = R() * 1.2 + 0.1, d = 300; sp.push(Math.cos(a) * Math.cos(e) * d, Math.sin(e) * d, Math.sin(a) * Math.cos(e) * d + 40); }
  sg.setAttribute('position', new THREE.Float32BufferAttribute(sp, 3));
  scene.add(new THREE.Points(sg, new THREE.PointsMaterial({ color: '#dfe8ff', size: 1.2, sizeAttenuation: false })));

  scene.traverse(o => { if (o.isMesh && !o.material.transparent) o.receiveShadow = true; });

  // ---- state & flow ----
  const camera = new THREE.PerspectiveCamera(58, 1, 0.1, 800);
  const state = { bay: 1, mode: 'browse', t: 0, driveT: 0, camPos: new THREE.Vector3(), camLook: new THREE.Vector3(), onDone: null, onChange: null };
  try { const s = JSON.parse(localStorage.getItem('braes.garage') || 'null'); if (s) { state.bay = s.bay ?? 1; s.idx?.forEach((v, i) => { if (bays[i]) bays[i].index = Math.min(v, bays[i].cars.length - 1); }); } } catch { /* fresh */ }
  const save = () => { try { localStorage.setItem('braes.garage', JSON.stringify({ bay: state.bay, idx: bays.map(b => b.index) })); } catch { /* no storage */ } };

  function placeCar(bay) {
    if (bay.model) { bay.carHolder.remove(bay.model.group); bay.model.dispose(); }
    const spec = bay.cars[bay.index];
    bay.model = buildCar(spec.id);
    bay.carHolder.add(bay.model.group);
    bay.model.group.rotation.y = 0.5;
  }
  bays.forEach(placeCar);

  function swapCar(dir) {
    const bay = bays[state.bay];
    if (bay.swap || bay.cars.length < 2) return;
    bay.swap = { t: 0, dir, swapped: false };
    sound?.lift(false);
  }

  function selectBay(i) {
    state.bay = (i + bays.length) % bays.length;
    save(); state.onChange?.();
    sound?.recordPlayer(bays[state.bay].id === 'vintage');
  }

  function current() { const b = bays[state.bay]; return b.cars[b.index]; }

  function driveOut(onDone) {
    state.mode = 'door'; state.t = 0; state.onDone = onDone;
    sound?.recordPlayer(false);
  }

  function enter() {
    state.mode = 'browse';
    bays.forEach(b => { b.doorOpen = 0; b.door.position.y = 0; b.door.scale.y = 1; b.lift.position.y = 0; b.carHolder.position.set(0, 0, 0); });
    sound?.recordPlayer(bays[state.bay].id === 'vintage');
  }

  function update(dt, inp) {
    state.t += dt;
    swirlU.uTime.value += dt;
    const bay = bays[state.bay];
    for (const b of bays) b.props.userData.vinyl && (b.props.userData.vinyl.rotation.y -= dt * 3.5);

    if (state.mode === 'browse') {
      const e = inp.stickEdge();
      if (inp.pressed('left') || e.x < 0) selectBay(state.bay - 1);
      if (inp.pressed('right') || e.x > 0) selectBay(state.bay + 1);
      if (inp.pressed('up') || e.y < 0) swapCar(-1);
      if (inp.pressed('down') || e.y > 0) swapCar(1);
    }
    // swaps: sink, change, rise
    for (const b of bays) {
      if (b.swap) {
        const s = b.swap; s.t += dt;
        const D = 0.9;
        if (s.t < D) b.lift.position.y = -1.9 * easeInOut(s.t / D);
        else {
          if (!s.swapped) { s.swapped = true; b.index = (b.index + s.dir + b.cars.length) % b.cars.length; placeCar(b); save(); state.onChange?.(); sound?.lift(true); }
          b.lift.position.y = -1.9 * (1 - easeInOut(Math.min(1, (s.t - D) / D)));
          if (s.t > 2 * D) { b.lift.position.y = 0; b.swap = null; }
        }
      }
      // idle turntable spin
      if (b.model && state.mode === 'browse') b.carHolder.rotation.y += dt * (b === bay ? 0.25 : 0.04);
    }

    // camera
    const bx = bayX(state.bay);
    const desired = new THREE.Vector3(), look = new THREE.Vector3();
    if (state.mode === 'browse') {
      desired.set(bx + 1.2, 1.5, -0.3); look.set(bx - 1.6, 0.6, -5.2);
    } else if (state.mode === 'door') {
      // turn the car to face the door, roll the door up
      bay.carHolder.rotation.y += (Math.round(bay.carHolder.rotation.y / (Math.PI * 2)) * Math.PI * 2 - bay.carHolder.rotation.y) * Math.min(1, dt * 4);
      bay.doorOpen = Math.min(1, bay.doorOpen + dt * 0.8);
      bay.door.scale.y = 1 - bay.doorOpen * 0.92; bay.door.position.y = WALL_H * bay.doorOpen * 0.46;
      desired.set(bx + 5.5, 2.4, 10.5); look.set(bx, 1.2, -1.5);
      if (bay.doorOpen >= 1) { state.mode = 'out'; state.driveT = 0; }
    } else if (state.mode === 'out') {
      state.driveT += dt;
      const t = state.driveT;
      const z = Math.max(0, t - 0.2) ** 2 * 2.6;
      bay.carHolder.position.z = z;
      bay.carHolder.position.x = -bx * Math.min(1, z / 21); // swing toward the portal
      for (const w of bay.model.wheels) w.spin.rotation.x += dt * (1 + z) * 3;
      desired.set(bx + 4.2 - Math.min(z, 16) * bx / 30, 1.25, 4.5 + Math.min(z, 16) * 0.65); look.set(bay.carHolder.position.x + bx, 0.9, -5.0 + z);
      if (-5.0 + z > 17.5) { state.mode = 'gone'; state.onDone?.(current()); }
    }
    if (state.mode !== 'gone') {
      const k = Math.min(1, dt * (state.mode === 'browse' ? 3.5 : 2.2));
      if (state.camPos.lengthSq() === 0) { state.camPos.copy(desired); state.camLook.copy(look); }
      state.camPos.lerp(desired, k); state.camLook.lerp(look, k);
      // gentle I/J/K/L peek
      // gentle I/J/K/L peek: L looks right, I looks up (never inverted)
      camera.position.copy(state.camPos);
      camera.lookAt(state.camLook.clone().add(new THREE.Vector3(inp.lookX * 1.6, -inp.lookY * 1.0, 0)));
    }
  }

  return { scene, camera, update, current, driveOut, enter, selectBay, state, bays, swapCar };
}

function easeInOut(t) { return t < 0.5 ? 2 * t * t : 1 - (-2 * t + 2) ** 2 / 2; }
