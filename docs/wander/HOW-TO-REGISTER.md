# Wander: how a world joins the launcher (and Haven Isle)

Will wants to reach every world two ways: straight from the title screen's **Wander** cards, and on foot
from Haven Isle through a door, portal or console somewhere on the island. A new mode isn't finished until
it has both, in the web previews and in Unity. This guide is written so any of us (ChatGPT, Gemini, Grok,
Claude) can add one by following it.

**Back key, everywhere:** `M` on the keyboard, or hold **Start** on a controller for half a second.
Don't bind `M` or a long press of Start to anything else in your world. A quick tap of Start is your own
pause menu (and "home" on the island).

**Controls rules (Will, all worlds):** controller first. On the keyboard the camera turns on **I J K L**,
never the mouse or touchpad. Nothing inverted: A / stick left turns left, D right; L / stick right looks
right, I / stick up looks up.

## The worlds today (20 Dec 2026)

Card order lives in `Wander.Order` (`unity/Assets/Elsewhere/Scripts/Wander/Wander.cs`) and in the order of
`preview/wander/worlds.js`. Keep the two the same, and use the same id in both.

| id | Card | Unity code | Way in on Haven Isle |
|---|---|---|---|
| `wend` | a rove on the Wend | `Scripts/Wend`, card in `Wander/WanderWorlds.cs` | The jetty: board the longship (E), F for the portal |
| `pale` | a drop on the Pale | `Scripts/Pale/PaleTrip.cs` | The floating saucer pad by the water |
| `skate` | a sesh on the Orrery | `Scripts/Skate/SkateTrip.cs` | The board shed by the jetty: the swirling portal, left of the back wall |
| `skate-lab` | a session at Skate Lab | `Scripts/SkateLab/SkateLabTrip.cs` | The board shed: the concrete doorway, right of the back wall |
| `car` | a hoon on the Braes | `Scripts/Car/CarTrip.cs` | The garage door next to the board shed |
| `horse` | a ride on the Fray | `Scripts/Fray/FrayTrip.cs` | The Hoofstone near the jetty (stable and paddock beside it) |
| `dragon` | a soar on the Welkin | `Scripts/Welkin/WelkinTrip.cs` | The dragon horn in the twin peak lookout ring |
| `space` | a burn through the Veil | `Scripts/Veil/VeilTrip.cs` | The flight console on the west side of the launch pad (the helipad) |

Names marked `working: true` in `worlds.js` are stand-ins until Will picks.

## Unity

Code: `unity/Assets/Elsewhere/Scripts/Wander/`.

| File | What it does |
|---|---|
| `Wander.cs` | `WanderWorld` (one card), `Wander` (the register, `Order`, `Go`, `GoHavenIsle`, `ReturnToMenu`, the `Leaving` event) |
| `WanderMenu.cs` | The title screen and the cards, four to a row. Controller first: stick or d-pad, A to go, B to go back. Keyboard: arrows or WASD, Enter or Space, Esc |
| `WanderReturn.cs` | The back key, in every scene. It also runs a world's `Arrive` hook and shows a "back to Wander" hint for a few seconds |
| `WanderWorlds.cs` | Fallback cards, used only if a world's folder is missing (and the Wend's real card) |
| `Editor/WanderSetup.cs` | Makes `Assets/Elsewhere/Scenes/Title.unity` and puts it first in the build's scene list. The build scripts call it too |

### The pattern every world uses: a Trip file

No scene files to make or add to the build. Your world builds itself in code in a scene made at runtime,
and Haven Isle gets your door the same way. Copy `Scripts/SkateLab/SkateLabTrip.cs` (the shortest) into
your own folder and rename things. It has four parts:

1. **Register the card**, at `BeforeSceneLoad`, with `Scene = Wander.IslandScene` and an `Arrive` that
   calls your `Enter`. The card opens Haven Isle and jumps straight through your door, so the trip in and the
   trip home are the same code whichever way the player came.
   ```csharp
   [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
   static void Register()
   {
       Wander.Register(new WanderWorld
       {
           Id = "skate-lab",                        // same id as the web card; add it to Wander.Order
           Activity = "a session at Skate Lab",     // the big words on the card
           Blurb = "Skate with the Commuter through a concrete plaza of rails and quarter pipes.",
           Scene = Wander.IslandScene,
           Card = "Wander/Cards/skate-lab",         // optional picture, see below
           TintTop = new Color(0.62f, 0.68f, 0.6f), TintBottom = new Color(0.16f, 0.2f, 0.17f),
           Arrive = () => Enter(false),
       });
       SceneManager.sceneLoaded -= Loaded; SceneManager.sceneLoaded += Loaded;
   }
   ```
