# Review: ChatGPT art batch 2 (Art Nouveau props and the fairy)

Branch `chatgpt/art-batch-2`, commit d9215b7 (17 Dec 2026): seven GLB files in `assets/models/`.
Reviewed 19 Dec 2026 by Claude. Rendered in three.js 0.160 (software GL) from three angles each.

| File | Size | What it is | Verdict | Where it went |
|---|---|---|---|---|
| fairy.glb | 4.3 cm tall, 3 meshes | The Daylily: red petal dress, rose glass wings on separate `Wings.L` / `Wings.R` pivots | Lovely. Wings flap well from those pivots. | Six "lead fairies" on Haven Isle, drawn 8.5x, that flit between the fae trees and come to hover in front of the warlock |
| lantern-cap.glb | 40 cm | Peacock-enamel mushroom with gold rim and warm gills | Excellent, reads as a lamp | Two round every fae tree at 6x, gills set glowing |
| bell-lily.glb | 24 cm | Ivory silk bell flower with amber stamens | Excellent | Round the fae trees (5x) and mushroom rings (smaller), nodding in the breeze |
| harp-root.glb | 27 cm wide | Weathered root arch with lichen and amber buds | Good; reads best big | Beside every other fae tree at 10x, buds glowing faintly |
| mirror-dew.glb | 15 cm leaf, 4 cm bead | Silvered water bead on a jade leaf (uses transmission and clearcoat) | Good; transmission may fall back to opaque in URP | Seven along the waterfall lagoon at 9x |
| pilgrim-beetle.glb | 20 cm long | Stag beetle, nacre shell | Excellent detail; static (no legs rig) | Six wandering beetles on the meadows at 4x, slow amble so the still legs don't read as sliding |
| vesper-bell.glb | 12 cm, pivot at the top | Bronze bell with four-lily relief | Excellent | In a timber frame by the longship jetty's ramp at 6x; E / X rings it (it swings on its pivot and tolls) |

No problems found: sensible triangle counts, clean normals, no missing textures. Not yet checked: how glTFast
renders transmission and clearcoat in URP on Will's Mac, and which way the beetle faces (assumed +Z).

Swapping: every file is loaded by name from `unity/Assets/Elsewhere/Resources/Models/Nouveau/`; replace a file
and the game picks it up. Sizes on the island are constants at the top of `Scripts/Island/Nouveau.cs`.
