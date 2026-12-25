# Living worlds: web preview

The creatures and keepers of the roaming worlds, on a phone or a computer. Status: **PROPOSED**, on `claude/living-worlds`, not merged.
The animals, their numbers and how they move are the same as in Unity. The scenery is only a stand-in for each world, and "you" are a small light.

Open `index.html` in a browser. It loads three.js r128 from cdnjs.

- `living.js`: creatures, characters and words, made by `tools/living-data/build.py`. Don't edit it by hand. Unity reads the same list from `Resources/Living/living.json`.
- `swarm.js`: how groups move, the same as `Swarm.cs`. `tools/living-data/test.sh` checks that they agree.
- `world.js`: meshes (as `LivingMesh.cs`), shader (as `LivingCrowd.shader`), camera and controls. `scenes.js`: the nine places.
- `kit.js`: a copy of `../haven-isle/kit.js`, made by the same build script.

Controls: left half of the screen flies, right half looks. W A S D and I J K L, or a controller's sticks. Nothing is inverted.
