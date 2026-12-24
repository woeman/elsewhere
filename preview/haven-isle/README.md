# Haven Isle: web preview

A small version of the island for a phone or a computer: meet the ten islanders, do their favours, battle or befriend the
sixteen creatures, and keep a journal (saved in the browser). Status: **PROPOSED**, on `claude/haven-isle-alive`, not merged.

Open `index.html` through any local web server started at the repo root (The Commuter's model is read from `unity/`).
A copy to play: https://claude.ai/artifact/ViPUuvgB8aspCxHQ1HBBMe (private to Will).
It loads three.js r128 from cdnjs. You tap a person or creature to travel there; you don't walk. The Unity game does that part.

- `haven.js`: words, shapes, places and battle numbers, made by `tools/haven-data/build.py`. Don't edit it by hand.
- `battle.js`: the battle rules, the same as `BattleCore.cs`. `tools/haven-data/test.sh` checks that they agree.
- `kit.js`: draws and moves the figures, a port of `HavenFigure.cs`. `island.js`: the ground (from `HavenIsle.Height`) with
  simple stand-in buildings. `game.js`: travelling, talk, favours, battles, journal.
- `commuter.js`: a copy of `../shared/commuter.js`. Edit the shared one and run `../shared/sync-commuter.sh`.
- `tests/play-through.js`: plays everything by pressing the page's own buttons.

Keys: J and L turn the map, I and K tilt it, 1 to 9 choose, Enter goes on.
