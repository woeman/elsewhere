// Music and sound for the Pale, made live with Web Audio (no samples, nothing to download).
//
// Will, 19 Dec 2026: "really intense liquid drum and bass... and we alternate between that and
// progressive metal... I want heavy distortion and insane guitar solos when we're skiing or
// snowboarding."
//
// Styles:
//   ufo   - liquid DnB, chilled: pads, sub, soft breaks, keys and a vocal pad (174 bpm)
//   dnb   - liquid DnB, full tilt: rolling breaks, reese bass, euphoric pads (174 bpm)
//   metal - progressive metal in 7/8: down-tuned distorted rhythm guitars doubled left and right,
//           djent-style kick unison, half-time snare, and a shred lead (150 bpm)
// While riding, dnb and metal alternate every 16 bars; an avalanche forces metal.
//
// Cadence hook: put rendered tracks in cadence/ and list them in cadence/manifest.json
// (see cadence/README.md). If the manifest has tracks, they play instead of the synth, chosen by
// the same director (style per scene), with crossfades. Or call window.ElsewhereMusic.use(manifest).

const A4 = 440;
const mtof = (m) => A4 * Math.pow(2, (m - 69) / 12);

export class PaleMusic {
  constructor() {
    this.ctx = null;
    this.enabled = true;
    this.volume = 0.8;
    this.scene = { mode: 'title', speed: 0, air: false, avalanche: false, hype: 0 };
    this.style = 'ufo';
    this.bar = 0;            // bar counter within the current section
    this.sectionBars = 16;
    this.listeners = [];
    this.external = null;
  }

  onChange(fn) { this.listeners.push(fn); }
  emit() { for (const f of this.listeners) f(this.style, this.external ? 'cadence' : 'synth'); }

  async start() {
    if (this.ctx) { this.ctx.resume(); return; }
    const ctx = this.ctx = new (window.AudioContext || window.webkitAudioContext)();
    this.master = ctx.createGain();
    this.master.gain.value = this.volume;
    const comp = ctx.createDynamicsCompressor();
    comp.threshold.value = -14; comp.knee.value = 8; comp.ratio.value = 4; comp.attack.value = 0.004; comp.release.value = 0.18;
    const limiter = ctx.createDynamicsCompressor();
    limiter.threshold.value = -2; limiter.knee.value = 0; limiter.ratio.value = 20; limiter.attack.value = 0.001; limiter.release.value = 0.05;
    this.master.connect(comp).connect(limiter).connect(ctx.destination);

    this.musicBus = ctx.createGain(); this.musicBus.connect(this.master);
    this.sfxBus = ctx.createGain(); this.sfxBus.gain.value = 0.9; this.sfxBus.connect(this.master);

    // Reverb: generated impulse (a cold, big hall).
    this.reverb = ctx.createConvolver();
    this.reverb.buffer = this._impulse(3.2, 2.4);
    this.revSend = ctx.createGain(); this.revSend.gain.value = 0.5;
    this.revSend.connect(this.reverb).connect(this.musicBus);

    this.noiseBuf = this._noise(2);
    this.drums = this._bus(0.9);
    this.bass = this._bus(0.8);
    this.keys = this._bus(0.55);
    this.gtr = this._bus(0.5);
    this.lead = this._bus(0.62);

    this._makeAmps();
    this._makeLead();

    this.nextTime = ctx.currentTime + 0.12;
    this.step = 0;
    this._newBar();
    this.timer = setInterval(() => this._tick(), 25);

    // Cadence: look for rendered tracks beside the page.
    try {
      const r = await fetch('cadence/manifest.json', { cache: 'no-store' });
      if (r.ok) { const m = await r.json(); if (m && m.tracks && m.tracks.length) this.use(m, 'cadence/'); }
    } catch (e) { /* no manifest: synth it is */ }
    window.ElsewhereMusic = { use: (m, base = '') => this.use(m, base), music: this };
    this.emit();
  }

  setEnabled(on) {
    this.enabled = on;
    if (this.master) this.master.gain.setTargetAtTime(on ? this.volume : 0, this.ctx.currentTime, 0.1);
  }

  setVolume(v) { this.volume = v; if (this.master && this.enabled) this.master.gain.setTargetAtTime(v, this.ctx.currentTime, 0.05); }

  // Called every frame by the game.
  setScene(s) { Object.assign(this.scene, s); if (this.external) this._externalPick(); }

  // ---- Cadence / external tracks ----------------------------------------------

  use(manifest, base = '') {
    const ctx = this.ctx;
    this.external = { tracks: {}, current: null, style: null };
    for (const t of manifest.tracks) {
      const el = new Audio(base + t.file);
      el.loop = true; el.crossOrigin = 'anonymous';
      const src = ctx.createMediaElementSource(el);
      const g = ctx.createGain(); g.gain.value = 0;
      src.connect(g).connect(this.musicBus);
      (this.external.tracks[t.style] ||= []).push({ el, g, meta: t });
    }
    // Silence the synth parts.
    for (const b of [this.drums, this.bass, this.keys, this.gtr, this.lead]) b.gain.value = 0;
    this._externalPick(true);
    this.emit();
  }

  _externalPick(force) {
    const want = this._wantStyle();
    const X = this.external;
    if (!force && X.style === want) return;
    const list = X.tracks[want] || X.tracks.dnb || Object.values(X.tracks)[0];
    if (!list) return;
    const next = list[Math.floor(Math.random() * list.length)];
    const now = this.ctx.currentTime;
    if (X.current && X.current !== next) { X.current.g.gain.setTargetAtTime(0, now, 0.8); const old = X.current; setTimeout(() => old.el.pause(), 4000); }
    next.el.play().catch(() => {});
    next.g.gain.setTargetAtTime(1, now, 0.8);
    X.current = next; X.style = want;
    this.style = want; this.emit();
  }

