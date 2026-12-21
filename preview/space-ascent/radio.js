// A valve radio in the Rebethan's cockpit. Everything that plays through it, live-composed
// placeholder stations or Cadence's tracks, goes through one chain that makes it sound like a
// worn record on an old set: band-limited, a little wow and flutter, soft saturation, vinyl
// crackle on top, and static and heterodyne whistle between stations.
import { STATIONS, HOME, BAND } from './stations.js';

const mtof = (m) => 440 * Math.pow(2, (m - 69) / 12);
const pick = (a) => a[Math.floor(Math.random() * a.length)];

function noiseBuffer(ctx, secs) {
  const b = ctx.createBuffer(1, ctx.sampleRate * secs, ctx.sampleRate);
  const d = b.getChannelData(0);
  for (let i = 0; i < d.length; i++) d[i] = Math.random() * 2 - 1;
  return b;
}

function crackleBuffer(ctx, secs) {
  const b = ctx.createBuffer(1, ctx.sampleRate * secs, ctx.sampleRate);
  const d = b.getChannelData(0);
  let lp = 0;
  for (let i = 0; i < d.length; i++) {
    lp += (Math.random() * 2 - 1 - lp) * 0.08;
    d[i] = lp * 0.05;
  }
  for (let k = 0; k < secs * 22; k++) { // pops and ticks
    const at = Math.floor(Math.random() * (d.length - 200)), amp = Math.random() < 0.15 ? 0.6 : 0.18 * Math.random();
    const len = 3 + Math.floor(Math.random() * 40);
    for (let j = 0; j < len; j++) d[at + j] += (Math.random() * 2 - 1) * amp * Math.exp(-j / (len * 0.3));
  }
  return b;
}

