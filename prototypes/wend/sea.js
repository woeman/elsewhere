// ============================================================================
//  THE WEND — THE SEA ITSELF
//  One height function drives everything: the drawn waves, the ship's bob,
//  the surfboard, the airtime off a ramp. Wave shapes the warlock makes
//  (ramps, bowls, rolling waves) and the world's whirlpools are added on top.
//  The Unity port (WendSea.cs) uses the same numbers.
// ============================================================================

export const SCULPT = {
  // Will: "morph the waves into shapes, I can make ramps out of them".
  ramp:   { life: 16, grow: 0.9, H: 7.0, L: 26, W: 16 },
  bowl:   { life: 22, grow: 1.2, H: 6.5, R: 26 },
  roller: { life: 20, grow: 1.5, H: 5.0, W: 70, speed: 10.5 },
  splash: { life: 6,  grow: 0.1, H: 2.2 },
  max: 7
};

export const WHIRL = { depth: 5.5, pullRange: 1.7 };

export class Sea {
  constructor() {
    this.sculpts = [];
    this.whirls = [];      // {x, z, r} from the world chunks nearby
    this.setSwell(1, 0);
    this.t = 0;
    // Tint output from sample(): how much magic glow and foam a point has.
    this.glow = 0; this.glowKind = 0; this.foam = 0;
  }

  setSwell(a, windYawDeg) {
    this.A = a;
    const w = windYawDeg * Math.PI / 180;
    const d = (o) => [Math.sin(w + o), Math.cos(w + o)];
    [this.x1, this.z1] = d(0); [this.x2, this.z2] = d(0.6); [this.x3, this.z3] = d(-0.9); [this.x4, this.z4] = d(1.7);
  }

  swell(x, z, t) {
    const A = this.A;
    return A * (0.55 * Math.sin((this.x1 * x + this.z1 * z) * 0.11 - t * 1.05)
              + 0.30 * Math.sin((this.x2 * x + this.z2 * z) * 0.20 - t * 1.45 + 1.3)
              + 0.15 * Math.sin((this.x3 * x + this.z3 * z) * 0.41 - t * 2.10 + 2.1)
              + 0.06 * Math.sin((this.x4 * x + this.z4 * z) * 0.62 - t * 2.90 + 0.4));
  }

  envelope(s, t) {
    const age = t - s.born, d = SCULPT[s.kind];
    if (age < 0 || age > d.life) return 0;
    const up = Math.min(1, age / d.grow), down = Math.min(1, (d.life - age) / 2.0);
    const k = Math.min(up, down);
    return k * k * (3 - 2 * k);
  }