  // ---- Director -----------------------------------------------------------------

  _wantStyle() {
    const s = this.scene;
    if (s.mode !== 'ride') return 'ufo';
    if (s.avalanche) return 'metal';
    return this.rideStyle || 'metal';
  }

  _newBar() {
    const s = this.scene;
    const prev = this.style;
    if (s.mode === 'ride') {
      if (!this.rideStyle) { this.rideStyle = 'metal'; this.bar = 0; }
      if (this.bar >= this.sectionBars) { this.rideStyle = this.rideStyle === 'metal' ? 'dnb' : 'metal'; this.bar = 0; }
    } else {
      this.rideStyle = null;
    }
    const want = this._wantStyle();
    if (want !== prev) { this.bar = 0; this.style = want; this.emit(); this.changed = true; } else this.changed = false;
    // Which bar of the section this is, and whether the next bar is a change (for fills).
    this.bpm = this.style === 'metal' ? 150 : 174;
    this.steps = this.style === 'metal' ? 14 : 16;
    this.stepDur = 60 / this.bpm / 4;
    const lastOfSection = s.mode === 'ride' && !s.avalanche && this.bar === this.sectionBars - 1;
    this.fill = lastOfSection || (this.bar % 8 === 7);
    this.riser = lastOfSection;
  }

  _tick() {
    if (!this.ctx || this.external) return;
    const ctx = this.ctx;
    while (this.nextTime < ctx.currentTime + 0.15) {
      if (this.step === 0 && this.barStart !== this.nextTime) { this.barStart = this.nextTime; this._barStart(this.nextTime); }
      this._playStep(this.step, this.nextTime);
      this.nextTime += this.stepDur;
      this.step++;
      if (this.step >= this.steps) { this.step = 0; this.bar++; this._newBar(); }
    }
  }

  _barStart(t) {
    if (this.changed || this.bar === 0) this.crash(t, 0.8);
    if (this.riser) this.riserFx(t, this.steps * this.stepDur);
    if (this.style === 'metal') this._planSolo(t);
  }

  _playStep(i, t) {
    if (this.style === 'metal') this._metalStep(i, t);
    else this._dnbStep(i, t, this.style === 'ufo');
  }

  // ---- Liquid DnB -------------------------------------------------------------

  _dnbStep(i, t, chill) {
    const bar = this.bar;
    const chord = DNB_CHORDS[bar % 4];
    const sd = this.stepDur;
    const hype = this.scene.hype || 0;
    const v = chill ? 0.55 : 1;
    // Drums: classic two-step, with ghost notes and rolling variations.
    const pat = this.fill ? DNB_FILL : (bar % 4 === 3 ? DNB_B : DNB_A);
    const c = pat[i];
    if (!chill || bar % 2 === 0 || i < 12) {
      if (c.includes('K')) this.kick(t, 0.95 * v, 'dnb');
      if (c.includes('S')) this.snare(t, 0.85 * v, 'dnb');
      if (c.includes('g')) this.snare(t, 0.25 * v, 'ghost');
      if (c.includes('r')) this.snare(t, 0.35 + (i / 16) * 0.5, 'roll');
    }
    if (!chill || i % 2 === 0) this.hat(t, (i % 4 === 2 ? 0.5 : 0.28) * v * (chill ? 0.8 : 1), i % 8 === 6 && !chill);
    if (!chill && i % 2 === 1) this.hat(t + sd * 0.5, 0.12, false);
    if (!chill && i === 0 && bar % 4 === 0) this.ride(t, 0.25);
    if (!chill && (i === 2 || i === 10) && hype > 0.5) this.ride(t, 0.2);

    // Pads: whole-bar chords.
    if (i === 0) this.pad(t, chord.pad, this.steps * sd * 1.02, chill ? 0.16 : 0.2);
    // Sub bass + reese: rolling pattern on the root.
    const bp = chill ? SUB_CHILL : SUB_ROLL;
    if (bp[i]) {
      const dur = bp[i] * sd;
      this.sub(t, mtof(chord.bass), dur * 0.95, chill ? 0.6 : 0.8);
      if (!chill) this.reese(t, mtof(chord.bass + 12), dur * 0.95, 0.24 + hype * 0.12);
    }
    // Keys: offbeat stabs (liquid piano), and an arp when chilled.
    if (!chill && (i === 3 || i === 6 || i === 11 || i === 14)) this.stab(t, chord.pad.map((n) => n + 12), sd * 1.6, 0.11);
    if (chill && i % 2 === 0) this.bell(t, mtof(chord.pad[(i / 2 + bar) % chord.pad.length] + 12), sd * 3, 0.07);
    // Vocal pad: a long "ooh" on the chord's top note.
    if (i === 0 && bar % 2 === 0) this.vox(t, mtof(chord.pad[chord.pad.length - 1] + (bar % 4 === 2 ? 2 : 0)), sd * 30, chill ? 0.07 : 0.09);
  }

  // ---- Progressive metal (7/8) -------------------------------------------------

