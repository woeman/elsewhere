// Builds an original car model from its art spec (art.js). Local frame: +Z is the nose, +Y up,
// origin on the ground under the middle of the wheelbase.
import * as THREE from 'three';
import { CARS, CAR_COMMON } from 'art';
import { paintLivery, sideV, topV } from './livery.js';

function interp(keys, u) {
  // smooth (cosine) interpolation through [u, value] keys
  if (u <= keys[0][0]) return keys[0][1];
  for (let k = 1; k < keys.length; k++) {
    if (u <= keys[k][0]) {
      const [u0, v0] = keys[k - 1], [u1, v1] = keys[k];
      const t = (u - u0) / (u1 - u0), s = (1 - Math.cos(t * Math.PI)) / 2;
      return v0 + (v1 - v0) * s;
    }
  }
  return keys[keys.length - 1][1];
}

const K = 9; // points per rounded corner

// Half cross-section (right side, x >= 0) from bottom centre to top centre.
function halfSection(hw, yb, yt, rTop, rBot, tumble) {
  const pts = [];
  const H = Math.max(0.01, yt - yb);
  rTop = Math.min(rTop, H * 0.6, hw * 0.9); rBot = Math.min(rBot, H * 0.3, hw * 0.5);
  const sideX = (y) => hw * (1 - tumble * Math.max(0, (y - yb) / H - 0.45));
  pts.push([0, yb]);
  for (let k = 0; k <= K; k++) { // bottom corner
    const a = -Math.PI / 2 + (k / K) * Math.PI / 2;
    const cx = hw - rBot, cy = yb + rBot;
    pts.push([cx + Math.cos(a) * rBot, cy + Math.sin(a) * rBot]);
  }
  for (let k = 0; k <= K; k++) { // top corner
    const a = (k / K) * Math.PI / 2;
    const top = yt - rTop;
    const cx = sideX(top) - rTop;
    pts.push([cx + Math.cos(a) * rTop, top + Math.sin(a) * rTop]);
  }
  pts.push([0, yt]);
  return pts;
}

function loft(sections, colorFn) {
  // sections: [{z, half: [[x,y]...], u}] — all halves have the same count
  const m = sections[0].half.length;
  const ring = m * 2 - 2; // mirror without duplicating centre points
  const pos = [], col = [], idx = [];
  const c = new THREE.Color();
  sections.forEach((s, si) => {
    const pts = [];
    for (let k = 0; k < m; k++) pts.push([s.half[k][0], s.half[k][1], k]);
    for (let k = m - 2; k >= 1; k--) pts.push([-s.half[k][0], s.half[k][1], k]);
    for (const [x, y, k] of pts) {
      pos.push(x, y, s.z);
      colorFn(c, s.u, x, y, k / (m - 1), s);
      col.push(c.r, c.g, c.b);
    }
  });
  for (let si = 0; si < sections.length - 1; si++) {
    for (let k = 0; k < ring; k++) {
      const a = si * ring + k, b = si * ring + (k + 1) % ring, d = (si + 1) * ring + k, e = (si + 1) * ring + (k + 1) % ring;
      idx.push(a, b, d, b, e, d);
    }
  }
  // end caps
  for (const [si, flip] of [[0, true], [sections.length - 1, false]]) {
    const centre = pos.length / 3;
    const s = sections[si];
    let cy = 0; for (const p of s.half) cy += p[1]; cy /= s.half.length;
    pos.push(0, cy, s.z); colorFn(c, s.u, 0, cy, 0.5, s); col.push(c.r, c.g, c.b);
    for (let k = 0; k < ring; k++) {
      const a = si * ring + k, b = si * ring + (k + 1) % ring;
      if (flip) idx.push(centre, b, a); else idx.push(centre, a, b);
    }
  }
  const g = new THREE.BufferGeometry();
  g.setAttribute('position', new THREE.Float32BufferAttribute(pos, 3));
  g.setAttribute('color', new THREE.Float32BufferAttribute(col, 3));
  g.setIndex(idx);
  g.computeVertexNormals();
  return g;
}

