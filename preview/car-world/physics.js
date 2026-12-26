// MECHANICS: arcade-loose car handling. A rigid body on four raycast spring wheels with a tyre model
// that lets the rear step out and comes back easily, plus Forza-style assists (yaw stability,
// drift help, air levelling). Tunables per car come from catalog.js.
import * as THREE from 'three';
import { ground, normalAt, collidersNear } from './world.js';

const G = 11.0;           // a touch heavier than real gravity: snappier, less floaty jumps
const SUB = 4;            // physics substeps per frame
const v3 = () => new THREE.Vector3();
const SURF = { tarmac: 1.0, verge: 0.82, grass: 0.66, gravel: 0.8, ice: 0.3 };

export class Car {
  constructor(model, spec) {
    this.model = model; this.spec = spec;
    this.m = spec.mass;
    const L = model.spec.length, W = model.spec.width, Hh = 1.0;
    this.half = new THREE.Vector3(W / 2, 0.45, L / 2);
    this.Iinv = new THREE.Vector3(12 / (this.m * (Hh * Hh + L * L)) * 0.9, 12 / (this.m * (W * W + L * L)) * 1.15, 12 / (this.m * (W * W + Hh * Hh)) * 0.6);
    this.com = new THREE.Vector3(0, 0.5, 0.05);
    this.travel = 0.18 + 0.14 * spec.susp;
    const k = this.m * G / 4 / (0.42 * this.travel);
    this.k = k; this.c = 2 * Math.sqrt(k * this.m / 4) * (0.55 + 0.2 * (1 - spec.susp));
    this.wheels = model.wheels.map(w => ({ ...w, comp: 0, prevComp: 0, contact: false, spinAng: 0, spinVel: 0, slip: 0, load: 0, surface: 'grass' }));
    this.pos = v3(); this.vel = v3(); this.q = new THREE.Quaternion(); this.w = v3();
    this.vmax = spec.top / 3.6;
    this.Fmax = spec.power * 1000;
    this.cd = this.Fmax * 0.36 / (this.vmax * this.vmax);
    this.steer = 0; this.gear = 1; this.shiftT = 0; this.rpm = 900; this.reverse = false;
    this.air = 0; this.inWater = 0; this.drift = 0; this.speed = 0; this.slip = 0; this.grounded = 0;
    this.upsideT = 0; this.hits = 0; this.lastHit = 0;
    this._t = { a: v3(), b: v3(), c: v3(), d: v3(), e: v3(), f: v3(), n: v3(), up: v3(), fw: v3(), rt: v3(), r: v3(), F: v3(), T: v3(), P: v3() };
    this._cols = [];
  }

  place(x, y, z, heading) {
    this.pos.set(x, y + 0.9, z);
    this.vel.set(0, 0, 0); this.w.set(0, 0, 0);
    this.q.setFromAxisAngle(new THREE.Vector3(0, 1, 0), heading);
    this.inWater = 0; this.upsideT = 0;
    for (const w of this.wheels) { w.comp = w.prevComp = 0; w.spinVel = 0; }
  }

  heading() { const f = this._t.fw.set(0, 0, 1).applyQuaternion(this.q); return Math.atan2(f.x, f.z); }
  forward(out) { return out.set(0, 0, 1).applyQuaternion(this.q); }

  applyImpulse(point, J) {
    this.vel.addScaledVector(J, 1 / this.m);
    const r = this._t.r.subVectors(point, this.pos);
    const T = this._t.T.crossVectors(r, J);
    this.addAngular(T, 1);
  }
  addAngular(T, dt) { // world torque (or angular impulse when dt=1)
    const qi = this._qi || (this._qi = new THREE.Quaternion());
    qi.copy(this.q).invert();
    const l = this._t.P.copy(T).applyQuaternion(qi);
    l.x *= this.Iinv.x * dt; l.y *= this.Iinv.y * dt; l.z *= this.Iinv.z * dt;
    l.applyQuaternion(this.q);
    this.w.add(l);
  }

  step(dtFrame, input, env) {
    const dt = dtFrame / SUB;
    for (let s = 0; s < SUB; s++) this.substep(dt, input, env);
    // visual update
    const m = this.model;
    const p = this._t.a.copy(this.com).applyQuaternion(this.q);
    m.group.position.copy(this.pos).sub(p);
    m.group.quaternion.copy(this.q);
    for (let i = 0; i < 4; i++) {
      const w = this.wheels[i], mw = m.wheels[i];
      mw.pivot.position.y = w.rest + (this.travel * 0.42 - w.comp) * -1 + 0.0;
      mw.pivot.position.y = Math.min(w.rest + 0.12, Math.max(w.rest - this.travel * 0.6, w.rest + (0.42 * this.travel - w.comp)));
      mw.pivot.rotation.y = w.front ? -this.steer : 0;
      w.spinAng += w.spinVel * dtFrame;
      mw.spin.rotation.x = w.spinAng;
    }
    m.setBrake(Math.max(input.brake, input.handbrake ? 0.4 : 0));
  }

