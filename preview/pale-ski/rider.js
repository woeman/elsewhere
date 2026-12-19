// The rider: skis or a snowboard, on snow, inside ice tunnels, on frozen lips, and in the air.
// Pure mechanics. The look of the rider comes from art/*.js through game.js.

import * as THREE from './vendor/three.module.min.js';
import {
  valleyX,
  height, normalAt, tunnelsNear, tunnelLocal, pillarsNear, railsNear, crevasseUnder,
  baseHeight, valleyFrame,
} from './world.js';

export const GEAR = {
  ski: { name: 'skis', turn: 2.05, grip: 6.0, drag: 0.0019, ollie: 6.6, spin: 8.6, flip: 7.0, stance: 0 },
  board: { name: 'snowboard', turn: 1.8, grip: 4.6, drag: 0.0021, ollie: 7.0, spin: 9.6, flip: 6.4, stance: 1.3 },
};

const G = 12.0;           // a little more than Earth, for snappier air
const MAX_SPEED = 46;     // m/s, soft cap (about 165 km/h)
const _v = new THREE.Vector3(), _w = new THREE.Vector3(), _n = new THREE.Vector3(), _q = new THREE.Quaternion();
const arr = [0, 0, 0];

function wrapTo(a, period) {
  a = ((a % period) + period) % period;
  return a > period / 2 ? a - period : a;
}

// Contact with the closest solid surface below/around a point.
// Returns sdf (positive = clear of the surface), the surface normal, and what it is.
export function contact(p, out) {
  out.tunnel = null;
  out.kind = 'snow';
  let best = Infinity;
  const pa = [p.x, p.y, p.z];
  for (const f of tunnelsNear(p.x, p.z)) {
    const L = tunnelLocal(f, pa);
    if (L.s < -0.4 || L.s > f.len + 0.4 || L.d < 1e-4) continue;
    if (L.d < f.R + f.shell * 0.5) {
      // Inside the tube: only the inner wall counts (the snow under it is carved away).
      out.sdf = f.R - L.d;
      out.n.set(-L.rx / L.d, -L.ry / L.d, -L.rz / L.d);
      out.kind = 'tunnel';
      out.tunnel = f;
      out.local = L;
      return out;
    }
    const s = L.d - (f.R + f.shell);
    if (s < best) {
      best = s;
      out.n.set(L.rx / L.d, L.ry / L.d, L.rz / L.d);
      out.kind = 'ice';
    }
  }
  const h = height(p.x, p.z);
  normalAt(p.x, p.z, arr);
  const s = (p.y - h) * arr[1];
  if (s < best) {
    best = s;
    out.n.set(arr[0], arr[1], arr[2]);
    out.kind = 'snow';
  }
  out.sdf = best;
  return out;
}

export class Rider {
  constructor() {
    this.pos = new THREE.Vector3();
    this.vel = new THREE.Vector3();
    this.fwd = new THREE.Vector3(0, 0, 1);
    this.up = new THREE.Vector3(0, 1, 0);
    this.n = new THREE.Vector3(0, 1, 0);
    this.gearKey = 'ski';
    this.mode = 'air';
    this.airYaw = 0; this.airPitch = 0; this.airTime = 0; this.grabTime = 0;
    this.grace = 0;
    this.switchStance = false;
    this.lean = 0;
    this.crashT = 0; this.crashWhy = '';
    this.rail = null; this.railT = 0; this.railSign = 1; this.railSpeed = 0; this.railTime = 0;
    this.tubeAngle = 0; this.tubePrev = null; this.inTube = false;
    this.safe = { pos: new THREE.Vector3(), fwd: new THREE.Vector3(0, 0, 1), t: 0 };
    this.events = [];      // things that happened this frame, for score, sound and HUD
    this.c = { sdf: 0, n: new THREE.Vector3(), kind: 'snow', tunnel: null, local: null };
    this.carve = 0;        // 0..1, how hard the edges are biting (for spray and sound)
    this.surfaceKind = 'snow';
  }

  get gear() { return GEAR[this.gearKey]; }
  get speed() { return this.vel.length(); }

  setGear(key) { this.gearKey = key; this.events.push({ type: 'gear', gear: key }); }

