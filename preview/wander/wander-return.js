// Wander back key for web previews. Add one line to a world's page:
//   <script src="../wander/wander-return.js"></script>
// Then M on the keyboard, or holding Start on a controller for half a second, goes back to the Wander cards.
// A world can also call WanderReturn.back() from its own pause menu, and can listen for
// window.addEventListener("wander:leaving", ...) to stop music or save first.
// A world that uses M itself can pick another key: <script src="../wander/wander-return.js" data-key="Backquote"></script>
(function () {
  if (window.Watch) return;   // watch me play: no back key, no hint
  var me = document.currentScript;
  var menu = new URL("index.html#cards", me ? me.src : location.href).href;
  var key = (me && me.dataset.key) || "KeyM";
  var HOLD = 0.5, held = 0, last = performance.now(), gone = false;

  function back() {
    if (gone) return;
    gone = true;
    try { window.dispatchEvent(new Event("wander:leaving")); } catch (e) {}
    location.href = menu;
  }
  window.WanderReturn = { back: back, menu: menu };

  addEventListener("keydown", function (e) {
    if (e.code === key && !e.repeat && !/INPUT|TEXTAREA/.test((e.target && e.target.tagName) || "")) back();
  }, true);

  // A small hint in the corner for the first few seconds, and a fill bar while Start is held.
  var hint = document.createElement("div");
  hint.textContent = "M / hold Start: back to Wander";
  hint.style.cssText = "position:fixed;right:14px;bottom:14px;z-index:2147483647;padding:8px 14px;border-radius:8px;" +
    "background:rgba(12,10,16,.78);color:#eadfce;font:14px/1.2 system-ui,sans-serif;letter-spacing:.02em;" +
    "pointer-events:none;transition:opacity .8s;opacity:1";
  function addHint() { document.body.appendChild(hint); setTimeout(function () { if (held <= 0) hint.style.opacity = 0; }, 5000); }
  if (document.body) addHint(); else addEventListener("DOMContentLoaded", addHint);

  function tick(now) {
    var dt = Math.min(0.1, (now - last) / 1000); last = now;
    var pads = navigator.getGamepads ? navigator.getGamepads() : [];
    var down = false;
    for (var i = 0; i < pads.length; i++) { var p = pads[i]; if (p && p.buttons[9] && p.buttons[9].pressed) down = true; }
    if (down) {
      held += dt;
      hint.style.transition = "none"; hint.style.opacity = 1;
      hint.textContent = "Back to Wander… " + Math.round(100 * Math.min(1, held / HOLD)) + "%";
      if (held >= HOLD) back();
    } else if (held > 0) {
      held = 0; hint.style.transition = "opacity .8s"; hint.style.opacity = 0;
      hint.textContent = "M / hold Start: back to Wander";
    }
    requestAnimationFrame(tick);
  }
  requestAnimationFrame(tick);
})();
