# Skate Lab · Wander destination

- Entry: `preview/wander/index.html#cards` → **a session at Skate Lab** → `preview/skate-lab/index.html`. This is a web preview, not a Unity scene or a lore change.
- Return: **M**, hold **Start** for half a second, or use **Back to Wander**. **P** sets the local session marker; **R** returns to it. The Orrery remains its own destination.
- Controls: W push, A/D steer, S brake, Space ollie, F kickflip, T tre flip, L laser flip, H hardflip. Controller: left stick steer, A/X push, B brake, right stick flick. Setup offers practice starts for either quarter pipe.
- Interaction: rails and ledges can be ground; banks, stair drop and quarter pipes have rideable surfaces. V5 regular stance: Commuter left foot forward, right foot pushing. No copied Skate assets or brands.
- Dependencies: same-origin Wander return helper only; no CDN or external preview access. The authentic detailed Commuter mesh was baked from Elsewhere's own asset; source geometry remains in Unity. Renderer is Canvas 2D with software depth for the skater. Audio can be opted into; short synthetic cues only.
- The browser folder has no Haven Isle portal or native Unity registration. Physical gamepad, phone hardware, and native builds have not been verified.
- Rebuild with `node build.cjs`; verify with `node --test tests/*.cjs`.
