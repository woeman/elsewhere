#!/usr/bin/env python3
"""Builds the Haven Isle data the game reads at run time:
  unity/Assets/Elsewhere/Resources/Haven/haven.json   (Unity: Resources.Load("Haven/haven"))
  preview/haven-isle/haven.js                         (the web version: window.HAVEN)
from Grok's text (unity/Assets/Elsewhere/Text/...), the art in art.py, and the places, favours and
battle numbers below. Edit those, then run:  python3 tools/haven-data/build.py
"""
import json, pathlib, re, sys
HERE = pathlib.Path(__file__).resolve().parent; ROOT = HERE.parents[1]
sys.path.insert(0, str(HERE))
import art
E = ROOT / "unity/Assets/Elsewhere"; N = E / "Text/npcs/haven-isle"
load = lambda p: json.loads(p.read_text(encoding="utf-8"))
barks, reactions, monologues = (load(N / f"{k}.json") for k in ("barks", "reactions", "monologues"))

# id: name, role, spot (x, z in the island file's coordinates), faces (x, z)
PEOPLE = {
    "elowen-shore": ("Elowen Shore", "Ferry keeper", (0.7, 93), (12, 100)),
    "torren-plank": ("Torren Plank", "Boat mender", (4.6, 77), (0, 84)),
    "lira-net": ("Lira Net", "Shore fisher", (18, 85.5), (24, 100)),
    "quill-drift": ("Quill Drift", "Tide marker", (-24, 80), (-28, 100)),
    "bram-hiveward": ("Bram Hiveward", "Beekeeper", (25.5, 5.8), (22, 12)),
    "moth-wren": ("Moth Wren", "Herbalist", (5.5, -36), (2, -30)),
    "nessa-low": ("Nessa Low", "Tender of the small cows", (-12.6, 34), (-5, 37)),
    "captain-biddy": ("Captain Biddy", "Captain of the chicken guards", (0.5, 11), (-6, 6)),
    "redmorn": ("Redmorn", "The angry rooster", (-3, 24), (-3, 10)),
    "vesper-grange": ("Vesper Grange", "Castle groundskeeper", (-8.8, -105.4), (-4, -98)),
}