  _metalStep(i, t) {
    const bar = this.bar;
    const sd = this.stepDur;
    const riff = METAL_RIFFS[Math.floor(bar / 4) % METAL_RIFFS.length];
    const root = METAL_ROOTS[bar % 4];
    const ch = riff[i];
    const avalanche = this.scene.avalanche;
    // Rhythm guitars + bass, doubled L/R.
    if (ch === 'x') { this.chug(t, METAL_LOW + root, sd * 0.9, true); this.bassGtr(t, METAL_LOW + root - 12, sd * 0.9); }
    else if (ch === 'X') { const len = this._sustain(riff, i) * sd; this.chug(t, METAL_LOW + root + 5, len, false); this.bassGtr(t, METAL_LOW + root + 5 - 12, len); }
    else if (ch === 'O') { const len = this._sustain(riff, i) * sd; this.chug(t, METAL_LOW + root + 7, len, false); this.bassGtr(t, METAL_LOW + root + 7 - 12, len); }
    else if (ch === 'Z') { const len = this._sustain(riff, i) * sd; this.chug(t, METAL_LOW + root + 1, len, false); this.bassGtr(t, METAL_LOW + root + 1 - 12, len); }
    // Drums: kick in unison with every chug; half-time snare on 8; china/crash on accents.
    if (ch === 'x' || ch === 'X' || ch === 'O' || ch === 'Z') this.kick(t, 0.9, 'metal');
    if (avalanche || bar % 8 >= 6) { // double bass blast
      this.kick(t + sd * 0.5, 0.65, 'metal');
      if (ch === '.') this.kick(t, 0.7, 'metal');
    }
    if (this.fill && i >= 10) this.snare(t, 0.4 + (i - 10) * 0.15, 'metal');
    else if (avalanche ? (i % 2 === 1) : i === 8) this.snare(t, 1.0, 'metal');
    if (ch === 'X' || ch === 'O' || ch === 'Z') this.china(t, 0.35);
    // Polymeter hats: groups of four against seven.
    if (i % 2 === 0) this.hat(t, ((this.bar * 14 + i) % 8 === 0) ? 0.45 : 0.22, false);
    if (i === 0 && bar % 2 === 0) this.ride(t, 0.3);
  }

  _sustain(riff, i) { let n = 1; while (i + n < riff.length && riff[i + n] === '-') n++; return n; }

  // Plan a bar of solo: Will wants "insane guitar solos". The lead comes in after the first
  // four bars of each metal section, and goes faster with speed, air and tricks.
  _planSolo(t0) {
    const bar = this.bar;
    const s = this.scene;
    const soloOn = this.scene.mode === 'ride' && (bar >= 4 || s.air || s.avalanche);
    if (!soloOn) { this._leadGate(t0, 0); return; }
    const sd = this.stepDur;
    const hype = Math.min(1, (s.speed || 0) / 30 * 0.6 + (s.air ? 0.4 : 0) + (s.hype || 0) * 0.5 + (s.avalanche ? 0.5 : 0));
    const notes = [];
    // Two halves of 7 sixteenths each.
    for (let half = 0; half < 2; half++) {
      const start = t0 + half * 7 * sd;
      const roll = Math.random();
      const tech = hype > 0.75 ? (roll < 0.35 ? 'sweep' : roll < 0.65 ? 'run' : roll < 0.85 ? 'tap' : 'bend')
        : hype > 0.4 ? (roll < 0.35 ? 'run' : roll < 0.55 ? 'trill' : roll < 0.75 ? 'tap' : 'bend')
        : (roll < 0.45 ? 'bend' : roll < 0.75 ? 'melody' : 'run');
      this._phrase(tech, start, 7 * sd, notes, bar, half);
    }
    for (const n of notes) this._leadNote(n);
  }

  _phrase(tech, t, len, out, bar, half) {
    const sc = SOLO_SCALE;
    const root = METAL_ROOTS[bar % 4];
    const fast = this.stepDur / 2;             // 32nd notes
    const sext = this.stepDur / 3;             // sixteenth-note sextuplets
    const pick = (lo, hi) => lo + Math.floor(Math.random() * (hi - lo + 1));
    let idx = pick(7, 11);
    const note = (k) => 76 + sc[((k % 7) + 7) % 7] + 12 * Math.floor(k / 7) - 12;
    if (tech === 'run') {
      const n = Math.floor(len / fast);
      const dir = Math.random() < 0.5 ? 1 : -1;
      for (let i = 0; i < n; i++) {
        // Groups of four that step: 1234 2345 3456...
        const k = idx + dir * (Math.floor(i / 4) + (i % 4));
        out.push({ t: t + i * fast, m: note(k), d: fast * 0.95 });
      }
    } else if (tech === 'sweep') {
      const tri = [0, 2, 4, 7, 9, 11, 14];
      const seq = tri.concat(tri.slice(0, -1).reverse());
      const n = Math.floor(len / sext);
      const base = 7 + (root === 1 ? 1 : 0);
      for (let i = 0; i < n; i++) out.push({ t: t + i * sext, m: note(base + seq[i % seq.length]), d: sext * 0.95 });
    } else if (tech === 'tap') {
      const n = Math.floor(len / sext);
      for (let i = 0; i < n; i++) {
        const grp = Math.floor(i / 6);
        const pat = [idx + 7 + grp, idx + 2 + grp, idx + grp];
        out.push({ t: t + i * sext, m: note(pat[i % 3]), d: sext * 0.9 });
      }
    } else if (tech === 'trill') {
      const n = Math.floor(len / fast);
      for (let i = 0; i < n; i++) out.push({ t: t + i * fast, m: note(idx + (i % 2)), d: fast * 0.95 });
    } else if (tech === 'bend') {
      // Pick-up notes, then a big bend held with wide vibrato.
      out.push({ t, m: note(idx - 2), d: this.stepDur * 0.9 });
      out.push({ t: t + this.stepDur, m: note(idx - 1), d: this.stepDur * 0.9 });
      out.push({ t: t + this.stepDur * 2, m: note(idx), d: len - this.stepDur * 2, bend: 2, vib: 1 });
    } else { // melody: slower, singing notes
      let tt = t;
      const lens = [2, 1, 1, 3];
      for (const L of lens) { out.push({ t: tt, m: note(idx), d: L * this.stepDur * 0.95, vib: L > 2 ? 1 : 0.3 }); idx += pick(-2, 2); tt += L * this.stepDur; }
    }
  }

