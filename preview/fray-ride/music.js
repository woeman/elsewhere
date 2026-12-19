// Music for the Fray, built as a hook that Will's Cadence tool can take over.
//
// THE HOOK (for Cadence)
//   window.ElsewhereMusic.register(provider)
//   provider = {
//     name: 'Cadence',
//     start({ ctx, destination }),      // an AudioContext and the node to connect to (already on the master bus)
//     setPlace(placeId, mood),          // 'home' | 'ford' | 'longbow' | 'steppe' | 'pass', mood = MOODS[placeId]
//     setIntensity(x),                  // 0 roaming .. 1 in the thick of it; updated ~4 times a second
//     cue(name, data),                  // 'arrive' 'charge' 'volley' 'rout' 'reinforce' 'victory' 'renew' 'portal' 'spell' 'eye'
//     stop(),
//   }
//   Registering swaps out the placeholder band below. Unregister with register(null).
//   The game also fires a DOM event 'elsewhere-music' with { detail: { type, ... } } for anything listening.
//
// THE PLACEHOLDER: a small synthesised pipe band (drones, chanter with grace notes, side drums, bass drum)
// and a string-and-horn section for the more "classical epic" fields. It plays an original march.

export const MOODS = {
  home:    { lead: 'pipes', strings: 0.25, drums: 0.0, tempo: 72, tags: ['calm', 'waterside', 'lone piper'] },
  ford:    { lead: 'pipes', strings: 0.35, drums: 1.0, tempo: 94, tags: ['highland', 'bagpipes', 'pipe band', 'battle'] },
  longbow: { lead: 'horns', strings: 1.0, drums: 0.9, tempo: 84, tags: ['autumn', 'orchestral', 'war drums', 'battle'] },
  steppe:  { lead: 'horns', strings: 0.7, drums: 1.0, tempo: 108, tags: ['steppe', 'drone', 'galloping drums', 'battle'] },
  pass:    { lead: 'pipes', strings: 1.0, drums: 1.0, tempo: 88, tags: ['night', 'siege', 'pipes and orchestra', 'epic'] },
};

// Just-intonation pipe scale around A.
const A = 440;
const NOTE = { lG: A * 8 / 9, A: A, B: A * 9 / 8, Cs: A * 5 / 4, D: A * 4 / 3, E: A * 3 / 2, Fs: A * 5 / 3, G: A * 16 / 9, hA: A * 2 };
// "The Fray Road", an original march. [note, beats]
const PH = {
  A1: [['A', 1], ['Cs', .5], ['E', .5], ['hA', 1], ['Fs', .5], ['E', .5], ['Fs', .75], ['E', .25], ['Cs', .5], ['B', .5], ['A', 1], ['B', 1]],
  A2: [['Cs', 1], ['E', .5], ['Fs', .5], ['hA', 1], ['G', .5], ['Fs', .5], ['E', .75], ['Cs', .25], ['B', .5], ['lG', .5], ['A', 2]],
  B1: [['E', .5], ['Fs', .5], ['hA', 1], ['hA', .5], ['G', .5], ['Fs', .5], ['E', .5], ['Fs', 1], ['D', 1], ['B', 1], ['D', 1]],
  B2: [['E', .5], ['Fs', .5], ['hA', 1], ['Fs', .5], ['E', .5], ['Cs', .5], ['B', .5], ['A', 1], ['Cs', .5], ['B', .5], ['A', 2]],
};
const FORM = ['A1', 'A2', 'A1', 'A2', 'B1', 'B2', 'B1', 'B2'];
const TUNE = FORM.flatMap((p) => PH[p]);
// Chords under the strings, one per bar of 4 beats (A mixolydian / minor colour).
const CHORDS = [[110, 138.6, 165], [98, 123.5, 146.8], [87.3, 110, 130.8], [98, 123.5, 146.8], [110, 130.8, 165], [73.4, 110, 146.8], [82.4, 103.8, 123.5], [110, 138.6, 165]];