// ---------- Instruments ----------
class Kit {
  constructor(ctx, out) {
    this.ctx = ctx; this.out = out; this.noise = noiseBuffer(ctx, 2);
  }
  osc(type, f, t, end) { const o = this.ctx.createOscillator(); o.type = type; o.frequency.setValueAtTime(f, t); o.start(t); o.stop(end); return o; }
  gain(v = 0) { const g = this.ctx.createGain(); g.gain.value = v; return g; }
  nz(t, end) { const s = this.ctx.createBufferSource(); s.buffer = this.noise; s.loop = true; s.start(t, Math.random()); s.stop(end); return s; }
  filt(type, f, q = 0.7) { const b = this.ctx.createBiquadFilter(); b.type = type; b.frequency.value = f; b.Q.value = q; return b; }
  adsr(g, t, a, peak, d, sus, dur, rel) {
    g.gain.setValueAtTime(0, t); g.gain.linearRampToValueAtTime(peak, t + a);
    g.gain.setTargetAtTime(sus, t + a, d); g.gain.setTargetAtTime(0, t + dur, rel);
  }
  // Electric piano (FM, Rhodes-like).
  ep(t, m, dur, vel = 1, out = this.out) {
    const f = mtof(m), end = t + dur + 1.5;
    const car = this.osc('sine', f, t, end), mod = this.osc('sine', f, t, end), mg = this.gain();
    mg.gain.setValueAtTime(f * 1.8 * vel, t); mg.gain.setTargetAtTime(f * 0.15, t, 0.25);
    mod.connect(mg).connect(car.frequency);
    const g = this.gain(); this.adsr(g, t, 0.005, 0.16 * vel, 0.6, 0.05 * vel, dur, 0.25);
    const trem = this.osc('sine', 4.8, t, end), tg = this.gain(0.025); trem.connect(tg).connect(g.gain);
    car.connect(g).connect(out);
    const tine = this.osc('sine', f * 7.1, t, t + 0.3), tng = this.gain(); this.adsr(tng, t, 0.002, 0.02 * vel, 0.04, 0, 0.1, 0.05);
    tine.connect(tng).connect(out);
  }
  bass(t, m, dur, vel = 1, out = this.out) {
    const f = mtof(m), end = t + dur + 0.6;
    const a = this.osc('triangle', f, t, end), b = this.osc('sine', f, t, end);
    const lp = this.filt('lowpass', 700); const g = this.gain();
    this.adsr(g, t, 0.008, 0.42 * vel, 0.18, 0.22 * vel, dur, 0.08);
    a.connect(lp); b.connect(lp); lp.connect(g).connect(out);
  }
  brush(t, vel = 1, out = this.out) {
    const n = this.nz(t, t + 0.6), bp = this.filt('bandpass', 3200, 0.6), g = this.gain();
    g.gain.setValueAtTime(0, t); g.gain.linearRampToValueAtTime(0.09 * vel, t + 0.05); g.gain.setTargetAtTime(0, t + 0.06, 0.09);
    n.connect(bp).connect(g).connect(out);
  }
  ride(t, vel = 1, out = this.out) {
    const n = this.nz(t, t + 0.8), hp = this.filt('highpass', 6500), g = this.gain();
    g.gain.setValueAtTime(0.06 * vel, t); g.gain.setTargetAtTime(0, t, 0.16);
    n.connect(hp).connect(g).connect(out);
    const p = this.osc('square', 5100, t, t + 0.4), pg = this.gain(); pg.gain.setValueAtTime(0.006 * vel, t); pg.gain.setTargetAtTime(0, t, 0.08);
    p.connect(pg).connect(out);
  }
  kick(t, vel = 1, out = this.out) {
    const o = this.osc('sine', 110, t, t + 0.5); o.frequency.exponentialRampToValueAtTime(42, t + 0.14);
    const g = this.gain(); g.gain.setValueAtTime(0.55 * vel, t); g.gain.setTargetAtTime(0, t + 0.02, 0.11);
    o.connect(g).connect(out);
  }
  rim(t, vel = 1, out = this.out) {
    const n = this.nz(t, t + 0.12), bp = this.filt('bandpass', 1900, 4), g = this.gain();
    g.gain.setValueAtTime(0.35 * vel, t); g.gain.setTargetAtTime(0, t, 0.018);
    n.connect(bp).connect(g).connect(out);
    const o = this.osc('triangle', 1650, t, t + 0.06), og = this.gain(); og.gain.setValueAtTime(0.08 * vel, t); og.gain.setTargetAtTime(0, t, 0.012);
    o.connect(og).connect(out);
  }
  shaker(t, vel = 1, out = this.out) {
    const n = this.nz(t, t + 0.1), hp = this.filt('highpass', 5200), g = this.gain();
    g.gain.setValueAtTime(0, t); g.gain.linearRampToValueAtTime(0.04 * vel, t + 0.015); g.gain.setTargetAtTime(0, t + 0.02, 0.025);
    n.connect(hp).connect(g).connect(out);
  }
  vibe(t, m, dur, vel = 1, out = this.out) {
    const f = mtof(m), end = t + dur + 2;
    const a = this.osc('sine', f, t, end), b = this.osc('sine', f * 4, t, end), bg = this.gain(0.2);
    const g = this.gain(); this.adsr(g, t, 0.004, 0.12 * vel, 0.9, 0.0, dur, 0.5);
    const trem = this.osc('sine', 5.5, t, end), tg = this.gain(0.04); trem.connect(tg).connect(g.gain);
    a.connect(g); b.connect(bg).connect(g); g.connect(out);
  }
  pad(t, m, dur, vel = 1, out = this.out) {
    const f = mtof(m), end = t + dur + 4;
    const lp = this.filt('lowpass', 900, 0.5), g = this.gain();
    g.gain.setValueAtTime(0, t); g.gain.linearRampToValueAtTime(0.035 * vel, t + dur * 0.4); g.gain.setTargetAtTime(0, t + dur, 1.2);
    for (const c of [-8, 7]) { const o = this.osc('sawtooth', f, t, end); o.detune.value = c; o.connect(lp); }
    lp.connect(g).connect(out);
  }
  bell(t, m, vel = 1, out = this.out) {
    const f = mtof(m);
    for (const [r, a, d] of [[1, 0.09, 1.6], [2.76, 0.04, 0.7], [5.4, 0.02, 0.3]]) {
      const o = this.osc('sine', f * r, t, t + d * 4), g = this.gain();
      g.gain.setValueAtTime(a * vel, t); g.gain.setTargetAtTime(0, t, d); o.connect(g).connect(out);
    }
  }
  pluck(t, m, dur, vel = 1, out = this.out, bright = 2600) {
    const f = mtof(m), end = t + dur + 0.6;
    const o = this.osc('sawtooth', f, t, end), o2 = this.osc('triangle', f * 1.003, t, end);
    const lp = this.filt('lowpass', bright, 1.2); lp.frequency.setValueAtTime(bright, t); lp.frequency.setTargetAtTime(500, t, 0.12);
    const g = this.gain(); this.adsr(g, t, 0.003, 0.1 * vel, 0.2, 0.015 * vel, dur, 0.06);
    o.connect(lp); o2.connect(lp); lp.connect(g).connect(out);
  }
  lead(t, m, dur, vel = 1, out = this.out) { // breathy flute / melodica
    const f = mtof(m), end = t + dur + 0.5;
    const o = this.osc('sawtooth', f, t, end), lp = this.filt('lowpass', 1400, 0.8), g = this.gain();
    const vib = this.osc('sine', 5.2, t, end), vg = this.gain(f * 0.006); vib.connect(vg).connect(o.frequency);
    this.adsr(g, t, 0.06, 0.05 * vel, 0.3, 0.035 * vel, dur, 0.12);
    const n = this.nz(t, end), ng = this.gain(0.004 * vel), bp = this.filt('bandpass', f * 2, 2); n.connect(bp).connect(ng).connect(g);
    o.connect(lp).connect(g).connect(out);
  }
  beep(t, f, dur, out = this.out) {
    const o = this.osc('sine', f, t, t + dur + 0.05), g = this.gain();
    g.gain.setValueAtTime(0, t); g.gain.linearRampToValueAtTime(0.09, t + 0.008); g.gain.setValueAtTime(0.09, t + dur); g.gain.linearRampToValueAtTime(0, t + dur + 0.01);
    o.connect(g).connect(out);
  }
}

