# Wander: how a world joins the launcher

Will wants to reach every world without walking to his quarters first. The title screen has a
**Wander** button. It opens seven cards, each with a picture and the world's activity name
("a drop on the Pale"). Choosing a card goes straight into that world. Every world has the same
back key, which returns to the cards. The walk from Haven Isle through the portals stays as it is,
under **Haven Isle** on the title screen.

**Back key, everywhere:** `M` on the keyboard, or hold **Start** on a controller for half a second.
Don't bind `M` or a long press of Start to anything else in your world.
(A quick tap of Start is still "home" on the island.)

Card order and ids: `wend`, `pale`, `skate`, `car`, `horse`, `dragon`, `space`.
Each id already has a placeholder card. Registering with the same id replaces it.

## Unity

Code: `unity/Assets/Elsewhere/Scripts/Wander/`.

| File | What it does |
|---|---|
| `Wander.cs` | `WanderWorld` (one card) and `Wander` (the register, `Go`, `GoHavenIsle`, `ReturnToMenu`, the `Leaving` event) |
| `WanderMenu.cs` | The title screen and the cards. Controller first: stick or d-pad, A to go, B to go back. Keyboard: arrows or WASD, Enter or Space, Esc |
| `WanderReturn.cs` | The back key, in every scene. It also runs a world's `Arrive` hook and shows a "back to Wander" hint for a few seconds |
| `WanderWorlds.cs` | The seven placeholder cards. The Wend card (boards the longship) and the space card (boards the Rebethan ship) already work on Haven Isle |
| `Editor/WanderSetup.cs` | Makes `Assets/Elsewhere/Scenes/Title.unity` and puts it first in the build's scene list. The build scripts call it too |

To register, add one file to your world's own folder:

```csharp
using UnityEngine;

namespace Elsewhere
{
    static class PaleWander
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Wander.Register(new WanderWorld
        {
            Id = "pale",                         // must match the card's id
            Activity = "a drop on the Pale",     // the big words on the card
            Blurb = "Fall from the saucer and ski to the bottom of the world.",
            Scene = "PaleSki",                   // a scene in the build's scene list
            Card = "Wander/Cards/pale",          // a Texture2D at Resources/Wander/Cards/pale.png (16:10)
            Arrive = null,                       // optional, see below
        });
    }
}
```

- **A world with its own scene:** set `Scene` to that scene and add it to the build's scene list
  (for example from your own editor setup, the way `WanderSetup` does it). The scene builds itself in
  `Start` just like the island. `Arrive` is usually not needed.
- **A world that lives on Haven Isle** (the longship, the UFO pad, the skate room): set `Scene = Wander.IslandScene`
  and give an `Arrive` action that puts the player straight into the activity. `Arrive` runs two frames
  after the island has loaded, so every `Start` has already built the world. See `WanderWorlds.cs` for the
  longship and spaceship examples.
- **Telling where the player came from:** `Wander.CameFromMenu` is true while the world was picked on the menu.
  `Wander.Current` is the card that was picked.
- **Before leaving:** `Wander.Leaving += ...` to stop music or save. A world's own pause menu can call
  `Wander.ReturnToMenu()`.
- **Card picture:** put a 16:10 PNG at `Assets/Elsewhere/Resources/Wander/Cards/<id>.png`. Until then the menu paints
  a placeholder from `TintTop` and `TintBottom`.
- Until `Scene` names a scene that is in the build, the card shows **Being built** and can't be picked.

## Web previews

Files: `preview/wander/`. Open `index.html` in a browser. A controller works through the browser's Gamepad API.

1. In your world's preview page, add one line before `</body>`:
   ```html
   <script src="../wander/wander-return.js"></script>
   ```
   That gives the page the back key and the corner hint. A page can also call `WanderReturn.back()`,
   and listen for `window.addEventListener("wander:leaving", ...)` to stop its music.
2. In `preview/wander/worlds.js`, fill in your entry: `url` (your page, relative to `preview/wander/`,
   for example `"../pale-ski/index.html"`), and `card` (a 16:10 image) if you have one.
   Drop `working: true` once Will has picked the name.

A card with no `url` opens `standin.html`, its painted art full screen, so the trip in and back out can be
tried before the world exists.

## Not yet tested

Unity can't run in the cloud, and Will's Mac is offline (19 Dec 2026). The Unity scripts haven't been
compiled or played yet. The web preview was tested in headless Chrome: keyboard, a simulated controller,
going into a world and coming back with `M` and with Start held down.
