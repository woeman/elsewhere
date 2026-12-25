# Music and sound for every world (25 Dec 2026)

Branch `claude/world-sound`, built on `claude/haven-isle-alive` (not merged). Merge that one first.

- 24 original pieces, about 75 creature/spell/interface sounds and 11 weather beds, all made by code in `tools/sound/` (README there: which piece plays where, how to swap one).
- `Scripts/Sound/Soundscape.cs` picks music and weather by place, crossfades, and drops under conversation. F3: music on, low, off.
- `Sfx.Play("name", where)` plays a file from `Resources/Sfx` and falls back to the old generated sound; `Sfx.Cue("name")` is for tunes and interface sounds.
- The Pale, the Fray, the Veil's radio and the Wend's accordion keep the music they had.

**Tested:** loudness, peaks, loop joins, tuning (measured); C# compile check adds no errors.
**Not tested:** nobody has listened to it, and it has not run in Unity. `Editor/SoundImport.cs` is outside the compile check.

**To check in Unity:** the title theme plays; it changes on the island, by T look, in the great hall and dungeon, at sea, through each castle realm, in a battle and back; no music doubles up in the Pale, Fray, Veil, Wend, Welkin, Braes or Orrery; F3 works in all of them; creature calls aren't too loud up close; no hitch when a piece first loads.