  dropFrom(pos, vel, fwd) {
    this.pos.copy(pos);
    this.vel.copy(vel);
    this.fwd.copy(fwd).setY(0).normalize();
    this.mode = 'air';
    this.airYaw = 0; this.airPitch = 0; this.airTime = 0; this.grabTime = 0;
    this.grace = 0.2;
    this.dropping = true;
    // Until we find somewhere better, the drop point is the safe point.
    const vf = valleyFrame(pos.x, pos.z);
    const sx = valleyX(vf.k, 0, pos.z);
    this.safe.pos.set(sx, height(sx, pos.z), pos.z);
    this.safe.fwd.set(0, 0, 1);
    this.events.push({ type: 'drop' });
  }

  respawn() {
    this.pos.copy(this.safe.pos);
    this.pos.y = height(this.pos.x, this.pos.z) + 0.05;
    this.fwd.copy(this.safe.fwd);
    const n = normalAt(this.pos.x, this.pos.z);
    this.n.set(n[0], n[1], n[2]);
    this.fwd.addScaledVector(this.n, -this.fwd.dot(this.n)).normalize();
    this.vel.copy(this.fwd).multiplyScalar(7);
    this.mode = 'ground';
    this.airYaw = this.airPitch = 0;
    this.up.set(0, 1, 0);
    this.events.push({ type: 'respawn' });
  }

  crash(why) {
    if (this.mode === 'crash') return;
    this.mode = 'crash';
    this.crashT = 0;
    this.crashWhy = why;
    this.rail = null;
    this.events.push({ type: 'crash', why });
  }

  // input: { steer, tuck, brake, jump (pressed this frame), spin, flip, grab }
  step(dt, input) {
    const sub = Math.min(6, Math.max(1, Math.ceil(dt / (1 / 240))));
    const h = dt / sub;
    for (let i = 0; i < sub; i++) {
      this._step(h, input);
      input = { ...input, jump: false };
    }
    this._safePoint(dt);
  }

  _step(dt, inp) {
    const gear = this.gear;
    if (this.mode === 'crash') {
      this.crashT += dt;
      this.vel.multiplyScalar(Math.exp(-2.5 * dt));
      this.vel.y -= G * dt;
      this.pos.addScaledVector(this.vel, dt);
      const c = contact(this.pos, this.c);
      if (c.sdf < 0) { this.pos.addScaledVector(c.n, -c.sdf); const vn = this.vel.dot(c.n); if (vn < 0) this.vel.addScaledVector(c.n, -vn * 1.3); }
      if (this.crashT > 1.7) this.respawn();
      return;
    }
    if (this.mode === 'rail') return this._rail(dt, inp);

    this.grace = Math.max(0, this.grace - dt);
    if (this.mode === 'ground') this._ground(dt, inp, gear);
    else this._air(dt, inp, gear);

    this._pillars();
    this._tryRail(inp);
    this._tube();

    // Swallowed by a crevasse.
    if (this.pos.y < baseHeight(this.pos.x, this.pos.z) - 3 && crevasseUnder(this.pos.x, this.pos.z, 1.5)) {
      this.crash('crevasse');
    }
  }