// ---------- Station generators ----------
// Each returns { beat (s), swing (0.5 = straight), step(s, t) } where a step is one eighth note.
function jazz(k) {
  const prog = [
    { r: 38, v: [53, 57, 60, 64], s: [62, 64, 65, 67, 69, 72, 74, 76], t: 3 },
    { r: 43, v: [53, 59, 64, 69], s: [67, 69, 71, 74, 76, 79], t: 4 },
    { r: 36, v: [52, 55, 59, 62], s: [64, 67, 69, 71, 74, 76], t: 4 },
    { r: 45, v: [55, 61, 64, 70], s: [64, 67, 69, 70, 73, 76], t: 4 },
    { r: 41, v: [57, 60, 64, 67], s: [65, 67, 69, 72, 74, 76], t: 4 },
    { r: 40, v: [56, 62, 67], s: [64, 67, 68, 71, 74], t: 4 },
    { r: 45, v: [60, 64, 67, 71], s: [69, 71, 72, 74, 76, 79], t: 3 },
    { r: 38, v: [54, 60, 64, 69], s: [66, 69, 71, 74, 76], t: 4 },
  ];
  let last = 74;
  return {
    beat: 60 / 74, swing: 0.64,
    step(s, t) {
      const bar = Math.floor(s / 8), pos = s % 8, c = prog[bar % prog.length], nx = prog[(bar + 1) % prog.length], b = this.beat;
      if (pos % 2 === 0) k.ride(t, 0.8 + Math.random() * 0.3);
      if (pos === 3 || pos === 7) k.ride(t, 0.45);
      if (pos === 2 || pos === 6) k.brush(t, 1);
      if (pos === 0 && bar % 2 === 0) k.kick(t, 0.35);
      if (pos % 2 === 0) {
        const beat = pos / 2;
        const n = [c.r, c.r + 7, c.r + (beat === 2 ? c.t : 10) + (Math.random() < 0.3 ? 12 : 0), nx.r + (Math.random() < 0.5 ? -1 : 1)][beat];
        k.bass(t, n, b * 0.9, 0.9);
      }
      if ((pos === 0 && Math.random() < 0.75) || (pos === 3 && Math.random() < 0.4) || (pos === 5 && Math.random() < 0.3)) {
        const dur = pos === 0 ? b * 1.6 : b * 0.4;
        c.v.forEach((m, i) => k.ep(t + i * 0.012, m, dur, pos === 0 ? 0.8 : 0.6));
      }
      const phrase = bar % 4 < 3;
      if (phrase && Math.random() < 0.34) {
        let m = pick(c.s);
        if (Math.abs(m - last) > 7) m = c.s.reduce((a, x) => (Math.abs(x - last) < Math.abs(a - last) ? x : a), c.s[0]);
        last = m;
        k.vibe(t, m + 12 * (Math.random() < 0.2 ? 1 : 0), b * (Math.random() < 0.5 ? 0.5 : 1), 0.7);
      }
    },
  };
}