  // ---- Instruments ---------------------------------------------------------------

  _bus(g) { const b = this.ctx.createGain(); b.gain.value = g; b.connect(this.musicBus); return b; }

  _noise(sec) {
    const ctx = this.ctx;
    const b = ctx.createBuffer(1, ctx.sampleRate * sec, ctx.sampleRate);
    const d = b.getChannelData(0);
    for (let i = 0; i < d.length; i++) d[i] = Math.random() * 2 - 1;
    return b;
  }

  _impulse(sec, decay) {
    const ctx = this.ctx;
    const len = ctx.sampleRate * sec;
    const b = ctx.createBuffer(2, len, ctx.sampleRate);
    for (let c = 0; c < 2; c++) {
      const d = b.getChannelData(c);
      for (let i = 0; i < len; i++) d[i] = (Math.random() * 2 - 1) * Math.pow(1 - i / len, decay);
    }
    return b;
  }

  _shaper(amount) {
    const n = 2048, curve = new Float32Array(n);
    for (let i = 0; i < n; i++) {
      const x = (i / (n - 1)) * 2 - 1;
      curve[i] = Math.tanh(x * amount) / Math.tanh(amount);
    }
    const s = this.ctx.createWaveShaper();
    s.curve = curve; s.oversample = '4x';
    return s;
  }

  _env(g, t, a, peak, d, sustain = 0, rel = 0.05, dur = 0) {
    g.gain.setValueAtTime(0, t);
    g.gain.linearRampToValueAtTime(peak, t + a);
    if (dur) {
      g.gain.setTargetAtTime(sustain * peak, t + a, d / 3);
      g.gain.setValueAtTime(sustain * peak, t + dur);
      g.gain.linearRampToValueAtTime(0, t + dur + rel);
    } else {
      g.gain.exponentialRampToValueAtTime(0.0001, t + a + d);
    }
  }

  _noiseSrc(t, dur) {
    const s = this.ctx.createBufferSource();
    s.buffer = this.noiseBuf;
    s.start(t, Math.random() * 1.5);
    s.stop(t + dur + 0.05);
    return s;
  }

  kick(t, v, kind) {
    const ctx = this.ctx;
    // Let the sky pulse on the kick (the aurora breathes with the music).
    setTimeout(() => { this.pulse = Math.max(this.pulse || 0, v); }, Math.max(0, (t - ctx.currentTime) * 1000));
    const o = ctx.createOscillator(), g = ctx.createGain();
    o.type = 'sine';
    const top = kind === 'metal' ? 130 : 165;
    o.frequency.setValueAtTime(top, t);
    o.frequency.exponentialRampToValueAtTime(kind === 'metal' ? 52 : 46, t + 0.07);
    this._env(g, t, 0.002, v, kind === 'metal' ? 0.22 : 0.38);
    o.connect(g).connect(this.drums);
    o.start(t); o.stop(t + 0.45);
    // Beater click.
    const n = this._noiseSrc(t, 0.02), f = ctx.createBiquadFilter(), ng = ctx.createGain();
    f.type = 'highpass'; f.frequency.value = kind === 'metal' ? 2500 : 3500;
    this._env(ng, t, 0.001, v * (kind === 'metal' ? 0.5 : 0.25), 0.015);
    n.connect(f).connect(ng).connect(this.drums);
  }

  snare(t, v, kind) {
    const ctx = this.ctx;
    const dur = kind === 'ghost' ? 0.06 : kind === 'roll' ? 0.08 : kind === 'metal' ? 0.24 : 0.17;
    const n = this._noiseSrc(t, dur), f = ctx.createBiquadFilter(), g = ctx.createGain();
    f.type = 'bandpass'; f.frequency.value = kind === 'metal' ? 1500 : 2100; f.Q.value = 0.6;
    this._env(g, t, 0.001, v * 0.8, dur);
    n.connect(f).connect(g).connect(this.drums);
    if (kind !== 'ghost') {
      const o = ctx.createOscillator(), og = ctx.createGain();
      o.type = 'triangle'; o.frequency.setValueAtTime(kind === 'metal' ? 175 : 205, t); o.frequency.exponentialRampToValueAtTime(140, t + 0.08);
      this._env(og, t, 0.001, v * 0.6, 0.1);
      o.connect(og).connect(this.drums); o.start(t); o.stop(t + 0.15);
      const s = ctx.createGain(); s.gain.value = kind === 'metal' ? 0.35 : 0.2; g.connect(s).connect(this.revSend);
    }
  }

  hat(t, v, open) {
    const ctx = this.ctx;
    const d = open ? 0.22 : 0.035;
    const n = this._noiseSrc(t, d), f = ctx.createBiquadFilter(), g = ctx.createGain();
    f.type = 'highpass'; f.frequency.value = 7500;
    this._env(g, t, 0.001, v * 0.5, d);
    n.connect(f).connect(g).connect(this.drums);
  }

  ride(t, v) {
    const ctx = this.ctx;
    const g = ctx.createGain(), f = ctx.createBiquadFilter();
    f.type = 'bandpass'; f.frequency.value = 6000; f.Q.value = 1.5;
    for (const r of [1, 1.47, 1.73, 2.13]) {
      const o = ctx.createOscillator(); o.type = 'square'; o.frequency.value = 410 * r;
      o.connect(f); o.start(t); o.stop(t + 1.0);
    }
    this._env(g, t, 0.001, v * 0.18, 0.9);
    f.connect(g).connect(this.drums);
  }

