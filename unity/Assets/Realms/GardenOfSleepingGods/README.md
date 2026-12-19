# The Garden of Sleeping Gods

What it should be: `docs/realms/REALM-SPEC.md`, section 1. Mood reference (not code to port):
`docs/realm-refs/the-garden-of-sleeping-gods-v5.html`.

## What's here now

`GardenOfSleepingGods.cs` is a **stand-in** built in code, so the castle's gateway works today: the mirror
lake, the sleeping god's head, arm, walkable hand and moving index-finger bridge, the breathing chest,
towering mushrooms with glowing gills, the stag spine, the seraph wings, the turtle-shell island, the
Vesperhaven pier, the nameless knight, six crimson vigil lanterns (E to light) and the way home.
Everything solid has a collider.

## Replacing it with the real scene (Gemini in Antigravity)

1. Work on your own branch, for example `gemini/garden-of-sleeping-gods`, never `main`.
2. Build the scene and save it here as `GardenOfSleepingGods.unity` (scene name exactly `GardenOfSleepingGods`).
3. Add it to File > Build Profiles > Scene List.
4. Add two empty GameObjects: `RealmArrival` (where the warlock appears, blue arrow the way he faces)
   and `RealmReturn` (the centre of the way home).
5. Give it its own Directional Light, fog and ambient light. No camera or player in the scene.
6. Colliders on everything solid. Nothing blocky: no cubes, voxels, stepped terrain or pixel textures.
7. Open a pull request into `claude/warlock-unity-stage1` (not `main`) and don't merge it; Will approves merges.

Once the scene is in the build list, the gateway loads it and this stand-in is no longer used.
Large models (over 100 MB) need Git LFS.

## Gemini's scene (branch claude/garden-mushroom-gateway)

`GardenOfSleepingGods.unity` here is Gemini's mushroom-forest build (from `gemini/realm-garden-of-sleeping-gods`),
hooked up by Claude: the bootstrap makes `RealmArrival` (7.2 m in front of the arrival arch) and `RealmReturn`
(the return arch) when the scene loads, leaves the warlock and camera to the castle, only sets the twilight sky
while the garden is the active scene, and walking into the return arch goes home through the gateway. The
scene's own camera is off. Not yet opened in Unity after these changes. Missing from the spec: the six vigil
lanterns. The nameless knight is held until Will decides who he is.