  _ground(dt, inp, gear) {
    let c = contact(this.pos, this.c);
    const n = _n.copy(c.n);
    this.n.copy(n);
    const inTube = c.kind === 'tunnel';
    this.surfaceKind = c.kind;

    // Glacial magic: inside an ice tunnel gravity is gentler and steering pushes you round the
    // wall, so you can carve up the side, over the roof and down again (Will: "do 360s, going up
    // the tunnel and through and down").
    this.vel.y -= G * (inTube ? 0.45 : 1) * dt;
    this.fwd.addScaledVector(n, -this.fwd.dot(n));
    if (this.fwd.lengthSq() < 1e-6) this.fwd.copy(this.vel).addScaledVector(n, -this.vel.dot(n));
    this.fwd.normalize();
    const spd = this.speed;
    if (inTube) {
      // Face along the tunnel; steering pushes you round the wall instead of turning you.
      const f = c.tunnel;
      _w.set(f.dir[0], f.dir[1], f.dir[2]);
      if (this.vel.dot(_w) < 0) _w.negate();
      _w.addScaledVector(n, -_w.dot(n)).normalize();
      this.fwd.lerp(_w, Math.min(1, dt * 6)).normalize();
      if (Math.abs(inp.steer) > 0.05 && spd < 38) {
        _w.crossVectors(this.fwd, n).normalize();
        this.vel.addScaledVector(_w, inp.steer * 30 * dt);
      }
    } else {
      const turnRate = gear.turn * (0.55 + 0.45 * Math.min(1, spd / 14)) * (1 + 0.6 * inp.brake);
      _q.setFromAxisAngle(n, -inp.steer * turnRate * dt);
      this.fwd.applyQuaternion(_q);
    }

    // Split velocity into normal and tangential parts.
    const vn = this.vel.dot(n);
    const vt = _v.copy(this.vel).addScaledVector(n, -vn);
    let st = vt.length();
    let a = st > 1e-4 ? vt.dot(this.fwd) / st : 1;
    if (a < -0.35 && st > 2.5 && !inTube) {
      // Moving backwards: ride switch rather than snapping round.
      this.fwd.negate();
      this.switchStance = !this.switchStance;
      a = -a;
    }
    // Carve: the edges turn the velocity toward the heading, keeping most of the speed.
    const grip = inTube ? 0.15 : gear.grip * (1 - 0.55 * inp.brake) * (c.kind === 'snow' ? 1 : 0.8);
    const k = 1 - Math.exp(-grip * dt);
    if (st > 0.05) {
      const target = _w.copy(this.fwd).multiplyScalar(st);
      const lateral = Math.sqrt(Math.max(0, 1 - a * a));
      this.carve += ((lateral * Math.min(1, st / 10) + inp.brake * 0.8) - this.carve) * Math.min(1, dt * 8);
      vt.lerp(target, k);
      // A little speed is lost to skidding.
      vt.multiplyScalar(1 - lateral * 0.25 * k);
    }
    st = vt.length();
    // Brake, drag and snow friction.
    if (st > 0.01) {
      const drag = gear.drag * (1 - 0.55 * inp.tuck) * st * st;
      const fric = (c.kind === 'snow' ? 0.04 : 0.015) * G * Math.abs(n.y) + inp.brake * 9;
      const dec = Math.min(st, (drag + fric) * dt);
      vt.multiplyScalar((st - dec) / st);
    }
    // Skate push when slow.
    if (inp.tuck > 0 && st < 9) vt.addScaledVector(this.fwd, 3.2 * inp.tuck * dt);
    // Soft speed cap.
    st = vt.length();
    if (st > MAX_SPEED) vt.multiplyScalar(1 - (st - MAX_SPEED) * 0.02 * dt * 10);

    this.vel.copy(vt).addScaledVector(n, vn);

    // Lean into turns (for the pose and camera).
    this.lean += ((-inp.steer * Math.min(1, st / 12)) - this.lean) * Math.min(1, dt * 6);

    if (inp.jump) {
      this.vel.addScaledVector(n, gear.ollie).addScaledVector(this.fwd, 0.6);
      this._takeOff('ollie');
      this.pos.addScaledVector(this.vel, dt);
      return;
    }

    this.pos.addScaledVector(this.vel, dt);

    c = contact(this.pos, this.c);
    const vn2 = this.vel.dot(c.n);
    if (c.sdf < 0) {
      this.pos.addScaledVector(c.n, -c.sdf);
      if (vn2 < 0) this.vel.addScaledVector(c.n, -vn2);
    } else if ((c.sdf < 0.6 && vn2 < 0.9) || (c.kind !== this.surfaceKind && c.sdf < 1.6 && vn2 < 4)
      || (c.kind === 'tunnel' && c.sdf < 1.2 && vn2 < 3.5 && this.speed > 7)) {
      // Hug small bumps, and stay down when passing from snow into an ice tunnel (or out).
      // Hug small bumps.
      this.pos.addScaledVector(c.n, -c.sdf);
      if (vn2 > 0) this.vel.addScaledVector(c.n, -vn2);
    } else {
      // The surface fell away faster than we could follow: airborne (lips, crests, tunnel roofs).
      this._takeOff(c.sdf >= 0.6 ? 'lip' : 'crest');
    }
    this.up.lerp(c.n, Math.min(1, dt * 12)).normalize();
  }