  crash(t, v) {
    const ctx = this.ctx;
    const n = this._noiseSrc(t, 1.8), f = ctx.createBiquadFilter(), g = ctx.createGain();
    f.type = 'highpass'; f.frequency.value = 4000;
    this._env(g, t, 0.002, v * 0.35, 1.7);
    n.connect(f).connect(g).connect(this.drums);
    const s = ctx.createGain(); s.gain.value = 0.3; g.connect(s).connect(this.revSend);
  }

  china(t, v) {
    const ctx = this.ctx;
    const n = this._noiseSrc(t, 0.7), f = ctx.createBiquadFilter(), g = ctx.createGain(), sh = this._shaper(3);
    f.type = 'bandpass'; f.frequency.value = 3200; f.Q.value = 2;
    this._env(g, t, 0.001, v * 0.5, 0.6);
    n.connect(f).connect(sh).connect(g).connect(this.drums);
  }

  riserFx(t, len) {
    const ctx = this.ctx;
    const n = this._noiseSrc(t, len), f = ctx.createBiquadFilter(), g = ctx.createGain();
    f.type = 'bandpass'; f.Q.value = 3;
    f.frequency.setValueAtTime(300, t); f.frequency.exponentialRampToValueAtTime(9000, t + len);
    g.gain.setValueAtTime(0.0001, t); g.gain.exponentialRampToValueAtTime(0.3, t + len);
    g.gain.linearRampToValueAtTime(0, t + len + 0.02);
    n.connect(f).connect(g).connect(this.drums);
  }

  sub(t, f, dur, v) {
    const ctx = this.ctx;
    const o = ctx.createOscillator(), g = ctx.createGain();
    o.type = 'sine'; o.frequency.setValueAtTime(f, t);
    this._env(g, t, 0.01, v * 0.7, 0.2, 0.85, 0.06, dur);
    o.connect(g).connect(this.bass); o.start(t); o.stop(t + dur + 0.1);
  }

  reese(t, f, dur, v) {
    const ctx = this.ctx;
    const g = ctx.createGain(), lp = ctx.createBiquadFilter(), sh = this._shaper(2.2);
    lp.type = 'lowpass'; lp.Q.value = 6;
    lp.frequency.setValueAtTime(260, t);
    lp.frequency.linearRampToValueAtTime(900 + Math.random() * 700, t + dur * 0.6);
    lp.frequency.linearRampToValueAtTime(300, t + dur);
    for (const c of [-14, 0, 13]) {
      const o = ctx.createOscillator(); o.type = 'sawtooth'; o.frequency.value = f; o.detune.value = c;
      o.connect(lp); o.start(t); o.stop(t + dur + 0.1);
    }
    this._env(g, t, 0.01, v, 0.1, 0.9, 0.05, dur);
    lp.connect(sh).connect(g).connect(this.bass);
  }

  pad(t, notes, dur, v) {
    const ctx = this.ctx;
    const g = ctx.createGain(), lp = ctx.createBiquadFilter();
    lp.type = 'lowpass'; lp.frequency.value = 1500; lp.Q.value = 0.5;
    notes.forEach((m, i) => {
      for (const c of [-9, 8]) {
        const o = ctx.createOscillator(), p = ctx.createStereoPanner();
        o.type = 'sawtooth'; o.frequency.value = mtof(m); o.detune.value = c;
        p.pan.value = (i / (notes.length - 1) - 0.5) * 1.2 * Math.sign(c);
        o.connect(p).connect(lp); o.start(t); o.stop(t + dur + 1.2);
      }
    });
    g.gain.setValueAtTime(0, t);
    g.gain.linearRampToValueAtTime(v * 0.35, t + 0.35);
    g.gain.setValueAtTime(v * 0.35, t + dur - 0.2);
    g.gain.linearRampToValueAtTime(0, t + dur + 1.0);
    lp.connect(g).connect(this.keys);
    const s = ctx.createGain(); s.gain.value = 0.9; g.connect(s).connect(this.revSend);
  }

  stab(t, notes, dur, v) {
    const ctx = this.ctx;
    const g = ctx.createGain(), lp = ctx.createBiquadFilter();
    lp.type = 'lowpass'; lp.frequency.setValueAtTime(3200, t); lp.frequency.exponentialRampToValueAtTime(700, t + dur);
    for (const m of notes) {
      const o = ctx.createOscillator(), mod = ctx.createOscillator(), mg = ctx.createGain();
      o.type = 'sine'; o.frequency.value = mtof(m);
      mod.frequency.value = mtof(m) * 2; mg.gain.setValueAtTime(mtof(m) * 1.2, t); mg.gain.exponentialRampToValueAtTime(1, t + dur);
      mod.connect(mg).connect(o.frequency);
      o.connect(lp); o.start(t); mod.start(t); o.stop(t + dur + 0.3); mod.stop(t + dur + 0.3);
    }
    this._env(g, t, 0.003, v, dur + 0.25);
    lp.connect(g).connect(this.keys);
    const s = ctx.createGain(); s.gain.value = 0.6; g.connect(s).connect(this.revSend);
  }

  bell(t, f, dur, v) {
    const ctx = this.ctx;
    const o = ctx.createOscillator(), mod = ctx.createOscillator(), mg = ctx.createGain(), g = ctx.createGain();
    o.frequency.value = f; mod.frequency.value = f * 3.5;
    mg.gain.setValueAtTime(f * 2, t); mg.gain.exponentialRampToValueAtTime(1, t + dur);
    mod.connect(mg).connect(o.frequency);
    this._env(g, t, 0.002, v, dur);
    o.connect(g).connect(this.keys);
    const s = ctx.createGain(); s.gain.value = 0.8; g.connect(s).connect(this.revSend);
    o.start(t); mod.start(t); o.stop(t + dur + 0.1); mod.stop(t + dur + 0.1);
  }