class Band {
  constructor() { this.place = 'home'; this.intensity = 0; this.target = 0; }
  start({ ctx, destination }) {
    this.ctx = ctx;
    this.out = ctx.createGain(); this.out.gain.value = 0.9; this.out.connect(destination);
    const bus = (g) => { const n = ctx.createGain(); n.gain.value = g; n.connect(this.out); return n; };
    this.pipeBus = bus(0); this.droneBus = bus(0); this.drumBus = bus(0); this.strBus = bus(0); this.hornBus = bus(0);
    // room: a short feedback delay pair for a big-hall feel
    const verb = ctx.createConvolver(); verb.buffer = this.impulse(2.6); const vg = ctx.createGain(); vg.gain.value = 0.32; verb.connect(vg); vg.connect(this.out);
    for (const b of [this.pipeBus, this.drumBus, this.strBus, this.hornBus]) b.connect(verb);
    this.noise = this.noiseBuffer();
    this.startDrones();
    this.beat = 0; this.next = ctx.currentTime + 0.2; this.noteIdx = 0; this.noteBeat = 0;
    this.timer = setInterval(() => this.schedule(), 40);
  }
  impulse(sec) {
    const c = this.ctx, n = c.sampleRate * sec, b = c.createBuffer(2, n, c.sampleRate);
    for (let ch = 0; ch < 2; ch++) { const d = b.getChannelData(ch); for (let i = 0; i < n; i++) d[i] = (Math.random() * 2 - 1) * Math.pow(1 - i / n, 2.6); }
    return b;
  }
  noiseBuffer() { const c = this.ctx, b = c.createBuffer(1, c.sampleRate, c.sampleRate), d = b.getChannelData(0); for (let i = 0; i < d.length; i++) d[i] = Math.random() * 2 - 1; return b; }
  startDrones() {
    const c = this.ctx;
    const lp = c.createBiquadFilter(); lp.type = 'lowpass'; lp.frequency.value = 1400; lp.Q.value = 0.7; lp.connect(this.droneBus);
    for (const [f, g] of [[110, 0.05], [220, 0.035], [220.6, 0.035], [330, 0.012]]) {
      const o = c.createOscillator(); o.type = 'sawtooth'; o.frequency.value = f;
      const gn = c.createGain(); gn.gain.value = g; o.connect(gn); gn.connect(lp); o.start();
    }
  }
  setPlace(id) { this.place = id; this.mood = MOODS[id] || MOODS.home; }
  setIntensity(x) { this.target = x; }
  cue(name) {
    if (!this.ctx) return;
    const t = this.ctx.currentTime;
    if (name === 'charge' || name === 'arrive') this.roll(t, 2.2, 0.5);
    if (name === 'victory' || name === 'renew') { this.chord(t, CHORDS[0], 5, 0.12); this.roll(t, 1.5, 0.4); }
    if (name === 'portal') this.whoosh(t);
  }
  stop() { clearInterval(this.timer); this.out?.disconnect(); }

