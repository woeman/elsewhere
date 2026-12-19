// ============================================================================
//  THE WEND — SOUND
//  Sea, wind and spell sounds, and an accordion shanty played live by a tiny
//  synth (Will: "We need accordion for roving the Wend"). To use a real
//  recording instead (for example one made in Cadence), put the file beside
//  this page and set MUSIC.track to its name: the synth then stays quiet.
// ============================================================================

export const MUSIC = {
  track: null,          // e.g. 'wend-shanty.mp3'
  volume: 0.32,
  tempo: 132,           // beats a minute; the tune is in 6/8, two beats a bar
};

// An original jig-shanty in D minor for squeezebox. Each note: [semitones from D4, length in eighths].
// Bars of six eighths. null is a rest.
const TUNE = [
  [0, 2], [3, 1], [5, 2], [7, 1],   [8, 2], [7, 1], [5, 3],
  [3, 2], [5, 1], [7, 2], [3, 1],   [2, 3], [-2, 3],
  [0, 2], [3, 1], [5, 2], [7, 1],   [10, 2], [8, 1], [7, 2], [5, 1],
  [3, 2], [2, 1], [0, 2], [-2, 1],  [0, 6],
  [12, 2], [10, 1], [8, 2], [7, 1], [8, 2], [10, 1], [12, 3],
  [10, 2], [8, 1], [7, 2], [5, 1],  [7, 3], [3, 3],
  [5, 2], [7, 1], [8, 2], [10, 1],  [12, 2], [10, 1], [8, 2], [7, 1],
  [5, 2], [3, 1], [2, 2], [-2, 1],  [0, 6]
];
// Bass and chord per bar (root semitones from D3), oom-pah on each half bar.
const BASS = [0, 0, -2, -5, 0, 8, -2, 0, 8, 8, 3, -5, 3, 8, -2, 0];

export class Sound {
  constructor() { this.on = true; this.ctx = null; }

  start() {
    if (this.ctx) return;
    const C = window.AudioContext || window.webkitAudioContext;
    if (!C) return;
    const ctx = this.ctx = new C();
    this.master = ctx.createGain(); this.master.gain.value = 0.9; this.master.connect(ctx.destination);
    // White noise, shared.
    const buf = ctx.createBuffer(1, ctx.sampleRate * 2, ctx.sampleRate), d = buf.getChannelData(0);
    for (let i = 0; i < d.length; i++) d[i] = Math.random() * 2 - 1;
    this.noise = buf;
    // The sea: low rumbling surf with a slow swell.
    this.sea = this.loopNoise('lowpass', 380, 0.22);
    const lfo = ctx.createOscillator(), lg = ctx.createGain();
    lfo.frequency.value = 0.12; lg.gain.value = 0.09; lfo.connect(lg); lg.connect(this.sea.gain.gain); lfo.start();
    // Wind and spray rise with speed.
    this.wind = this.loopNoise('bandpass', 900, 0.0);
    this.spray = this.loopNoise('highpass', 2600, 0.0);
    // Music bus.
    this.music = ctx.createGain(); this.music.gain.value = MUSIC.volume; this.music.connect(this.master);
    if (MUSIC.track) {
      const a = new Audio(MUSIC.track); a.loop = true;
      ctx.createMediaElementSource(a).connect(this.music); a.play().catch(() => {});
    } else {
      this.beat = 0; this.noteIx = 0; this.noteLeft = 0; this.nextAt = ctx.currentTime + 0.6;
      this.timer = setInterval(() => this.schedule(), 60);
    }
  }

  loopNoise(type, freq, vol) {
    const ctx = this.ctx, src = ctx.createBufferSource(), f = ctx.createBiquadFilter(), g = ctx.createGain();
    src.buffer = this.noise; src.loop = true; f.type = type; f.frequency.value = freq; g.gain.value = vol;
    src.connect(f); f.connect(g); g.connect(this.master); src.start();
    return { gain: g, filter: f };
  }

  setMotion(speed, airborne) {
    if (!this.ctx) return;
    const t = this.ctx.currentTime, k = Math.min(1, speed / 28);
    this.wind.gain.gain.setTargetAtTime(0.015 + k * 0.1, t, 0.3);
    this.wind.filter.frequency.setTargetAtTime(600 + k * 900, t, 0.3);
    this.spray.gain.gain.setTargetAtTime(airborne ? 0 : k * 0.05, t, 0.15);
  }

  toggle() {
    this.on = !this.on;
    if (this.ctx) this.master.gain.setTargetAtTime(this.on ? 0.9 : 0, this.ctx.currentTime, 0.1);
    return this.on;
  }