  vox(t, f, dur, v) {
    const ctx = this.ctx;
    const o = ctx.createOscillator(), lfo = ctx.createOscillator(), lg = ctx.createGain(), g = ctx.createGain();
    o.type = 'sawtooth'; o.frequency.value = f;
    lfo.frequency.value = 5.2; lg.gain.value = 9; lfo.connect(lg).connect(o.detune);
    const out = ctx.createGain(); out.gain.value = 1;
    for (const [ff, q, a] of [[730, 9, 1], [1090, 10, 0.6], [2440, 12, 0.25]]) {
      const bp = ctx.createBiquadFilter(), bg = ctx.createGain();
      bp.type = 'bandpass'; bp.frequency.value = ff; bp.Q.value = q; bg.gain.value = a;
      o.connect(bp).connect(bg).connect(out);
    }
    g.gain.setValueAtTime(0, t); g.gain.linearRampToValueAtTime(v, t + 0.8);
    g.gain.setValueAtTime(v, t + dur * 0.7); g.gain.linearRampToValueAtTime(0, t + dur);
    out.connect(g).connect(this.keys);
    const s = ctx.createGain(); s.gain.value = 1.2; g.connect(s).connect(this.revSend);
    o.start(t); lfo.start(t); o.stop(t + dur + 0.1); lfo.stop(t + dur + 0.1);
  }

  // Two amp chains (left and right) for doubled rhythm guitars: heavy distortion and a cab.
  _makeAmps() {
    const ctx = this.ctx;
    this.amps = [-0.75, 0.75].map((pan) => {
      const input = ctx.createGain(); input.gain.value = 1;
      const hp = ctx.createBiquadFilter(); hp.type = 'highpass'; hp.frequency.value = 95;
      const tight = ctx.createBiquadFilter(); tight.type = 'peaking'; tight.frequency.value = 720; tight.gain.value = 4; tight.Q.value = 0.8;
      const pre = ctx.createGain(); pre.gain.value = 22;
      const sh = this._shaper(6);
      const scoop = ctx.createBiquadFilter(); scoop.type = 'peaking'; scoop.frequency.value = 500; scoop.gain.value = -5; scoop.Q.value = 0.9;
      const pres = ctx.createBiquadFilter(); pres.type = 'peaking'; pres.frequency.value = 2600; pres.gain.value = 4; pres.Q.value = 1.1;
      const cab = ctx.createBiquadFilter(); cab.type = 'lowpass'; cab.frequency.value = 5200; cab.Q.value = 0.9;
      const cab2 = ctx.createBiquadFilter(); cab2.type = 'lowpass'; cab2.frequency.value = 7500;
      const out = ctx.createGain(); out.gain.value = 0.11;
      const p = ctx.createStereoPanner(); p.pan.value = pan;
      input.connect(hp).connect(tight).connect(pre).connect(sh).connect(scoop).connect(pres).connect(cab).connect(cab2).connect(out).connect(p).connect(this.gtr);
      return input;
    });
  }

  chug(t, m, dur, mute) {
    const ctx = this.ctx;
    const intervals = mute ? [0, 7] : [0, 7, 12];
    this.amps.forEach((amp, side) => {
      const g = ctx.createGain(), lp = ctx.createBiquadFilter();
      lp.type = 'lowpass'; lp.frequency.value = mute ? 1100 : 5000;
      const tt = t + side * 0.006; // the two takes are never quite together
      for (const iv of intervals) {
        const o = ctx.createOscillator(); o.type = 'sawtooth';
        o.frequency.value = mtof(m + iv); o.detune.value = side ? 6 : -5;
        o.connect(lp); o.start(tt); o.stop(tt + dur + 0.1);
      }
      if (mute) this._env(g, tt, 0.002, 0.9, Math.min(0.14, dur));
      else this._env(g, tt, 0.002, 0.8, 0.25, 0.75, 0.05, dur);
      lp.connect(g).connect(amp);
    });
  }

  bassGtr(t, m, dur) {
    const ctx = this.ctx;
    const o = ctx.createOscillator(), o2 = ctx.createOscillator(), lp = ctx.createBiquadFilter(), g = ctx.createGain(), sh = this._shaper(1.8);
    o.type = 'sawtooth'; o2.type = 'square'; o.frequency.value = mtof(m); o2.frequency.value = mtof(m);
    lp.type = 'lowpass'; lp.frequency.value = 800;
    this._env(g, t, 0.003, 0.5, 0.2, 0.7, 0.04, dur * 0.95);
    o.connect(lp); o2.connect(lp); lp.connect(sh).connect(g).connect(this.bass);
    o.start(t); o2.start(t); o.stop(t + dur + 0.1); o2.stop(t + dur + 0.1);
  }