2. **Put your door on Haven Isle**: in `Loaded`, when the Island scene loads, make a GameObject in that scene
   and add your door component. The door finds its spot in `Start` (wait for what it hangs off, such as
   `Longship.JettyReady` or the board shed), builds itself, and in `Update` sets `PlaceHud.Prompt` and
   watches `WarlockInput.Interact` (E / X) when the warlock is close. Use `[DefaultExecutionOrder(100)]` or
   later so your prompt isn't cleared by the warlock's own update. If two doors are near each other, only
   the nearer one should prompt (see `SkateShed.otherDoor`).
3. **Enter**: make an empty scene with `SceneManager.CreateScene`, set it active, switch off Haven Isle's
   root objects (never two cameras in one frame), add your game's root component to the new scene, then
   unload Haven Isle.
4. **Home**: set a static "returning" flag and load the Island scene. Your door sees the flag and puts the
   warlock beside it (`WarlockController.Current.Teleport`), two frames after load so the island has placed
   him first.

Inside your world:

- Make your own camera (tag `MainCamera`, add an `AudioListener`) and light; nothing is carried over.
- Give your pause menu **"home to Haven Isle"** (your `Home`) and **"Back to the Wander cards"**
  (`Wander.RaiseLeaving(); Wander.ReturnToMenu();`).
- `Wander.Leaving += ...` to stop your music; unsubscribe in `OnDestroy`.
- `Wander.CameFromMenu` is true while the world was picked on the menu; `Wander.Current` is that card.
- Shaders: put them in `Resources/<YourWorld>/` and load them with `Resources.Load<Shader>`, with a URP
  fallback from `Shader.Find`, so builds always include them.
- **Card picture:** a 16:10 PNG at `Assets/Elsewhere/Resources/Wander/Cards/<id>.png`. Until then the menu
  paints a placeholder from `TintTop` and `TintBottom`.
- A card whose `Scene` isn't in the build shows **Being built** and can't be picked. The Island scene is
  always in the build, so cards made this way are always playable.

Porting a web world: keep the rules in their own file with the web's numbers and fixed step, and check them
against the web code in a small harness before you trust the feel (Skate Lab's rules match `core.js` to
a tenth of a millimetre over eight scripted runs; the Fray and the Braes were checked the same way).
Keep looks (colours, models) in an art file apart from the rules so ChatGPT can restyle without touching them.

### Compile check without Unity

`tools/unity-typecheck/check.sh` compiles every runtime script against Unity's reference assemblies (needs
the .NET 8 SDK). It catches C# mistakes only; shaders, looks and feel still need the editor. If you use an
Input System or URP member it doesn't know, add it to `tools/unity-typecheck/Stubs.cs`.

## Web previews

Files: `preview/wander/`. Open `index.html` in a browser. A controller works through the browser's Gamepad API.

1. In your world's preview page, add one line before `</body>`:
   ```html
   <script src="../wander/wander-return.js"></script>
   ```
   That gives the page the back key and the corner hint. A page can also call `WanderReturn.back()`,
   and listen for `window.addEventListener("wander:leaving", ...)` to stop its music.
2. In `preview/wander/worlds.js`, add or fill in your entry: `id` (the same as Unity's), `activity`, `blurb`,
   `url` (your page, relative to `preview/wander/`, for example `"../skate-lab/index.html"`), and `card`
   (a 16:10 image) if you have one. Drop `working: true` once Will has picked the name.

A card with no `url` opens `standin.html`, its painted art full screen, so the trip in and back out can be
tried before the world exists.

## Checklist for a new mode

- [ ] Web page has `wander-return.js`; `worlds.js` entry added in card order
- [ ] Unity Trip file registers the same id; id added to `Wander.Order` in the same place
- [ ] A door, portal or console on Haven Isle, with an E / X prompt, and the warlock comes home beside it
- [ ] Pause menu has "home to Haven Isle" and "Back to the Wander cards"; `M` and held Start left free
- [ ] I J K L camera, controller first, nothing inverted
- [ ] `tools/unity-typecheck/check.sh` prints no errors
- [ ] Say in your notes what you tested and what you only assumed

## Not yet tested

Unity can't run in the cloud. As of 20 Dec 2026 every world's Unity code compiles in the check above, but
none of the newer worlds (the Orrery, Skate Lab, the Braes, the Fray, the Welkin, the Veil) has been opened
in the Unity editor yet: looks, shaders, frame rate and the doors' exact spots on the island need a play-test
on Will's Mac. The web launcher was tested in headless Chrome: keyboard, a simulated controller, going into a
world and coming back with `M` and with Start held down.