// One side of the body (sign +1 right, -1 left) with UVs for a painted livery (livery.js).
// Points of a half section: 0 bottom centre, 1..K+1 bottom corner, K+2..2K+2 top corner, last top centre.
function loftHalf(sections, sign) {
  const m = sections[0].half.length;
  const pos = [], uv = [], idx = [];
  const topFrom = (K + 1) + Math.ceil(K / 2) + 1; // first index painted from the top space
  sections.forEach((s) => {
    for (let k = 0; k < m; k++) {
      const [x, y] = s.half[k];
      pos.push(sign * x, y, s.z);
      const U = sign > 0 ? 1 - s.u : s.u;
      uv.push(U, k >= topFrom ? topV(x / Math.max(0.01, s.hw)) : sideV(y));
    }
  });
  for (let si = 0; si < sections.length - 1; si++) {
    for (let k = 0; k < m - 1; k++) {
      const a = si * m + k, b = a + 1, d = a + m, e = d + 1;
      if (sign > 0) idx.push(a, b, d, b, e, d); else idx.push(a, d, b, b, d, e);
    }
  }
  // end caps (each half closes its own side of the nose and tail)
  for (const [si, first] of [[0, true], [sections.length - 1, false]]) {
    const s = sections[si];
    let cy = 0; for (const p of s.half) cy += p[1]; cy /= s.half.length;
    const centre = pos.length / 3;
    pos.push(0, cy, s.z); uv.push(sign > 0 ? 1 - s.u : s.u, sideV(cy));
    for (let k = 0; k < m - 1; k++) {
      const a = si * m + k, b = a + 1;
      const flip = (first ? 1 : -1) * sign > 0;
      if (flip) idx.push(centre, b, a); else idx.push(centre, a, b);
    }
  }
  const g = new THREE.BufferGeometry();
  g.setAttribute('position', new THREE.Float32BufferAttribute(pos, 3));
  g.setAttribute('uv', new THREE.Float32BufferAttribute(uv, 2));
  g.setIndex(idx);
  g.computeVertexNormals();
  return g;
}

function numberTexture(text, bg = '#f4f1e6', ink = '#111') {
  const c = document.createElement('canvas'); c.width = 128; c.height = 128;
  const g = c.getContext('2d');
  g.fillStyle = bg; g.beginPath(); g.arc(64, 64, 58, 0, Math.PI * 2); g.fill();
  g.fillStyle = ink; g.font = 'bold 72px sans-serif'; g.textAlign = 'center'; g.textBaseline = 'middle'; g.fillText(text, 64, 68);
  const t = new THREE.CanvasTexture(c); t.colorSpace = THREE.SRGBColorSpace; return t;
}