  _takeOff(why) {
    this.mode = 'air';
    this.airYaw = 0; this.airPitch = 0; this.airTime = 0; this.grabTime = 0;
    this.grace = 0.12;
    this.takeoffUp = this.up.clone();
    this.spinArmed = false; this.flipArmed = false;
    this.events.push({ type: 'air', why });
  }

  _air(dt, inp, gear) {
    this.vel.y -= G * dt;
    const s = this.speed;
    if (s > 0.1) this.vel.multiplyScalar(1 - Math.min(0.02, 0.0009 * s * dt));
    // Dropping from the saucer: the robe billows and caps the fall at about 24 m/s.
    if (this.dropping && this.vel.y < -24) this.vel.y += (-24 - this.vel.y) * Math.min(1, dt * 3);
    this.airTime += dt;
    // Spins and flips need a fresh press in the air, so a held carve or tuck doesn't flip you by accident.
    if (!inp.spin) this.spinArmed = true;
    if (!inp.flip) this.flipArmed = true;
    const spin = this.spinArmed ? inp.spin : 0, flip = this.flipArmed ? inp.flip : 0;
    this.airYaw += spin * gear.spin * dt;
    this.airPitch += flip * gear.flip * dt;
    // Landing assist: with nothing held, ease toward the nearest clean landing (straight or switch).
    if (!spin && this.airTime > 0.15) {
      const t = Math.round(this.airYaw / Math.PI) * Math.PI;
      this.airYaw += (t - this.airYaw) * Math.min(1, dt * 3.5);
    }
    if (!flip && this.airTime > 0.15) {
      const t = Math.round(this.airPitch / (Math.PI * 2)) * Math.PI * 2;
      this.airPitch += (t - this.airPitch) * Math.min(1, dt * 3);
    }
    if (inp.grab) this.grabTime += dt;
    // Air drift: a touch of steering.
    _w.set(this.vel.z, 0, -this.vel.x).normalize();
    this.vel.addScaledVector(_w, -inp.steer * 1.2 * dt * (inp.spin ? 0 : 1));
    this.up.lerp(_w.set(0, 1, 0), Math.min(1, dt * 1.5)).normalize();
    this.lean *= Math.exp(-3 * dt);
    this.pos.addScaledVector(this.vel, dt);

    if (this.grace > 0) return;
    const c = contact(this.pos, this.c);
    if (c.sdf < 0) {
      this.pos.addScaledVector(c.n, -c.sdf);
      this._land(c);
    }
  }

  _land(c) {
    const impact = -this.vel.dot(c.n);
    const yawErr = Math.abs(wrapTo(this.airYaw, Math.PI));
    const pitchErr = Math.abs(wrapTo(this.airPitch, Math.PI * 2));
    const dropping = this.dropping;
    this.dropping = false;
    // Turn the heading by however far we spun.
    _q.setFromAxisAngle(c.n, this.airYaw);
    this.fwd.addScaledVector(c.n, -this.fwd.dot(c.n)).normalize().applyQuaternion(_q);
    const halfTurns = Math.round(Math.abs(this.airYaw) / Math.PI);
    if (halfTurns % 2 === 1) { this.switchStance = !this.switchStance; this.fwd.negate(); }

    const vn = this.vel.dot(c.n);
    if (vn < 0) this.vel.addScaledVector(c.n, -vn);

    // A saucer drop lands in deep powder: always survivable, but it scrubs speed.
    const tooHard = !dropping && impact > 30;
    if (dropping) this.vel.multiplyScalar(0.55);
    if (!dropping && (pitchErr > 0.95 || yawErr > 1.0) || tooHard) {
      this.crash(tooHard ? 'impact' : 'landing');
      this.lastBad = { yawErr, pitchErr, impact };
      return;
    }
    const clean = yawErr < 0.4 && pitchErr < 0.45;
    if (!clean) this.vel.multiplyScalar(0.8);
    this.mode = 'ground';
    this.up.copy(c.n);
    this.events.push({
      type: 'land', clean, airTime: this.airTime, spin: Math.abs(this.airYaw), flip: this.airPitch,
      grab: this.grabTime, impact, dropping,
    });
  }