  // The lead: always-running oscillators, gated and slid for legato shred.
  _makeLead() {
    const ctx = this.ctx;
    const o1 = ctx.createOscillator(), o2 = ctx.createOscillator();
    o1.type = 'sawtooth'; o2.type = 'square'; o2.detune.value = 7;
    const vib = ctx.createOscillator(), vibG = ctx.createGain();
    vib.frequency.value = 6.2; vibG.gain.value = 0;
    vib.connect(vibG); vibG.connect(o1.detune); vibG.connect(o2.detune);
    const mix = ctx.createGain(); mix.gain.value = 0.5;
    o1.connect(mix); o2.connect(mix);
    const gate = ctx.createGain(); gate.gain.value = 0;
    const hp = ctx.createBiquadFilter(); hp.type = 'highpass'; hp.frequency.value = 300;
    const pre = ctx.createGain(); pre.gain.value = 30;
    const sh = this._shaper(8);
    const mid = ctx.createBiquadFilter(); mid.type = 'peaking'; mid.frequency.value = 1700; mid.gain.value = 7; mid.Q.value = 1;
    const cab = ctx.createBiquadFilter(); cab.type = 'lowpass'; cab.frequency.value = 6000; cab.Q.value = 1.2;
    const out = ctx.createGain(); out.gain.value = 0.085;
    mix.connect(gate).connect(hp).connect(pre).connect(sh).connect(mid).connect(cab).connect(out).connect(this.lead);
    // Delay (dotted eighth) and reverb.
    const dl = ctx.createDelay(1.5); dl.delayTime.value = (60 / 150) * 0.75;
    const fb = ctx.createGain(); fb.gain.value = 0.32;
    const dg = ctx.createGain(); dg.gain.value = 0.35;
    out.connect(dl).connect(fb).connect(dl); dl.connect(dg).connect(this.lead);
    const rs = ctx.createGain(); rs.gain.value = 0.5; out.connect(rs).connect(this.revSend);
    o1.start(); o2.start(); vib.start();
    this.leadNodes = { o1, o2, gate, vibG };
  }

  _leadGate(t, v) { this.leadNodes.gate.gain.setTargetAtTime(v, t, 0.03); }

  _leadNote(n) {
    const { o1, o2, gate, vibG } = this.leadNodes;
    const f = mtof(n.m);
    for (const o of [o1, o2]) {
      o.frequency.setValueAtTime(o.frequency.value || f, n.t);
      o.frequency.exponentialRampToValueAtTime(f, n.t + 0.008);
      if (n.bend) {
        o.frequency.setValueAtTime(f, n.t + 0.06);
        o.frequency.exponentialRampToValueAtTime(f * Math.pow(2, n.bend / 12), n.t + 0.22);
      }
    }
    // Pick attack: a small dip then full gate (legato feel).
    gate.gain.setValueAtTime(0.55, n.t);
    gate.gain.linearRampToValueAtTime(1, n.t + 0.004);
    gate.gain.setValueAtTime(1, n.t + n.d * 0.92);
    vibG.gain.setValueAtTime(0, n.t);
    if (n.vib) vibG.gain.linearRampToValueAtTime(35 * n.vib, n.t + Math.min(0.35, n.d));
  }

  // ---- Sound effects ---------------------------------------------------------------

  sfx(name, v = 1) {
    if (!this.ctx) return;
    const ctx = this.ctx, t = ctx.currentTime;
    const dest = this.sfxBus;
    if (name === 'land' || name === 'thud') {
      const o = ctx.createOscillator(), g = ctx.createGain();
      o.frequency.setValueAtTime(110, t); o.frequency.exponentialRampToValueAtTime(40, t + 0.15);
      this._env(g, t, 0.002, 0.5 * v, 0.2); o.connect(g).connect(dest); o.start(t); o.stop(t + 0.3);
      const n = this._noiseSrc(t, 0.25), f = ctx.createBiquadFilter(), ng = ctx.createGain();
      f.type = 'lowpass'; f.frequency.value = 1800; this._env(ng, t, 0.002, 0.4 * v, 0.22);
      n.connect(f).connect(ng).connect(dest);
    } else if (name === 'crash') {
      const n = this._noiseSrc(t, 0.9), f = ctx.createBiquadFilter(), g = ctx.createGain();
      f.type = 'lowpass'; f.frequency.setValueAtTime(3000, t); f.frequency.exponentialRampToValueAtTime(200, t + 0.8);
      this._env(g, t, 0.002, 0.7, 0.9); n.connect(f).connect(g).connect(dest);
    } else if (name === 'trick') {
      [0, 4, 7, 12].forEach((iv, i) => this._blip(t + i * 0.06, mtof(76 + iv), 0.18, 0.12 * v, dest));
    } else if (name === 'big') {
      [0, 3, 7, 10, 12, 15].forEach((iv, i) => this._blip(t + i * 0.05, mtof(72 + iv), 0.25, 0.12, dest));
    } else if (name === 'beam') {
      const o = ctx.createOscillator(), g = ctx.createGain();
      o.type = 'triangle'; o.frequency.setValueAtTime(300, t); o.frequency.exponentialRampToValueAtTime(1400, t + 1.4);
      const l = ctx.createOscillator(), lg = ctx.createGain(); l.frequency.value = 14; lg.gain.value = 60; l.connect(lg).connect(o.frequency);
      this._env(g, t, 0.05, 0.15, 0.6, 0.8, 0.3, 1.2); o.connect(g).connect(dest); o.start(t); l.start(t); o.stop(t + 1.8); l.stop(t + 1.8);
    } else if (name === 'drop') {
      const n = this._noiseSrc(t, 0.8), f = ctx.createBiquadFilter(), g = ctx.createGain();
      f.type = 'bandpass'; f.Q.value = 2; f.frequency.setValueAtTime(2500, t); f.frequency.exponentialRampToValueAtTime(300, t + 0.8);
      this._env(g, t, 0.01, 0.35, 0.8); n.connect(f).connect(g).connect(dest);
    } else if (name === 'grind') {
      const n = this._noiseSrc(t, 0.12), f = ctx.createBiquadFilter(), g = ctx.createGain();
      f.type = 'bandpass'; f.frequency.value = 3800; f.Q.value = 6; this._env(g, t, 0.002, 0.2 * v, 0.1);
      n.connect(f).connect(g).connect(dest);
    } else if (name === 'turn') {
      [0, 7, 12, 19, 24].forEach((iv, i) => this._blip(t + i * 0.35, mtof(52 + iv), 2.5, 0.08, this.revSend));
    } else if (name === 'wisp') {
      // Each wisp in a chain rings one note higher up a pentatonic run.
      const run = [0, 3, 5, 7, 10, 12, 15];
      this._blip(t, mtof(79 + run[Math.min(6, v | 0)]), 0.4, 0.09, dest);
      this._blip(t, mtof(91 + run[Math.min(6, v | 0)]), 0.3, 0.03, this.revSend);
    } else if (name === 'warn') {
      for (let i = 0; i < 3; i++) this._blip(t + i * 0.22, mtof(64), 0.15, 0.15, dest, 'square');
    }
  }

