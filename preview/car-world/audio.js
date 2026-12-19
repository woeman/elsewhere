// Engine, tyres, wind, gravel, impacts, horn, garage record player, and a clean hook for music.
// Synthesised in WebAudio so the preview needs no sound files. Each engine has its own voice.

// Music hook for Will's Cadence tool. Anything can call:
//   window.ElsewhereMusic.play(url | AudioBuffer, { loop: true, volume: 0.6 })
//   window.ElsewhereMusic.stop()
// and the game ducks engine noise under it. The world also announces moments it could score:
//   window.addEventListener('elsewhere:music-cue', e => e.detail) // { cue: 'garage'|'drive'|'season', season }

const VOICES = {
  flat4: { cyl: 4, base: 0.5, wave: 'sawtooth', lp: 1500, burble: 0.35, burbleHz: 0.5, sub: 0.6 },
  inline4: { cyl: 4, base: 1.0, wave: 'sawtooth', lp: 2200, burble: 0.1, burbleHz: 1, sub: 0.3 },
  turbo5: { cyl: 5, base: 1.0, wave: 'sawtooth', lp: 1900, burble: 0.2, burbleHz: 0.5, sub: 0.4, whistle: 0.06 },
  v12: { cyl: 12, base: 1.0, wave: 'sawtooth', lp: 4200, burble: 0.05, burbleHz: 1, sub: 0.2 },
  v8hi: { cyl: 8, base: 1.0, wave: 'sawtooth', lp: 3200, burble: 0.15, burbleHz: 0.5, sub: 0.35 },
  v6: { cyl: 6, base: 1.0, wave: 'sawtooth', lp: 2400, burble: 0.12, burbleHz: 0.5, sub: 0.35, whistle: 0.03 },
  inline6: { cyl: 6, base: 1.0, wave: 'sawtooth', lp: 2800, burble: 0.08, burbleHz: 1, sub: 0.3 },
  electric: { cyl: 2, base: 6.0, wave: 'sine', lp: 6000, burble: 0, burbleHz: 1, sub: 0, electric: true },
  inline4old: { cyl: 4, base: 1.0, wave: 'square', lp: 1300, burble: 0.25, burbleHz: 0.5, sub: 0.5 },
  v8muscle: { cyl: 8, base: 1.0, wave: 'sawtooth', lp: 1200, burble: 0.55, burbleHz: 0.25, sub: 0.9 },
};

export class Sound {
  constructor() { this.ctx = null; this.ready = false; this.duck = 1; }

  start() {
    if (this.ctx) { this.ctx.resume?.(); return; }
    try {
      const AC = window.AudioContext || window.webkitAudioContext;
      this.ctx = new AC();
    } catch { return; }
    const c = this.ctx;
    this.master = c.createGain(); this.master.gain.value = 0.5; this.master.connect(c.destination);
    this.fx = c.createGain(); this.fx.connect(this.master);
    // noise buffer
    const nb = c.createBuffer(1, c.sampleRate * 2, c.sampleRate);
    const d = nb.getChannelData(0); for (let i = 0; i < d.length; i++) d[i] = Math.random() * 2 - 1;
    this.noiseBuf = nb;
    const noise = (type, f, q) => {
      const s = c.createBufferSource(); s.buffer = nb; s.loop = true;
      const fl = c.createBiquadFilter(); fl.type = type; fl.frequency.value = f; fl.Q.value = q;
      const g = c.createGain(); g.gain.value = 0;
      s.connect(fl); fl.connect(g); g.connect(this.fx); s.start();
      return { g, fl };
    };
    this.squeal = noise('bandpass', 1100, 7);
    this.wind = noise('lowpass', 500, 0.5);
    this.gravel = noise('bandpass', 260, 0.8);
    this.engine = null;
    this.ready = true;
    this.setupMusic();
  }

  setEngine(soundId) {
    if (!this.ready) { this.pendingVoice = soundId; return; }
    this.pendingVoice = null;
    const c = this.ctx;
    if (this.engine) { const e = this.engine; e.out.gain.setTargetAtTime(0, c.currentTime, 0.05); setTimeout(() => e.nodes.forEach(n => { try { n.stop(); } catch { /* */ } }), 400); }
    if (!soundId) { this.engine = null; return; }
    const V = VOICES[soundId] || VOICES.inline4;
    const out = c.createGain(); out.gain.value = 0;
    const lp = c.createBiquadFilter(); lp.type = 'lowpass'; lp.frequency.value = V.lp; lp.Q.value = 1.5;
    const am = c.createGain(); am.gain.value = 1;
    lp.connect(am); am.connect(out); out.connect(this.master);
    const o1 = c.createOscillator(); o1.type = V.wave;
    const o2 = c.createOscillator(); o2.type = V.electric ? 'sine' : 'square';
    const o3 = c.createOscillator(); o3.type = 'sine';
    const g1 = c.createGain(), g2 = c.createGain(), g3 = c.createGain();
    g1.gain.value = 0.5; g2.gain.value = 0.18; g3.gain.value = V.sub * 0.6;
    o1.connect(g1); o2.connect(g2); o3.connect(g3); g1.connect(lp); g2.connect(lp); g3.connect(lp);
    // burble: amplitude wobble at firing-ish rate
    const lfo = c.createOscillator(); lfo.type = 'triangle'; const lg = c.createGain(); lg.gain.value = V.burble * 0.5;
    lfo.connect(lg); lg.connect(am.gain);
    const nodes = [o1, o2, o3, lfo];
    let wh = null;
    if (V.whistle) { wh = c.createOscillator(); wh.type = 'sine'; const wg = c.createGain(); wg.gain.value = V.whistle; wh.connect(wg); wg.connect(out); nodes.push(wh); }
    nodes.forEach(n => n.start());
    this.engine = { V, out, lp, o1, o2, o3, lfo, wh, nodes };
  }