export function buildCar(id) {
  const A = CARS[id];
  const col = Object.fromEntries(Object.entries({ ...CAR_COMMON, ...A.colors }).map(([k, v]) => [k, new THREE.Color(v)]));
  const L = A.length, half = L / 2, R = A.wheelR, WB = A.wheelbase;
  const axles = [-WB / 2, WB / 2];
  const archR = R * 1.18;
  const group = new THREE.Group();
  const extras = new Set(A.extras || []);

  const topAt = (u) => interp(A.top, u);
  const hwAt = (u) => interp(A.hw, u);
  const bottomAt = (u) => {
    const z = -half + u * L;
    let b = A.ride + 0.05 * Math.sin(u * Math.PI) * 0;
    // tuck the nose and tail up a little
    b += Math.max(0, (u - 0.9) / 0.1) * 0.08 + Math.max(0, (0.06 - u) / 0.06) * 0.06;
    for (const az of axles) {
      const dz = Math.abs(z - az);
      if (dz < archR) b = Math.max(b, R + Math.sqrt(archR * archR - dz * dz) * 0.95);
    }
    return Math.min(b, topAt(u) - 0.12);
  };

  // --- Body ---
  const STN = 72;
  const bodySecs = [];
  for (let s = 0; s <= STN; s++) {
    const u = s / STN;
    const ease = Math.sin(Math.min(u, 1 - u) / 0.5 * Math.PI / 2); // round the ends
    let hw = hwAt(u) * (0.86 + 0.14 * Math.min(1, ease * 3));
    // round the corners in plan view so noses and tails aren't flat slabs
    if (u > 0.93) { const k = (u - 0.93) / 0.07; hw *= 0.6 + 0.4 * Math.sqrt(Math.max(0, 1 - k * k)); }
    if (u < 0.05) { const k = (0.05 - u) / 0.05; hw *= 0.72 + 0.28 * Math.sqrt(Math.max(0, 1 - k * k)); }
    const yb = bottomAt(u), yt = topAt(u);
    bodySecs.push({ u, z: -half + u * L, half: halfSection(hw, yb, yt, 0.16 + 0.1 * (1 - Math.min(1, ease * 3)), 0.07, 0.18), yb, yt, hw });
  }
  const liv = A.livery;
  const bodyColor = (c, u, x, y, k, s) => {
    const y01 = (y - s.yb) / Math.max(0.01, s.yt - s.yb);
    const lat = Math.abs(x) / Math.max(0.01, s.hw);
    const onTop = k > 0.78;
    c.copy(col.body);
    if (y01 < 0.12 && !onTop) c.copy(col.trim); // sills and lower valance
    if (liv === 'rally') {
      const band = 0.38 + (u - 0.5) * 0.55;
      if (!onTop && Math.abs(y01 - band) < 0.11) c.copy(col.stripe);
      if (onTop && u > 0.8 && lat < 0.55) c.copy(col.accent);
    } else if (liv === 'twoTone') {
      if (y01 < 0.42 && !onTop) c.copy(col.accent);
    } else if (liv === 'stripes') {
      if (onTop && lat > 0.07 && lat < 0.24) c.copy(col.stripe);
      if (!onTop && u > 0.1 && u < 0.9 && Math.abs(y01 - 0.3) < 0.04) c.copy(col.stripe);
    } else if (liv === 'sideStripe') {
      if (!onTop && Math.abs(y01 - 0.58) < 0.05) c.copy(col.stripe);
    }
    // grille opening at the nose
    if (!extras.has('noGrille') && u > 0.985 && lat < 0.55 && y01 > 0.25 && y01 < 0.6) c.copy(col.grille);
    // rear panel darker diffuser zone
    if (u < 0.015 && y01 < 0.35) c.copy(col.grille);
  };
  let body;
  if (A.paint) {
    // a painted livery: two halves, each wrapped in its own canvas (livery.js)
    body = new THREE.Group();
    for (const sign of [1, -1]) {
      const m = new THREE.MeshPhysicalMaterial({ map: paintLivery(A, sign > 0), roughness: 0.3, metalness: 0.12, clearcoat: 1, clearcoatRoughness: 0.06 });
      body.add(new THREE.Mesh(loftHalf(bodySecs, sign), m));
    }
  } else {
    const paint = new THREE.MeshPhysicalMaterial({ vertexColors: true, roughness: 0.32, metalness: 0.35, clearcoat: 1, clearcoatRoughness: 0.08 });
    body = new THREE.Mesh(loft(bodySecs, bodyColor), paint);
  }
  group.add(body);

  // --- Cabin (glasshouse) ---
  const C = A.cabin;
  const cabSecs = [];
  const CST = 40;
  for (let s = 0; s <= CST; s++) {
    const u = C.u0 + (C.u1 - C.u0) * (s / CST);
    const belt = topAt(u) - 0.03;
    let rise;
    if (u < C.r0) rise = (u - C.u0) / (C.r0 - C.u0);
    else if (u > C.r1) rise = (C.u1 - u) / (C.u1 - C.r1);
    else rise = 1;
    rise = Math.sin(Math.max(0, Math.min(1, rise)) * Math.PI / 2);
    const top = belt + Math.max(0.005, (C.roof - belt) * rise);
    const hw = hwAt(u) * 0.93;
    cabSecs.push({ u, z: -half + u * L, half: halfSection(hw, belt, top, 0.12 + 0.18 * rise, 0.02, 1 - C.roofW), yb: belt, yt: top, hw, rise });
  }
  const cabColor = (c, u, x, y, k, s) => {
    const y01 = (y - s.yb) / Math.max(0.01, s.yt - s.yb);
    const isRoof = s.rise > 0.97 && k > (A.roofK ?? 0.86); // roofK: how far down the sides the painted roof reaches
    c.copy(col.glass);
    if (isRoof && !A.glassRoof) c.copy(col.roof || col.body);
    if (liv === 'rally' && isRoof) c.copy(col.accent);
    if (liv === 'stripes' && isRoof && Math.abs(x) / s.hw > 0.07 && Math.abs(x) / s.hw < 0.24) c.copy(col.stripe);
    if (y01 < 0.06) c.copy(col.belt || col.body);
    if (A.banner && !isRoof && y01 > 0.82 && s.u > C.r1 - 0.01) c.copy(col.banner); // sponsor strip atop the windscreen
  };
  const glassMat = new THREE.MeshPhysicalMaterial({ vertexColors: true, roughness: 0.08, metalness: 0.5, clearcoat: 1, clearcoatRoughness: 0.03 });
  const cabin = new THREE.Mesh(loft(cabSecs, cabColor), glassMat);
  group.add(cabin);

  const mat = (c, o = {}) => new THREE.MeshStandardMaterial({ color: c, roughness: 0.5, ...o });
  const trimMat = mat(col.trim, { roughness: 0.6 });
  const chromeMat = mat(col.chrome, { metalness: 1, roughness: 0.15 });
  const darkMat = mat(col.grille, { roughness: 0.7 });
  const bodyMat = new THREE.MeshPhysicalMaterial({ color: col.body, roughness: 0.32, metalness: 0.35, clearcoat: 1 });
  const accentMat = new THREE.MeshPhysicalMaterial({ color: col.accent, roughness: 0.35, metalness: 0.3, clearcoat: 1 });

  // --- Lights ---
  const headMat = mat(col.head, { emissive: col.head, emissiveIntensity: 0.4 });
  const tailMat = mat(col.tail, { emissive: col.tail, emissiveIntensity: 0.6 });
  const uN = 0.975, yN = topAt(uN), hwN = hwAt(uN);
  for (const sx of [-1, 1]) {
    let lamp;
    if (extras.has('roundLights')) lamp = new THREE.Mesh(new THREE.SphereGeometry(0.11, 14, 10).scale(1, 1, 0.5), headMat);
    else lamp = new THREE.Mesh(new THREE.SphereGeometry(0.1, 14, 8).scale(2.1, 0.6, 0.6), headMat);
    lamp.position.set(sx * hwN * 0.62, yN - 0.12, half - 0.06);
    group.add(lamp);
    if (extras.has('chromeBumpers') && extras.has('roundLights')) {
      const ring = new THREE.Mesh(new THREE.TorusGeometry(0.115, 0.018, 6, 16), chromeMat);
      ring.position.copy(lamp.position); ring.position.z += 0.03; group.add(ring);
    }
    const tl = new THREE.Mesh(new THREE.SphereGeometry(0.1, 12, 8).scale(2.4, 0.5, 0.4), tailMat);
    tl.position.set(sx * hwAt(0.02) * 0.62, topAt(0.02) - 0.14, -half + 0.04);
    group.add(tl);
  }
  if (!extras.has('noGrille')) {
    const gr = new THREE.Mesh(new THREE.SphereGeometry(0.1, 12, 6).scale(hwN * 4.5, 1.2, 0.3), darkMat);
    gr.position.set(0, yN * 0.55, half - 0.01); group.add(gr);
  }
  // number plates
  const plateMat = mat(col.plate, { roughness: 0.4 });
  const plateF = new THREE.Mesh(new THREE.PlaneGeometry(0.5, 0.12), plateMat); plateF.position.set(0, A.ride + 0.22, half + 0.035); group.add(plateF);
  const plateR = new THREE.Mesh(new THREE.PlaneGeometry(0.5, 0.12), plateMat); plateR.position.set(0, topAt(0.0) - 0.42, -half - 0.035); plateR.rotation.y = Math.PI; group.add(plateR);

  // --- Mirrors ---
  const uM = C.r1 + 0.02;
  for (const sx of [-1, 1]) {
    const mir = new THREE.Mesh(new THREE.SphereGeometry(0.08, 10, 6).scale(1.4, 0.9, 0.7), extras.has('chromeBumpers') ? chromeMat : bodyMat);
    mir.position.set(sx * (hwAt(uM) + 0.08), topAt(uM) + 0.12, -half + uM * L); group.add(mir);
  }

  // --- Extras ---
  const wing = (w, chord, y, z, endplates = true, stalks = true, m = trimMat) => {
    const shape = new THREE.Shape();
    shape.moveTo(0, 0); shape.quadraticCurveTo(chord * 0.4, 0.07, chord, 0.01); shape.lineTo(chord, -0.01); shape.quadraticCurveTo(chord * 0.4, 0.02, 0, -0.02);
    const g = new THREE.ExtrudeGeometry(shape, { depth: w, bevelEnabled: false });
    g.translate(0, 0, -w / 2); g.rotateY(Math.PI / 2);
    const mesh = new THREE.Mesh(g, m); mesh.position.set(0, y, z); group.add(mesh);
    if (endplates) for (const sx of [-1, 1]) { const ep = new THREE.Mesh(new THREE.BoxGeometry(0.02, 0.16, chord * 1.05), m); ep.position.set(sx * w / 2, y, z - chord / 2); group.add(ep); }
    if (stalks) for (const sx of [-0.32, 0.32]) { const st = new THREE.Mesh(new THREE.CylinderGeometry(0.02, 0.025, y - topAt(0.06) + 0.02, 6), m); st.position.set(sx * w, (y + topAt(0.06)) / 2, z - chord * 0.5); group.add(st); }
  };
  const tailY = topAt(0.05);
  if (extras.has('bigWing')) wing(hwAt(0.05) * 2 * 0.98, 0.34, tailY + 0.32, -half + 0.42, true, true, liv === 'twoTone' ? accentMat : trimMat);
  if (extras.has('tableWing')) wing(hwAt(0.05) * 2 * 1.02, 0.55, tailY + 0.12, -half + 0.6, true, true, bodyMat);
  if (extras.has('activeWing')) wing(hwAt(0.05) * 2 * 0.95, 0.3, tailY + 0.12, -half + 0.35, false, true, trimMat);
  if (extras.has('roofWing')) wing(hwAt(C.u0) * 2 * C.roofW * 1.05, 0.3, C.roof - 0.02, -half + C.u0 * L + 0.32, true, false, bodyMat);
  if (extras.has('duckTail') || extras.has('lipSpoiler')) {
    const h = extras.has('duckTail') ? 0.07 : 0.035;
    const lip = new THREE.Mesh(new THREE.CapsuleGeometry(h, hwAt(0.04) * 1.8, 4, 8).rotateZ(Math.PI / 2).scale(1, 1, 1.6), bodyMat);
    lip.position.set(0, tailY + h * 0.6, -half + 0.12); group.add(lip);
  }
  if (extras.has('hoodScoop')) {
    const s = new THREE.Mesh(new THREE.SphereGeometry(0.2, 12, 8).scale(1.3, 0.4, 2.2), bodyMat);
    s.position.set(0, topAt(0.78) + 0.02, -half + 0.78 * L); group.add(s);
  }
  if (extras.has('roofScoop')) {
    const s = new THREE.Mesh(new THREE.SphereGeometry(0.12, 10, 6).scale(1.4, 0.6, 1.8), accentMat);
    s.position.set(0, C.roof + 0.03, -half + ((C.r0 + C.r1) / 2) * L + 0.3); group.add(s);
  }
  if (extras.has('roofSnorkel')) {
    const s = new THREE.Mesh(new THREE.SphereGeometry(0.14, 10, 6).scale(1.2, 0.8, 2.6), bodyMat);
    s.position.set(0, C.roof + 0.04, -half + C.r0 * L + 0.2); group.add(s);
  }
  if (extras.has('hoodVents')) for (const sx of [-1, 1]) {
    const v = new THREE.Mesh(new THREE.PlaneGeometry(0.22, 0.35).rotateX(-Math.PI / 2 + 0.1), darkMat);
    v.position.set(sx * 0.32, topAt(0.82) + 0.012, -half + 0.82 * L); group.add(v);
  }
  if (extras.has('louvres')) {
    for (let k = 0; k < 5; k++) {
      const l = new THREE.Mesh(new THREE.BoxGeometry(hwAt(0.2) * 1.0, 0.015, 0.05), darkMat);
      const u = C.u0 + 0.02 + k * 0.022; l.position.set(0, topAt(u) + 0.04 + k * 0.035, -half + u * L); group.add(l);
    }
  }
  if (extras.has('sideIntakes')) for (const sx of [-1, 1]) {
    const it = new THREE.Mesh(new THREE.CircleGeometry(0.22, 16).scale(1.6, 0.6, 1), darkMat);
    it.position.set(sx * (hwAt(0.33) + 0.003), (topAt(0.33) + bottomAt(0.33)) / 2 + 0.05, -half + 0.33 * L);
    it.rotation.y = sx * Math.PI / 2; group.add(it);
  }
  if (extras.has('diffuser')) for (let k = -2; k <= 2; k++) {
    const f = new THREE.Mesh(new THREE.BoxGeometry(0.02, 0.14, 0.35), darkMat);
    f.position.set(k * 0.25, A.ride + 0.08, -half + 0.12); group.add(f);
  }
  const exhausts = extras.has('quadExhaust') ? [-0.55, -0.42, 0.42, 0.55] : extras.has('sidePipes') ? [] : [0.45];
  for (const ex of exhausts) {
    const p = new THREE.Mesh(new THREE.CylinderGeometry(0.045, 0.05, 0.25, 10).rotateX(Math.PI / 2), chromeMat);
    p.position.set(ex * hwAt(0.02), A.ride + 0.12, -half + 0.05); group.add(p);
  }
  if (extras.has('sidePipes')) for (const sx of [-1, 1]) {
    const p = new THREE.Mesh(new THREE.CylinderGeometry(0.05, 0.05, WB * 0.6, 10).rotateX(Math.PI / 2), chromeMat);
    p.position.set(sx * (hwAt(0.5) + 0.02), A.ride + 0.06, 0); group.add(p);
  }
  if (extras.has('chromeBumpers')) for (const [u, z] of [[0.99, half + 0.03], [0.01, -half - 0.03]]) {
    const b = new THREE.Mesh(new THREE.CapsuleGeometry(0.045, hwAt(u) * 1.9, 4, 8).rotateZ(Math.PI / 2), chromeMat);
    b.position.set(0, A.ride + 0.2, z); group.add(b);
  }
  if (extras.has('mudflaps')) for (const az of axles) for (const sx of [-1, 1]) {
    const f = new THREE.Mesh(new THREE.PlaneGeometry(A.wheelW * 1.1, 0.3), mat(liv === 'rally' ? col.stripe : '#111', { side: THREE.DoubleSide }));
    f.position.set(sx * (hwAt(0.5) - A.wheelW * 0.5), 0.2, az - R - 0.08); group.add(f);
  }
  if (extras.has('lightPod')) {
    for (let k = 0; k < 4; k++) {
      const l = new THREE.Mesh(new THREE.CylinderGeometry(0.085, 0.085, 0.06, 14).rotateX(Math.PI / 2), headMat);
      l.position.set((k - 1.5) * 0.22, yN - 0.02, half + 0.1); group.add(l);
      const rim = new THREE.Mesh(new THREE.TorusGeometry(0.088, 0.014, 5, 14), trimMat); rim.position.copy(l.position); group.add(rim);
    }
  }
  if (extras.has('flares')) for (const az of axles) for (const sx of [-1, 1]) {
    const f = new THREE.Mesh(new THREE.TorusGeometry(archR * 0.98, 0.04, 6, 16, Math.PI), bodyMat);
    f.rotation.y = Math.PI / 2; f.position.set(sx * (hwAt(0.5) + 0.01), R, az); group.add(f);
  }
  if (A.number) {
    const tex = numberTexture(A.number);
    for (const sx of [-1, 1]) {
      const d = new THREE.Mesh(new THREE.CircleGeometry(0.22, 24), new THREE.MeshStandardMaterial({ map: tex, transparent: true, roughness: 0.4 }));
      const u = 0.52; d.position.set(sx * (hwAt(u) * 0.98 + 0.02), (topAt(u) + bottomAt(u)) / 2 + 0.06, -half + u * L);
      d.rotation.y = sx * Math.PI / 2; group.add(d);
    }
  }

  // --- Wheels ---
  const tyreMat = mat(col.tyre, { roughness: 0.92 });
  const rimMat = mat(col.wheel, { metalness: 0.8, roughness: 0.3 });
  const brakeMat = mat(col.brake, { roughness: 0.5 });
  const discMat = mat(col.disc, { metalness: 0.8, roughness: 0.4 });
  const wheels = [];
  const track = hwAt(0.5) - A.wheelW * 0.38;
  for (const az of axles) for (const sx of [-1, 1]) {
    const pivot = new THREE.Group(); pivot.position.set(sx * track, R, az);
    const spin = new THREE.Group(); pivot.add(spin);
    const tyre = new THREE.Mesh(new THREE.CylinderGeometry(R, R, A.wheelW, 24, 1).rotateZ(Math.PI / 2), tyreMat);
    const wall = new THREE.Mesh(new THREE.TorusGeometry(R - 0.02, 0.035, 6, 24).rotateY(Math.PI / 2), tyreMat);
    wall.position.x = sx * A.wheelW * 0.5; spin.add(tyre, wall);
    const face = sx * (A.wheelW / 2 + 0.002);
    if (extras.has('aeroWheels')) {
      const d = new THREE.Mesh(new THREE.CylinderGeometry(R * 0.72, R * 0.72, 0.02, 24).rotateZ(Math.PI / 2), rimMat); d.position.x = face; spin.add(d);
    } else if (extras.has('wireWheels')) {
      const rim = new THREE.Mesh(new THREE.TorusGeometry(R * 0.66, 0.025, 6, 24).rotateY(Math.PI / 2), rimMat); rim.position.x = face; spin.add(rim);
      for (let k = 0; k < 18; k++) {
        const sp = new THREE.Mesh(new THREE.CylinderGeometry(0.006, 0.006, R * 0.62, 3), rimMat);
        sp.rotation.x = (k / 18) * Math.PI * 2; sp.position.set(face, 0, 0); sp.translateY(R * 0.31); spin.add(sp);
      }
      const hub = new THREE.Mesh(new THREE.CylinderGeometry(0.06, 0.08, 0.08, 6).rotateZ(Math.PI / 2), chromeMat); hub.position.x = face + sx * 0.03; spin.add(hub);
    } else {
      const rim = new THREE.Mesh(new THREE.CylinderGeometry(R * 0.7, R * 0.7, 0.03, 24).rotateZ(Math.PI / 2), darkMat); rim.position.x = face - sx * 0.01; spin.add(rim);
      const lip = new THREE.Mesh(new THREE.TorusGeometry(R * 0.69, 0.018, 6, 24).rotateY(Math.PI / 2), rimMat); lip.position.x = face; spin.add(lip);
      const spokes = extras.has('chromeBumpers') ? 8 : 5;
      for (let k = 0; k < spokes; k++) {
        const sp = new THREE.Mesh(new THREE.BoxGeometry(0.03, R * 0.62, 0.06), rimMat);
        sp.rotation.x = (k / spokes) * Math.PI * 2; sp.position.set(face, 0, 0); sp.translateY(R * 0.31); spin.add(sp);
      }
      const hub = new THREE.Mesh(new THREE.CylinderGeometry(0.06, 0.06, 0.04, 10).rotateZ(Math.PI / 2), rimMat); hub.position.x = face; spin.add(hub);
    }
    const disc = new THREE.Mesh(new THREE.CylinderGeometry(R * 0.58, R * 0.58, 0.03, 20).rotateZ(Math.PI / 2), discMat); disc.position.x = sx * (A.wheelW / 2 - 0.06);
    pivot.add(disc);
    const cal = new THREE.Mesh(new THREE.BoxGeometry(0.05, 0.18, 0.12), brakeMat); cal.position.set(sx * (A.wheelW / 2 - 0.03), R * 0.32, -0.08 * Math.sign(az)); pivot.add(cal);
    group.add(pivot);
    wheels.push({ pivot, spin, front: az > 0, side: sx, rest: R, x: sx * track, z: az });
  }

  // interior silhouette so the glass isn't see-through to nothing
  const seat = new THREE.Mesh(new THREE.BoxGeometry(hwAt(0.5) * 1.5, 0.3, 1.2), mat(col.interior));
  seat.position.set(0, topAt(0.5) - 0.1, -half + ((C.r0 + C.r1) / 2) * L); group.add(seat);
  // Where the driver sits (right-hand drive) and how tall he may be under this roof.
  const driverSeat = new THREE.Group();
  driverSeat.position.set(-hwAt(0.5) * 0.34, R * 0.85, seat.position.z);
  group.add(driverSeat);
  const driverHeight = Math.max(0.7, Math.min(1.45, topAt(0.5) - R * 0.85 - 0.12));

  group.traverse(o => { if (o.isMesh) { o.castShadow = true; o.receiveShadow = false; } });

  return {
    group, wheels, spec: A, track, wheelbase: WB, R, driverSeat, driverHeight, interior: seat,
    setBrake(v) { tailMat.emissiveIntensity = 0.6 + v * 2.4; },
    setHeadlights(v) { headMat.emissiveIntensity = 0.4 + v * 2.5; },
    dispose() { group.traverse(o => { if (o.isMesh) { o.geometry.dispose(); if (o.material.map?.isCanvasTexture) o.material.map.dispose(); } }); },
  };
}
