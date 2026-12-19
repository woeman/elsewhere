// Sound effects, all synthesised so the preview needs no audio files. Swap for recorded sounds later.
export class Sfx {
  constructor(ctx, dest) {
    this.ctx = ctx; this.out = ctx.createGain(); this.out.gain.value = 0.9; this.out.connect(dest);
    const b = ctx.createBuffer(1, ctx.sampleRate * 2, ctx.sampleRate), d = b.getChannelData(0);
    for (let i = 0; i < d.length; i++) d[i] = Math.random() * 2 - 1;
    this.noise = b;
    // continuous beds: battle din and wind
    this.din = this.bed(500, 0.8, 'bandpass'); this.wind = this.bed(380, 0.5, 'lowpass');
    this.water = this.bed(1600, 0.7, 'highpass');
    this.clangT = 0; this.hoofT = 0; this.hoofI = 0;
  }
  bed(freq, q, type) {
    const c = this.ctx, s = c.createBufferSource(); s.buffer = this.noise; s.loop = true;
    const f = c.createBiquadFilter(); f.type = type; f.frequency.value = freq; f.Q.value = q;
    const g = c.createGain(); g.gain.value = 0; s.connect(f); f.connect(g); g.connect(this.out); s.start();
    return { g, f };
  }
  burst(t, freq, q, dur, vel, type = 'bandpass', dest = this.out) {
    const c = this.ctx, s = c.createBufferSource(); s.buffer = this.noise;
    const f = c.createBiquadFilter(); f.type = type; f.frequency.value = freq; f.Q.value = q;
    const g = c.createGain(); g.gain.setValueAtTime(vel, t); g.gain.exponentialRampToValueAtTime(0.0008, t + dur);
    s.connect(f); f.connect(g); g.connect(dest); s.start(t, Math.random() * 1.5); s.stop(t + dur + 0.02);
  }
  tone(t, f0, f1, dur, vel, type = 'sine') {
    const c = this.ctx, o = c.createOscillator(); o.type = type; o.frequency.setValueAtTime(f0, t); o.frequency.exponentialRampToValueAtTime(Math.max(20, f1), t + dur);
    const g = c.createGain(); g.gain.setValueAtTime(vel, t); g.gain.exponentialRampToValueAtTime(0.0008, t + dur);
    o.connect(g); g.connect(this.out); o.start(t); o.stop(t + dur + 0.02);
  }
  // per-frame: fighting nearby (0..1), wind (0..1), horse pace, splash
  update(dt, fight, windAmt, gait, speed, inWater) {
    const t = this.ctx.currentTime;
    this.din.g.gain.setTargetAtTime(fight * 0.32, t, 0.4);
    this.wind.g.gain.setTargetAtTime(0.03 + windAmt * 0.12 + Math.min(1, speed / 16) * 0.1, t, 0.5);
    this.wind.f.frequency.setTargetAtTime(300 + speed * 40, t, 0.5);
    this.water.g.gain.setTargetAtTime(inWater && speed > 1 ? 0.12 : 0, t, 0.2);
    this.clangT -= dt;
    if (fight > 0.05 && this.clangT <= 0) {
      this.clangT = 0.04 + Math.random() * 0.25 / fight;
      const f = 1800 + Math.random() * 2600;
      this.tone(t, f, f * 0.97, 0.12 + Math.random() * 0.15, 0.03 * fight, 'triangle');
      if (Math.random() < 0.3) this.burst(t, 900, 1, 0.08, 0.05 * fight);
    }
    // hoofbeats: a 4-beat walk, 2-beat trot, 3-beat canter, 4-beat gallop
    if (speed > 0.3) {
      const pattern = gait >= 4 ? [0, 0.09, 0.2, 0.27] : gait === 3 ? [0, 0.14, 0.22] : gait === 2 ? [0, 0.5] : [0, 0.25, 0.5, 0.75];
      const cycle = gait >= 4 ? 0.42 - Math.min(0.1, (speed - 12) * 0.01) : gait === 3 ? 0.6 : gait === 2 ? 0.62 : 1.0;
      this.hoofT += dt / cycle;
      const ph = this.hoofT % 1, prev = (this.hoofT - dt / cycle) % 1;
      for (const p of pattern) if ((prev <= p && ph > p) || (prev > ph && (p > prev || p <= ph))) {
        const v = 0.15 + Math.min(0.25, speed * 0.015);
        if (inWater) this.burst(t, 1200, 0.8, 0.15, v * 0.8, 'bandpass');
        else { this.burst(t, 260 + Math.random() * 80, 2.2, 0.09, v * 1.6, 'bandpass'); this.tone(t, 120, 60, 0.07, v * 0.6); }
      }
    }
  }
  fireball() { const t = this.ctx.currentTime; this.burst(t, 600, 0.5, 0.5, 0.25, 'lowpass'); this.tone(t, 300, 900, 0.3, 0.06, 'sawtooth'); }
  boom(dist = 20) { const t = this.ctx.currentTime, v = Math.min(1, 30 / (dist + 10)); this.burst(t, 180, 0.6, 1.4, 0.9 * v, 'lowpass'); this.tone(t, 90, 30, 0.9, 0.6 * v); }
  thunder(dist = 30) {
    const t = this.ctx.currentTime, v = Math.min(1, 50 / (dist + 20));
    this.burst(t, 4000, 0.4, 0.25, 0.5 * v, 'highpass');
    for (let i = 0; i < 6; i++) this.burst(t + 0.08 + i * 0.22 + Math.random() * 0.1, 120 + Math.random() * 100, 0.7, 1.6, 0.5 * v * (1 - i / 7), 'lowpass');
  }
  gale() { const t = this.ctx.currentTime; const c = this.ctx, s = c.createBufferSource(); s.buffer = this.noise; const f = c.createBiquadFilter(); f.type = 'bandpass'; f.Q.value = 1.5; f.frequency.setValueAtTime(300, t); f.frequency.exponentialRampToValueAtTime(2400, t + 0.5); f.frequency.exponentialRampToValueAtTime(500, t + 1.4); const g = c.createGain(); g.gain.setValueAtTime(0.001, t); g.gain.linearRampToValueAtTime(0.5, t + 0.25); g.gain.exponentialRampToValueAtTime(0.001, t + 1.5); s.connect(f); f.connect(g); g.connect(this.out); s.start(t); s.stop(t + 1.6); }
  hearten() { const t = this.ctx.currentTime; for (const [i, f] of [[0, 440], [1, 554], [2, 659], [3, 880]]) this.tone(t + i * 0.09, f, f, 1.2, 0.05, 'triangle'); }
  volley(dist) { const t = this.ctx.currentTime, v = Math.min(0.5, 40 / (dist + 20)); this.burst(t, 2600, 0.6, 1.2, v * 0.4, 'bandpass'); }
  arrowNear() { const t = this.ctx.currentTime; this.burst(t, 3500, 2, 0.25, 0.2, 'bandpass'); }
  thud() { const t = this.ctx.currentTime; this.tone(t, 160, 50, 0.2, 0.35); this.burst(t, 400, 1, 0.15, 0.2); }
  neigh() {
    const t = this.ctx.currentTime, c = this.ctx, o = c.createOscillator(); o.type = 'sawtooth';
    o.frequency.setValueAtTime(700, t); o.frequency.linearRampToValueAtTime(1100, t + 0.15); for (let i = 0; i < 8; i++) o.frequency.linearRampToValueAtTime(900 - i * 60 + (i % 2) * 120, t + 0.2 + i * 0.08); o.frequency.linearRampToValueAtTime(300, t + 1.1);
    const f = c.createBiquadFilter(); f.type = 'bandpass'; f.frequency.value = 1400; f.Q.value = 3;
    const g = c.createGain(); g.gain.setValueAtTime(0.0001, t); g.gain.linearRampToValueAtTime(0.09, t + 0.08); g.gain.linearRampToValueAtTime(0.0001, t + 1.15);
    o.connect(f); f.connect(g); g.connect(this.out); o.start(t); o.stop(t + 1.2);
  }
  roar(vel = 0.3) { const t = this.ctx.currentTime; for (let i = 0; i < 5; i++) this.burst(t + i * 0.1, 400 + i * 90, 0.8, 2.2, vel * 0.3, 'bandpass'); }
  portal() { const t = this.ctx.currentTime; this.tone(t, 200, 1600, 1.4, 0.12, 'sine'); this.tone(t, 300, 2400, 1.4, 0.06, 'triangle'); }
}