# One favour each, from Grok's haven-isle.md. Every keepsake adds 3 to the warlock's nerve.
FAVOURS = {
    "elowen-shore": dict(title="The lost oar", ask="An oar went over the side and drifted in among the cove rocks. Bring it back before it gets ideas.",
        steps=[dict(do="gather", what="oar", text="Find the oar among the cove rocks", take="Pull the oar out of the rocks", spots=[(-12.5, 87)])],
        keepsake="Salt-glass charm", about="Keeps one pocket dry."),
    "bram-hiveward": dict(title="Stand very still", ask="One hive is restless. Stand by it while I look, and don't move. They hate a fidget.",
        steps=[dict(do="wait", text="Stand still by the restless hive", secs=12, spots=[(28.2, 4.4)])],
        keepsake="Comb of dark honey", about="Still warm. Still humming."),
    "captain-biddy": dict(title="The lost whistle", ask="My whistle is somewhere in the tall grass near the cliff. The guards are pretending not to have noticed.",
        steps=[dict(do="gather", what="whistle", text="Find the whistle in the long grass by the cliff", take="Pick up the whistle", spots=[(-16.5, -66)])],
        keepsake="Guard's white feather", about="For the hat. You are now, technically, on parade."),
    "redmorn": dict(title="What circles the fence", ask="Something is wearing my shadow in my yard. Deal with it. I am not asking. I am crowing.",
        steps=[dict(do="battle", creature="yard-shadow", text="Win or befriend the Yard Shadow", spots=[])],
        keepsake="Bright red feather", about="He will say you stole it."),
    "nessa-low": dict(title="Stones on the cow path", ask="There are stones on the path down to the spring. The little ones trip. Would you clear them?",
        steps=[dict(do="gather", what="stone", text="Clear the stones from the cow path", take="Lift the stone clear", spots=[(-15.5, 47.5), (-12, 51.5), (-8, 55), (-4, 58.5)])],
        keepsake="Quiet cowbell", about="Rings only when you are near home."),
    "torren-plank": dict(title="Dry oakum", ask="I'm out of oakum. There's a dry bale up behind the barn. Bring it before the pitch sets.",
        steps=[dict(do="gather", what="oakum", text="Fetch the bale of oakum from behind the barn", take="Take the oakum", spots=[(-12, -43.5)])],
        keepsake="Unsnapping line", about="He says it will not snap. He says it twice."),
    "vesper-grange": dict(title="Fallen stones", ask="The cliff let go of some stones last night. They are on the path. I would rather they were not.",
        steps=[dict(do="gather", what="stone", text="Clear the fallen stones from the cliff path", take="Roll the stone off the path", spots=[(-8, -69), (-14.5, -79), (-15.5, -89.5), (-1, -96)])],
        keepsake="Garden-gate key", about="Small, cold, and slightly too heavy."),
    "lira-net": dict(title="The day's catch", ask="Run this basket up to the farmhouse for me? Quickly. One of them is still making suggestions.",
        steps=[dict(do="go", text="Leave the basket by the farmhouse well", take="Set the basket down", spots=[(-12.4, 6.6)])],
        keepsake="Carved bone hook", about="She has promised to save you the best fish."),
    "moth-wren": dict(title="The driest bed", ask="The far bed is thirsty. The spring by the lagoon has the right sort of water. The well has the wrong sort.",
        steps=[dict(do="go", text="Fill the can at the lagoon", take="Fill the watering can", spots=[(-29, -2)]),
               dict(do="go", text="Water the dry herb bed", take="Water the herbs", spots=[(8.6, -38)])],
        keepsake="Pot of living soil", about="Do not leave it alone with other soil."),
    "quill-drift": dict(title="The reach of the tide", ask="Tell Elowen the tide will reach the seventh post tonight. Use those words. She'll know.",
        steps=[dict(do="talk", to="elowen-shore", text="Tell Elowen the tide will reach the seventh post", spots=[],
                    say=["The seventh post. Tonight.", "Then I'll move the ferry up a rope. Tell Quill the water and I have spoken."])],
        keepsake="Chart of quiet coves", about="Folded so many times it has opinions about folding."),
}

# Spot, and what each of the four moves does, in the order Grok wrote them:
# strike hurts; heavy is slow and hurts twice as much (ward it); drain hurts and heals it;
# hinder halves your next spell; guard halves what you do this turn.
CREATURES = {
    "small-herdling": ((-14.5, -48), "strike hinder guard guard"),
    "guard-fledgling": ((-19.5, 8.5), "strike heavy hinder guard"),
    "hive-drone": ((30.5, 6.8), "hinder strike hinder guard"),
    "yard-shadow": ((-13.4, 21), "strike drain heavy hinder"),
    "tide-lurker": ((27, 86.5), "guard drain strike hinder"),
    "gull-choir": ((0, 106.5), "hinder heavy guard strike"),
    "net-wraith": ((8.5, 86), "hinder strike heavy strike"),
    "cove-maw": ((-15, 90), "heavy strike hinder strike"),
    "ledge-watcher": ((-17.3, -84.6), "hinder strike strike guard"),
    "ivy-crawler": ((3.5, -104.4), "strike hinder drain guard"),
    "cliff-choir": ((5.4, -100), "hinder heavy strike guard"),
    "drop-maw": ((26, -121.4), "heavy strike hinder strike"),
    "cellar-drip": ((-12.6, -130.6), "guard strike hinder drain"),
    "barrel-shift": ((-4.2, -131.4), "strike strike hinder heavy"),
    "chain-rattle": ((-3.4, -127), "strike heavy guard strike"),
    "root-mouth": ((-8.4, -131.6), "heavy drain strike hinder"),
}
TIER = {"farm": 0, "sea": 1, "cliff": 2, "castle": 3}
NERVE = {"shy": 18, "curious": 22, "grumpy": 26, "vicious": 30}
POWER = {"shy": 3, "curious": 4, "grumpy": 5, "vicious": 6}
KIND = {"shy": 20, "curious": 24, "grumpy": 16, "vicious": 12}