function bossa(k) {
  const prog = [
    { r: 45, v: [55, 60, 64, 67] }, { r: 38, v: [54, 60, 64, 69] }, { r: 43, v: [54, 59, 62, 66] }, { r: 36, v: [52, 55, 59, 64] },
    { r: 42, v: [52, 57, 60, 64] }, { r: 47, v: [51, 57, 60, 63] }, { r: 40, v: [55, 59, 62, 66] }, { r: 40, v: [56, 62, 64, 68] },
  ];
  const comp = [[1, 3, 4, 6], [1, 3, 5, 6]];
  const clave = [[0, 3, 6], [2, 4]];
  const mel = [76, 74, 72, 71, 69, 67, 64];
  return {
    beat: 60 / 132, swing: 0.5,
    step(s, t) {
      const bar = Math.floor(s / 8), pos = s % 8, c = prog[Math.floor(bar / 1) % prog.length];
      k.shaker(t, pos % 2 ? 1 : 0.5);
      if (pos === 0) k.bass(t, c.r, this.beat * 1.5, 0.8);
      if (pos === 4) k.bass(t, c.r + 7, this.beat * 1.5, 0.7);
      if (comp[bar % 2].includes(pos)) c.v.forEach((m, i) => k.pluck(t + i * 0.008, m, this.beat * 0.45, 0.8, k.out, 2000));
      if (clave[bar % 2].includes(pos)) k.rim(t, 0.6);
      if (bar % 4 >= 2 && pos % 2 === 0 && Math.random() < 0.5) k.lead(t, pick(mel), this.beat * (Math.random() < 0.5 ? 1 : 2), 0.8);
    },
  };
}

function dub(k, delayIn) {
  const prog = [{ r: 43, v: [55, 58, 62] }, { r: 43, v: [55, 58, 62] }, { r: 36, v: [55, 60, 63] }, { r: 38, v: [54, 57, 62] }];
  const line = { 0: 0, 3: 0, 5: 10, 6: 12, 7: 7 };
  return {
    beat: 60 / 72, swing: 0.55,
    step(s, t) {
      const bar = Math.floor(s / 8), pos = s % 8, c = prog[bar % prog.length];
      if (pos === 4) k.kick(t, 0.9);
      if (pos === 2 || pos === 6) k.rim(t, 0.7, Math.random() < 0.4 ? delayIn : k.out);
      if (pos % 2 === 1) c.v.forEach((m) => k.pluck(t, m + 12, 0.12, 0.9, Math.random() < 0.3 ? delayIn : k.out, 3600));
      if (pos in line) k.bass(t, c.r - 12 + 12 + line[pos] - 12, this.beat * 0.7, 1.1);
      if (bar % 8 >= 6 && pos === 0) k.lead(t, c.v[2] + 12, this.beat * 2.5, 1, delayIn);
      if (pos % 2 === 0) k.shaker(t, 0.4);
    },
  };
}

function ambient(k) {
  const chords = [[48, 55, 62, 64, 71], [45, 52, 60, 64, 67], [41, 48, 57, 64, 67, 71], [43, 50, 57, 59, 66]];
  return {
    beat: 3.2, swing: 0.5,
    step(s, t) {
      if (s % 4 === 0) chords[(s / 4) % chords.length].forEach((m) => k.pad(t, m, 3.2 * 2.2, 1));
      if (Math.random() < 0.55) k.bell(t + Math.random() * 1.2, pick([72, 74, 76, 79, 81, 83, 86]), 0.7);
      if (s % 2 === 1 && Math.random() < 0.5) k.vibe(t + 0.4, pick([60, 64, 67, 71]), 2.5, 0.4);
    },
  };
}

