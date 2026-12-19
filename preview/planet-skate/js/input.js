/* =====================================================================
   PLANET SKATE · INPUT
   Controller first (Skate-style "flick it" on the right stick), with a
   simplified keyboard scheme. Camera turns on I J K L, never the mouse.
   Produces one plain snapshot per frame plus a queue of events, so the
   skate code never reads keys or gamepads directly.
   ===================================================================== */
(function () {
  'use strict';

  // --------------------------------------------------- mapping (editable)
  const KEYS = {
    push: ['KeyW', 'ArrowUp'], brake: ['KeyS', 'ArrowDown'], left: ['KeyA', 'ArrowLeft'], right: ['KeyD', 'ArrowRight'],
    pop: ['Space'], nollieMod: ['ShiftLeft', 'ShiftRight'],
    kickflip: ['KeyF'], heelflip: ['KeyG'], shove: ['KeyV'], treflip: ['KeyC'], hardflip: ['KeyX'],
    spinL: ['KeyQ'], spinR: ['KeyE'], grab: ['KeyZ'],
    camL: ['KeyJ'], camR: ['KeyL'], camUp: ['KeyI'], camDown: ['KeyK'], zoomIn: ['KeyU'], zoomOut: ['KeyO'],
    respawn: ['KeyR'], warp: ['KeyT'], help: ['KeyH', 'Escape'], room: ['KeyB'], stance: ['Tab'], confirm: ['Enter', 'NumpadEnter'],
    planet1: ['Digit1'], planet2: ['Digit2'], planet3: ['Digit3'], planet4: ['Digit4'], planet5: ['Digit5']
  };
  // standard gamepad mapping
  const PAD = { A: 0, B: 1, X: 2, Y: 3, LB: 4, RB: 5, LT: 6, RT: 7, VIEW: 8, MENU: 9, LS: 10, RS: 11, UP: 12, DOWN: 13, LEFT: 14, RIGHT: 15 };
  const DEAD = 0.18;

  const down = new Set();
  const pressedQ = [];
  const releasedQ = [];
  addEventListener('keydown', (e) => {
    if (e.repeat) return;
    if (['Space', 'Tab', 'ArrowUp', 'ArrowDown', 'ArrowLeft', 'ArrowRight'].includes(e.code)) e.preventDefault();
    down.add(e.code); pressedQ.push(e.code);
    Input.lastDevice = 'keyboard';
  });
  addEventListener('keyup', (e) => { down.delete(e.code); releasedQ.push(e.code); });
  addEventListener('blur', () => down.clear());
  const any = (names) => names.some(k => down.has(k));
  const was = (q, names) => q.some(k => names.includes(k));

  // ---------------------------------------------- right-stick flick reader
  // Hold the stick down (tail loaded) then flick it up = ollie.
  // Up-left / up-right = kickflip / heelflip (regular; mirrored for goofy).
  // Half circle through a side to the top = 360 flip (kick side) or
  // hardflip (heel side). Swing to a side and let go = pop shove-it.
  // Hold it up first and flick down = the nollie version of each.
  function region(x, y) { // y up positive
    const m = Math.hypot(x, y);
    if (m < 0.45) return 'C';
    const a = Math.atan2(y, x) * 180 / Math.PI; // 0 = right, 90 = up
    if (a >= 67.5 && a < 112.5) return 'U';
    if (a >= 22.5 && a < 67.5) return 'UR';
    if (a >= -22.5 && a < 22.5) return 'R';
    if (a >= -67.5 && a < -22.5) return 'DR';
    if (a >= -112.5 && a < -67.5) return 'D';
    if (a >= -157.5 && a < -112.5) return 'DL';
    if (a >= 112.5 && a < 157.5) return 'UL';
    return 'L';
  }
  const flick = { state: 'idle', load: null, path: [], leftAt: 0, airPrimed: true };
  function readFlick(x, y, now, grounded, out) {
    const r = region(x, y);
    const m = Math.hypot(x, y);
    if (flick.state === 'idle') {
      if (r === 'D' && m > 0.7) { flick.state = 'loaded'; flick.load = 'tail'; flick.path = []; flick.leftAt = 0; }
      else if (r === 'U' && m > 0.7 && grounded) { flick.state = 'loaded'; flick.load = 'nose'; flick.path = []; flick.leftAt = 0; }
      else if (!grounded && m > 0.8 && flick.airPrimed && r !== 'C' && r !== 'D') {
        // late flip in the air: a quick push out from the middle
        out.push({ type: 'flickAir', dir: r });
        flick.airPrimed = false;
      }
      if (r === 'C') flick.airPrimed = true;
      out.crouch = 0;
      return;
    }
    // loaded
    const home = flick.load === 'tail' ? 'D' : 'U';
    const goal = flick.load === 'tail' ? 'U' : 'D';
    out.crouch = flick.load === 'tail' ? Math.min(1, m) : 0.6;
    if (r === home || (flick.path.length === 0 && (r === home + 'L' || r === home + 'R'))) {
      flick.leftAt = now; flick.path = []; return;
    }
    if (r !== 'C' && flick.path[flick.path.length - 1] !== r) flick.path.push(r);
    const reached = r === goal || r === goal + 'L' || r === goal + 'R';
    if (reached && m > 0.7) {
      const dt = now - flick.leftAt;
      const strength = Math.max(0.62, Math.min(1, 1.1 - dt * 1.6));
      const sides = flick.path.filter(p => p === 'L' || p === 'R');
      let shape = 'straight';
      if (sides.length) shape = sides[0] === 'L' ? 'circleL' : 'circleR';
      else if (r === goal + 'L') shape = 'flickL';
      else if (r === goal + 'R') shape = 'flickR';
      out.push({ type: 'flickPop', load: flick.load, shape, strength });
      flick.state = 'idle'; flick.airPrimed = false;
      return;
    }
    if (r === 'C') {
      // let go after swinging to a side = shove-it; otherwise cancel
      const side = flick.path.find(p => p === 'L' || p === 'R');
      if (side) out.push({ type: 'flickPop', load: flick.load, shape: side === 'L' ? 'shoveL' : 'shoveR', strength: 0.85 });
      flick.state = 'idle';
    }
    if (now - flick.leftAt > 0.6 && flick.leftAt > 0) flick.state = 'idle';
  }

  // ------------------------------------------------------------- polling
  const prevPad = [];
  let spaceHeldSince = 0;
  const Input = {
    lastDevice: 'keyboard',
    padName: '',
    poll(now, ctx) {
      const out = [];
      out.crouch = 0;
      const s = {
        steer: 0, push: 0, brake: 0, crouch: 0, spinAxis: 0, grabL: 0, grabR: 0,
        camYaw: 0, camPitch: 0, zoom: 0, warp: false, grindHold: null, events: out
      };
      // keyboard
      s.steer = (any(KEYS.right) ? 1 : 0) - (any(KEYS.left) ? 1 : 0);
      s.push = any(KEYS.push) ? 1 : 0;
      s.brake = any(KEYS.brake) ? 1 : 0;
      s.spinAxis = s.steer;
      s.camYaw = (any(KEYS.camR) ? 1 : 0) - (any(KEYS.camL) ? 1 : 0);
      s.camPitch = (any(KEYS.camUp) ? 1 : 0) - (any(KEYS.camDown) ? 1 : 0);
      s.zoom = (any(KEYS.zoomOut) ? 1 : 0) - (any(KEYS.zoomIn) ? 1 : 0);
      s.warp = any(KEYS.warp);
      if (any(KEYS.grab)) s.grabR = 1;
      const shift = any(KEYS.nollieMod);
      if (any(KEYS.pop)) {
        if (!spaceHeldSince) spaceHeldSince = now;
        s.crouch = Math.min(1, 0.4 + (now - spaceHeldSince) * 2.5);
      }
      const P = pressedQ.splice(0), Rl = releasedQ.splice(0);
      if (was(Rl, KEYS.pop) && spaceHeldSince) {
        const held = now - spaceHeldSince;
        out.push({ type: 'pop', load: shift ? 'nose' : 'tail', trick: null, strength: Math.max(0.65, Math.min(1, 0.6 + held * 1.4)) });
        spaceHeldSince = 0;
      }
      if (!any(KEYS.pop)) spaceHeldSince = 0;
      const flipKey = (names, trick) => { if (was(P, names)) out.push({ type: 'trickKey', trick, load: shift ? 'nose' : 'tail' }); };
      flipKey(KEYS.kickflip, 'kickflip'); flipKey(KEYS.heelflip, 'heelflip'); flipKey(KEYS.shove, 'shove');
      flipKey(KEYS.treflip, 'treflip'); flipKey(KEYS.hardflip, 'hardflip');
      if (was(P, KEYS.spinL)) out.push({ type: 'spin', dir: 1 });
      if (was(P, KEYS.spinR)) out.push({ type: 'spin', dir: -1 });
      if (was(P, KEYS.respawn)) out.push({ type: 'respawn' });
      if (was(P, KEYS.help)) out.push({ type: 'help' });
      if (was(P, KEYS.room)) out.push({ type: 'room' });
      if (was(P, KEYS.stance)) out.push({ type: 'stance' });
      if (was(P, KEYS.confirm)) out.push({ type: 'confirm' });
      for (let i = 1; i <= 5; i++) if (was(P, KEYS['planet' + i])) out.push({ type: 'planet', n: i - 1 });
      // menu navigation (keyboard)
      if (was(P, ['ArrowLeft', 'KeyA'])) out.push({ type: 'nav', x: -1, y: 0 });
      if (was(P, ['ArrowRight', 'KeyD'])) out.push({ type: 'nav', x: 1, y: 0 });
      if (was(P, ['ArrowUp', 'KeyW'])) out.push({ type: 'nav', x: 0, y: 1 });
      if (was(P, ['ArrowDown', 'KeyS'])) out.push({ type: 'nav', x: 0, y: -1 });
      if (was(P, ['KeyQ', 'KeyE'])) out.push({ type: 'stanceNav' });

      // gamepad
      const pads = navigator.getGamepads ? navigator.getGamepads() : [];
      let gp = null;
      for (const p of pads) if (p && p.connected) { gp = p; break; }
      if (gp) {
        Input.padName = gp.id;
        const b = (i) => gp.buttons[i] ? gp.buttons[i].value : 0;
        const pressed = (i) => b(i) > 0.5 && !(prevPad[i] > 0.5);
        const ax = (i) => { const v = gp.axes[i] || 0; return Math.abs(v) < DEAD ? 0 : v; };
        const lx = ax(0), ly = -ax(1), rx = ax(2), ry = -ax(3);
        const padActive = Math.abs(lx) + Math.abs(ly) + Math.abs(rx) + Math.abs(ry) > 0.3 || gp.buttons.some(x => x.value > 0.5);
        if (padActive) Input.lastDevice = 'gamepad';
        if (Math.abs(lx) > Math.abs(s.steer)) { s.steer = lx; s.spinAxis = lx; }
        if (b(PAD.A) > 0.5) s.push = 1;
        if (b(PAD.B) > 0.3) s.brake = Math.max(s.brake, b(PAD.B));
        s.grabL = Math.max(s.grabL, b(PAD.LT)); s.grabR = Math.max(s.grabR, b(PAD.RT));
        if (b(PAD.LEFT) > 0.5) s.camYaw = -1;
        if (b(PAD.RIGHT) > 0.5) s.camYaw = 1;
        if (b(PAD.UP) > 0.5) s.warp = true;
        if (pressed(PAD.DOWN)) out.push({ type: 'recenter' });
        if (pressed(PAD.LB)) out.push({ type: 'spin', dir: 1 });
        if (pressed(PAD.RB)) out.push({ type: 'spin', dir: -1 });
        if (pressed(PAD.Y)) out.push({ type: 'respawn' });
        if (pressed(PAD.VIEW)) out.push({ type: 'help' });
        // Start: a quick tap opens the board room; holding it is Wander's back key
        if (pressed(PAD.MENU)) Input._menuAt = now;
        if (b(PAD.MENU) <= 0.5 && prevPad[PAD.MENU] > 0.5 && Input._menuAt && now - Input._menuAt < 0.35) out.push({ type: 'room' });
        if (pressed(PAD.A)) out.push({ type: 'confirm', pad: true });
        if (pressed(PAD.X)) out.push({ type: 'stance' });
        // menu nav from the stick / d-pad
        const nav = (cond, x, y, key) => { if (cond && !Input['_n' + key]) out.push({ type: 'nav', x, y }); Input['_n' + key] = cond; };
        nav(lx > 0.6 || b(PAD.RIGHT) > 0.5, 1, 0, 'r'); nav(lx < -0.6 || b(PAD.LEFT) > 0.5, -1, 0, 'l');
        nav(ly > 0.6, 0, 1, 'u'); nav(ly < -0.6 || b(PAD.DOWN) > 0.5, 0, -1, 'd');
        if (pressed(PAD.LB) || pressed(PAD.RB)) out.push({ type: 'stanceNav' });
        // right stick: flick-it
        readFlick(rx, ry, now, ctx.grounded, out);
        s.crouch = Math.max(s.crouch, out.crouch || 0);
        if (ctx.grinding || !ctx.grounded) {
          const rr = region(rx, ry);
          if (Math.hypot(rx, ry) > 0.6) s.grindHold = rr;
        }
        for (let i = 0; i < gp.buttons.length; i++) prevPad[i] = gp.buttons[i].value;
      }
      return s;
    },
    mapping: { KEYS, PAD }
  };
  window.SkateInput = Input;
})();