# Friends who come from other worlds (the main quest, Scripts/Haven/Embers.cs), Unity only: id: name, description, what it does when you say hello.
COMPANIONS = {
    "fray-rook": ("Fray Rook", "A standard-bearer's rook with no standard left to bear. It has decided you'll do.", "It drops something shiny in your hat. It wants it noted."),
}

out = {"people": [], "creatures": []}
for pid, (name, role, spot, face) in PEOPLE.items():
    rum = load(N / f"rumours/{pid}.json")
    assert len(rum) == 12 and all(r["truth"] in ("true", "false", "unknown") for r in rum), pid
    assert set(reactions[pid]) >= {"greet", "farewell", "gift", "ignored", "night", "after_battle", "low_health"}, pid
    f = dict(FAVOURS[pid]); f["steps"] = [dict(s, spots=[list(p) for p in s["spots"]]) for s in f["steps"]]
    out["people"].append(dict(id=pid, name=name, role=role, spot=list(spot), face=list(face), barks=barks[pid], reactions=reactions[pid],
        monologues=monologues[pid], rumours=rum, favour=f, art=art.ISLANDERS.get(pid)))
for area, tier in TIER.items():
    for c in load(E / f"Text/battles/creatures/{area}.json"):
        spot, kinds = CREATURES[c["id"]]; kinds = kinds.split(); t = c["temperament"]
        assert len(kinds) == len(c["moves"]) == 4, c["id"]
        out["creatures"].append(dict(id=c["id"], name=c["name"], area=area, description=c["description"], temperament=t, spot=list(spot),
            nerve=NERVE[t] + 3 * tier, power=POWER[t] + tier // 2, kind=KIND[t],
            moves=[dict(name=m["name"], effect=m["effect"], does=k) for m, k in zip(c["moves"], kinds)],
            start=c["battle_start"], creature_won=c["on_win"], creature_lost=c["on_lose"], befriend=c["befriend_line"], art=art.CREATURES[c["id"]]))
assert len(out["people"]) == 10 and len(out["creatures"]) == 16

mats = (E / "Scripts/Core/Mats.cs").read_text()
used = {p["m"] for g in ("people", "creatures") for q in out[g] if q["art"] for p in q["art"]["parts"]}
companions = [dict(id=i, name=n, description=d, befriend=b, art=art.COMPANIONS[i]) for i, (n, d, b) in COMPANIONS.items()]
num = r"\s*([\d.]+)f?\s*"; col = rf"C\({num},{num},{num}\)"
palette = {}
for m in re.finditer(rf'\b([DE])\("(\w+)",\s*{col},\s*{col},\s*{col}(?:,\s*{col},\s*{col},\s*{col})?', mats):
    g = [float(v) if v else 0 for v in m.groups()[2:]]
    palette[m[2]] = {"c": [g[0:3], g[3:6]], "e": [g[9:12], g[12:15]]}
for m in re.finditer(rf'\b(Same|Glow)\("(\w+)",\s*{col}(?:,\s*{col})?', mats):
    g = [float(v) if v else 0 for v in m.groups()[2:]]
    palette[m[2]] = {"c": [g[0:3]] * 2, "e": [g[3:6]] * 2}
used |= {p["m"] for p in art.REDMORN["parts"]}
missing = used - set(palette)
missing |= {p["m"] for c in companions for p in c["art"]["parts"]} - set(palette)
assert not missing, f"no swatch in Mats.cs for {missing}"

j = json.dumps(dict(out, companions=companions), ensure_ascii=False, separators=(",", ":"))
u = E / "Resources/Haven"; u.mkdir(parents=True, exist_ok=True); (u / "haven.json").write_text(j, encoding="utf-8")
w = ROOT / "preview/haven-isle"; w.mkdir(parents=True, exist_ok=True)
(w / "haven.js").write_text("// Made by tools/haven-data/build.py. Don't edit by hand.\nwindow.HAVEN=" + json.dumps(dict(out, palette=palette, redmorn=art.REDMORN), ensure_ascii=False, separators=(",", ":")) + ";\n", encoding="utf-8")
print("people", len(out["people"]), "creatures", len(out["creatures"]), "mats", len(used), "json KB", len(j) // 1024)