  // ---- the accordion
  reed(freq, when, dur, vol) {
    const ctx = this.ctx, out = ctx.createGain(), f = ctx.createBiquadFilter();
    f.type = 'bandpass'; f.frequency.value = Math.min(4000, freq * 3); f.Q.value = 0.7;
    // Musette tuning: three reeds a little apart, which is what makes it sound like an accordion.
    for (const [type, det, v] of [['sawtooth', -9, 0.5], ['square', 0, 0.35], ['sawtooth', 11, 0.5]]) {
      const o = ctx.createOscillator(); o.type = type; o.frequency.value = freq; o.detune.value = det;
      const g = ctx.createGain(); g.gain.value = v; o.connect(g); g.connect(f); o.start(when); o.stop(when + dur + 0.1);
    }
    f.connect(out); out.connect(this.music);
    out.gain.setValueAtTime(0, when);
    out.gain.linearRampToValueAtTime(vol, when + 0.03);
    out.gain.setValueAtTime(vol * 0.85, when + dur * 0.6);
    out.gain.linearRampToValueAtTime(0, when + dur + 0.06);
  }

  schedule() {
    if (!this.ctx || !this.on) return;
    const ctx = this.ctx, eighth = 60 / MUSIC.tempo / 3;
    while (this.nextAt < ctx.currentTime + 0.25) {
      const when = this.nextAt;
      // Melody.
      if (this.noteLeft <= 0) {
        const [n, len] = TUNE[this.noteIx];
        this.noteIx = (this.noteIx + 1) % TUNE.length;
        this.noteLeft = len;
        if (n !== null) this.reed(293.66 * Math.pow(2, n / 12), when, len * eighth * 0.92, 0.2);
      }
      this.noteLeft--;
      // Oom-pah: bass on 1 and 4 of each bar, chord on 2-3 and 5-6 (button side of the squeezebox).
      const pos = this.beat % 6, bar = Math.floor(this.beat / 6) % BASS.length, root = 146.83 * Math.pow(2, BASS[bar] / 12);
      if (pos === 0) this.reed(root / 2, when, eighth * 1.6, 0.2);
      if (pos === 3) this.reed(root * Math.pow(2, 7 / 12) / 2, when, eighth * 1.6, 0.17);
      if (pos === 1 || pos === 4) {
        const minor = BASS[bar] === 0 || BASS[bar] === -5 ? 3 : 4;
        for (const s of [0, minor, 7]) this.reed(root * Math.pow(2, s / 12), when, eighth * 0.8, 0.07);
      }
      this.beat++;
      this.nextAt += eighth;
    }
  }

  // ---- effects
  chime(freq = 880, vol = 0.12) {
    if (!this.ctx || !this.on) return;
    const ctx = this.ctx, t = ctx.currentTime;
    for (const m of [1, 2.01, 3.02]) {
      const o = ctx.createOscillator(), g = ctx.createGain();
      o.frequency.value = freq * m; o.type = 'sine';
      g.gain.setValueAtTime(vol / m, t); g.gain.exponentialRampToValueAtTime(0.0001, t + 0.9 / m);
      o.connect(g); g.connect(this.master); o.start(t); o.stop(t + 1);
    }
  }
  sparkleRun() { [0, 4, 7, 12, 16].forEach((s, i) => setTimeout(() => this.chime(880 * Math.pow(2, s / 12), 0.08), i * 70)); }
  splash(vol = 0.35) {
    if (!this.ctx || !this.on) return;
    const ctx = this.ctx, t = ctx.currentTime, src = ctx.createBufferSource(), f = ctx.createBiquadFilter(), g = ctx.createGain();
    src.buffer = this.noise; f.type = 'lowpass'; f.frequency.setValueAtTime(3000, t); f.frequency.exponentialRampToValueAtTime(300, t + 0.8);
    g.gain.setValueAtTime(vol, t); g.gain.exponentialRampToValueAtTime(0.001, t + 0.9);
    src.connect(f); f.connect(g); g.connect(this.master); src.start(t); src.stop(t + 1);
  }
  whoosh() {
    if (!this.ctx || !this.on) return;
    const ctx = this.ctx, t = ctx.currentTime, src = ctx.createBufferSource(), f = ctx.createBiquadFilter(), g = ctx.createGain();
    src.buffer = this.noise; f.type = 'bandpass'; f.Q.value = 2; f.frequency.setValueAtTime(200, t); f.frequency.exponentialRampToValueAtTime(1800, t + 0.7);
    g.gain.setValueAtTime(0.0001, t); g.gain.exponentialRampToValueAtTime(0.3, t + 0.3); g.gain.exponentialRampToValueAtTime(0.001, t + 1.1);
    src.connect(f); f.connect(g); g.connect(this.master); src.start(t); src.stop(t + 1.2);
  }
  moan() {
    if (!this.ctx || !this.on) return;
    const ctx = this.ctx, t = ctx.currentTime, o = ctx.createOscillator(), f = ctx.createBiquadFilter(), g = ctx.createGain();
    o.type = 'sawtooth'; o.frequency.setValueAtTime(70, t); o.frequency.linearRampToValueAtTime(110, t + 1.4); o.frequency.linearRampToValueAtTime(48, t + 3.4);
    f.type = 'lowpass'; f.frequency.value = 320;
    g.gain.setValueAtTime(0.0001, t); g.gain.exponentialRampToValueAtTime(0.25, t + 0.6); g.gain.exponentialRampToValueAtTime(0.001, t + 3.6);
    o.connect(f); f.connect(g); g.connect(this.master); o.start(t); o.stop(t + 3.8);
  }
}