function beacon(k) {
  const MORSE = { R: '.-.', W: '.--', 7: '--...' };
  const seq = [];
  for (const ch of 'RW7') { for (const sym of MORSE[ch]) seq.push(sym === '.' ? 1 : 3, -1); seq.push(-2); }
  return {
    beat: 0.24, swing: 0.5,
    step(s, t) {
      const cyc = s % 64;
      if (cyc === 0) [76, 81, 88].forEach((m, i) => k.bell(t + i * 0.18, m, 0.9));
      if (cyc >= 8) {
        // Morse: each step is one dot length (0.12 s).
        const i = cyc - 8;
        let acc = 0;
        for (const v of seq) {
          if (acc === i && v > 0) k.beep(t, 760, v * 0.11);
          acc += Math.abs(v);
          if (acc > i) break;
        }
      }
      if (s % 128 === 32) k.pad(t, 57, 6, 0.6);
    },
  };
}

const GENS = { jazz, bossa, dub, ambient, beacon };

// ---------- The radio ----------
export class Radio {
  constructor(ctx, dest) {
    this.ctx = ctx;
    this.stations = STATIONS.map((s) => ({ ...s }));
    this.freq = this.stations[HOME].freq;
    this.on = true; this.vol = 0.7; this.interference = 0;
    // External attenuation is confined to the original pirate transmitter.
    this.pirateReception = 1;
    const g = (v) => { const n = ctx.createGain(); n.gain.value = v; return n; };
    const f = (type, fr, q = 0.7) => { const b = ctx.createBiquadFilter(); b.type = type; b.frequency.value = fr; b.Q.value = q; return b; };

    this.bus = g(1);
    const wow = ctx.createDelay(0.1); wow.delayTime.value = 0.012;
    const lfo = ctx.createOscillator(); lfo.frequency.value = 0.55; const lfoG = g(0.0011); lfo.connect(lfoG).connect(wow.delayTime); lfo.start();
    const flut = ctx.createOscillator(); flut.frequency.value = 7.3; const flutG = g(0.00012); flut.connect(flutG).connect(wow.delayTime); flut.start();
    const hp = f('highpass', 260), lp = f('lowpass', 3300, 0.9), mid = f('peaking', 1100); mid.gain.value = 4;
    const shaper = ctx.createWaveShaper();
    const curve = new Float32Array(1024); for (let i = 0; i < 1024; i++) { const x = (i / 1023) * 2 - 1; curve[i] = Math.tanh(x * 2.2) / Math.tanh(2.2); }
    shaper.curve = curve;
    this.out = g(0);
    this.bus.connect(wow).connect(hp).connect(lp).connect(mid).connect(shaper).connect(this.out).connect(dest);

    const crk = ctx.createBufferSource(); crk.buffer = crackleBuffer(ctx, 6); crk.loop = true; crk.start();
    this.crackle = g(0.5); crk.connect(f('highpass', 400)).connect(this.crackle).connect(this.out);

    const st = ctx.createBufferSource(); st.buffer = noiseBuffer(ctx, 2); st.loop = true; st.start();
    this.static = g(0); st.connect(f('bandpass', 1700, 0.5)).connect(this.static).connect(this.bus);
    this.whistleO = ctx.createOscillator(); this.whistleO.start();
    this.whistle = g(0); this.whistleO.connect(this.whistle).connect(this.bus);

    this.delayIn = g(1);
    const dl = ctx.createDelay(2); dl.delayTime.value = (60 / 72) * 0.75; const fb = g(0.55); const dlf = f('lowpass', 1800);
    this.delayIn.connect(dl).connect(dlf).connect(fb).connect(dl);
    this.delayRet = dlf;

    for (const s of this.stations) {
      s.gain = g(0); s.gain.connect(this.bus); s.str = 0;
      s.kitOut = g(1); s.kitOut.connect(s.gain);
    }
    this.epoch = ctx.currentTime;
    this.timer = setInterval(() => this.pump(), 60);
  }

