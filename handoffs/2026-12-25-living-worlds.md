# Living worlds (25 Dec 2026, Claude)

Branch `claude/living-worlds` (from `claude/haven-isle-alive`, with main and `claude/main-quest` merged in). No PR, not merged.

**What it adds.** 15 groups of creatures (764 animals) and six keepers in the eight roaming worlds. Names and lines are proposed, not canon.
Everything about them is in `tools/living-data/build.py`; run it after a change, then `tools/living-data/test.sh`.

**Unity.** `Scripts/Living` and `Resources/Living`. A world calls `LivingWorlds.Make(parent, worldId, focus)` and sets `Ground`; see the small hooks in
`WendRove`, `PaleGame`, `SkateGame`, `SkateLabGame`, `CarGame`, `FrayGame`, `WelkinGame` and `VeilGame`. Each group is one draw call.
Meeting a group or a keeper adds a journal entry through `Journal.Spot`. Sounds need `claude/world-sound`; without it they stay silent.

**Tested.** Compiles in `tools/unity-typecheck`. Swarm movement: C# and JavaScript agree, and all 15 groups stay together, spaced and in range.
The web preview runs in headless Chrome, and every creature and keeper was looked at there.

**Not tested.** Nothing has run in Unity: the shader, shadows, keepers' positions, panels and frame rate are all assumed.
It should queue with the other Mac play-tests.

**Not covered.** The castle realms (Garden, Funeral Express, cathedral, orchard). The Welkin has no keeper, and the Wend keeps its seafarer.
