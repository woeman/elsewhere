# Elsewhere's sound

All of it is made by the scripts in this folder: arithmetic, no samples, no recordings from anywhere, no music
generator. The tunes are original. So nothing here needs a licence or a credit.

    pip install numpy scipy soundfile pyloudnorm
    python3 render.py              # music, about 2.5 minutes (or: render.py feast battle)
    python3 render_sfx.py          # creatures, spells, weather (or: render_sfx.py rooster)

Both take `--draft DIR` to write somewhere else first. The same input always makes the same sound.

| File | What |
|---|---|
| `synth.py` | the instruments, drums, reverb and echo, and the mixer (levels are in dB beside the tune) |
| `music.py` | the 24 pieces, written as notes: `"A4:1 D5:2"` is A for one beat, D for two |
| `sfx.py` | one-shot sounds and the looping beds (wind, sea, rain, night, fire...) |

## Where each piece plays

`unity/Assets/Elsewhere/Scripts/Sound/Soundscape.cs` picks music for the title, the island, its seas and the castle's realms.

| Piece (`Resources/`) | Plays |
|---|---|
| `Music/title` | title screen: the Elsewhere theme |
| `Music/haven-day`, `haven-night`, `haven-dream` | Haven Isle in its three looks (T): the same theme, three moods |
| `Music/feast`, `dungeon` | the great hall, the dungeon under it |
| `Music/battle` | creature battles |
| `Music/sail`, `deep`, `cove`, `lumen` | home waters, the Howling Deep, the Drowned Cove, the Lumen Sea |
| `Music/drift` | space above the island |
| `Music/garden`, `express`, `cathedral`, `clockwork` | the four realms, each in key with the drone its world already hums |
| `Welkin/Music/sea`, `cloud`, `above`, `edge` | dragon flight: one piece at four heights, all running together, faded by altitude |
| `Car/Music/...`, `Skate/Music/...` | the Braes and the Orrery, in turn |

The Pale, the Fray, the Veil's radio and the Wend's accordion already made their own music and are unchanged.

**To use a different track** (Cadence, or anything else): save it over the file of the same name. Nothing else to change.
**F3** in the game: music on, low, off.
**A new sound:** add it to `SOUNDS` in `sfx.py`, render, then `Sfx.Play("name", where)` or, for a tune or interface sound, `Sfx.Cue("name")`.
**A new realm:** give it a piece in `Soundscape.PickMusic`; until then it gets `drift`.

## Checked, and not

Measured: loudness, peaks, that loops join, tuning of every instrument, and tune notes that clash with their chord.
The C# is compile-checked. Not checked: how any of it *sounds* (nobody has listened yet), and nothing has run in Unity.
