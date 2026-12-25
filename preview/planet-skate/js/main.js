/* =====================================================================
   PLANET SKATE · MAIN
   Scenes, orbit clock, camera (I J K L), the Gyre leap between planets,
   HUD, the skateboard room and the portal. Glue between the parts.
   ===================================================================== */
(function () {
  'use strict';
  const V3 = THREE.Vector3;
  const W = window.SkateWorld, A = window.SkateArt, SK = window.SkateSkater, IN = window.SkateInput, SND = window.SkateSound, TH = window.SKATE_THEME;
  const $ = (id) => document.getElementById(id);
  const PL = W.PLANETS;

  // ------------------------------------------------------------ renderer
  const renderer = new THREE.WebGLRenderer({ antialias: true, powerPreference: 'high-performance' });
  renderer.setPixelRatio(Math.min(window.devicePixelRatio || 1, 1.75));
  renderer.setSize(innerWidth, innerHeight);
  $('app').appendChild(renderer.domElement);
  const camera = new THREE.PerspectiveCamera(70, innerWidth / innerHeight, 0.1, 9000);
  addEventListener('resize', () => { renderer.setSize(innerWidth, innerHeight); camera.aspect = innerWidth / innerHeight; camera.updateProjectionMatrix(); });

  const title = TH.titles[Math.floor(Math.random() * TH.titles.length)];
  $('tName').textContent = title; $('wTitle').textContent = title;
  document.title = 'Elsewhere · ' + title;

  // --------------------------------------------------------------- scenes
  const scene = new THREE.Scene();
  const roomScene = new THREE.Scene();
  const sky = A.buildSky(); scene.add(sky.group);
  const roomSky = A.buildSky(); roomScene.add(roomSky.group);
  const hole = A.buildBlackHole(); scene.add(hole.group);
  scene.add(A.buildOrbitLines(PL));
  const amb = TH.ambient;
  scene.add(new THREE.HemisphereLight(new THREE.Color(amb.sky), new THREE.Color(amb.ground), amb.intensity));
  const starlight = new THREE.DirectionalLight(new THREE.Color(amb.starlight), amb.starlightIntensity);
  starlight.position.fromArray(TH.sky.milkyNormal).multiplyScalar(-100);
  scene.add(starlight);
  const rider = A.buildRider(renderer); scene.add(rider.root);
  const fx = A.buildFx(scene);
  const room = A.buildRoom(roomScene);
  const planetArt = [];
  let slingshot = null;

  // ------------------------------------------------------------- state
  let mode = 'title'; // title | room | portal | world
  let orbitT = 0, warp = 1, time = 0;
  const S = SK.create(PL[0]);
  let boardSel = 0;
  let helpOpen = false;
  const saved = (window.claude && window.claude.hot && window.claude.hot.data) || {};
  if (saved.score) S.score = saved.score;
  if (saved.best) S.bestCombo = saved.best;
  if (typeof saved.board === 'number') boardSel = saved.board;
  if (saved.stance) S.stance = saved.stance;
  try { window.claude && window.claude.hot && window.claude.hot.snapshot(() => ({ score: S.score, best: S.bestCombo, board: boardSel, stance: S.stance })); } catch (e) { /* no hot reload here */ }

  // start the clock a little before Ossuary and Vesper pass close
  (function () {
    for (let t = 0; t < 4000; t += 0.5) if (W.gapBetween(PL[0], PL[1], t) < W.LAUNCH_WINDOW) { orbitT = Math.max(0, t - 40); return; }
  })();
  PL.forEach(P => W.orbitPos(P, orbitT, P.center));

  // ------------------------------------------------------------ building
  async function buildPlanets() {
    for (let i = 0; i < PL.length; i++) {
      $('tStatus').textContent = 'Building ' + PL[i].name + '…';
      await new Promise(r => setTimeout(r, 30));
      const a = A.buildPlanet(PL[i]);
      scene.add(a.group);
      planetArt.push(a);
      $('tBar').style.width = ((i + 1) / PL.length * 100) + '%';
    }
    slingshot = window.createVesperSlingshot(W, SK, scene, rider, planetArt, bestOpen);
    $('tStatus').textContent = IN.padName ? 'Controller found' : 'Controller or keyboard';
    $('tGo').style.display = 'inline-block';
    titleReady = true;
    rider.setBoard(TH.boards[boardSel % TH.boards.length], 0);
  }
  let titleReady = false;
  $('tGo').addEventListener('click', () => { if (titleReady) enterRoom(); });

  // ---------------------------------------------------------- HUD bits
  let toastT = 0;
  function toast(msg, color) {
    const t = $('toast'); t.textContent = msg; t.style.color = color || '#fff'; t.style.opacity = 1; toastT = 1.6;
  }
  const fmt = (n) => Math.round(n).toLocaleString('en-GB');
  function setPlanetHud() {
    $('wPlanet').textContent = S.planet.name;
    $('wBlurb').textContent = S.planet.blurb + ' Radius ' + S.planet.radius + ' m.';
  }

  // ------------------------------------------------------------- room
  function enterRoom() {
    slingshot?.reset();
    SND.start();
    mode = 'room';
    $('title').style.display = 'none';
    $('hud').style.display = 'none';
    $('roomui').style.display = 'block';
    updateRoomUi();
  }
  function updateRoomUi() {
    const s = room.slots[boardSel];
    $('rName').textContent = s.name;
    $('rReg').className = S.stance > 0 ? 'on' : '';
    $('rGoof').className = S.stance < 0 ? 'on' : '';
  }
  let portalT = 0;
  function rideIntoPortal() {
    const s = room.slots[boardSel];
    rider.setBoard(s.recipe, s.variant);
    mode = 'portal'; portalT = 0;
    SND.blip('portal');
  }
  function enterWorld(planetIdx) {
    mode = 'world';
    $('roomui').style.display = 'none';
    $('hud').style.display = 'block';
    SK.respawn(S, PL[planetIdx || 0]);
    snapCamera();
    setPlanetHud();
    fade(0);
    toast(S.planet.name, '#8ef0ff');
  }
  function fade(to) { $('fade').style.opacity = to; }

  // ------------------------------------------------------------ camera
  const cam = { yaw: 0, pitch: 0.34, dist: 6.2, idle: 0, rel: new V3(), heading: new V3(0, 0, 1), up: new V3(0, 1, 0), fov: 70 };
  const riderWorld = new V3();
  function snapCamera() {
    slingshot?.reset();
    const d = S.p.clone().normalize();
    cam.up.copy(d);
    cam.heading.copy(S.f);
    cam.rel.copy(S.p).addScaledVector(S.f, -cam.dist).addScaledVector(d, 2.6);
    fx.trailReset(S.planet.center.clone().add(S.p));
  }

  function updateCamera(dt, inp) {
    if (inp.camYaw || inp.camPitch || inp.zoom) cam.idle = 0; else cam.idle += dt;
    // L / d-pad right turns the view right, I tilts it up (never inverted)
    cam.yaw -= inp.camYaw * 2.1 * dt;
    cam.pitch = Math.max(-0.15, Math.min(1.25, cam.pitch - inp.camPitch * 1.3 * dt));
    cam.dist = Math.max(3.2, Math.min(18, cam.dist + inp.zoom * 7 * dt));
    const speed = S.v.length();
    if (cam.idle > 3 && speed > 4) cam.yaw *= Math.exp(-0.7 * dt);

    let pos, upDir, center;
    if (S.mode === 'gyre') {
      center = S.planet.center; pos = tmpH.copy(gyre.pos).sub(center); upDir = gyre.up;
    } else {
      center = S.planet.center;
      pos = S.p; upDir = tmpA.copy(S.p).normalize();
    }
    // heading: where we are travelling, along the ground
    const travel = tmpB.copy(S.mode === 'gyre' ? gyre.dir : S.v);
    travel.addScaledVector(upDir, -travel.dot(upDir));
    if (travel.length() < 1.5 || S.mode === 'bail') travel.copy(S.f).multiplyScalar(S.fakie ? -1 : 1);
    travel.normalize();
    cam.heading.lerp(travel, 1 - Math.exp(-(S.mode === 'air' ? 1.5 : 3.2) * dt));
    cam.heading.addScaledVector(upDir, -cam.heading.dot(upDir)).normalize();
    cam.up.lerp(upDir, 1 - Math.exp(-4 * dt)).normalize();
    const back = tmpC.copy(cam.heading).negate().applyAxisAngle(cam.up, cam.yaw);
    const dist = cam.dist + Math.min(4, speed * 0.07) + (S.mode === 'gyre' ? 8 : 0);
    const target = tmpD.copy(pos).addScaledVector(cam.up, 1.5);
    const want = tmpE.copy(target).addScaledVector(back, Math.cos(cam.pitch) * dist).addScaledVector(cam.up, Math.sin(cam.pitch) * dist);
    cam.rel.lerp(want, 1 - Math.exp(-(S.mode === 'gyre' ? 10 : 7) * dt));
    if (S.mode !== 'gyre') {
      // keep the camera above the ground
      const r = cam.rel.length(), dd = tmpF.copy(cam.rel).divideScalar(r);
      const h = W.heightAt(S.planet, dd) + 0.8;
      if (r < h) cam.rel.copy(dd).multiplyScalar(h);
    }
    camera.position.copy(center).add(cam.rel);
    camera.up.copy(cam.up);
    camera.lookAt(tmpG.copy(center).add(target).addScaledVector(cam.heading, 2));
    const fovWant = 70 + Math.min(14, speed * 0.3) + (S.mode === 'gyre' ? 16 : 0);
    cam.fov += (fovWant - cam.fov) * Math.min(1, dt * 3);
    camera.fov = cam.fov; camera.updateProjectionMatrix();
  }
  const tmpA = new V3(), tmpB = new V3(), tmpC = new V3(), tmpD = new V3(), tmpE = new V3(), tmpF = new V3(), tmpG = new V3(), tmpH = new V3();

  // ------------------------------------------------------ the Gyre leap
  const gyre = { pos: new V3(), up: new V3(), dir: new V3() };
  let windows = [], windowsT = 0;
  function computeWindows() {
    windows = PL.filter(B => B !== S.planet).map(B => {
      const gap = W.gapBetween(S.planet, B, orbitT);
      const nw = W.nextWindow(S.planet, B, orbitT, 400);
      return { B, gap, open: gap < W.LAUNCH_WINDOW, at: nw ? nw.at : null };
    });
  }
  function bestOpen(worldPos, upDir) {
    let best = null;
    windows.forEach(w => {
      if (!w.open) return;
      const el = tmpA.copy(w.B.center).sub(worldPos).normalize().dot(upDir);
      if (!best || el > best.el) best = { B: w.B, el, gap: w.gap };
    });
    return best;
  }
  function tryGyre() {
    if (S.mode !== 'air' || !S.launch || S.launch.checked) return;
    if (S.airT > 0.3) { S.launch.checked = true; return; }
    const L = S.launch;
    const ok = (L.kind === 'ramp' && L.rise > SK.TUNE.gyreMinRise) || (L.gyre && L.rise > 2.5) ||
      (L.kind === 'pop' && L.speed > 13) || (L.kind === 'rail' && L.speed > 11);
    if (!ok) return;
    const wp = tmpB.copy(S.planet.center).add(S.p);
    const upDir = tmpC.copy(S.p).normalize();
    const b = bestOpen(wp, upDir);
    if (!b || b.el < 0.22) return;
    L.checked = true;
    startGyre(b.B, b.gap);
  }
  function startGyre(B, gap) {
    const Ap = S.planet;
    const wp = Ap.center.clone().add(S.p);
    const nLand = wp.clone().sub(B.center).normalize();
    // land on a clear patch near the point facing us
    const Erel = nLand.clone().multiplyScalar(W.heightAt(B, nLand) + 1.2);
    const T = Math.max(1.9, Math.min(4.2, 1.5 + gap / 55));
    const m0 = S.v.clone();
    if (m0.length() > 40) m0.setLength(40);
    Object.assign(gyre, { A: Ap, B, t: 0, T, Srel: S.p.clone(), m0: m0.multiplyScalar(T * 0.9), nLand, Erel, upA: S.p.clone().normalize() });
    S.mode = 'gyre';
    slingshot?.begin(gyre, S.launch);
    SND.blip('gyre');
    toast('Gyre leap → ' + B.name, '#8ef0ff');
    fx.ring(wp, gyre.upA, TH.fx.gyreReady, 14, 0.8);
  }
  function stepGyre(dt, inp) {
    gyre.t += dt;
    const s = Math.min(1, gyre.t / gyre.T);
    const PA = tmpA.copy(gyre.A.center).add(gyre.Srel);
    const PB = tmpB.copy(gyre.B.center).add(gyre.Erel);
    const m1 = tmpC.copy(gyre.nLand).multiplyScalar(-9 * gyre.T);
    const s2 = s * s, s3 = s2 * s;
    const h00 = 2 * s3 - 3 * s2 + 1, h10 = s3 - 2 * s2 + s, h01 = -2 * s3 + 3 * s2, h11 = s3 - s2;
    const prev = tmpD.copy(gyre.pos);
    gyre.pos.copy(PA).multiplyScalar(h00).addScaledVector(gyre.m0, h10).addScaledVector(PB, h01).addScaledVector(m1, h11);
    if (gyre.t > dt) gyre.dir.subVectors(gyre.pos, prev).normalize();
    // rider up turns from planet A to planet B
    const ua = tmpE.copy(gyre.pos).sub(gyre.A.center).normalize();
    const ub = tmpF.copy(gyre.pos).sub(gyre.B.center).normalize();
    const k = s * s * (3 - 2 * s);
    gyre.up.copy(ua).lerp(ub, k).normalize();
    // the trip is drawn relative to planet A until we land
    S.p.copy(gyre.pos).sub(S.planet.center);
    SK.airExtras(S, dt, inp, gyre.up);
    S.airT += dt;
    if (Math.random() < 0.5) fx.trailPush(gyre.pos);
    if (s >= 1) {
      // arrive: hand over to planet B, falling gently onto the surface
      const B = gyre.B;
      S.planet = B;
      S.p.copy(gyre.pos).sub(B.center);
      const d = S.p.clone().normalize();
      const tangent = gyre.dir.clone().addScaledVector(d, -gyre.dir.dot(d));
      if (tangent.lengthSq() < 1e-4) tangent.copy(S.f);
      tangent.normalize();
      S.v.copy(tangent).multiplyScalar(10).addScaledVector(d, -4);
      S.mode = 'air';
      S.launch = { checked: true };
      S.gyreDone = true;
      cam.heading.copy(tangent); cam.up.copy(d);
      cam.rel.copy(S.p).addScaledVector(tangent, -cam.dist - 2).addScaledVector(d, 3);
      setPlanetHud();
      computeWindows();
    }
  }

  // ------------------------------------------------------- the orrery
  const orr = $('orr').getContext('2d');
  function drawOrrery() {
    const c = orr, w = 300, h = 300, sc = 300 / 2 / 1250;
    c.clearRect(0, 0, w, h);
    c.save(); c.translate(w / 2, h / 2);
    PL.forEach(P => { c.strokeStyle = 'rgba(185,140,255,.22)'; c.lineWidth = 1; c.beginPath(); c.arc(0, 0, P.orbit.a * sc, 0, 7); c.stroke(); });
    c.fillStyle = '#000'; c.strokeStyle = '#ffb066'; c.lineWidth = 3; c.beginPath(); c.arc(0, 0, 9, 0, 7); c.fill(); c.stroke();
    windows.forEach(wn => {
      if (!wn.open) return;
      c.strokeStyle = 'rgba(142,240,255,.9)'; c.lineWidth = 2; c.beginPath();
      c.moveTo(S.planet.center.x * sc, S.planet.center.z * sc); c.lineTo(wn.B.center.x * sc, wn.B.center.z * sc); c.stroke();
    });
    PL.forEach(P => {
      c.fillStyle = TH.planets[P.id].accent;
      const r = 3 + P.radius / 22;
      c.beginPath(); c.arc(P.center.x * sc, P.center.z * sc, r, 0, 7); c.fill();
      if (P === S.planet) { c.strokeStyle = '#fff'; c.lineWidth = 2; c.beginPath(); c.arc(P.center.x * sc, P.center.z * sc, r + 4, 0, 7); c.stroke(); }
    });
    c.restore();
  }

  // ----------------------------------------------------------- HUD tick
  let hudT = 0, comboShownT = 0;
  function updateHud(dt) {
    hudT -= dt;
    toastT -= dt;
    if (toastT <= 0) $('toast').style.opacity = 0;
    comboShownT -= dt;
    if (S.combo.length) {
      $('cList').textContent = S.combo.join(' + ');
      $('cPts').textContent = fmt(S.comboPts) + ' × ' + S.comboMult;
      comboShownT = 1.4;
    } else if (comboShownT <= 0) { $('cList').textContent = ''; $('cPts').textContent = ''; }
    if (hudT > 0) return;
    hudT = 0.1;
    $('sScore').textContent = fmt(S.score);
    $('sBest').textContent = 'Best combo ' + fmt(S.bestCombo);
    $('stSpeed').textContent = Math.round(S.v.length() * 3.6);
    $('stStance').textContent = (S.stance > 0 ? 'Regular' : 'Goofy') + (S.fakie ? ' · fakie' : '');
    const label = { ground: 'Rolling', air: 'Airborne', grind: S.grind ? S.grind.name : 'Grinding', bail: 'Bailed', gyre: 'Gyre leap' }[S.mode];
    $('stMode').textContent = label + (warp > 1 ? ' · spinning the Gyre ×' + warp : '');
    const open = windows.filter(w => w.open);
    const box = $('window');
    if (open.length) {
      box.className = 'panel open';
      $('wiHead').textContent = 'Launch window: ' + open.map(w => w.B.name).join(', ');
      $('wiBody').textContent = 'Hit any ramp fast while it is overhead (follow the ring). ' + Math.round(open[0].gap) + ' m gap.';
    } else {
      box.className = 'panel';
      const soon = windows.filter(w => w.at !== null).sort((a, b) => a.at - b.at)[0];
      $('wiHead').textContent = 'Next close pass';
      $('wiBody').textContent = soon ? soon.B.name + ' in ' + secs((soon.at - orbitT) / warp) + ' · hold T or D-pad ↑ to spin the Gyre' : 'No planet close for a while · hold T or D-pad ↑ to spin the Gyre';
    }
  }
  function secs(s) { s = Math.max(0, Math.round(s)); return Math.floor(s / 60) + ':' + String(s % 60).padStart(2, '0'); }

  function updateMarker() {
    const m = $('marker');
    const open = windows.filter(w => w.open);
    const target = open.length ? open : windows.filter(w => w.at !== null).sort((a, b) => a.at - b.at).slice(0, 1);
    if (!target.length || S.mode === 'gyre') { m.style.display = 'none'; return; }
    const B = target[0].B;
    const p = tmpA.copy(B.center).project(camera);
    const behind = p.z > 1;
    let x = (p.x * 0.5 + 0.5) * innerWidth, y = (-p.y * 0.5 + 0.5) * innerHeight;
    const on = !behind && x > 20 && x < innerWidth - 20 && y > 20 && y < innerHeight - 20;
    m.style.display = 'block';
    m.className = on ? '' : 'edge';
    if (!on) {
      let dx = x - innerWidth / 2, dy = y - innerHeight / 2;
      if (behind) { dx = -dx; dy = -dy; }
      const k = Math.min((innerWidth / 2 - 40) / Math.abs(dx || 1), (innerHeight / 2 - 60) / Math.abs(dy || 1));
      x = innerWidth / 2 + dx * k; y = innerHeight / 2 + dy * k;
      m.querySelector('.ring').style.transform = 'rotate(' + (Math.atan2(dy, dx) * 180 / Math.PI + 90) + 'deg)';
    } else m.querySelector('.ring').style.transform = '';
    m.style.left = x + 'px'; m.style.top = y + 'px';
    const dist = Math.round(B.center.distanceTo(S.planet.center) - B.radius - S.planet.radius);
    $('mLabel').textContent = B.name + ' · ' + dist + ' m' + (open.length ? '' : ' (not yet)');
    m.style.opacity = open.length ? 1 : 0.55;
  }

  // ---------------------------------------------------- skater → visuals
  const basis = new THREE.Matrix4();
  const rx = new V3(), ry = new V3(), rz = new V3();
  let riderUp = new V3(0, 1, 0);
  function placeRider(dt) {
    const center = S.planet.center;
    const upWant = S.mode === 'gyre' ? gyre.up : (S.mode === 'ground' || S.mode === 'bail' ? S.n : tmpA.copy(S.p).normalize());
    riderUp.lerp(upWant, 1 - Math.exp(-14 * dt)).normalize();
    ry.copy(riderUp);
    rz.copy(S.f).addScaledVector(ry, -S.f.dot(ry)).normalize();
    rx.crossVectors(ry, rz);
    basis.makeBasis(rx, ry, rz);
    rider.root.quaternion.setFromRotationMatrix(basis);
    if (S.mode === 'gyre') rider.root.position.copy(gyre.pos);
    else rider.root.position.copy(center).add(S.p);
    riderWorld.copy(rider.root.position);
    const fp = SK.flipPose(S);
    const bailK = S.mode === 'bail' ? Math.min(1, (1.25 - S.bailT) * 4) * (S.bailT > 0.3 ? 1 : S.bailT / 0.3) : 0;
    rider.pose({ stance: S.stance, crouch: S.crouch, lean: S.mode === 'ground' ? S.lean : 0, grab: S.grab, flip: fp, bail: bailK, headDir: S.fakie ? -1 : 1, armSwing: S.mode === 'air' || S.mode === 'gyre' ? 0.6 : 0, airy: S.mode === 'air' || S.mode === 'gyre' });
  }

  // ------------------------------------------------------------- events
  function drainSkaterEvents() {
    const evs = S.events.splice(0);
    for (const e of evs) {
      const wp = tmpA.copy(S.planet.center).add(S.p);
      switch (e.type) {
        case 'pop': SND.blip('pop'); fx.ring(wp, S.n, TH.fx.popRing, 2.5, 0.35); break;
        case 'land':
          slingshot?.touchdown(S.planet, e);
          SND.blip('land');
          fx.ring(tmpA.copy(S.planet.center).add(e.p), e.n, TH.fx.land, 3.5, 0.45);
          break;
        case 'bail': SND.blip('bail'); toast(e.why || 'Bail!', TH.fx.bail); break;
        case 'bank': SND.blip('bank'); toast('+' + fmt(e.total), '#ffd27a'); break;
        case 'piece': if (/flip|Shove/i.test(e.name)) SND.blip('flip'); break;
        case 'spark': fx.spark(tmpA.copy(S.planet.center).add(e.p), e.dir, 2); break;
        case 'respawn': snapCamera(); break;
      }
    }
  }

  // ---------------------------------------------------------------- loop
  const FIXED = 1 / 120;
  let acc = 0, last = performance.now();
  let lastInput = null;
  function frame(now) {
    requestAnimationFrame(frame);
    const dt = Math.min(0.05, (now - last) / 1000);
    last = now;
    time += dt;
    const inp = IN.poll(now / 1000, { grounded: S.mode === 'ground' || S.mode === 'grind', grinding: S.mode === 'grind' });
    if (window.SKATE.virtual) Object.assign(inp, window.SKATE.virtual.state || {}), inp.events.push(...(window.SKATE.virtual.events.splice(0)));
    lastInput = inp;
    for (const ev of inp.events) {
      if (ev.type !== 'nav') SND.start();
      if (ev.type === 'help') { helpOpen = !helpOpen; $('help').style.display = helpOpen ? 'flex' : 'none'; continue; }
      if (helpOpen) { if (ev.type === 'confirm') { helpOpen = false; $('help').style.display = 'none'; } continue; }
      if (mode === 'title') { if (ev.type === 'confirm' && titleReady) enterRoom(); continue; }
      if (mode === 'room') {
        if (ev.type === 'nav') {
          const n = room.slots.length;
          if (ev.x) boardSel = (boardSel + ev.x + n) % n;
          if (ev.y) boardSel = Math.max(0, Math.min(n - 1, boardSel + (ev.y > 0 ? 16 : -16)));
          SND.blip('select'); updateRoomUi();
        } else if (ev.type === 'stanceNav' || ev.type === 'stance') { S.stance *= -1; SND.blip('select'); updateRoomUi(); }
        else if (ev.type === 'confirm') rideIntoPortal();
        continue;
      }
      if (mode !== 'world') continue;
      if (ev.type === 'room') { slingshot?.reset(); mode = 'room'; $('hud').style.display = 'none'; $('roomui').style.display = 'block'; updateRoomUi(); continue; }
      if (ev.type === 'planet') { SK.respawn(S, PL[ev.n]); setPlanetHud(); computeWindows(); toast(S.planet.name, '#8ef0ff'); continue; }
      if (ev.type === 'recenter') { cam.yaw = 0; continue; }
      if (ev.type === 'nav' || ev.type === 'stanceNav' || ev.type === 'confirm') continue;
      SK.handle(S, ev);
    }

    if (mode === 'world') {
      warp = inp.warp && S.mode !== 'gyre' ? 10 : 1;
      orbitT += dt * warp;
      PL.forEach((P, i) => { W.orbitPos(P, orbitT, P.center); if (planetArt[i]) planetArt[i].group.position.copy(P.center); });
      windowsT -= dt;
      if (windowsT <= 0) { computeWindows(); windowsT = 0.25; }
      if (S.mode === 'gyre') stepGyre(dt, inp);
      else {
        acc += dt;
        let n = 0;
        while (acc >= FIXED && n < 10) { SK.step(S, FIXED, inp); acc -= FIXED; n++; if (S.mode === 'gyre') break; }
        if (n >= 10) acc = 0;
        tryGyre();
      }
      drainSkaterEvents();
      placeRider(dt);
      updateCamera(dt, inp);
      slingshot?.update(dt, S, gyre, camera, orbitT, warp, inp);
      if (S.mode !== 'gyre') fx.trailPush(tmpA.copy(S.planet.center).add(S.p).addScaledVector(riderUp, 0.1));
      fx.trailOpacity(Math.min(0.6, S.v.length() / 40));
      const open = windows.some(w => w.open);
      planetArt.forEach((a, i) => a.update(time, open && (PL[i] === S.planet || windows.some(w => w.open && w.B === PL[i]))));
      const tw = windows.find(w => w.open);
      fx.tether(riderWorld, tw ? tw.B.center : riderWorld, !!tw && S.mode !== 'gyre', time);
      fx.update(dt);
      SND.tick(S.v.length(), S.mode === 'ground', S.mode === 'grind');
      sky.update(time, camera.position, dt);
      hole.update(time, camera);
      updateHud(dt);
      updateMarker();
      if (Math.floor(time * 4) !== Math.floor((time - dt) * 4)) drawOrrery();
      renderer.render(scene, camera);
    } else {
      // title / room / portal
      SND.tick(0, false, false); // no wheels rolling in here
      const slot = room.slots[boardSel];
      let want, look;
      if (mode === 'portal') {
        portalT += dt;
        const pp = room.portal.getWorldPosition(new V3());
        want = pp.clone().add(new V3(-3.4 + Math.min(1, portalT / 1.6) * 3.6, 0, 0));
        look = pp;
        if (portalT > 1.2) fade(Math.min(1, (portalT - 1.2) / 0.4));
        if (portalT > 1.75) enterWorld(Math.max(0, PL.indexOf(S.planet))); // back to the planet you left
      } else {
        want = slot.base.clone().addScaledVector(slot.normal, 2.4).add(new V3(0, 0.15, 0));
        look = slot.base.clone();
        if (mode === 'title') { want = new V3(0.5, 1.9, 4.2); look = new V3(-1.5, 1.6, -3); }
      }
      roomCam.pos.lerp(want, 1 - Math.exp(-4 * dt));
      roomCam.look.lerp(look, 1 - Math.exp(-5 * dt));
      roomCam.yaw += inp.camYaw * 1.5 * dt; roomCam.pitch += inp.camPitch * 1.0 * dt;
      roomCam.yaw *= Math.exp(-1.5 * dt); roomCam.pitch *= Math.exp(-1.5 * dt);
      camera.position.copy(roomCam.pos);
      camera.up.set(0, 1, 0);
      const lookAt = roomCam.look.clone().sub(roomCam.pos).applyAxisAngle(new V3(0, 1, 0), -roomCam.yaw);
      lookAt.y += roomCam.pitch * 2;
      camera.lookAt(roomCam.pos.clone().add(lookAt));
      camera.fov = 62; camera.updateProjectionMatrix();
      room.update(time, mode === 'title' ? -1 : boardSel, mode === 'portal' ? Math.min(1, portalT) : 0);
      roomSky.update(time, camera.position, dt);
      renderer.render(roomScene, camera);
    }
  }
  const roomCam = { pos: new V3(0.5, 1.9, 4.2), look: new V3(-1.5, 1.6, -3), yaw: 0, pitch: 0 };

  // -------------------------------------------------------------- touch
  if (matchMedia('(pointer: coarse)').matches) {
    $('touch').style.display = 'block';
    const v = { state: {}, events: [] };
    window.SKATE_TOUCH = v;
    const stick = $('tStick');
    let sid = null, sx = 0, sy = 0;
    stick.addEventListener('pointerdown', e => { sid = e.pointerId; const r = stick.getBoundingClientRect(); sx = r.left + r.width / 2; sy = r.top + r.height / 2; stick.setPointerCapture(sid); });
    stick.addEventListener('pointermove', e => { if (e.pointerId !== sid) return; const x = Math.max(-1, Math.min(1, (e.clientX - sx) / 55)), y = Math.max(-1, Math.min(1, (e.clientY - sy) / 55)); v.state.steer = x; v.state.spinAxis = x; v.state.push = y < -0.5 ? 1 : 0; v.state.brake = y > 0.5 ? 1 : 0; });
    const endStick = () => { sid = null; v.state.steer = 0; v.state.spinAxis = 0; v.state.push = 0; v.state.brake = 0; };
    stick.addEventListener('pointerup', endStick); stick.addEventListener('pointercancel', endStick);
    document.querySelectorAll('#touch .btn').forEach(b => {
      const ev = b.dataset.ev;
      b.addEventListener('pointerdown', (e) => {
        e.preventDefault(); SND.start();
        if (mode !== 'world') { v.events.push({ type: 'confirm' }); return; }
        if (ev === 'pop') v.events.push({ type: 'pop', load: 'tail', strength: 0.95 });
        else if (ev === 'kickflip' || ev === 'heelflip') v.events.push({ type: 'trickKey', trick: ev, load: 'tail' });
        else if (ev === 'spinL') v.events.push({ type: 'spin', dir: 1 });
        else if (ev === 'spinR') v.events.push({ type: 'spin', dir: -1 });
        else if (ev === 'push') v.state.push = 1;
      });
      b.addEventListener('pointerup', () => { if (ev === 'push') v.state.push = 0; });
    });
    $('title').addEventListener('pointerdown', () => { if (titleReady) enterRoom(); });
  }

  // --------------------------------------------------------- test hooks
  window.SKATE = {
    S, W, PL, camera, renderer, scene, roomScene, get mode() { return mode; },
    virtual: window.SKATE_TOUCH || null,
    setVirtual(v) { this.virtual = v; },
    enterWorld, enterRoom, rideIntoPortal, setOrbitT(t) { orbitT = t; PL.forEach(P => W.orbitPos(P, orbitT, P.center)); computeWindows(); },
    get orbitT() { return orbitT; }, get windows() { return windows; }, gyre
  };

  addEventListener('wander:leaving', () => { try { SND.stop && SND.stop(); } catch (e) { /* ignore */ } });
  buildPlanets().then(() => { computeWindows(); });
  requestAnimationFrame(frame);
})();