  update(car, dt, active) {
    if (!this.ready) return;
    if (this.pendingVoice) { this.setEngine(this.pendingVoice); this.pendingVoice = null; }
    const c = this.ctx, t = c.currentTime, e = this.engine;
    const duck = this.duck;
    if (e) {
      const V = e.V;
      const rpm = car ? car.rpm : 900;
      const f = (rpm / 60) * (V.cyl / 2) * V.base * 0.5;
      e.o1.frequency.setTargetAtTime(f, t, 0.03);
      e.o2.frequency.setTargetAtTime(f * (V.electric ? 1.5 : 0.5), t, 0.03);
      e.o3.frequency.setTargetAtTime(f * 0.5, t, 0.03);
      e.lfo.frequency.setTargetAtTime(Math.max(2, f * 0.125 * V.burbleHz), t, 0.05);
      if (e.wh) e.wh.frequency.setTargetAtTime(1800 + rpm * 0.6, t, 0.05);
      const thr = car ? car._thr || 0 : 0;
      e.lp.frequency.setTargetAtTime(V.lp * (0.55 + 0.6 * thr) * (0.7 + rpm / 9000), t, 0.05);
      const vol = active ? (V.electric ? 0.05 + 0.25 * thr + (rpm / 7300) * 0.1 : 0.16 + 0.22 * thr) : 0;
      e.out.gain.setTargetAtTime(vol * duck, t, 0.06);
    }
    const sp = car ? car.speed : 0;
    this.squeal.g.gain.setTargetAtTime(active && car ? Math.min(0.35, car.slip * 0.4) * (car.grounded ? 1 : 0) * (onDirt(car) ? 0.2 : 1) : 0, t, 0.04);
    this.squeal.fl.frequency.setTargetAtTime(900 + Math.min(600, sp * 8), t, 0.05);
    this.wind.g.gain.setTargetAtTime(active ? Math.min(0.35, sp * sp * 0.00004) : 0, t, 0.1);
    this.wind.fl.frequency.setTargetAtTime(300 + sp * 12, t, 0.1);
    this.gravel.g.gain.setTargetAtTime(active && car && onDirt(car) && car.grounded ? Math.min(0.4, sp * 0.012 + car.slip * 0.2) : 0, t, 0.06);
  }