  /** Surface height at (x, z). With tint, also sets this.glow / glowKind / foam. */
  sample(x, z, t = this.t, tint = false) {
    let h = this.swell(x, z, t);
    let glow = 0, kind = 0, foam = 0;
    for (let i = 0; i < this.sculpts.length; i++) {
      const s = this.sculpts[i];
      const env = s.env;
      if (env <= 0) continue;
      let c = 0;
      const dx = x - s.x, dz = z - s.z;
      if (s.kind === 'ramp') {
        const d = SCULPT.ramp;
        const u = dx * s.dx + dz * s.dz, v = Math.abs(-dx * s.dz + dz * s.dx);
        if (u < -d.L - 1 || u > 9 || v > d.W / 2 + 7) continue;
        const across = 1 - smooth(d.W / 2, d.W / 2 + 7, v);
        const along = u <= 0 ? (u < -d.L ? 0 : Math.pow((u + d.L) / d.L, 2.2)) : Math.exp(-(u * u) / 6.5);
        c = d.H * along * across;
      } else if (s.kind === 'bowl') {
        const d = SCULPT.bowl;
        const r = Math.sqrt(dx * dx + dz * dz);
        if (r > d.R + 16) continue;
        c = r < d.R ? d.H * Math.pow(r / d.R, 2.5) - 0.8 * (1 - r / d.R) : d.H * Math.exp(-((r - d.R) * (r - d.R)) / 30);
      } else if (s.kind === 'roller') {
        const d = SCULPT.roller;
        const age = t - s.born, cx = s.x + s.dx * d.speed * age, cz = s.z + s.dz * d.speed * age;
        const ex = x - cx, ez = z - cz;
        const u = ex * s.dx + ez * s.dz, v = Math.abs(-ex * s.dz + ez * s.dx);
        if (u < -45 || u > 22 || v > d.W / 2 + 16) continue;
        const across = 1 - smooth(d.W / 2, d.W / 2 + 16, v);
        const along = u > 0 ? Math.exp(-(u * u) / 40) : Math.exp(-(u * u) / 220);
        c = d.H * along * across;
      } else if (s.kind === 'splash') {
        const d = SCULPT.splash, age = t - s.born, r0 = age * 15;
        const r = Math.sqrt(dx * dx + dz * dz);
        if (Math.abs(r - r0) > 10) continue;
        c = d.H * Math.exp(-((r - r0) * (r - r0)) / 9) * Math.exp(-age * 0.45);
      }
      c *= env;
      h += c;
      if (tint && c > 0.05) {
        const g = c / SCULPT[s.kind].H;
        if (g > glow) { glow = g; kind = s.kindIndex; }
      }
    }
    for (let i = 0; i < this.whirls.length; i++) {
      const w = this.whirls[i];
      const dx = x - w.x, dz = z - w.z, rr = dx * dx + dz * dz;
      if (rr > w.r * w.r) continue;
      const r = Math.sqrt(rr), k = 1 - r / w.r;
      h -= WHIRL.depth * k * k;
      if (tint) {
        const arm = 0.5 + 0.5 * Math.sin(3 * Math.atan2(dz, dx) + r * 0.32 - t * 2.6);
        foam = Math.max(foam, arm * arm * arm * k * 1.4);
      }
    }
    if (tint) { this.glow = glow; this.glowKind = kind; this.foam = foam; }
    return h;
  }

  /** Slope of the surface at (x, z): [dh/dx, dh/dz]. */
  slope(x, z, t = this.t) {
    const e = 0.6;
    return [(this.sample(x + e, z, t) - this.sample(x - e, z, t)) / (2 * e),
            (this.sample(x, z + e, t) - this.sample(x, z - e, t)) / (2 * e)];
  }

  /** The warlock bends the sea. dir is the way he faces (unit x, z). */
  shape(kind, x, z, dx, dz, t) {
    const kinds = ['ramp', 'bowl', 'roller', 'splash'];
    const s = { kind, kindIndex: kinds.indexOf(kind), x, z, dx, dz, born: t, env: 0 };
    this.sculpts.push(s);
    while (this.sculpts.length > SCULPT.max) this.sculpts.shift();
    return s;
  }

  update(t) {
    this.t = t;
    for (const s of this.sculpts) s.env = this.envelope(s, t);
    this.sculpts = this.sculpts.filter(s => t - s.born < SCULPT[s.kind].life);
  }

  /** Whirlpool flow at a point: [push x, push z, strength 0..1]. */
  whirlFlow(x, z) {
    let fx = 0, fz = 0, best = 0;
    for (const w of this.whirls) {
      const dx = w.x - x, dz = w.z - z, r = Math.hypot(dx, dz), R = w.r * WHIRL.pullRange;
      if (r > R || r < 0.01) continue;
      const k = 1 - r / R;
      const nx = dx / r, nz = dz / r;
      // Swirl round (anticlockwise seen from above) and draw in.
      fx += (-nz * 9 + nx * 3.2) * k; fz += (nx * 9 + nz * 3.2) * k;
      best = Math.max(best, r < w.r ? 1 - r / w.r : 0);
    }
    return [fx, fz, best];
  }
}

export function smooth(a, b, x) {
  const k = Math.min(1, Math.max(0, (x - a) / (b - a)));
  return k * k * (3 - 2 * k);
}
