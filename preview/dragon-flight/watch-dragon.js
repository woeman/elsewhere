// A closer dragon for the television cameras: one continuous hide over the
// game's own skeleton (same neck, tail, wings, beat and colours), a carved head
// with a jaw, horns, blinking eyes, back spines and jointed legs. Watch mode only.
export function grow(g, look) {
  const T = g.THREE, D = g.D, M = D.model, V = T.Vector3, C = h => new T.Color(h), { sin, cos, PI, exp, pow, abs, min, max } = Math;
  const lerp = (a, b, t) => a + (b - a) * t, S = g.noise.smooth;
  // ---- put the simple parts away (the living wings, the saddle and the rider stay)
  const old = new Set([g.dMat.dragon, g.dMat.belly, g.dMat.spines, g.dMat.bone, g.dMat.eyes, g.dMat.wing]);
  M.traverse(o => { if (o.isMesh && old.has(o.material)) o.visible = false; });

  // ---- hide: painted scales, with broad plates along the belly
  const TW = 1024, TH = 512, col = document.createElement('canvas'), bum = document.createElement('canvas'); col.width = bum.width = TW; col.height = bum.height = TH;
  { const c = col.getContext('2d'), b = bum.getContext('2d'); c.fillStyle = '#8f8f8f'; c.fillRect(0, 0, TW, TH); b.fillStyle = '#303030'; b.fillRect(0, 0, TW, TH);
    let s = 77; const rnd = () => (s = (s * 16807) % 2147483647) / 2147483647;
    const rows = 26, n = 58, rh = TH / rows, cw = TW / n;
    for (let j = rows; j >= -1; j--) for (let i = -1; i <= n; i++) { const x = (i + (j & 1) * .5) * cw, y = j * rh, u = ((x / TW) % 1 + 1) % 1; if (u > .39 && u < .61) continue;
      const big = 1 + .35 * exp(-pow(min(u, 1 - u) / .06, 2)), w = cw * .56 * big, h = rh * 1.25 * big, v = 150 + rnd() * 70;
      for (const yy of [y, y + TH, y - TH]) { c.beginPath(); c.moveTo(x - w, yy); c.quadraticCurveTo(x - w * .9, yy + h * .8, x, yy + h); c.quadraticCurveTo(x + w * .9, yy + h * .8, x + w, yy); c.quadraticCurveTo(x, yy - h * .4, x - w, yy);
        const gr = c.createLinearGradient(0, yy - h * .3, 0, yy + h); gr.addColorStop(0, `rgb(${v * .62},${v * .62},${v * .6})`); gr.addColorStop(.7, `rgb(${v},${v},${v * .97})`); gr.addColorStop(1, `rgb(${min(255, v * 1.25)},${min(255, v * 1.25)},${v * 1.1})`); c.fillStyle = gr; c.fill(); c.lineWidth = 1.6; c.strokeStyle = 'rgba(20,24,18,.6)'; c.stroke();
        b.beginPath(); b.moveTo(x - w, yy); b.quadraticCurveTo(x - w * .9, yy + h * .8, x, yy + h); b.quadraticCurveTo(x + w * .9, yy + h * .8, x + w, yy); b.quadraticCurveTo(x, yy - h * .4, x - w, yy); const g2 = b.createLinearGradient(0, yy - h * .3, 0, yy + h); g2.addColorStop(0, '#3c3c3c'); g2.addColorStop(.8, '#e2e2e2'); g2.addColorStop(1, '#ffffff'); b.fillStyle = g2; b.fill(); b.lineWidth = 2; b.strokeStyle = '#101010'; b.stroke(); } }
    const pl = 6, ph = TH / pl; for (let j = 0; j < pl; j++) { const y = j * ph, x0 = TW * .385, x1 = TW * .615; const gr = c.createLinearGradient(0, y, 0, y + ph); gr.addColorStop(0, '#8c8c88'); gr.addColorStop(.25, '#d2d2cc'); gr.addColorStop(.85, '#f0f0ea'); gr.addColorStop(1, '#5c5a52'); c.fillStyle = gr; c.fillRect(x0, y, x1 - x0, ph);
      const g2 = b.createLinearGradient(0, y, 0, y + ph); g2.addColorStop(0, '#202020'); g2.addColorStop(.3, '#a0a0a0'); g2.addColorStop(.86, '#ffffff'); g2.addColorStop(1, '#101010'); b.fillStyle = g2; b.fillRect(x0, y, x1 - x0, ph); }
  }
  const tex = (cv, srgb) => { const t = new T.CanvasTexture(cv); t.wrapS = t.wrapT = T.RepeatWrapping; t.anisotropy = 8; t.colorSpace = srgb ? T.SRGBColorSpace : T.NoColorSpace; return t; };
  const hideMap = tex(col, true), hideBump = tex(bum, false);
  const skin = new T.MeshPhysicalMaterial({ vertexColors: true, map: hideMap, bumpMap: hideBump, bumpScale: 1.6, roughness: .52, metalness: .05, clearcoat: .22, clearcoatRoughness: .45, envMapIntensity: .55 });
  const hard = new T.MeshStandardMaterial({ vertexColors: true, roughness: .42, envMapIntensity: .6 });
  const back = C('#1d4227'), flank = C('#4f9147'), light = C('#93b558'), belly = C('#d9bb82'), dark = C('#13281b'), horn = C('#5a4632'), tipc = C('#efe0bd');
  const shade = (u, along, out, hot = 0) => { // u: 0 at the spine, .5 at the belly
    const a = abs(u > .5 ? 1 - u : u) * 2, m = .5 + .5 * sin(along * 1.9 + 3 * sin(a * 5 + along * .7)); out.copy(back).lerp(flank, S(.03, .42, a)); out.lerp(light, S(.42, .74, a) * .55); out.lerp(belly, S(.70, .80, a));
    if (a < .72) out.lerp(dark, S(.62, .95, m) * (1 - a) * .75); return out.multiplyScalar(1 + hot); };

  // ---- the long body: rings laid along the living spine
  const RING = 128, SIDE = 30, pos = new Float32Array((RING + 1) * (SIDE + 1) * 3), colr = new Float32Array(pos.length), uv = new Float32Array((RING + 1) * (SIDE + 1) * 2), idx = [];
  for (let j = 0; j < RING; j++) for (let i = 0; i < SIDE; i++) { const a = j * (SIDE + 1) + i; idx.push(a, a + SIDE + 1, a + 1, a + 1, a + SIDE + 1, a + SIDE + 2); }
  const bodyG = new T.BufferGeometry(); bodyG.setAttribute('position', new T.BufferAttribute(pos, 3).setUsage(T.DynamicDrawUsage)); bodyG.setAttribute('normal', new T.BufferAttribute(new Float32Array(pos.length), 3).setUsage(T.DynamicDrawUsage)); bodyG.setAttribute('color', new T.BufferAttribute(colr, 3)); bodyG.setAttribute('uv', new T.BufferAttribute(uv, 2)); bodyG.setIndex(idx); bodyG.boundingSphere = new T.Sphere(new V(), 24);
  const body = new T.Mesh(bodyG, skin); body.frustumCulled = false; M.add(body);
  // stations from tail tip to skull: radius across, radius up, radius down
  const ST = []; for (let i = 8; i >= 0; i--) ST.push({ seg: i, r: [lerp(.70, .10, pow(i / 8, .85)), lerp(.66, .11, pow(i / 8, .85)), lerp(.62, .09, pow(i / 8, .85))] });
  for (const [z, y, a, b, c] of [[-2.55, .02, .98, .88, .82], [-1.5, -.02, 1.22, 1.06, 1.05], [-.2, -.05, 1.3, 1.14, 1.2], [1.1, .02, 1.42, 1.2, 1.38], [2.3, .14, 1.36, 1.2, 1.36], [3.25, .38, 1.06, 1.02, 1.1]]) ST.push({ at: new V(0, y, z), r: [a, b, c] });
  for (const [y, z, r] of [[.22, .62, .80], [.55, 1.22, .66], [.93, 1.82, .555], [1.27, 2.38, .49], [1.47, 2.85, .44]]) ST.push({ neck: new V(0, y, z), r: [r, r * 1.02, r * 1.04] });
  const NK = ST.length; for (const s of ST) s.p = new V();
  const chain = new T.Matrix4(), tmpM = new T.Matrix4(), tan = new V(), side = new V(), up = new V(), c0 = new V(), c1 = new V(), Y = new V(0, 1, 0), cc = new T.Color();
  const cat = (a, b, c, d, t) => .5 * ((2 * b) + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t * t * t);
  const spineAt = (s, out, rad) => { const x = min(NK - 1.0001, max(0, s)), i = x | 0, t = x - i, A = ST[max(0, i - 1)], B = ST[i], E = ST[i + 1], F = ST[min(NK - 1, i + 2)]; out.set(cat(A.p.x, B.p.x, E.p.x, F.p.x, t), cat(A.p.y, B.p.y, E.p.y, F.p.y, t), cat(A.p.z, B.p.z, E.p.z, F.p.z, t)); if (rad) for (let k = 0; k < 3; k++) rad[k] = max(.02, cat(A.r[k], B.r[k], E.r[k], F.r[k], t)); };
  { // colours and scale spacing never change
    let v = 0; for (let j = 0; j <= RING; j++) { const s = j / RING * (NK - 1); v += lerp(.055, .105, S(0, 9, s)) * (s > 15 ? .72 : 1) * 1.0; for (let i = 0; i <= SIDE; i++) { const k = j * (SIDE + 1) + i, u = i / SIDE; shade(u, s * 1.4, cc); colr[k * 3] = cc.r * 1.35; colr[k * 3 + 1] = cc.g * 1.35; colr[k * 3 + 2] = cc.b * 1.35; uv[k * 2] = u; uv[k * 2 + 1] = -v; } } }
  // ---- back spines ride the same curve
  const thorn = new T.BufferGeometry(); { const p = [], cl = [], N = 9; const ring = []; for (let j = 0; j <= N; j++) { const t = j / N, w = (1 - t) * .5 + .0, r = []; for (let i = 0; i <= 8; i++) { const a = i / 8 * 2 * PI; r.push([sin(a) * w * .26, t * 1.0 - .06, cos(a) * w * .62 - t * t * .72]); } ring.push(r); }
    for (let j = 0; j < N; j++) for (let i = 0; i < 8; i++) for (const [a, b] of [[j, i], [j, i + 1], [j + 1, i], [j, i + 1], [j + 1, i + 1], [j + 1, i]]) { p.push(...ring[a][b]); cc.copy(horn).lerp(tipc, S(.15, 1, a / N) * .8).multiplyScalar(.8); cl.push(cc.r, cc.g, cc.b); }
    thorn.setAttribute('position', new T.Float32BufferAttribute(p, 3)); thorn.setAttribute('color', new T.Float32BufferAttribute(cl, 3)); thorn.computeVertexNormals(); }
  const NT = 34, thorns = new T.InstancedMesh(thorn, hard, NT); thorns.instanceMatrix.setUsage(T.DynamicDrawUsage); thorns.frustumCulled = false; M.add(thorns);
  const thornAt = []; for (let i = 0; i < NT; i++) { const s = lerp(.7, NK - 1.15, i / (NT - 1)); const sad = s > 11.9 && s < 14.1; thornAt.push({ s, k: sad ? 0 : (.26 + .42 * S(0, 9, s)) * (s > 14 ? lerp(1.0, .72, (s - 14) / 5) : 1) }); }
  const bx = new V(), bm = new T.Matrix4(), rad = [0, 0, 0];
  function drape() {
    let link = 0; chain.identity(); const tailM = []; for (let i = 0; i < 9; i++) { const q = D.tail[i].g; q.updateMatrix(); chain.multiply(q.matrix); tailM.push(chain.clone()); } D.neck.updateMatrix();
    for (const s of ST) { if (s.seg !== undefined) s.p.set(0, 0, s.seg === 8 ? -.9 : -.35).applyMatrix4(tailM[s.seg]); else if (s.at) s.p.copy(s.at); else s.p.copy(s.neck).applyMatrix4(D.neck.matrix); }
    const breath = 1 + .012 * sin(g.simT * 1.7);
    for (let j = 0; j <= RING; j++) { const s = j / RING * (NK - 1); spineAt(s, c0, rad); spineAt(s + .08, c1); const c2 = _p; spineAt(s - .08, c2); tan.subVectors(c1, c2).normalize(); side.crossVectors(Y, tan).normalize(); up.crossVectors(tan, side); const br = s > 9 && s < 14 ? breath : 1, cap = j === 0 ? .02 : 1;
      for (let i = 0; i <= SIDE; i++) { const a = i / SIDE * 2 * PI, k = (j * (SIDE + 1) + i) * 3, ca = cos(a), sa = sin(a), ry = ca > 0 ? rad[1] : rad[2]; const ridge = ca > 0 ? pow(ca, 10) * .07 * rad[1] : 0, m = 1 + .05 * cos(2 * a); const x = sa * rad[0] * br * cap * m, y = (ca * ry * br + ridge) * cap;
        pos[k] = c0.x + side.x * x + up.x * y; pos[k + 1] = c0.y + side.y * x + up.y * y; pos[k + 2] = c0.z + side.z * x + up.z * y; } }
    bodyG.attributes.position.needsUpdate = true; bodyG.computeVertexNormals(); // join the seam
    const N = bodyG.attributes.normal.array; for (let j = 0; j <= RING; j++) { const a = j * (SIDE + 1) * 3, b = a + SIDE * 3; for (let k = 0; k < 3; k++) N[a + k] = N[b + k] = (N[a + k] + N[b + k]) / 2; }
    thornAt.forEach((h, i) => { spineAt(h.s, c0, rad); spineAt(h.s + .08, c1); spineAt(h.s - .08, _p); tan.subVectors(c1, _p).normalize(); side.crossVectors(Y, tan).normalize(); up.crossVectors(tan, side); c0.addScaledVector(up, rad[1] * .99); bm.makeBasis(bx.copy(side).multiplyScalar(h.k), up.clone().multiplyScalar(h.k * 1.05), tan.clone().multiplyScalar(h.k)); bm.setPosition(c0); thorns.setMatrixAt(i, bm); }); thorns.instanceMatrix.needsUpdate = true;
  }
  const _p = new V();

  // ---- lofts for the head and the limbs: stations of [centre, width, up, down], swept to a skin
  function loft(st, mat, tint, sides = 20, sub = 5, open) { const P = [], Cn = [], Uv = [], I = []; const rows = (st.length - 1) * sub; const get = (i, k) => st[min(st.length - 1, max(0, i))][k];
    for (let j = 0; j <= rows; j++) { const x = j / sub, i = min(st.length - 2, x | 0), t = x - i, q = [0, 1, 2, 3, 4, 5].map(k => cat(get(i - 1, k), get(i, k), get(i + 1, k), get(i + 2, k), t)); const n = [0, 1, 2].map(k => cat(get(i - 1, k), get(i, k), get(i + 1, k), get(i + 2, k), min(1, t + .05)) - cat(get(i - 1, k), get(i, k), get(i + 1, k), get(i + 2, k), max(0, t - .05)));
      tan.set(...n).normalize(); side.crossVectors(abs(tan.y) > .95 ? bx.set(0, 0, -1) : Y, tan).normalize(); up.crossVectors(tan, side);
      for (let k = 0; k <= sides; k++) { const a = k / sides * 2 * PI, ca = cos(a), sa = sin(a), w = max(.001, q[3]), h = max(.001, ca > 0 ? q[4] : q[5]); const sx = Math.sign(sa) * pow(abs(sa), .9) * w, sy = ca * h; P.push(q[0] + side.x * sx + up.x * sy, q[1] + side.y * sx + up.y * sy, q[2] + side.z * sx + up.z * sy); tint(k / sides, j / rows, cc); Cn.push(cc.r, cc.g, cc.b); Uv.push(k / sides, -j / rows * .9); } }
    for (let j = 0; j < rows; j++) for (let k = 0; k < sides; k++) { const a = j * (sides + 1) + k; I.push(a, a + sides + 1, a + 1, a + 1, a + sides + 1, a + sides + 2); }
    const G = new T.BufferGeometry(); G.setAttribute('position', new T.Float32BufferAttribute(P, 3)); G.setAttribute('color', new T.Float32BufferAttribute(Cn, 3)); G.setAttribute('uv', new T.Float32BufferAttribute(Uv, 2)); G.setIndex(I); G.computeVertexNormals(); const N = G.attributes.normal.array; for (let j = 0; j <= rows; j++) { const a = j * (sides + 1) * 3, b = a + sides * 3; for (let k = 0; k < 3; k++) N[a + k] = N[b + k] = (N[a + k] + N[b + k]) / 2; } return new T.Mesh(G, mat); }
  const bright = 1.3, scaleTint = (u, v, o) => shade(u, v * 5, o).multiplyScalar(bright), hornTint = (u, v, o) => o.copy(horn).lerp(tipc, S(.2, 1, v)).multiplyScalar(.62 + .3 * abs(sin(v * 38)) + .1);
  // ---- head (in the neck's own space, so it still nods and turns with it)
  const head = new T.Group(); head.position.set(0, 1.47, 2.85); D.neck.add(head);
  head.add(loft([[0, -.02, -.25, .43, .43, .44], [0, .05, .12, .52, .43, .40], [0, .10, .55, .545, .40, .30], [0, .06, .95, .45, .33, .22], [0, -.02, 1.35, .335, .25, .17], [0, -.06, 1.75, .30, .22, .15], [0, -.09, 2.05, .27, .22, .13], [0, -.13, 2.25, .15, .13, .09], [0, -.15, 2.31, .02, .02, .02]], skin, (u, v, o) => scaleTint(u * .74 + (u > .5 ? .26 : 0), v, o), 24, 6));
  const jaw = new T.Group(); jaw.position.set(0, -.17, .30); head.add(jaw);
  jaw.add(loft([[0, -.05, -.32, .36, .2, .26], [0, -.07, .1, .43, .17, .2], [0, -.07, .55, .35, .11, .15], [0, -.05, 1.0, .255, .08, .12], [0, -.03, 1.4, .225, .07, .11], [0, -.01, 1.68, .17, .06, .1], [0, .01, 1.84, .02, .02, .03]], skin, (u, v, o) => scaleTint(.28 + u * .44, v, o), 20, 5));
  const mouth = new T.MeshStandardMaterial({ color: C('#5e1a1c'), roughness: .35 }), tongue = new T.Mesh(new T.SphereGeometry(1, 14, 8), mouth); tongue.scale.set(.15, .05, .72); tongue.position.set(0, .035, .8); jaw.add(tongue);
  const palate = new T.Mesh(new T.SphereGeometry(1, 14, 8), mouth); palate.scale.set(.27, .05, .85); palate.position.set(0, -.135, 1.05); head.add(palate);
  const ivory = new T.MeshStandardMaterial({ color: C('#efe6cd'), roughness: .3 }), fang = new T.ConeGeometry(.034, .17, 7), teeth = [];
  for (const s of [-1, 1]) for (let i = 0; i < 9; i++) { const t = i / 8, z = lerp(.75, 2.12, t), k = (i === 7 ? 1.9 : i === 4 ? 1.35 : 1) * (.8 + .3 * sin(i * 2.3)); const m = new T.Mesh(fang, ivory); m.position.set(s * lerp(.40, .17, S(.0, 1, t)) * .93, -.20 - .05 * k + lerp(.03, 0, t), z); m.rotation.x = PI; m.scale.setScalar(k); head.add(m); if (i < 8) { const l = new T.Mesh(fang, ivory); l.position.set(s * lerp(.33, .15, t) * .93, .10 + .02 * k, lerp(.5, 1.62, t)); l.scale.setScalar(.8 * k); jaw.add(l); } }
  // horns, brows, cheek thorns, nostrils, eyes
  for (const s of [-1, 1]) {
    const H = (st, w) => head.add(loft(st.map(([x, y, z, r]) => [s * x, y, z, r, r, r]), hard, hornTint, 12, 7));
    H([[.25, .30, .10, .135], [.36, .58, -.30, .115], [.50, .83, -.85, .09], [.60, .96, -1.45, .06], [.62, 1.16, -1.98, .03], [.60, 1.30, -2.25, .004]]);
    H([[.42, .16, -.02, .085], [.58, .26, -.36, .065], [.72, .32, -.78, .04], [.80, .42, -1.12, .004]]);
    H([[.46, -.06, .16, .07], [.62, -.12, -.12, .05], [.74, -.12, -.44, .004]]); H([[.40, -.28, .22, .055], [.52, -.40, .0, .04], [.60, -.44, -.26, .004]]);
    H([[.13, .19, 1.92, .055], [.15, .30, 1.84, .035], [.15, .38, 1.72, .003]]);
    head.add(loft([[s * .22, .34, 1.12, .05, .06, .04], [s * .37, .38, .86, .10, .10, .07], [s * .47, .40, .56, .11, .12, .08], [s * .48, .34, .22, .07, .07, .06], [s * .44, .30, .05, .01, .01, .01]], skin, (u, v, o) => o.copy(back).lerp(flank, .25).multiplyScalar(1.2), 12, 5));
    const no = new T.Mesh(new T.SphereGeometry(.055, 10, 8), new T.MeshStandardMaterial({ color: 0x0a0605, roughness: .3 })); no.scale.set(.7, .8, 1.3); no.position.set(s * .155, .055, 2.10); head.add(no);
    const fin = new T.BufferGeometry(), a = [s * .42, .02, .02], q = [[.86, .62, -.62], [1.0, .30, -.86], [.98, -.06, -.90], [.84, -.38, -.74]].map(p => [s * p[0], p[1], p[2]]), P = [], K = []; for (let i = 0; i < 3; i++) for (let j = 0; j < 6; j++) { const f = t => { const b = a, x = q[i].map((v2, k) => lerp(v2, q[i + 1][k], t)), dip = 1 - .22 * sin(PI * t); return x.map((v2, k) => lerp(b[k], v2, dip)); }; for (const [p, k] of [[a, 0], [f(j / 6), 1], [f((j + 1) / 6), 1]]) { P.push(...p); cc.copy(k ? C('#b07a35') : back); K.push(cc.r, cc.g, cc.b); } }
    fin.setAttribute('position', new T.Float32BufferAttribute(P, 3)); fin.setAttribute('color', new T.Float32BufferAttribute(K, 3)); fin.computeVertexNormals(); const web = new T.Mesh(fin, new T.MeshStandardMaterial({ vertexColors: true, side: T.DoubleSide, roughness: .7, emissive: C('#6a3208'), emissiveIntensity: .25 })); head.add(web); for (const p of q) head.add(loft([[...a, .05, .05, .05], [lerp(a[0], p[0], .5), lerp(a[1], p[1], .5) + .03, lerp(a[2], p[2], .5), .035, .035, .035], [...p, .006, .006, .006]], hard, hornTint, 8, 4));
  }
  const iris = document.createElement('canvas'); iris.width = iris.height = 128; { const c = iris.getContext('2d'); c.fillStyle = '#1a0503'; c.fillRect(0, 0, 128, 128); const gr = c.createRadialGradient(64, 64, 4, 64, 64, 46); gr.addColorStop(0, '#ffd23a'); gr.addColorStop(.45, '#ff7a1c'); gr.addColorStop(1, '#a01408'); c.fillStyle = gr; c.beginPath(); c.arc(64, 64, 46, 0, 7); c.fill(); for (let i = 0; i < 70; i++) { const a = i / 70 * 6.283; c.strokeStyle = i % 2 ? 'rgba(255,220,90,.45)' : 'rgba(90,10,0,.4)'; c.beginPath(); c.moveTo(64 + cos(a) * 12, 64 + sin(a) * 12); c.lineTo(64 + cos(a) * 44, 64 + sin(a) * 44); c.stroke(); } c.fillStyle = '#050101'; c.beginPath(); c.ellipse(64, 64, 6.5, 40, 0, 0, 7); c.fill(); }
  const eyeT = tex(iris, true); eyeT.wrapS = eyeT.wrapT = T.ClampToEdgeWrapping; const eyeM = new T.MeshPhysicalMaterial({ map: eyeT, emissiveMap: eyeT, emissive: 0xffffff, emissiveIntensity: .55, roughness: .08, clearcoat: 1, envMapIntensity: 1.2 }), lids = [];
  for (const s of [-1, 1]) { const e = new T.Group(); e.position.set(s * .445, .235, .66); e.rotation.y = s * 1.12; e.rotation.z = s * -.1; head.add(e); const G = new T.SphereGeometry(.135, 24, 16), U2 = G.attributes.uv, P2 = G.attributes.position; for (let i = 0; i < P2.count; i++) U2.setXY(i, .5 + P2.getX(i) / .27 * 1.35, .5 + P2.getY(i) / .27 * 1.35); e.add(new T.Mesh(G, eyeM)); const lid = new T.Mesh(new T.SphereGeometry(.15, 20, 8, 0, 2 * PI, 0, PI / 2), new T.MeshStandardMaterial({ color: C('#2f5a2f'), roughness: .6, side: T.DoubleSide })); e.add(lid); lids.push(lid); }
  // ---- tail fin
  { const f = new T.BufferGeometry(), P = [], K = [], edge = [[0, 0, -.3], [.30, .02, -.75], [.72, .03, -1.35], [.62, 0, -1.7], [.30, -.02, -2.0], [0, 0, -2.7]]; for (const s of [-1, 1]) for (let i = 0; i < 5; i++) { for (const p of [[0, 0, lerp(-.3, -2.7, i / 5)], edge[i], edge[i + 1]]) { P.push(p[0] * s, p[1], p[2]); cc.copy(abs(p[0]) > .1 ? C('#8a5a30') : back); K.push(cc.r, cc.g, cc.b); } for (const p of [[0, 0, lerp(-.3, -2.7, i / 5)], edge[i + 1], [0, 0, lerp(-.3, -2.7, (i + 1) / 5)]]) { P.push(p[0] * s, p[1], p[2]); cc.copy(abs(p[0]) > .1 ? C('#8a5a30') : back); K.push(cc.r, cc.g, cc.b); } } f.setAttribute('position', new T.Float32BufferAttribute(P, 3)); f.setAttribute('color', new T.Float32BufferAttribute(K, 3)); f.computeVertexNormals(); const m = new T.Mesh(f, new T.MeshStandardMaterial({ vertexColors: true, side: T.DoubleSide, roughness: .7 })); D.tail[8].g.add(m); D.tail[8].g.add(loft([[0, 0, -.4, .10, .10, .10], [0, .01, -1.5, .06, .06, .06], [0, 0, -2.75, .005, .005, .005]], skin, scaleTint, 10, 6)); }
  // ---- legs: hip, knee, foot. Trailing in flight, under him when he stands.
  const legs = []; for (const s of [-1, 1]) for (const hind of [0, 1]) { const k = hind ? 1.12 : .86, hip = new T.Group(), knee = new T.Group(), ankle = new T.Group(); hip.position.set(s * (hind ? .86 : .92), hind ? -.35 : -.42, hind ? -1.75 : 2.25); M.add(hip); hip.add(knee); knee.position.set(s * .16, -1.12 * k, .1); knee.add(ankle); ankle.position.set(0, -1.05 * k, 0);
    hip.add(loft([[s * -.12, .38 * k, 0, .30 * k, .42 * k, .42 * k], [s * .06, -.1, .02, .44 * k, .5 * k, .5 * k], [s * .15, -.62 * k, .08, .30 * k, .33 * k, .3 * k], [s * .16, -1.12 * k, .1, .19 * k, .2 * k, .2 * k], [s * .16, -1.24 * k, .1, .05, .05, .05]], skin, (u, v, o) => o.copy(back).lerp(flank, .35 + .5 * v).multiplyScalar(1.25), 16, 5));
    knee.add(loft([[0, .12, 0, .10, .1, .1], [0, -.02, 0, .20 * k, .21 * k, .2 * k], [0, -.5 * k, -.05, .155 * k, .17 * k, .16 * k], [0, -1.05 * k, 0, .13 * k, .14 * k, .13 * k], [0, -1.14 * k, 0, .03, .03, .03]], skin, (u, v, o) => o.copy(flank).lerp(back, v * .6).multiplyScalar(1.2), 14, 5));
    const toes = []; for (let i = 0; i < 4; i++) { const toe = new T.Group(), a = [-.5, 0, .5, PI][i]; toe.rotation.y = a; ankle.add(toe); const L = i === 3 ? .34 : .62; toe.add(loft([[0, 0, -.04, .10, .10, .09], [0, .05, L * .45, .085, .085, .08], [0, -.02, L * .9, .07, .07, .06], [0, -.03, L, .03, .03, .03]], skin, (u, v, o) => o.copy(back).lerp(flank, .3).multiplyScalar(1.2), 10, 4)); toe.add(loft([[0, 0, L * .86, .055, .055, .05], [0, .03, L + .12, .042, .045, .04], [0, -.06, L + .3, .003, .003, .003]], hard, hornTint, 8, 4)); toes.push(toe); }
    legs.push({ s, hind, hip, knee, ankle, toes }); }
  M.traverse(o => { if (o.isMesh) { o.castShadow = o.receiveShadow = true; } });
  look.solid(D.root);

  // ---- alive: blinks, a glance, the jaw, the legs
  const life = { gazeYaw: 0, gazePitch: 0, wantYaw: 0, wantPitch: 0, jaw: 0, stand: 0, blinkIn: 2, blink: 0 };
  life.step = dt => {
    const F = g.F, w = Watch;
    life.gazeYaw = w.ease(life.gazeYaw, life.wantYaw, 1.9, dt); life.gazePitch = w.ease(life.gazePitch, life.wantPitch, 1.9, dt);
    D.neck.rotation.y += life.gazeYaw * .62; D.neck.rotation.x += life.gazePitch * .6; head.rotation.set(life.gazePitch * .5 - .05 - (F.pitch > 0 ? 0 : 0), life.gazeYaw * .5, life.gazeYaw * -.12);
    const open = F.roarT > 0 ? .62 * min(1, F.roarT * 1.4) * S(2.2, 1.9, F.roarT) + .05 * sin(F.roarT * 40) * min(1, F.roarT) : .035 + .03 * sin(g.simT * .9); life.jaw = w.ease(life.jaw, max(0, open), 12, dt); jaw.rotation.x = life.jaw; head.rotation.x -= life.jaw * .3;
    if ((life.blinkIn -= dt) < 0) { life.blinkIn = 1.6 + w.rnd() * 4.5; life.blink = 1; } life.blink = max(0, life.blink - dt * 5); const shut = sin(min(1, life.blink) * PI); for (const l of lids) l.rotation.x = lerp(-1.15, .75, shut);
    const st = life.stand; for (const L of legs) { const sw = sin(g.simT * 1.3 + L.hind * 2 + L.s) * .04; L.hip.rotation.set(lerp(L.hind ? 1.22 : 1.0, L.hind ? -.5 : .30, st) + sw * (1 - st), 0, lerp(L.s * .10, L.s * .16, st)); L.knee.rotation.x = lerp(L.hind ? .28 : .75, L.hind ? .98 : -.52, st) + sw; L.ankle.rotation.x = lerp(L.hind ? .55 : .5, L.hind ? -.48 : .22, st); for (const t of L.toes) t.rotation.x = lerp(.35, 0, st); }
    drape();
  };
  life.head = head; life.legs = legs; life.jawG = jaw; life.body = body; return life;
}