  _pillars() {
    for (const s of pillarsNear(this.pos.x, this.pos.z)) {
      if (this.pos.y > s.y + s.h || this.pos.y < s.y - 2) continue;
      const dx = this.pos.x - s.x, dz = this.pos.z - s.z;
      const d = Math.hypot(dx, dz);
      const r = s.r + 0.35;
      if (d >= r || d < 1e-4) continue;
      const nx = dx / d, nz = dz / d;
      const vn = this.vel.x * nx + this.vel.z * nz;
      // On top of a block: stand on it.
      if (this.pos.y > s.y + s.h - 0.8 && this.vel.y <= 0) {
        this.pos.y = s.y + s.h;
        if (this.mode === 'air') { this.vel.y = 0; this.mode = 'ground'; this.events.push({ type: 'land', clean: true, airTime: this.airTime, spin: 0, flip: 0, grab: 0, impact: 0 }); }
        continue;
      }
      this.pos.x = s.x + nx * r; this.pos.z = s.z + nz * r;
      if (vn < -11) { this.crash('ice'); return; }
      if (vn < 0) { this.vel.x -= nx * vn * 1.4; this.vel.z -= nz * vn * 1.4; this.events.push({ type: 'bump' }); }
    }
  }

  _tryRail(inp) {
    if (this.mode === 'rail' || this.mode === 'crash') return;
    for (const r of railsNear(this.pos.x, this.pos.z)) {
      const ax = r.a[0], ay = r.a[1], az = r.a[2];
      const dx = r.b[0] - ax, dy = r.b[1] - ay, dz = r.b[2] - az;
      const L2 = dx * dx + dy * dy + dz * dz, L = Math.sqrt(L2);
      const t = ((this.pos.x - ax) * dx + (this.pos.y - ay) * dy + (this.pos.z - az) * dz) / L2;
      if (t < 0 || t > 1) continue;
      const px = ax + dx * t, py = ay + dy * t, pz = az + dz * t;
      const hd = Math.hypot(this.pos.x - px, this.pos.z - pz);
      const above = this.pos.y - py;
      if (hd > 1.0 || above < -0.35 || above > 1.3) continue;
      const along = (this.vel.x * dx + this.vel.y * dy + this.vel.z * dz) / L;
      if (Math.abs(along) < 3) continue;
      if (this.mode === 'ground' && above < 0.1) continue; // must ollie onto it
      this.mode = 'rail';
      this.rail = r; this.railT = t; this.railLen = L;
      this.railSign = Math.sign(along);
      this.railSpeed = Math.abs(along);
      this.railTime = 0;
      this.railDir = new THREE.Vector3(dx / L, dy / L, dz / L).multiplyScalar(this.railSign);
      this.events.push({ type: 'rail-on' });
      return;
    }
  }

  _rail(dt, inp) {
    const d = this.railDir;
    this.railSpeed += -G * d.y * dt - 0.6 * dt;
    this.railTime += dt;
    this.railT += (this.railSign * this.railSpeed * dt) / this.railLen;
    const r = this.rail;
    const t = this.railT;
    this.pos.set(r.a[0] + (r.b[0] - r.a[0]) * t, r.a[1] + (r.b[1] - r.a[1]) * t + 0.06, r.a[2] + (r.b[2] - r.a[2]) * t);
    this.vel.copy(d).multiplyScalar(this.railSpeed);
    this.fwd.copy(d).setY(0).normalize();
    this.up.lerp(_w.set(0, 1, 0), Math.min(1, dt * 8));
    this.lean = Math.sin(this.railTime * 7) * 0.25;
    const off = t < 0 || t > 1 || this.railSpeed < 0.5;
    if (inp.jump || off) {
      if (inp.jump) this.vel.y += this.gear.ollie * 0.9;
      this.events.push({ type: 'rail-off', time: this.railTime });
      this.rail = null;
      this._takeOff('rail');
    }
  }

