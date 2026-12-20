// MECHANICS: controller-first input with a keyboard fallback. Camera on I/J/K/L (never the mouse).
//
// Controller (standard mapping)            Keyboard
//   RT throttle, LT brake/reverse            W / Up throttle, S / Down brake/reverse
//   Left stick steer                         A D / Left Right steer
//   A handbrake                              Space handbrake
//   Right stick look around                  I J K L look around
//   Y change camera                          C change camera
//   X reset to road                          R reset to road
//   LB turn the season                       V turn the season
//   RB horn                                  H horn
//   D-pad up headlights                      F headlights
//   B (hold) look back                       B (hold) look back
//   View map, Menu (tap) pause               Tab map, Esc pause, P photo mode
//   Menu (hold) / M: back to the Wander cards (handled by preview/wander/wander-return.js)
// In the garage: E / Y walks into the Rally Hall.
// In menus: D-pad / stick / arrows / WASD move, A / Enter / Space choose, B / Esc back.

const keys = new Set();
const pressedKeys = new Set();
addEventListener('keydown', e => {
  if (['ArrowUp', 'ArrowDown', 'ArrowLeft', 'ArrowRight', 'Space', 'Tab'].includes(e.code)) e.preventDefault();
  if (!keys.has(e.code)) pressedKeys.add(e.code);
  keys.add(e.code);
});
addEventListener('keyup', e => keys.delete(e.code));
addEventListener('blur', () => keys.clear());

const prevButtons = [];
let padPressed = new Set();
let lastPad = null;
export let usingPad = false;

function pad() {
  const pads = navigator.getGamepads ? navigator.getGamepads() : [];
  for (const p of pads) if (p && p.connected) return p;
  return null;
}
const dz = (v, d = 0.12) => (Math.abs(v) < d ? 0 : (v - Math.sign(v) * d) / (1 - d));

export const input = {
  steer: 0, throttle: 0, brake: 0, handbrake: false, lookX: 0, lookY: 0, lookBack: false, analog: false,
  menuX: 0, menuY: 0,
  _kbSteer: 0,
  poll(dt) {
    const p = pad();
    padPressed = new Set();
    let ps = 0, pt = 0, pb = 0, phb = false, plx = 0, ply = 0, plb = false;
    if (p) {
      p.buttons.forEach((b, i) => { const v = b.pressed; if (v && !prevButtons[i]) padPressed.add(i); prevButtons[i] = v; });
      // Start: a quick tap pauses; holding it is the Wander back key, so act on release only
      if (p.buttons[9]?.pressed) this._startHeld = (this._startHeld || 0) + dt;
      else { if (this._startHeld > 0 && this._startHeld < 0.4) padPressed.add('startTap'); this._startHeld = 0; }
      ps = dz(p.axes[0] || 0);
      pt = p.buttons[7]?.value || 0; pb = p.buttons[6]?.value || 0;
      phb = !!p.buttons[0]?.pressed;
      plx = dz(p.axes[2] || 0, 0.15); ply = dz(p.axes[3] || 0, 0.15);
      plb = !!p.buttons[1]?.pressed;
      if (Math.abs(ps) > 0.2 || pt > 0.1 || pb > 0.1 || padPressed.size) usingPad = true;
    }
    const k = c => keys.has(c);
    const kl = k('KeyA') || k('ArrowLeft'), kr = k('KeyD') || k('ArrowRight');
    const kTarget = (kr ? 1 : 0) - (kl ? 1 : 0);
    // keyboard steering ramps in, and snaps back faster: smooth like a light analog thumb
    const rate = kTarget === 0 || Math.sign(kTarget) !== Math.sign(this._kbSteer) ? 7 : 3.2;
    this._kbSteer += Math.max(-rate * dt, Math.min(rate * dt, kTarget - this._kbSteer));
    const kbAny = kl || kr || k('KeyW') || k('KeyS') || k('ArrowUp') || k('ArrowDown');
    if (kbAny) usingPad = false;

    this.analog = Math.abs(ps) > 0.01 && !(kl || kr);
    this.steer = this.analog ? Math.sign(ps) * Math.abs(ps) ** 1.4 : this._kbSteer;
    this.throttle = Math.max(pt, k('KeyW') || k('ArrowUp') ? 1 : 0);
    this.brake = Math.max(pb, k('KeyS') || k('ArrowDown') ? 1 : 0);
    this.handbrake = phb || k('Space');
    this.lookX = plx || ((k('KeyL') ? 1 : 0) - (k('KeyJ') ? 1 : 0));
    this.lookY = ply || ((k('KeyK') ? 1 : 0) - (k('KeyI') ? 1 : 0));
    this.lookBack = plb || k('KeyB');
    this.menuX = Math.round(dz(p?.axes[0] || 0, 0.5)) + (padPressed.has(15) ? 1 : 0) - (padPressed.has(14) ? 1 : 0);
    this.menuY = Math.round(dz(p?.axes[1] || 0, 0.5)) + (padPressed.has(13) ? 1 : 0) - (padPressed.has(12) ? 1 : 0);
    lastPad = p;
  },
  // edge-triggered actions; call once per frame after poll
  pressed(action) {
    const K = c => pressedKeys.has(c), B = i => padPressed.has(i);
    switch (action) {
      case 'camera': return K('KeyC') || B(3);
      case 'reset': return K('KeyR') || B(2);
      case 'season': return K('KeyV') || B(4);
      case 'horn': return K('KeyH') || B(5);
      case 'lights': return K('KeyF') || B(12);
      case 'map': return K('Tab') || B(8);
      case 'pause': return K('Escape') || K('KeyG') || B('startTap');
      case 'photo': return K('KeyP');
      case 'left': return K('ArrowLeft') || K('KeyA') || B(14);
      case 'right': return K('ArrowRight') || K('KeyD') || B(15);
      case 'up': return K('ArrowUp') || K('KeyW') || B(12);
      case 'down': return K('ArrowDown') || K('KeyS') || B(13);
      case 'ok': return K('Enter') || K('Space') || B(0);
      case 'back': return K('Escape') || K('Backspace') || B(1);
      case 'hall': return K('KeyE') || B(3);
      case 'help': return K('Slash') || K('F1');
    }
    return false;
  },
  endFrame() { pressedKeys.clear(); },
  held(code) { return keys.has(code); },
  stickEdge() { // menu stick as edge events (so holding the stick doesn't spin through menus)
    const x = this.menuX, y = this.menuY;
    const ex = x !== this._mx ? x : 0, ey = y !== this._my ? y : 0;
    this._mx = x; this._my = y;
    return { x: ex, y: ey };
  },
  rumble(strength = 0.5, ms = 120) {
    try { lastPad?.vibrationActuator?.playEffect?.('dual-rumble', { duration: ms, strongMagnitude: strength, weakMagnitude: strength * 0.6 }); } catch { /* not supported */ }
  },
};