  substep(dt, inp, env) {
    const t = this._t, sp = this.spec;
    const up = t.up.set(0, 1, 0).applyQuaternion(this.q);
    const fwB = t.fw.set(0, 0, 1).applyQuaternion(this.q);
    const vF = this.vel.dot(fwB);
    this.speed = this.vel.length();

    // steering: speed-sensitive lock, smoothed
    const maxSteer = (sp.lock ?? 0.62) / (1 + this.speed / 14) + (sp.lockMin ?? 0.06); // lock, lockMin, hold: a drift set-up, only used when the game plays itself
    const target = -inp.steer * maxSteer;
    this.steer += (target - this.steer) * Math.min(1, dt * (inp.analog ? 14 : 7));

    // gears (for sound + a little shift kick)
    const sNorm = Math.abs(vF) / this.vmax;
    const gears = [0, 0.16, 0.3, 0.45, 0.6, 0.78, 1.02];
    let g = 1; while (g < 6 && sNorm > gears[g] * 0.96) g++;
    if (g !== this.gear) { if (g > this.gear) this.shiftT = 0.12; this.gear = g; }
    this.shiftT = Math.max(0, this.shiftT - dt);
    const gl = gears[g - 1], gh = gears[g];
    const tr = Math.min(1.08, (sNorm - gl) / (gh - gl));
    const rpmTarget = 900 + Math.max(0, tr) * 6400 * (0.7 + 0.3 * (g > 1 ? 1 : tr)) + (this.grounded < 2 || this.burn ? inp.throttle * 1400 : 0);
    this.rpm += (rpmTarget - this.rpm) * Math.min(1, dt * 12);

    // reverse logic: hold brake when nearly stopped to back up
    if (inp.brake > 0.3 && vF < 0.8 && inp.throttle < 0.1) this.reverse = true;
    if (inp.throttle > 0.1 && vF > -0.8) this.reverse = false;
    let throttle = this.reverse ? inp.brake : inp.throttle;
    let brake = this.reverse ? inp.throttle : inp.brake;
    if (this.reverse && vF < -8) throttle = 0;

    const engineF = this.Fmax * (1 - 0.6 * Math.min(1, sNorm)) * (this.shiftT > 0 ? 0.55 : 1) * (this.reverse ? -0.5 : 1);
    const downforce = sp.downforce * 0.9 * this.speed * this.speed;

    const frozen = env.frozen;
    const winter = env.winter || 0;
    this.grounded = 0; this.slip = 0; this.burn = false;
    let anyWater = false;
    const F = t.F.set(0, -G * this.m, 0); // accumulate world force
    const T = t.T2 || (t.T2 = v3()); T.set(0, 0, 0);

    for (let i = 0; i < 4; i++) {
      const w = this.wheels[i];
      const local = t.a.set(w.x, w.rest + this.travel - this.com.y, w.z - this.com.z);
      const A = t.b.copy(local).applyQuaternion(this.q).add(this.pos);
      const gr = ground(A.x, A.z, frozen);
      w.surface = gr.surface;
      if (gr.water > gr.y && A.y < gr.water + 0.2) anyWater = true;
      const upY = Math.max(0.35, up.y);
      const dist = (A.y - gr.y) / upY - w.rest; // anchor to tyre bottom
      w.prevComp = w.comp;
      w.comp = this.travel - dist;
      if (w.comp <= 0) { w.contact = false; w.comp = 0; w.spinVel *= 0.995; continue; }
      if (w.comp > this.travel * 1.6) w.comp = this.travel * 1.6;
      w.contact = true; this.grounded++;
      const n = normalAt(A.x, A.z, t.n, frozen);
      const compVel = (w.comp - w.prevComp) / dt;
      let Fz = this.k * w.comp + this.c * compVel + downforce / 4;
      if (w.comp > this.travel) Fz += this.k * 6 * (w.comp - this.travel); // bump stop
      Fz = Math.max(0, Fz);
      w.load = Fz;
      // contact point
      const P = t.c.copy(A).addScaledVector(up, -(dist + w.rest));
      const r = t.d.subVectors(P, this.pos);
      const vP = t.e.crossVectors(this.w, r).add(this.vel);
      // wheel frame on the ground plane
      const fw = t.f.set(Math.sin(w.front ? this.steer : 0), 0, Math.cos(w.front ? this.steer : 0)).applyQuaternion(this.q);
      fw.addScaledVector(n, -fw.dot(n)).normalize();
      const sd = t.rt.crossVectors(n, fw).normalize(); // points left
      const vl = vP.dot(fw), vs = vP.dot(sd);

      // grip
      let mu = 1.25 * (SURF[gr.surface] ?? 0.7);
      const onDirt = gr.surface === 'gravel' || gr.surface === 'grass' || gr.surface === 'verge';
      mu *= onDirt ? sp.dirtGrip : sp.grip;
      if (gr.surface === 'tarmac') mu *= 1 - winter * 0.22; else if (onDirt) mu *= 1 - winter * 0.12;
      const rear = !w.front;
      const hb = inp.handbrake && rear;
      if (hb) mu *= 0.5;

      // longitudinal
      const driveShare = rear ? sp.drive : 1 - sp.drive;
      let Fx = throttle * engineF * driveShare / 2;
      if (brake > 0) Fx -= Math.sign(vl) * Math.min(1, Math.abs(vl) * 2) * brake * Fz * 1.1;
      if (hb) Fx -= Math.sign(vl) * Math.min(1, Math.abs(vl)) * Fz * 0.8;
      Fx -= vl * 12; // rolling resistance

      // lateral: slip-angle curve with a soft fall-off past the peak (the slide)
      const alpha = Math.atan2(vs, Math.abs(vl) + 2.5);
      const peak = 0.14;
      const a = Math.abs(alpha) / peak;
      const drop = rear ? 0.18 + sp.slide * 0.22 : 0.12;
      const shape = a < 1 ? Math.sin(a * Math.PI / 2) : Math.max(sp.hold ?? 0.62, 1 - (a - 1) * drop);
      let Fy = -Math.sign(alpha) * shape * mu * Fz;
      // friction circle: wheelspin/lock eats lateral grip
      const maxF = mu * Fz;
      const want = Math.hypot(Fx, Fy);
      if (want > maxF) {
        const k = maxF / want;
        // let the longitudinal win a bit on driven rear wheels: power oversteer
        const lk = rear && throttle > 0.5 ? Math.min(1, k * 1.25) : k;
        Fx *= lk; Fy *= k;
        if (rear && throttle > 0.6 && Math.abs(vl) < 12) this.burn = true;
      }
      // low-speed hold so the car doesn't creep sideways on slopes
      if (Math.abs(vl) < 1.5 && Math.abs(vs) < 1.5) Fy = THREE.MathUtils.clamp(-vs * this.m * 0.25 / dt * 0.02, -maxF, maxF);

      const Fw = t.P.copy(fw).multiplyScalar(Fx).addScaledVector(sd, Fy).addScaledVector(up, Fz);
      F.add(Fw);
      T.add(t.a.crossVectors(r, Fw));

      w.slip = Math.max(Math.abs(alpha) > peak * 1.4 ? Math.min(1, (Math.abs(alpha) - peak) * 2.5) : 0, hb ? Math.min(1, Math.abs(vl) / 10) : 0, this.burn && rear ? 0.8 : 0);
      this.slip = Math.max(this.slip, w.slip * (Math.abs(vl) + Math.abs(vs) > 3 ? 1 : 0));
      w.spinVel = hb ? 0 : vl / w.rest + (this.burn && rear ? 25 : 0);
    }

    // aero drag
    F.addScaledVector(this.vel, -this.cd * this.speed);
    // water
    if (anyWater || this.pos.y < (ground(this.pos.x, this.pos.z, frozen).water ?? -1e9) + 0.2) {
      this.inWater += dt;
      F.addScaledVector(this.vel, -this.m * 2.2);
      F.y += this.m * G * 0.7;
    }

    // --- assists ---
    const wy = this.w.dot(up);
    const sideV = this.vel.dot(t.rt.set(1, 0, 0).applyQuaternion(this.q));
    const fwdV = this.vel.dot(fwB);
    this.drift = Math.atan2(-sideV, Math.abs(fwdV) + 0.01) * (this.speed > 4 ? 1 : 0);
    if (this.grounded >= 2) {
      // yaw stability: pull yaw rate toward what the steering asks for
      const L = this.model.wheelbase;
      const wantYaw = fwdV * Math.tan(this.steer) / L;
      const err = wantYaw - wy;
      const sliding = Math.abs(this.drift) > 0.25;
      const gain = sp.assist * (sliding ? 0.9 : 2.2) * this.m * 1.2;
      T.addScaledVector(up, err * gain);
      // drift help: if the body angle passes ~40 degrees, ease it back
      if (Math.abs(this.drift) > 0.7 && this.speed > 8) T.addScaledVector(up, -wy * this.m * 3 * sp.assist * (Math.abs(this.drift) - 0.7));
      // roll and pitch damping (planted, arcade)
      const wr = t.a.copy(this.w).addScaledVector(up, -wy);
      T.addScaledVector(wr, -this.m * 2.2);
    } else {
      // in the air: gently level the car so landings work
      this.air += dt;
      const level = t.a.crossVectors(up, t.b.set(0, 1, 0));
      T.addScaledVector(level, this.m * 4.5);
      T.addScaledVector(this.w, -this.m * 0.9);
      // a little air steer
      T.addScaledVector(t.b.set(0, 1, 0), -inp.steer * this.m * 0.8);
    }
    if (this.grounded > 0 && this.air > 0) { this.landed = this.air; this.air = 0; }

    // integrate
    this.vel.addScaledVector(F, dt / this.m);
    this.addAngular(T, dt);
    this.pos.addScaledVector(this.vel, dt);
    const wq = new THREE.Quaternion(this.w.x * dt * 0.5, this.w.y * dt * 0.5, this.w.z * dt * 0.5, 0).multiply(this.q);
    this.q.x += wq.x; this.q.y += wq.y; this.q.z += wq.z; this.q.w += wq.w; this.q.normalize();

    this.bodyContacts(dt, frozen);
    this.obstacleContacts();

    // flipped over?
    if (up.y < 0.2 && this.speed < 3) this.upsideT += dt; else this.upsideT = 0;
  }

