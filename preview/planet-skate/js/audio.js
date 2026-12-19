/* =====================================================================
   PLANET SKATE · SOUND (art side: swap freely)
   All synthesised with WebAudio, no files. Starts on the first key or
   button press because browsers block sound before that.
   ===================================================================== */
(function () {
  'use strict';
  let ctx = null, master, roll, rollF, rollG, grind, grindG, drone;
  function noiseBuffer(c) {
    const b = c.createBuffer(1, c.sampleRate * 2, c.sampleRate);
    const d = b.getChannelData(0);
    for (let i = 0; i < d.length; i++) d[i] = Math.random() * 2 - 1;
    return b;
  }
  function loopNoise(c, buf) { const s = c.createBufferSource(); s.buffer = buf; s.loop = true; s.start(); return s; }

  const Sound = {
    on: false,
    start() {
      if (ctx) { if (ctx.state === 'suspended') ctx.resume(); return; }
      try { ctx = new (window.AudioContext || window.webkitAudioContext)(); } catch (e) { return; }
      master = ctx.createGain(); master.gain.value = 0.55; master.connect(ctx.destination);
      const nb = noiseBuffer(ctx);
      // wheels rolling
      roll = loopNoise(ctx, nb); rollF = ctx.createBiquadFilter(); rollF.type = 'bandpass'; rollF.Q.value = 0.8;
      rollG = ctx.createGain(); rollG.gain.value = 0; roll.connect(rollF).connect(rollG).connect(master);
      // grinding
      grind = loopNoise(ctx, nb); const gf = ctx.createBiquadFilter(); gf.type = 'bandpass'; gf.frequency.value = 2600; gf.Q.value = 6;
      grindG = ctx.createGain(); grindG.gain.value = 0; grind.connect(gf).connect(grindG).connect(master);
      // the void hums
      drone = ctx.createGain(); drone.gain.value = 0.0; drone.connect(master);
      const lp = ctx.createBiquadFilter(); lp.type = 'lowpass'; lp.frequency.value = 420; lp.connect(drone);
      [55, 82.4, 110.3, 164.8].forEach((f, i) => {
        const o = ctx.createOscillator(); o.type = i % 2 ? 'sawtooth' : 'triangle'; o.frequency.value = f; o.detune.value = (i - 1.5) * 7;
        const g = ctx.createGain(); g.gain.value = 0.11 / (i + 1);
        const lfo = ctx.createOscillator(); lfo.frequency.value = 0.05 + i * 0.03; const lg = ctx.createGain(); lg.gain.value = 0.05 / (i + 1);
        lfo.connect(lg).connect(g.gain); lfo.start(); o.connect(g).connect(lp); o.start();
      });
      drone.gain.linearRampToValueAtTime(0.5, ctx.currentTime + 3);
      Sound.on = true;
    },
    stop() { if (ctx) ctx.suspend(); },
    tick(speed, grounded, grinding) {
      if (!ctx) return;
      const t = ctx.currentTime;
      rollF.frequency.setTargetAtTime(220 + speed * 32, t, 0.05);
      rollG.gain.setTargetAtTime(grounded ? Math.min(0.32, speed * 0.018) : 0, t, 0.04);
      grindG.gain.setTargetAtTime(grinding ? 0.12 + Math.min(0.12, speed * 0.008) : 0, t, 0.03);
    },
    blip(type) {
      if (!ctx) return;
      const t = ctx.currentTime;
      const env = (node, a, d, peak) => { const g = ctx.createGain(); g.gain.setValueAtTime(0, t); g.gain.linearRampToValueAtTime(peak, t + a); g.gain.exponentialRampToValueAtTime(0.0001, t + a + d); node.connect(g).connect(master); return g; };
      if (type === 'pop' || type === 'land' || type === 'bail') {
        const o = ctx.createOscillator(); o.type = 'sine';
        o.frequency.setValueAtTime(type === 'pop' ? 180 : 110, t); o.frequency.exponentialRampToValueAtTime(40, t + 0.15);
        env(o, 0.004, type === 'bail' ? 0.4 : 0.16, type === 'pop' ? 0.5 : 0.7); o.start(t); o.stop(t + 0.5);
        const n = ctx.createBufferSource(); n.buffer = noiseBuffer(ctx); const f = ctx.createBiquadFilter(); f.type = 'highpass'; f.frequency.value = type === 'pop' ? 1800 : 600;
        n.connect(f); env(f, 0.002, 0.06, 0.4); n.start(t); n.stop(t + 0.2);
      } else if (type === 'flip') {
        const o = ctx.createOscillator(); o.type = 'triangle'; o.frequency.setValueAtTime(520, t); o.frequency.exponentialRampToValueAtTime(980, t + 0.12);
        env(o, 0.01, 0.12, 0.12); o.start(t); o.stop(t + 0.3);
      } else if (type === 'bank') {
        [523.25, 659.25, 783.99].forEach((f, i) => { const o = ctx.createOscillator(); o.type = 'sine'; o.frequency.value = f; const g = env(o, 0.01, 0.6, 0.12); g.gain.setValueAtTime(0, t); g.gain.linearRampToValueAtTime(0.12, t + 0.02 + i * 0.06); g.gain.exponentialRampToValueAtTime(0.0001, t + 0.8 + i * 0.06); o.start(t); o.stop(t + 1.2); });
      } else if (type === 'gyre') {
        const n = ctx.createBufferSource(); n.buffer = noiseBuffer(ctx); const f = ctx.createBiquadFilter(); f.type = 'bandpass'; f.Q.value = 3;
        f.frequency.setValueAtTime(200, t); f.frequency.exponentialRampToValueAtTime(3200, t + 1.4); f.frequency.exponentialRampToValueAtTime(300, t + 3);
        n.connect(f); const g = env(f, 0.5, 2.6, 0.5); n.start(t); n.stop(t + 3.5);
        const o = ctx.createOscillator(); o.type = 'sine'; o.frequency.setValueAtTime(110, t); o.frequency.exponentialRampToValueAtTime(440, t + 2.5); env(o, 0.3, 2.4, 0.18); o.start(t); o.stop(t + 3);
      } else if (type === 'select') {
        const o = ctx.createOscillator(); o.type = 'triangle'; o.frequency.value = 880; env(o, 0.005, 0.08, 0.08); o.start(t); o.stop(t + 0.15);
      } else if (type === 'portal') {
        const o = ctx.createOscillator(); o.type = 'sawtooth'; o.frequency.setValueAtTime(60, t); o.frequency.exponentialRampToValueAtTime(900, t + 1.5);
        const f = ctx.createBiquadFilter(); f.type = 'lowpass'; f.frequency.value = 1200; o.connect(f); env(f, 0.4, 1.3, 0.2); o.start(t); o.stop(t + 2);
      }
    }
  };
  window.SkateSound = Sound;
})();
