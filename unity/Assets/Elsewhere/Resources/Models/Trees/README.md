# Trees

The island's trees are drawn in code (`Scripts/Island/Flora.cs`) until the Meshy trees Will liked are downloaded.

To swap a kind for a real model, put the file in its own folder with the same name:

| Kind | Path |
|---|---|
| Oak | `Trees/Oak/Oak.glb` |
| Pine | `Trees/Pine/Pine.glb` |
| Birch | `Trees/Birch/Birch.glb` |
| Blossom (the orchard and the pink trees) | `Trees/Blossom/Blossom.glb` |
| Fae (the rare glowing tree the fairies gather round) | `Trees/Fae/Fae.glb` |

Every tree of that kind then uses the model, scaled to the stand-in's height, turned at random, with a trunk collider. The ferns and mushroom rings at its foot stay. Add each model's author and licence to `unity/CREDITS.md`.
