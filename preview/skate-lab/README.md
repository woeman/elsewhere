# Skate Lab · Wander destination

- Entry: `preview/wander/index.html#cards` → **a session at Skate Lab** → `preview/skate-lab/index.html`. This is a web preview, not a Unity scene or a lore change.
- Return: **M**, hold **Start** for half a second, or use **Back to Wander**. **P** sets the local session marker; **R** returns to it. The Orrery remains its own destination.
- Controls: W push, A/D steer, S brake, Space ollie, F kickflip, T tre flip, L laser flip, H hardflip. Controller: left stick steer, A/X push, B brake, right stick flick. Setup offers practice starts for either quarter pipe.
- Interaction: rails and ledges can be ground; banks, stair drop and quarter pipes have rideable surfaces. V5 regular stance: Commuter left foot forward, right foot pushing. No copied Skate assets or brands.
- Dependencies: same-origin Wander return helper only; no CDN or external preview access. The authentic detailed Commuter mesh was baked from Elsewhere's own asset; source geometry remains in Unity. Renderer is Canvas 2D with software depth for the skater. Audio can be opted into; short synthetic cues only.
- Unity (20 Dec 2026): ported to `unity/Assets/Elsewhere/Scripts/SkateLab/` (Wander card `skate-lab`; on Haven Isle, the concrete doorway on the right of the board shed's back wall). `SkateLabCore.cs` is a line-for-line port of `src/core.js` and matched it to about 0.1 mm over eight scripted runs. Unity reads `unity/Assets/Elsewhere/Resources/SkateLab/park.json`: **when you change `park.json` here, copy it there too.** Unity keys differ where I J K L are the camera: laser flip is X, heelflip G, and there is no K-then-I keyboard flick. Physical gamepad, phone hardware, and native builds have not been verified.
- Rebuild with `node build.cjs`; verify with `node --test tests/*.cjs`.

## Watch me play

- `index.html?watch=1` skates by itself (`&style=session|line|close|cruise`, `&chapter=n`, `&seed=n`, `&tv=1`; see `../shared/watch.js`). Without `?watch` nothing changes: the page loads one tiny extra script and stops there.
- `watch/brain.js`: the skater's head. It holds a virtual controller and uses the real stick flicks (tre, laser and hardflip use the game's keys, which have no flick). Before each run through the park it imagines the run with `src/core.js` and only rides ones that work a little early or late too; it also uses this to plan the bails.
- `watch/session.js`: styles, chapters, choice of tricks, cuts, slow-motion replays. `watch/shots.js`: cameras; each is checked against the path ahead so no camera stares at the side of a ledge.
- `watch/film.js`, `look.js`, `city.js`, `rider.js`: a three.js film of the same physics, about 0.4 s behind it, so knees bend before the pop. The park is built from `park.json`, so it follows any change there. three.js comes from `../pale-ski/vendor/`, the Commuter from `../shared/models/`.
- The film's page hooks are at the end of `src/app.js`; run `node build.cjs` after changing them.