  pump() {
    const now = this.ctx.currentTime;
    for (const s of this.stations) {
      const near = Math.abs(s.freq - this.freq) < 0.55 && this.on;
      if (s.tracks && s.tracks.length) { this.trackStation(s, near); continue; }
      if (!near) { s.player = null; continue; }
      if (!s.player) {
        const kit = new Kit(this.ctx, s.kitOut);
        if (s.gen === 'dub') { this.delayRet.disconnect(); this.delayRet.connect(s.kitOut); }
        s.player = GENS[s.gen || 'ambient'](kit, this.delayIn);
        // Stations keep time while you're away: pick up where the broadcast would be now.
        s.nextStep = Math.ceil((now + 0.05 - this.epoch) / s.player.beat) * 2;
      }
      const p = s.player;
      for (;;) {
        const t = this.epoch + Math.floor(s.nextStep / 2) * p.beat + (s.nextStep % 2) * p.beat * p.swing;
        if (t > now + 0.35) break;
        if (t >= now - 0.05) p.step(s.nextStep, t);
        s.nextStep++;
      }
    }
  }

  trackStation(s, near) {
    if (!s.audio) {
      s.audio = new Audio(); s.audio.crossOrigin = 'anonymous'; s.ti = 0;
      s.audio.src = s.tracks[0];
      s.audio.addEventListener('ended', () => { s.ti = (s.ti + 1) % s.tracks.length; s.audio.src = s.tracks[s.ti]; s.audio.play().catch(() => {}); });
      this.ctx.createMediaElementSource(s.audio).connect(s.gain);
    }
    if (near && s.audio.paused) s.audio.play().catch(() => {});
    if (!near && !s.audio.paused) s.audio.pause();
  }

  update(dt) {
    let best = null, bestStr = 0;
    for (const s of this.stations) {
      const d = Math.abs(s.freq - this.freq);
      const dial = Math.pow(Math.max(0, 1 - Math.max(0, d - 0.06) / 0.38), 2);
      const str = s.gen === 'bossa' && s.freq === 99.3 ? dial * this.pirateReception : dial;
      s.str = str;
      s.gain.gain.setTargetAtTime(str * (1 - this.interference * 0.5), this.ctx.currentTime, 0.05);
      if (str > bestStr) { bestStr = str; best = s; }
    }
    const nearest = this.stations.reduce((a, s) => (Math.abs(s.freq - this.freq) < Math.abs(a.freq - this.freq) ? s : a));
    const d = Math.abs(nearest.freq - this.freq);
    const T = this.ctx.currentTime;
    this.static.gain.setTargetAtTime(0.32 * Math.pow(1 - bestStr, 1.3) + 0.015 + this.interference * 0.25, T, 0.04);
    this.whistle.gain.setTargetAtTime(d > 0.05 && d < 0.45 ? 0.012 * (1 - bestStr * 0.6) : 0, T, 0.05);
    this.whistleO.frequency.setTargetAtTime(180 + d * 5200, T, 0.03);
    this.crackle.gain.setTargetAtTime(0.55 + this.interference * 0.6, T, 0.1);
    this.out.gain.setTargetAtTime(this.on ? this.vol * 0.9 : 0, T, 0.08);
    this.locked = bestStr > 0.85 ? best : null;
    this.best = best; this.bestStr = bestStr;
  }

  tune(delta) { this.freq = Math.min(BAND[1], Math.max(BAND[0], Math.round((this.freq + delta) * 100) / 100)); }
  seek(dir) {
    const list = this.stations.map((s) => s.freq).sort((a, b) => a - b);
    const next = dir > 0 ? list.find((f) => f > this.freq + 0.05) : [...list].reverse().find((f) => f < this.freq - 0.05);
    this.freq = next ?? (dir > 0 ? list[0] : list[list.length - 1]);
  }
  toggle() { this.on = !this.on; }
  volume(d) { this.vol = Math.min(1, Math.max(0, this.vol + d)); }

  addFiles(files) {
    let f = 89.1;
    const taken = () => this.stations.some((s) => Math.abs(s.freq - f) < 0.9);
    for (const file of files) {
      while (taken() && f < 107.9) f += 0.4;
      const s = { freq: Math.round(f * 10) / 10, name: file.name.replace(/\.[^.]+$/, ''), genre: 'Dropped in: ' + file.name, tracks: [URL.createObjectURL(file)] };
      const g = this.ctx.createGain(); g.gain.value = 0; g.connect(this.bus); s.gain = g; s.str = 0;
      this.stations.push(s);
      this.freq = s.freq;
    }
  }
}