  thump(strength = 1) {
    if (!this.ready) return;
    const c = this.ctx, s = c.createBufferSource(); s.buffer = this.noiseBuf;
    const f = c.createBiquadFilter(); f.type = 'lowpass'; f.frequency.value = 220;
    const g = c.createGain(); g.gain.setValueAtTime(Math.min(1, 0.4 * strength), c.currentTime); g.gain.exponentialRampToValueAtTime(0.001, c.currentTime + 0.35);
    s.connect(f); f.connect(g); g.connect(this.fx); s.start(); s.stop(c.currentTime + 0.4);
  }
  splash() {
    if (!this.ready) return;
    const c = this.ctx, s = c.createBufferSource(); s.buffer = this.noiseBuf;
    const f = c.createBiquadFilter(); f.type = 'bandpass'; f.frequency.value = 700; f.Q.value = 0.6;
    const g = c.createGain(); g.gain.setValueAtTime(0.6, c.currentTime); g.gain.exponentialRampToValueAtTime(0.001, c.currentTime + 1.2);
    s.connect(f); f.connect(g); g.connect(this.fx); s.start(); s.stop(c.currentTime + 1.3);
  }
  horn(kind) {
    if (!this.ready) return;
    const c = this.ctx, t = c.currentTime;
    const notes = kind === 'vintage' ? [349, 440] : kind === 'super' ? [494, 587] : [415, 523];
    for (const n of notes) {
      const o = c.createOscillator(); o.type = 'square'; o.frequency.value = n;
      const f = c.createBiquadFilter(); f.type = 'lowpass'; f.frequency.value = 1800;
      const g = c.createGain(); g.gain.setValueAtTime(0.0, t); g.gain.linearRampToValueAtTime(0.09, t + 0.02); g.gain.setValueAtTime(0.09, t + 0.38); g.gain.linearRampToValueAtTime(0, t + 0.45);
      o.connect(f); f.connect(g); g.connect(this.fx); o.start(t); o.stop(t + 0.5);
    }
  }
  chime(up = true) {
    if (!this.ready) return;
    const c = this.ctx, t = c.currentTime;
    (up ? [523, 659, 784] : [784, 659]).forEach((n, i) => {
      const o = c.createOscillator(); o.type = 'triangle'; o.frequency.value = n;
      const g = c.createGain(); g.gain.setValueAtTime(0, t + i * 0.07); g.gain.linearRampToValueAtTime(0.08, t + i * 0.07 + 0.01); g.gain.exponentialRampToValueAtTime(0.001, t + i * 0.07 + 0.5);
      o.connect(g); g.connect(this.fx); o.start(t + i * 0.07); o.stop(t + i * 0.07 + 0.6);
    });
  }
  lift(on) { // hydraulic hum for the garage turntable lift
    if (!this.ready) return;
    const c = this.ctx, t = c.currentTime;
    const o = c.createOscillator(); o.type = 'sawtooth'; o.frequency.setValueAtTime(70, t); o.frequency.linearRampToValueAtTime(on ? 95 : 60, t + 1.1);
    const f = c.createBiquadFilter(); f.type = 'lowpass'; f.frequency.value = 300;
    const g = c.createGain(); g.gain.setValueAtTime(0, t); g.gain.linearRampToValueAtTime(0.08, t + 0.1); g.gain.linearRampToValueAtTime(0, t + 1.2);
    o.connect(f); f.connect(g); g.connect(this.fx); o.start(t); o.stop(t + 1.3);
  }

  // Record player in the vintage bay: vinyl crackle and a slow, warm three-chord loop
  recordPlayer(on) {
    if (!this.ready) return;
    const c = this.ctx;
    if (on && !this.vinyl) {
      const s = c.createBufferSource(); s.buffer = this.noiseBuf; s.loop = true;
      const f = c.createBiquadFilter(); f.type = 'highpass'; f.frequency.value = 3000;
      const g = c.createGain(); g.gain.value = 0;
      s.connect(f); f.connect(g); g.connect(this.master); s.start();
      g.gain.setTargetAtTime(0.025, c.currentTime, 0.3);
      const out = c.createGain(); out.gain.value = 0; out.connect(this.master);
      const lp = c.createBiquadFilter(); lp.type = 'lowpass'; lp.frequency.value = 1400; lp.connect(out);
      out.gain.setTargetAtTime(0.06, c.currentTime, 0.5);
      const chords = [[220, 277, 330, 415], [196, 247, 294, 370], [174.6, 220, 262, 330], [196, 247, 294, 349]];
      let step = 0;
      const play = () => {
        const t = c.currentTime;
        for (const n of chords[step % 4]) {
          const o = c.createOscillator(); o.type = 'triangle'; o.frequency.value = n * (1 + (Math.random() - 0.5) * 0.004);
          const gg = c.createGain(); gg.gain.setValueAtTime(0, t); gg.gain.linearRampToValueAtTime(0.12, t + 0.05); gg.gain.exponentialRampToValueAtTime(0.001, t + 2.3);
          o.connect(gg); gg.connect(lp); o.start(t); o.stop(t + 2.4);
        }
        step++;
      };
      play();
      const timer = setInterval(play, 2400);
      this.vinyl = { s, g, out, timer };
    } else if (!on && this.vinyl) {
      const v = this.vinyl; this.vinyl = null;
      v.g.gain.setTargetAtTime(0, c.currentTime, 0.2); v.out.gain.setTargetAtTime(0, c.currentTime, 0.2);
      clearInterval(v.timer); setTimeout(() => { try { v.s.stop(); } catch { /* */ } }, 800);
    }
  }

  setupMusic() {
    const self = this;
    let src = null, gain = null;
    window.ElsewhereMusic = {
      async play(what, { loop = true, volume = 0.6 } = {}) {
        if (!self.ready) return false;
        const c = self.ctx;
        this.stop();
        let buf = what;
        if (typeof what === 'string') { const r = await fetch(what); buf = await c.decodeAudioData(await r.arrayBuffer()); }
        src = c.createBufferSource(); src.buffer = buf; src.loop = loop;
        gain = c.createGain(); gain.gain.value = volume;
        src.connect(gain); gain.connect(self.master); src.start();
        self.duck = 0.6;
        return true;
      },
      stop() { try { src?.stop(); } catch { /* */ } src = null; self.duck = 1; },
    };
  }
  cue(cue, extra = {}) { dispatchEvent(new CustomEvent('elsewhere:music-cue', { detail: { cue, ...extra } })); }
}

function onDirt(car) { return car.wheels.some(w => w.contact && (w.surface === 'gravel' || w.surface === 'grass')); }