  // ---- voices
  pipe(t, f, dur, vel) {
    const c = this.ctx, o = c.createOscillator(), o2 = c.createOscillator(); o.type = 'sawtooth'; o2.type = 'square';
    o.frequency.setValueAtTime(f, t); o2.frequency.setValueAtTime(f * 1.003, t);
    const bp = c.createBiquadFilter(); bp.type = 'peaking'; bp.frequency.value = 1250; bp.gain.value = 9; bp.Q.value = 1.4;
    const bp2 = c.createBiquadFilter(); bp2.type = 'peaking'; bp2.frequency.value = 2900; bp2.gain.value = 6; bp2.Q.value = 2;
    const lp = c.createBiquadFilter(); lp.type = 'lowpass'; lp.frequency.value = 5200;
    const g = c.createGain(); g.gain.setValueAtTime(0.0001, t); g.gain.linearRampToValueAtTime(0.06 * vel, t + 0.012); g.gain.setValueAtTime(0.06 * vel, t + dur - 0.015); g.gain.linearRampToValueAtTime(0.0001, t + dur);
    const og = c.createGain(); og.gain.value = 0.35; o2.connect(og);
    o.connect(bp); og.connect(bp); bp.connect(bp2); bp2.connect(lp); lp.connect(g); g.connect(this.pipeBus);
    o.start(t); o2.start(t); o.stop(t + dur + 0.02); o2.stop(t + dur + 0.02);
  }
  horn(t, f, dur, vel) {
    const c = this.ctx, g = c.createGain(), lp = c.createBiquadFilter(); lp.type = 'lowpass'; lp.frequency.setValueAtTime(500, t); lp.frequency.linearRampToValueAtTime(1500, t + 0.15); lp.Q.value = 1;
    g.gain.setValueAtTime(0.0001, t); g.gain.linearRampToValueAtTime(0.05 * vel, t + 0.08); g.gain.setValueAtTime(0.05 * vel, t + dur * 0.8); g.gain.linearRampToValueAtTime(0.0001, t + dur);
    for (const d of [0.997, 1.003]) { const o = c.createOscillator(); o.type = 'sawtooth'; o.frequency.value = f / 2 * d; o.connect(lp); o.start(t); o.stop(t + dur + 0.05); }
    lp.connect(g); g.connect(this.hornBus);
  }
  chord(t, fs, dur, vel) {
    const c = this.ctx, lp = c.createBiquadFilter(); lp.type = 'lowpass'; lp.frequency.value = 900; lp.connect(this.strBus);
    const g = c.createGain(); g.gain.setValueAtTime(0.0001, t); g.gain.linearRampToValueAtTime(vel, t + dur * 0.35); g.gain.linearRampToValueAtTime(0.0001, t + dur); g.connect(lp);
    for (const f of fs) for (const d of [0.996, 1.004, 2.001]) { const o = c.createOscillator(); o.type = 'sawtooth'; o.frequency.value = f * d; const og = c.createGain(); og.gain.value = d > 2 ? 0.25 : 0.5; o.connect(og); og.connect(g); o.start(t); o.stop(t + dur + 0.05); }
  }
  snare(t, vel) {
    const c = this.ctx, s = c.createBufferSource(); s.buffer = this.noise;
    const hp = c.createBiquadFilter(); hp.type = 'bandpass'; hp.frequency.value = 3200; hp.Q.value = 0.6;
    const g = c.createGain(); g.gain.setValueAtTime(0.22 * vel, t); g.gain.exponentialRampToValueAtTime(0.001, t + 0.09);
    s.connect(hp); hp.connect(g); g.connect(this.drumBus); s.start(t, Math.random() * 0.5); s.stop(t + 0.1);
  }
  bass(t, vel, f = 58) {
    const c = this.ctx, o = c.createOscillator(); o.type = 'sine';
    o.frequency.setValueAtTime(f * 1.8, t); o.frequency.exponentialRampToValueAtTime(f, t + 0.08);
    const g = c.createGain(); g.gain.setValueAtTime(0.5 * vel, t); g.gain.exponentialRampToValueAtTime(0.001, t + 0.55);
    o.connect(g); g.connect(this.drumBus); o.start(t); o.stop(t + 0.6);
  }
  roll(t, dur, vel) { for (let x = 0; x < dur; x += 0.045) this.snare(t + x, vel * (0.3 + 0.7 * x / dur)); this.bass(t + dur, 1); }
  whoosh(t) {
    const c = this.ctx, s = c.createBufferSource(); s.buffer = this.noise; s.loop = true;
    const bp = c.createBiquadFilter(); bp.type = 'bandpass'; bp.Q.value = 2; bp.frequency.setValueAtTime(200, t); bp.frequency.exponentialRampToValueAtTime(3000, t + 1.2);
    const g = c.createGain(); g.gain.setValueAtTime(0.0001, t); g.gain.linearRampToValueAtTime(0.4, t + 0.6); g.gain.linearRampToValueAtTime(0.0001, t + 1.4);
    s.connect(bp); bp.connect(g); g.connect(this.out); s.start(t); s.stop(t + 1.5);
  }

