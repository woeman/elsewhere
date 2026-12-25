# The hearth: one quest across the worlds

Branch `claude/main-quest`, on top of `claude/haven-isle-alive`. Not merged. **All the story and dialogue is PROPOSED, not canon.** The knight and the ghost coach are not part of it.

The feasting hall's hearth has burned low because its seven embers blew out through the portals. Vesper Grange starts the quest; seven islanders each give a lead. Embers can be found in any order, even before talking to anyone, and nothing is locked behind them. Laying all seven relights the hearth and brings the islanders to a feast.

| World (Wander id) | Islander | What to do there | Gift, saved in the journal |
|---|---|---|---|
| The Wend (`wend`) | Elowen Shore | Get within 40 m of a giant creature | Undertow, a battle spell |
| The Pale (`pale`) | Moth Wren | Ride down to the Turn | Slower, longer glide |
| The Orrery (`skate`) | Torren Plank | Leap from planet to planet | Seven jumps instead of five |
| The Braes (`car`) | Bram Hiveward | Pass a speed trap at 80 mph | Faster boosted flight |
| The Fray (`horse`) | Captain Biddy | Hearten both hosts in one battle | A rook companion |
| The Welkin (`dragon`) | Redmorn | Reach the thin sky | Faster climbing |
| The Veil (`space`) | Quill Drift | Climb through the Veil | Starfall, a battle spell |

Skate Lab has no ember.

## Working on it
- Words, rules and gift numbers: `Scripts/Haven/Embers.cs`. A world only calls `Embers.Find("its id")`.
- Saving: `Journal.cs`, same save key as before with extra lists.
- Creature seen in another world: `Journal.Spot("wend", "Sea serpent")`. Safe every frame; it appears on the journal's Creatures page. Use `Befriend` or `Beat` only for ids in `haven.json`.
- The two spells follow the same rules in `BattleCore.cs` and `preview/haven-isle/battle.js`, but are only switched on in Unity.

## Tested
- `tools/haven-data/test.sh`: C# and web battle rules agree; quest played in 400 random orders with saving and reloading between steps; an older journal loads and keeps its contents. This runs the real quest and journal code outside Unity with a stand-in for Unity's JSON and saving.
- `tools/unity-typecheck/check.sh`: no errors outside the known false ones in `Realms/`.

## Not tested
- Nothing here has run in Unity. Looks, where the feast guests stand, panel positions, and whether each world's task feels right are assumptions from reading the code. So is battle balance with the new spells.
- On a Mac: run the build with `-elsewhereEmbers -embersOut DIR`. It uses a separate test journal, photographs the hearth, gifts and feast, then quits. It does not visit the worlds; those seven tasks need someone to play them.