  bodyContacts(dt, frozen) {
    // keep the body shell out of the ground (roof, bumpers, sills)
    const t = this._t;
    const hx = this.half.x * 0.85, hz = this.half.z * 0.82;
    const ys = [-0.08, 0.75];
    for (const sx of [-1, 1]) for (const sz of [-1, 1]) for (const yy of ys) {
      const p = t.a.set(sx * hx, yy, sz * hz).applyQuaternion(this.q).add(this.pos);
      const gy = ground(p.x, p.z, frozen).y;
      const pen = gy - p.y;
      if (pen <= 0) continue;
      const n = normalAt(p.x, p.z, t.n, frozen);
      this.pos.addScaledVector(n, pen * 0.6);
      const r = t.d.subVectors(p, this.pos);
      const vP = t.e.crossVectors(this.w, r).add(this.vel);
      const vn = vP.dot(n);
      if (vn < 0) {
        const J = t.f.copy(n).multiplyScalar(-vn * this.m * 0.25 * 1.2);
        const vt = t.c.copy(vP).addScaledVector(n, -vn);
        J.addScaledVector(vt, -this.m * 0.25 * 0.06);
        this.applyImpulse(p, J);
      }
    }
  }

  obstacleContacts() {
    const t = this._t;
    const fw = this.forward(t.fw); fw.y = 0; fw.normalize();
    const rad = this.half.x * 1.0;
    const offs = [-this.half.z + rad, 0, this.half.z - rad];
    const cols = collidersNear(this.pos.x, this.pos.z, this._cols);
    for (const o of offs) {
      const cx = this.pos.x + fw.x * o, cz = this.pos.z + fw.z * o;
      for (const c of cols) {
        const dx = cx - c.x, dz = cz - c.z, d = Math.hypot(dx, dz), R = rad + c.r;
        if (d >= R || d < 1e-4) continue;
        const n = t.n.set(dx / d, 0, dz / d);
        const pen = R - d;
        this.pos.addScaledVector(n, pen);
        const P = t.a.set(c.x + n.x * c.r, this.pos.y, c.z + n.z * c.r);
        const r = t.d.subVectors(P, this.pos);
        const vP = t.e.crossVectors(this.w, r).add(this.vel);
        const vn = vP.dot(n);
        if (vn < 0) {
          const J = t.f.copy(n).multiplyScalar(-vn * this.m * 1.25 * 0.6);
          const vt = t.c.copy(vP).addScaledVector(n, -vn); vt.y = 0;
          J.addScaledVector(vt, -this.m * 0.12);
          this.applyImpulse(P, J);
          if (-vn > 3) { this.hits++; this.lastHit = -vn; }
        }
      }
    }
  }
}
