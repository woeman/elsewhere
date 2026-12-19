/* =====================================================================
   PLANET SKATE · SKATER (mechanics)
   Board physics on a round planet, stance, pops, flips, spins, grabs,
   grinds, bails, combos and the launch between planets.
   Pure logic: reads SkateWorld, never touches meshes or colours.
   ===================================================================== */
(function () {
  'use strict';
  const V3 = THREE.Vector3;
  const W = () => window.SkateWorld;

  const TUNE = {
    pushAccel: 9, pushMax: 13.5, maxSpeed: 44,
    steerSlow: 2.3, steerFast: 1.15, grip: 7,
    popSpeed: 7.6, nolliePop: 7.2,
    spinStep: Math.PI, spinRate: 10, freeSpin: 5.2,
    landAngle: 42 * Math.PI / 180,
    slamSpeed: 30,
    comboBank: 1.0,
    grindReach: 0.8, grindMinSpeed: 2.0,
    gyreMinRise: 4.0
  };

  // Flip tricks. roll/yaw/pitch in turns; kick side flips with roll -1 for
  // regular (mirrored for goofy). pts = base score.
  const TRICKS = {
    ollie: { name: 'Ollie', dur: 0.32, roll: 0, yaw: 0, pts: 60 },
    kickflip: { name: 'Kickflip', dur: 0.42, roll: -1, yaw: 0, pts: 120 },
    heelflip: { name: 'Heelflip', dur: 0.42, roll: 1, yaw: 0, pts: 120 },
    shoveBS: { name: 'BS Pop Shove-it', dur: 0.36, roll: 0, yaw: 0.5, pts: 90 },
    shoveFS: { name: 'FS Pop Shove-it', dur: 0.36, roll: 0, yaw: -0.5, pts: 90 },
    varialKick: { name: 'Varial Kickflip', dur: 0.5, roll: -1, yaw: 0.5, pts: 200 },
    varialHeel: { name: 'Varial Heelflip', dur: 0.5, roll: 1, yaw: -0.5, pts: 200 },
    treflip: { name: '360 Flip', dur: 0.56, roll: -1, yaw: 1, pts: 320 },
    hardflip: { name: 'Hardflip', dur: 0.5, roll: -1, yaw: -0.5, pitch: 0.5, pts: 280 }
  };

  // map a flick / key to a trick id, honouring stance (goofy mirrors L/R)
  function trickFromShape(shape, stance) {
    const g = stance < 0;
    const L = g ? 'R' : 'L';
    switch (shape) {
      case 'straight': return 'ollie';
      case 'flick' + L: return 'kickflip';
      case 'flickL': case 'flickR': return 'heelflip';
      case 'circle' + L: return 'treflip';
      case 'circleL': case 'circleR': return 'hardflip';
      case 'shove' + L: return 'shoveBS';
      case 'shoveL': case 'shoveR': return 'shoveFS';
    }
    return 'ollie';
  }
  function trickFromAirFlick(dir, stance) {
    const g = stance < 0;
    const m = (d) => g ? d.replace('L', 'x').replace('R', 'L').replace('x', 'R') : d;
    switch (m(dir)) {
      case 'UL': return 'kickflip';
      case 'UR': return 'heelflip';
      case 'L': return 'shoveBS';
      case 'R': return 'shoveFS';
      case 'DL': return 'varialKick';
      case 'DR': return 'varialHeel';
    }
    return null;
  }

  // ----------------------------------------------------------- the skater
  function create(planet) {
    const S = {
      planet, p: new V3(), v: new V3(), f: new V3(0, 0, 1), n: new V3(0, 1, 0),
      mode: 'ground', stance: 1, fakie: false,
      crouch: 0, lean: 0, airT: 0, groundT: 0, launch: null,
      spin: 0, spinTarget: 0, spinPending: 0, spinPendingT: 0, spinFree: 0,
      flip: null, flipQueue: null, flipCount: 0, lateFlip: false,
      grab: 0, grabT: 0, grabName: '',
      grind: null, grindCooldown: 0,
      bailT: 0, gyre: null,
      combo: [], comboPts: 0, comboMult: 0, comboFlash: '', score: 0, bestCombo: 0,
      events: [], // for audio / fx / HUD: {type, ...}
      info: {}
    };
    respawn(S);
    return S;
  }

  function respawn(S, planet) {
    if (planet) S.planet = planet;
    const P = S.planet;
    const d = P.spawnDir.clone();
    S.p.copy(d).multiplyScalar(W().heightAt(P, d) + 0.02);
    S.f.copy(P.spawnFwd);
    S.v.copy(S.f).multiplyScalar(5);
    W().normalAt(P, d, S.n);
    S.mode = 'ground'; S.airT = 0; S.flip = null; S.flipQueue = null; S.spin = 0; S.spinTarget = 0; S.spinFree = 0;
    S.grind = null; S.bailT = 0; S.gyre = null; S.fakie = false; S.grab = 0;
    S.combo = []; S.comboPts = 0; S.comboMult = 0;
    S.events.push({ type: 'respawn' });
  }

  const tmp = new V3(), tmp2 = new V3(), tmp3 = new V3(), up = new V3(), N = new V3(), cTmp = new V3();
  function rotAround(vec, axis, ang) { return vec.applyAxisAngle(axis, ang); }

  // ---------------------------------------------------------------- combos
  function addPiece(S, name, pts) {
    S.combo.push(name);
    S.comboPts += pts;
    S.comboMult = S.combo.length;
    S.groundT = 0;
    S.events.push({ type: 'piece', name, pts });
  }
  function bankCombo(S) {
    if (!S.combo.length) return;
    const total = Math.round(S.comboPts * S.comboMult);
    S.score += total;
    S.bestCombo = Math.max(S.bestCombo, total);
    S.events.push({ type: 'bank', total, list: S.combo.slice(), mult: S.comboMult });
    S.combo = []; S.comboPts = 0; S.comboMult = 0;
  }
  function bail(S, why) {
    S.mode = 'bail'; S.bailT = 1.25; S.flip = null; S.flipQueue = null; S.grab = 0; S.grind = null;
    S.v.multiplyScalar(0.35);
    if (S.combo.length) S.events.push({ type: 'lost', list: S.combo.slice() });
    S.combo = []; S.comboPts = 0; S.comboMult = 0;
    S.events.push({ type: 'bail', why });
  }

  function spinName(S, turns) {
    const deg = Math.round(Math.abs(turns) / Math.PI) * 180;
    if (!deg) return '';
    // frontside = chest turns to face forward first (CCW from above for regular)
    const fs = Math.sign(turns) === S.stance;
    return (fs ? 'FS ' : 'BS ') + deg;
  }

  // start a flip trick (from pop or late in the air)
  function startFlip(S, id, opts) {
    const def = TRICKS[id];
    if (!def) return;
    if (S.flip) {
      // same trick again early = double it
      if (S.flip.id === id && S.flip.t / S.flip.dur < 0.55 && !S.flip.double && id !== 'ollie') {
        S.flip.double = true; S.flip.dur *= 1.55; S.flip.mult = 2;
        return;
      }
      if (!S.flipQueue) S.flipQueue = { id, opts };
      return;
    }
    S.flip = { id, def, t: 0, dur: def.dur, mult: 1, double: false, late: !!(opts && opts.late), nollie: !!(opts && opts.nollie), fakie: S.fakie };
  }

  function finishFlip(S) {
    const F = S.flip;
    if (!F) return;
    if (F.id !== 'ollie') {
      let name = (F.double ? 'Double ' : '') + F.def.name;
      if (F.nollie) name = 'Nollie ' + name;
      else if (F.fakie) name = 'Fakie ' + name;
      const pts = F.def.pts * (F.double ? 2.3 : 1) * (F.nollie ? 1.25 : 1) * (F.fakie ? 1.1 : 1) + (F.late ? 60 : 0);
      S.airPieces.push({ name, pts, late: F.late });
    }
    S.flipCount++;
    S.flip = null;
    if (S.flipQueue) { const q = S.flipQueue; S.flipQueue = null; startFlip(S, q.id, Object.assign({}, q.opts, { late: true })); }
  }

  // board orientation offsets while a flip runs (radians)
  function flipPose(S) {
    const F = S.flip;
    if (!F) return { roll: 0, yaw: 0, pitch: 0, lift: 0 };
    const k = Math.min(1, F.t / F.dur);
    const e = k < 0.5 ? 2 * k * k : 1 - Math.pow(-2 * k + 2, 2) / 2;
    const m = F.double ? 2 : 1;
    const st = S.stance;
    if (F.id === 'ollie') return { roll: 0, yaw: 0, pitch: Math.sin(k * Math.PI) * 0.35 * (F.nollie ? -1 : 1), lift: Math.sin(k * Math.PI) * 0.12 };
    return {
      roll: (F.def.roll || 0) * Math.PI * 2 * e * m * st,
      yaw: (F.def.yaw || 0) * Math.PI * 2 * e * st,
      pitch: (F.def.pitch || 0) * Math.PI * 2 * e,
      lift: Math.sin(k * Math.PI) * 0.22
    };
  }

  // ----------------------------------------------------------- takeoff
  function takeoff(S, kind, input) {
    const P = S.planet;
    const d = tmp.copy(S.p).normalize();
    S.mode = 'air'; S.airT = 0; S.launch = { kind, rise: S.v.dot(d), speed: S.v.length(), gyre: !!S.info.gyre };
    S.airPieces = [];
    S.spin = 0; S.spinFree = 0;
    S.spinTarget = S.spinPending; S.spinPending = 0;
    S.f0 = S.f.clone();
    S.events.push({ type: 'takeoff', kind });
  }

  function pop(S, load, strength, trickId) {
    if (S.mode !== 'ground' && S.mode !== 'grind') return;
    const d = tmp3.copy(S.p).normalize();
    const n = S.mode === 'grind' ? d : S.n;
    const nollie = load === 'nose';
    S.v.addScaledVector(n, (nollie ? TUNE.nolliePop : TUNE.popSpeed) * strength);
    if (S.mode === 'grind') { endGrind(S, false); }
    takeoff(S, 'pop');
    S.launch.nollie = nollie;
    startFlip(S, trickId || 'ollie', { nollie });
    if (!trickId || trickId === 'ollie') S.airPieces.ollie = { nollie };
    S.events.push({ type: 'pop', strength, nollie });
  }

  // ------------------------------------------------------------- grinds
  function tryGrind(S, hold) {
    if (S.grindCooldown > 0) return false;
    const P = S.planet;
    const d = tmp.copy(S.p).normalize();
    if (S.v.dot(d) > 2.5) return false;
    let best = null;
    const R2 = (TUNE.grindReach + 1.6) * (TUNE.grindReach + 1.6);
    for (const rl of P.rails) {
      if (rl.center.distanceTo(S.p) > rl.rad + 2) continue;
      const n = rl.pts.length, segs = rl.closed ? n : n - 1;
      for (let i = 0; i < segs; i++) {
        const a = rl.pts[i];
        if (a.distanceToSquared(S.p) > R2) continue;
        const b = rl.pts[(i + 1) % n];
        tmp2.subVectors(b, a);
        const L2 = tmp2.lengthSq();
        const t = Math.max(0, Math.min(1, tmp3.subVectors(S.p, a).dot(tmp2) / L2));
        cTmp.copy(a).addScaledVector(tmp2, t);
        const dist = cTmp.distanceTo(S.p);
        if (dist < TUNE.grindReach && (!best || dist < best.dist)) {
          if (tmp3.subVectors(S.p, cTmp).dot(d) < -0.35) continue;
          best = { rl, i, t, dist, c: cTmp.clone(), dir: tmp2.clone().normalize(), len: Math.sqrt(L2) };
        }
      }
    }
    if (!best) return false;
    const s = S.v.dot(best.dir);
    if (Math.abs(s) < TUNE.grindMinSpeed) return false;
    // which grind: board along the rail or across it
    const fa = Math.abs(S.f.dot(best.dir));
    let name;
    if (hold === 'D') name = '5-0 Grind';
    else if (hold === 'U') name = 'Nosegrind';
    else if (fa > 0.8) name = '50-50 Grind';
    else if (fa < 0.45) name = (hold === 'R' || hold === 'L') ? 'Lipslide' : 'Boardslide';
    else name = 'Crooked Grind';
    if (best.rl.kind === 'coping') name = name.replace('Grind', 'on the coping').replace('Boardslide', 'Coping Slide');
    // a flip still spinning when you lock on = bail
    if (S.flip && S.flip.id !== 'ollie' && S.flip.t / S.flip.dur < 0.75) { bail(S, 'Flip not caught'); return true; }
    if (S.flip) finishFlip(S);
    // land the air pieces into the combo first
    commitAir(S);
    S.mode = 'grind';
    S.grind = { rl: best.rl, i: best.i, t: best.t, s, name, time: 0 };
    S.p.copy(best.c);
    S.airT = 0;
    S.events.push({ type: 'grindStart', name });
    return true;
  }

  function endGrind(S, offEnd) {
    const G = S.grind;
    if (!G) return;
    const pts = 60 + G.time * 140;
    if (G.time > 0.12) addPiece(S, G.name, pts);
    S.grind = null;
    S.grindCooldown = 0.3;
    S.events.push({ type: 'grindEnd' });
  }

  function stepGrind(S, dt, input) {
    const G = S.grind, rl = G.rl, n = rl.pts.length;
    const P = S.planet;
    const segs = rl.closed ? n : n - 1;
    const a = rl.pts[G.i], b = rl.pts[(G.i + 1) % n];
    const dir = tmp2.subVectors(b, a); const L = dir.length(); dir.divideScalar(L);
    const d = tmp.copy(S.p).normalize();
    G.s += -P.gravity * d.dot(dir) * dt;
    G.s *= Math.exp(-0.18 * dt);
    G.time += dt;
    G.t += G.s * dt / L;
    while (G.t > 1) {
      G.t -= 1; G.i++;
      if (G.i >= segs) { if (rl.closed) G.i = 0; else { G.i = segs - 1; G.t = 1; exitGrind(S, dir, d); return; } }
    }
    while (G.t < 0) {
      G.t += 1; G.i--;
      if (G.i < 0) { if (rl.closed) G.i = segs - 1; else { G.i = 0; G.t = 0; exitGrind(S, dir, d); return; } }
    }
    const a2 = rl.pts[G.i], b2 = rl.pts[(G.i + 1) % n];
    S.p.copy(a2).lerp(b2, G.t);
    const dir2 = tmp3.subVectors(b2, a2).normalize();
    S.v.copy(dir2).multiplyScalar(G.s);
    // keep the board facing as it was, tangent to up
    const d2 = tmp.copy(S.p).normalize();
    S.f.addScaledVector(d2, -S.f.dot(d2)).normalize();
    S.n.copy(d2);
    if (Math.abs(G.s) < 1.0) exitGrind(S, dir2, d2);
    if (Math.random() < 0.6) S.events.push({ type: 'spark', p: S.p.clone(), dir: dir2.clone().multiplyScalar(Math.sign(G.s)) });
  }
  function exitGrind(S, dir, d) {
    const s = S.grind ? S.grind.s : 0;
    endGrind(S, true);
    S.v.copy(dir).multiplyScalar(s).addScaledVector(d, 2.2);
    takeoff(S, 'rail');
  }

  // --------------------------------------------------- air → combo pieces
  function commitAir(S) {
    const pieces = S.airPieces || [];
    const spinTurns = S.spin;
    const sn = spinName(S, spinTurns);
    const flips = pieces.filter(p => p.name);
    if (flips.length) {
      flips.forEach((p, i) => {
        let name = p.name;
        let pts = p.pts;
        if (i === 0 && sn) { name = sn + ' ' + name; pts += Math.round(Math.abs(spinTurns) / Math.PI) * 130; }
        if (p.late) name += ' (late)';
        addPiece(S, name, pts);
      });
    } else if (sn) {
      const ol = pieces.ollie;
      addPiece(S, sn + (ol && ol.nollie ? ' Nollie' : ' Ollie'), Math.round(Math.abs(spinTurns) / Math.PI) * 130);
    } else if (pieces.ollie && S.airT > 0.5) {
      addPiece(S, pieces.ollie.nollie ? 'Nollie' : 'Ollie', 40);
    }
    if (S.grabT > 0.15) addPiece(S, S.grabName + ' Grab', 60 + S.grabT * 160);
    if (S.airT > 1.7) addPiece(S, 'Big Air ' + S.airT.toFixed(1) + 's', Math.round((S.airT - 1) * 120));
    if (S.gyreDone) { addPiece(S, 'Gyre Leap → ' + S.planet.name, 2000); S.gyreDone = false; }
    S.airPieces = [];
    S.grabT = 0;
  }

  // ---------------------------------------------------------------- land
  function land(S) {
    const P = S.planet;
    const d = tmp.copy(S.p).normalize();
    W().normalAt(P, d, N);
    const vn = S.v.dot(N);
    const vt = tmp2.copy(S.v).addScaledVector(N, -vn);
    const sp = vt.length();
    S.p.copy(d).multiplyScalar(W().heightAt(P, d));
    S.n.copy(N);
    const micro = S.airT < 0.2 && !S.flip && !(S.airPieces && S.airPieces.length) && Math.abs(S.spin) < 0.5 && !S.gyreDone;
    // board facing projected on the landing surface
    S.f.addScaledVector(N, -S.f.dot(N)).normalize();
    if (!micro) {
      if (S.flip && S.flip.id !== 'ollie' && S.flip.t / S.flip.dur < 0.78) { S.mode = 'ground'; bail(S, 'Board still flipping'); return; }
      if (S.flip) finishFlip(S);
      if (-vn > TUNE.slamSpeed) { S.mode = 'ground'; bail(S, 'Slammed'); return; }
      if (sp > 1.5) {
        const td = vt.clone().divideScalar(sp);
        const ang = S.f.angleTo(td);
        if (ang < TUNE.landAngle) { S.f.lerp(td, 0.85).normalize(); S.fakie = false; }
        else if (ang > Math.PI - TUNE.landAngle) { S.f.lerp(td.negate(), 0.85).normalize(); S.fakie = true; }
        else { S.mode = 'ground'; bail(S, 'Landed sideways'); return; }
      }
      commitAir(S);
      S.events.push({ type: 'land', impact: -vn, p: S.p.clone(), n: N.clone() });
    } else if (S.flip) {
      S.flip = null;
    }
    const keep = Math.max(0.72, 1 - Math.max(0, -vn - 4) * 0.012);
    S.v.copy(vt).multiplyScalar(keep);
    S.mode = 'ground';
    S.grab = 0;
    S.spin = 0; S.spinTarget = 0; S.spinFree = 0;
    S.groundT = 0;
  }

  // spins, flips and grabs while airborne (also used during a Gyre leap)
  function airExtras(S, dt, input, upDir) {
    const stepDelta = S.spinTarget - S.spin;
    const maxStep = TUNE.spinRate * dt;
    let dSpin = Math.max(-maxStep, Math.min(maxStep, stepDelta));
    const free = (input.spinAxis || 0) * TUNE.freeSpin * dt * -1;
    S.spinTarget += free;
    dSpin += free;
    S.spin += dSpin;
    if (dSpin) rotAround(S.f, upDir, dSpin);
    S.f.addScaledVector(upDir, -S.f.dot(upDir)).normalize();
    S.crouch += ((S.grab ? 0.85 : 0.35) - S.crouch) * Math.min(1, dt * 10);
    if (S.flip) { S.flip.t += dt; if (S.flip.t >= S.flip.dur) finishFlip(S); }
    const g = Math.max(input.grabL || 0, input.grabR || 0);
    if (g > 0.5 && !S.flip) {
      if (!S.grab) S.grabName = (input.grabL > 0.5 && input.grabR > 0.5) ? 'Mute' : (input.grabL > 0.5 ? 'Melon' : 'Indy');
      S.grab = 1; S.grabT += dt;
    } else S.grab = 0;
  }

  // ----------------------------------------------------------- per step
  function step(S, dt, input) {
    const P = S.planet;
    S.grindCooldown = Math.max(0, S.grindCooldown - dt);
    if (S.spinPendingT > 0) { S.spinPendingT -= dt; if (S.spinPendingT <= 0) S.spinPending = 0; }
    const d = up.copy(S.p).normalize();

    if (S.mode === 'gyre') return; // handled by main (needs orbit clock)

    if (S.mode === 'bail') {
      S.bailT -= dt;
      W().normalAt(P, d, S.n);
      S.v.addScaledVector(S.n, -S.v.dot(S.n));
      S.v.multiplyScalar(Math.exp(-2.2 * dt));
      S.p.addScaledVector(S.v, dt);
      const d2 = tmp.copy(S.p).normalize();
      S.p.copy(d2).multiplyScalar(W().heightAt(P, d2));
      if (S.bailT <= 0) {
        S.mode = 'ground';
        if (S.v.lengthSq() > 0.5) S.f.copy(S.v).normalize();
        S.f.addScaledVector(S.n, -S.f.dot(S.n)).normalize();
        S.fakie = false;
        S.events.push({ type: 'recover' });
      }
      return;
    }

    if (S.mode === 'grind') { stepGrind(S, dt, input); return; }

    if (S.mode === 'ground') {
      S.groundT += dt;
      if (S.groundT > TUNE.comboBank) bankCombo(S);
      const n = W().normalAt(P, d, S.n, S.v.lengthSq() > 0.25 ? S.v : S.f);
      // keep speed while the surface curves under us
      const sp0 = S.v.length();
      const vn = S.v.dot(n);
      S.v.addScaledVector(n, -vn);
      if (Math.abs(vn) < sp0 * 0.6 && S.v.lengthSq() > 1e-6) S.v.setLength(sp0);
      // gravity along the slope (Gyre ramps carry you up them: no slow-down)
      if (!S.info.gyre) {
        tmp.copy(d).multiplyScalar(-P.gravity);
        S.v.addScaledVector(tmp.addScaledVector(n, -tmp.dot(n)), dt);
      }
      // board facing
      S.f.addScaledVector(n, -S.f.dot(n)).normalize();
      const sp = S.v.length();
      const steerRate = TUNE.steerSlow + (TUNE.steerFast - TUNE.steerSlow) * Math.min(1, sp / 22);
      rotAround(S.f, n, -input.steer * steerRate * dt);
      // carve assist: on a side slope the trucks turn the board downhill a
      // little, so walls, bowls and the snake run guide you round
      if (sp > 1) {
        const gT = tmp3.copy(d).multiplyScalar(-P.gravity); gT.addScaledVector(n, -gT.dot(n));
        const side = tmp2.crossVectors(n, S.f);
        const lat = gT.dot(side);
        const dirSign = Math.sign(S.v.dot(S.f)) || 1;
        rotAround(S.f, n, Math.max(-1.2, Math.min(1.2, lat / Math.max(sp, 4) * 0.85)) * dt * dirSign);
      }
      S.lean += (input.steer - S.lean) * Math.min(1, dt * 8);
      // grip: velocity follows the board (either way round)
      if (sp > 0.3) {
        const dirSign = Math.sign(S.v.dot(S.f)) || 1;
        tmp2.copy(S.f).multiplyScalar(dirSign);
        const vh = tmp3.copy(S.v).divideScalar(sp);
        const k = 1 - Math.exp(-TUNE.grip * dt);
        const align = Math.abs(vh.dot(tmp2));
        vh.lerp(tmp2, k).normalize();
        S.v.copy(vh).multiplyScalar(sp * (1 - 0.1 * k * (1 - align)));
        S.fakie = dirSign < 0;
      }
      // push / brake / friction
      const tdir = tmp2.copy(S.f).multiplyScalar(S.fakie ? -1 : 1);
      const along = S.v.dot(tdir);
      if (input.push && along < TUNE.pushMax && S.crouch < 0.3) S.v.addScaledVector(tdir, TUNE.pushAccel * dt);
      if (input.brake) S.v.multiplyScalar(Math.exp(-2.6 * dt * input.brake));
      S.v.multiplyScalar(Math.exp(-(0.025 + 0.0008 * sp) * dt));
      if (S.v.length() > TUNE.maxSpeed) S.v.setLength(TUNE.maxSpeed);
      S.crouch += (input.crouch - S.crouch) * Math.min(1, dt * 14);
      // move and stick to the surface (or leave it)
      S.p.addScaledVector(S.v, dt);
      const r = S.p.length();
      const d2 = tmp.copy(S.p).divideScalar(r);
      const H = W().heightAt(P, d2, S.info);
      const gap = r - H;
      if (gap > 0.004 + P.gravity * dt * dt * 1.2 && S.v.dot(d2) > 0.4) {
        // the ground fell away: launch
        if (n.dot(d2) < 0.55) {
          // vert: keep a little drift back into the transition
          const nh = tmp3.copy(n).addScaledVector(d2, -n.dot(d2)).normalize();
          const vh = S.v.clone().addScaledVector(d2, -S.v.dot(d2));
          const c = vh.dot(nh);
          if (c < 0.7) S.v.addScaledVector(nh, 0.7 - c);
        }
        takeoff(S, 'ramp');
      } else {
        S.p.copy(d2).multiplyScalar(H);
      }
      return;
    }

    if (S.mode === 'air') {
      S.airT += dt;
      S.v.addScaledVector(d, -P.gravity * dt);
      S.p.addScaledVector(S.v, dt);
      airExtras(S, dt, input, tmp.copy(S.p).normalize());
      const d2 = tmp.copy(S.p).normalize();
      // rails
      if (tryGrind(S, input.grindHold)) return;
      // ground
      const H = W().heightAt(P, d2);
      if (S.p.length() <= H) land(S);
      else if (S.p.length() > P.radius + 450 || S.airT > 14) respawn(S);
    }
  }

  // ------------------------------------------------------- input events
  function handle(S, ev) {
    if (S.mode === 'bail') return;
    const grounded = S.mode === 'ground' || S.mode === 'grind';
    switch (ev.type) {
      case 'pop':
        if (grounded) pop(S, ev.load, ev.strength, null);
        break;
      case 'flickPop': {
        const id = trickFromShape(ev.shape, S.stance);
        if (grounded) pop(S, ev.load, ev.strength, id === 'ollie' ? null : id);
        else if (id !== 'ollie') startFlip(S, id, { late: true });
        break;
      }
      case 'flickAir': {
        const id = trickFromAirFlick(ev.dir, S.stance);
        if (id && !grounded) startFlip(S, id, { late: true });
        break;
      }
      case 'trickKey': {
        const id = ev.trick === 'shove' ? 'shoveBS' : ev.trick;
        if (grounded) pop(S, ev.load, 0.95, id);
        else startFlip(S, id, { late: S.airT > 0.25 });
        break;
      }
      case 'spin':
        if (S.mode === 'air' || S.mode === 'gyre') S.spinTarget += ev.dir * TUNE.spinStep;
        else { S.spinPending += ev.dir * TUNE.spinStep; S.spinPendingT = 0.7; }
        break;
      case 'respawn': respawn(S); break;
      case 'stance': S.stance *= -1; break;
    }
  }

  window.SkateSkater = { create, step, handle, respawn, flipPose, takeoff, commitAir, bankCombo, airExtras, land, TUNE, TRICKS };
})();