  // ---- sequencer: sixteenths
  schedule() {
    const c = this.ctx, m = this.mood || MOODS.home;
    this.intensity += (this.target - this.intensity) * 0.08;
    const I = this.intensity, now = c.currentTime;
    const lead = m.lead === 'pipes';
    const set = (bus, v) => bus.gain.setTargetAtTime(v, now, 0.6);
    set(this.droneBus, lead ? 0.75 + I * 0.25 : m.tags.includes('drone') ? 0.5 : 0.12);
    set(this.pipeBus, lead ? 0.55 + I * 0.45 : 0);
    set(this.hornBus, lead ? I * 0.35 : 0.5 + I * 0.5);
    set(this.strBus, m.strings * (0.35 + I * 0.65));
    set(this.drumBus, m.drums * (0.15 + I * 0.85));
    const spb = 60 / (m.tempo * (1 + I * 0.06));
    while (this.next < now + 0.18) {
      const t = this.next, b = this.beat, sixteenth = b % 4, beatInBar = ((b / 4) | 0) % 4;
      if (sixteenth === 0 && beatInBar === 0) {
        const bar = ((b / 16) | 0) % CHORDS.length;
        this.chord(t, CHORDS[bar], spb * 4.1, 0.05);
      }
      // melody: advance through TUNE in quarter-beat steps
      if (this.noteBeat <= 0) {
        const [n, beats] = TUNE[this.noteIdx]; const f = NOTE[n], dur = beats * spb;
        const sparse = m.tempo < 80; // the home air plays the tune slow and sparse
        if (!sparse || this.noteIdx % 2 === 0) {
          if (lead) {
            if (beats >= 0.5 && Math.random() < 0.7) this.pipe(t, NOTE.G * 1.0, 0.035, 0.8); // high-G grace note
            this.pipe(t + (beats >= 0.5 ? 0.035 : 0), f, dur - 0.04, 1);
          }
          this.horn(t, f, dur * 0.95, 0.6 + I * 0.4);
        }
        this.noteBeat = beats * 4; this.noteIdx = (this.noteIdx + 1) % TUNE.length;
      }
      this.noteBeat -= 1;
      // drums
      if (m.drums > 0) {
        if (sixteenth === 0 && (beatInBar % 2 === 0 || I > 0.5)) this.bass(t, 0.6 + I * 0.4);
        if (m.tags.includes('galloping drums') && (sixteenth === 0 || sixteenth === 3 || sixteenth === 2) && I > 0.25) this.bass(t, 0.35, 70);
        if (I > 0.2 && (sixteenth === 0 && beatInBar % 2 === 1)) this.snare(t, 0.9);
        if (I > 0.45 && (sixteenth === 2 || (sixteenth === 3 && Math.random() < 0.5))) this.snare(t, 0.45);
        if (I > 0.75 && sixteenth % 1 === 0 && Math.random() < 0.6) this.snare(t + spb / 8, 0.3);
      }
      this.beat++; this.next += spb / 4;
    }
  }
}

export class MusicDirector {
  constructor() { this.band = new Band(); this.provider = this.band; this.place = 'home'; this.intensity = 0; this.enabled = true; }
  attach(ctx, destination) {
    this.ctx = ctx; this.dest = ctx.createGain(); this.dest.connect(destination);
    this.provider.start({ ctx, destination: this.dest });
    this.provider.setPlace(this.place, MOODS[this.place]);
  }
  register(provider) {
    if (this.provider) this.provider.stop();
    this.provider = provider || (this.band = new Band());
    if (this.ctx) { this.provider.start({ ctx: this.ctx, destination: this.dest }); this.provider.setPlace(this.place, MOODS[this.place]); }
    return true;
  }
  setPlace(id) { this.place = id; this.provider?.setPlace?.(id, MOODS[id]); this.emit('place', { place: id }); }
  setIntensity(x) { this.intensity = x; this.provider?.setIntensity?.(x); }
  cue(name, data = {}) { this.provider?.cue?.(name, data); this.emit(name, data); }
  setEnabled(on) { this.enabled = on; if (this.dest) this.dest.gain.setTargetAtTime(on ? 1 : 0, this.ctx.currentTime, 0.3); }
  emit(type, data) { try { window.dispatchEvent(new CustomEvent('elsewhere-music', { detail: { type, ...data } })); } catch (e) { /* no DOM */ } }
}