  // Count full loops around the inside of an ice tunnel.
  _tube() {
    const c = this.c;
    if (c.kind === 'tunnel' && this.mode === 'ground' && c.local) {
      const f = c.tunnel;
      // Angle of the radial vector around the tunnel axis, measured from straight down.
      const ax = new THREE.Vector3(f.dir[0], f.dir[1], f.dir[2]);
      const right = new THREE.Vector3().crossVectors(ax, new THREE.Vector3(0, 1, 0)).normalize();
      const upT = new THREE.Vector3().crossVectors(right, ax).normalize();
      const r = new THREE.Vector3(c.local.rx, c.local.ry, c.local.rz);
      const ang = Math.atan2(r.dot(right), -r.dot(upT));
      if (this.tubePrev !== null) {
        let da = ang - this.tubePrev;
        if (da > Math.PI) da -= Math.PI * 2;
        if (da < -Math.PI) da += Math.PI * 2;
        this.tubeAngle += da;
        this.tubeMax = Math.max(this.tubeMax || 0, Math.abs(this.tubeAngle));
        if (Math.abs(this.tubeAngle) >= Math.PI * 2) {
          this.events.push({ type: 'tube-360' });
          this.tubeAngle = 0;
        }
      }
      this.tubePrev = ang;
      if (!this.inTube) { this.inTube = true; this.events.push({ type: 'tube-in' }); }
    } else if (this.inTube && (c.kind !== 'tunnel')) {
      // Left the tunnel (or flew across it).
      const inside = this._insideAnyTube();
      if (!inside) {
        this.inTube = false;
        this.events.push({ type: 'tube-out', max: this.tubeMax || 0 });
        this.tubeAngle = 0; this.tubePrev = null; this.tubeMax = 0;
      }
    }
  }

  _insideAnyTube() {
    const pa = [this.pos.x, this.pos.y, this.pos.z];
    for (const f of tunnelsNear(this.pos.x, this.pos.z)) {
      const L = tunnelLocal(f, pa);
      if (L.s > -0.4 && L.s < f.len + 0.4 && L.d < f.R) return true;
    }
    return false;
  }

  _safePoint(dt) {
    this.safe.t += dt;
    if (this.mode !== 'ground' || this.c.kind !== 'snow' || this.safe.t < 0.6) return;
    const { l, floor } = valleyFrame(this.pos.x, this.pos.z);
    if (Math.abs(l) > floor + 30) return;
    if (crevasseUnder(this.pos.x, this.pos.z)) return;
    this.safe.t = 0;
    this.safe.pos.copy(this.pos);
    this.safe.fwd.copy(this.vel).setY(0);
    if (this.safe.fwd.lengthSq() < 0.01) this.safe.fwd.copy(this.fwd).setY(0);
    this.safe.fwd.normalize();
  }

  // Orientation of the rider for drawing: a quaternion and the stance yaw (board riders stand sideways).
  pose(out) {
    const up = this.mode === 'ground' ? this.n : this.up;
    const f = _v.copy(this.fwd).addScaledVector(up, -this.fwd.dot(up));
    if (f.lengthSq() < 1e-6) f.set(0, 0, 1);
    f.normalize();
    const right = _w.crossVectors(f, up).normalize();
    const m = new THREE.Matrix4().makeBasis(right, up, f.clone().negate());
    out.setFromRotationMatrix(m);
    // Board/ski frame faces -z in local space by default; rotate 180 so it faces f.
    out.multiply(_q.setFromAxisAngle(new THREE.Vector3(0, 1, 0), Math.PI));
    if (this.mode === 'air') {
      out.multiply(_q.setFromAxisAngle(new THREE.Vector3(0, 1, 0), -this.airYaw));
      out.multiply(_q.setFromAxisAngle(new THREE.Vector3(1, 0, 0), -this.airPitch));   // W tips you forward (frontflip)
    }
    out.multiply(_q.setFromAxisAngle(new THREE.Vector3(0, 0, 1), this.lean * 0.45));
    if (this.mode === 'crash') {
      out.multiply(_q.setFromAxisAngle(new THREE.Vector3(1, 0.3, 0.2).normalize(), this.crashT * 9));
    }
    return out;
  }
}