  _blip(t, f, d, v, dest, type = 'sine') {
    const ctx = this.ctx;
    const o = ctx.createOscillator(), g = ctx.createGain();
    o.type = type; o.frequency.value = f;
    this._env(g, t, 0.003, v, d);
    o.connect(g).connect(dest); o.start(t); o.stop(t + d + 0.05);
  }

  // Continuous beds: wind (speed), carve scrape, saucer hum, avalanche rumble.
  beds() {
    if (this._beds || !this.ctx) return this._beds;
    const ctx = this.ctx;
    const loop = (filterType, freq, q) => {
      const s = ctx.createBufferSource(); s.buffer = this.noiseBuf; s.loop = true;
      const f = ctx.createBiquadFilter(); f.type = filterType; f.frequency.value = freq; f.Q.value = q;
      const g = ctx.createGain(); g.gain.value = 0;
      s.connect(f).connect(g).connect(this.sfxBus); s.start();
      return { f, g };
    };
    const wind = loop('bandpass', 500, 0.7);
    const carve = loop('bandpass', 1400, 1.4);
    const rumble = loop('lowpass', 110, 0.8);
    const hum = ctx.createOscillator(), hum2 = ctx.createOscillator(), hg = ctx.createGain();
    hum.type = 'sawtooth'; hum.frequency.value = 55; hum2.type = 'sine'; hum2.frequency.value = 110.7;
    const hlp = ctx.createBiquadFilter(); hlp.type = 'lowpass'; hlp.frequency.value = 300;
    hg.gain.value = 0; hum.connect(hlp); hum2.connect(hlp); hlp.connect(hg).connect(this.sfxBus); hum.start(); hum2.start();
    this._beds = { wind, carve, rumble, hum: hg };
    return this._beds;
  }

  updateBeds(s) {
    const b = this.beds();
    if (!b) return;
    const t = this.ctx.currentTime;
    b.wind.g.gain.setTargetAtTime(Math.min(0.45, 0.05 + s.speed * 0.011), t, 0.1);
    b.wind.f.frequency.setTargetAtTime(300 + s.speed * 30, t, 0.1);
    b.carve.g.gain.setTargetAtTime(s.carve * Math.min(1, s.speed / 15) * 0.35, t, 0.05);
    b.carve.f.frequency.setTargetAtTime(900 + s.speed * 40, t, 0.1);
    b.rumble.g.gain.setTargetAtTime(s.rumble * 1.4, t, 0.2);
    b.hum.gain.setTargetAtTime(s.hum * 0.12, t, 0.2);
  }
}

// ---- Song data -------------------------------------------------------------------

// Liquid DnB in E minor: Cmaj9 - D6/9 - Bm7 - Em9 (pad voicings in MIDI, bass root).
const DNB_CHORDS = [
  { bass: 36, pad: [52, 55, 59, 62] },
  { bass: 38, pad: [54, 57, 62, 64] },
  { bass: 35, pad: [50, 54, 57, 62] },
  { bass: 40, pad: [55, 59, 62, 66] },
];
// K kick, S snare, g ghost snare, r roll.
const DNB_A = ['K', '', '', '', 'S', '', '', 'g', '', 'g', 'K', '', 'S', '', '', 'g'];
const DNB_B = ['K', '', 'g', '', 'S', '', 'g', 'K', '', 'g', 'K', '', 'S', 'g', '', 'K'];
const DNB_FILL = ['K', '', '', '', 'S', '', '', 'g', '', 'K', '', 'r', 'r', 'r', 'r', 'r'];
// Sub patterns: note lengths in steps (0 = no new note).
const SUB_ROLL = [3, 0, 0, 1, 0, 0, 2, 0, 0, 0, 3, 0, 0, 2, 0, 1];
const SUB_CHILL = [6, 0, 0, 0, 0, 0, 4, 0, 0, 0, 6, 0, 0, 0, 0, 0];

// Prog metal in 7/8 (14 sixteenths). x chug (palm-muted low root), X/O/Z open accents
// (a fourth, a fifth and a flat second above), '-' hold, '.' rest.
const METAL_LOW = 35; // B1, a seven-string's low string
const METAL_RIFFS = [
  'x.xx.X-x.xO--.',
  'xx.x.xZ-xx.X--',
  'x.x.xxX-x.xxO-',
  'xxx.Z--xxx.O--',
];
const METAL_ROOTS = [0, 0, 1, -2]; // B, B, C, A: dark and Phrygian
// Lead scale: B Phrygian dominant (B C D# E F# G A), as semitones from the scale's root.
const SOLO_SCALE = [0, 1, 4, 5, 7, 8, 10].map((n) => n - 5); // offset so note(7..14) sits round B4
