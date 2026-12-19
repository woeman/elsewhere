// The one-person flying saucer: fly anywhere over the Pale, drop out at any point,
// and call it back to beam you up.

import * as THREE from './vendor/three.module.min.js';
import { height } from './world.js';

const MIN_CLEAR = 14;     // metres above the snow
const MAX_ALT = 260;

export class Saucer {
  constructor() {
    this.pos = new THREE.Vector3();
    this.vel = new THREE.Vector3();
    this.yaw = 0;            // heading; 0 = looking down the mountain (+z)
    this.bank = 0;
    this.pitch = 0;
    this.beam = false;
    this.beamLen = 0;
    this.hoverAlt = 55;      // wanted height above the ground
  }

  get forward() { return new THREE.Vector3(Math.sin(this.yaw), 0, Math.cos(this.yaw)); }

  // input: { throttle (-1..1), turn (-1..1), lift (-1..1), boost (0/1) }
  fly(dt, inp) {
    this.yaw -= inp.turn * 1.5 * dt;
    const fwd = this.forward;
    const top = inp.boost ? 85 : 42;
    const want = fwd.clone().multiplyScalar(inp.throttle * top);
    this.vel.x += (want.x - this.vel.x) * Math.min(1, dt * 1.6);
    this.vel.z += (want.z - this.vel.z) * Math.min(1, dt * 1.6);
    this.hoverAlt = Math.min(MAX_ALT, Math.max(MIN_CLEAR, this.hoverAlt + inp.lift * 30 * dt));
    // Look ahead so it rises before ridges, not into them.
    const ahead = this.pos.clone().addScaledVector(this.vel, 1.2);
    const g = Math.max(height(this.pos.x, this.pos.z), height(ahead.x, ahead.z));
    const targetY = g + this.hoverAlt;
    this.vel.y += ((targetY - this.pos.y) * 1.6 - this.vel.y) * Math.min(1, dt * 2.5);
    this.pos.addScaledVector(this.vel, dt);
    const floor = height(this.pos.x, this.pos.z) + MIN_CLEAR * 0.6;
    if (this.pos.y < floor) { this.pos.y = floor; this.vel.y = Math.max(0, this.vel.y); }
    this.bank += ((inp.turn * 0.35 + 0) - this.bank) * Math.min(1, dt * 3);
    this.pitch += ((inp.throttle * 0.12) - this.pitch) * Math.min(1, dt * 3);
  }

  // Shadow a rider from above and behind, ready for a pickup.
  follow(dt, target, targetVel) {
    const back = targetVel.clone().setY(0);
    if (back.lengthSq() < 1) back.set(0, 0, 1);
    back.normalize();
    const want = target.clone().addScaledVector(back, -22);
    want.y = Math.max(target.y + 32, height(want.x, want.z) + MIN_CLEAR);
    this.pos.lerp(want, Math.min(1, dt * 1.2));
    this.yaw = Math.atan2(back.x, back.z);
    this.vel.copy(targetVel);
    this.bank *= 0.95;
  }

  // Swoop to just above a point (pickup). Returns true when there.
  swoop(dt, target) {
    const want = target.clone().add(new THREE.Vector3(0, 9, 0));
    this.pos.lerp(want, Math.min(1, dt * 3));
    return this.pos.distanceTo(want) < 1.5;
  }

  apply(obj) {
    obj.position.copy(this.pos);
    obj.rotation.set(0, 0, 0);
    obj.rotateY(this.yaw);
    obj.rotateX(this.pitch);
    obj.rotateZ(-this.bank);
  }
}
