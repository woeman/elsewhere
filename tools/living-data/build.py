#!/usr/bin/env python3
"""Creatures and characters that live in the roaming worlds (not Haven Isle: that is tools/haven-data).

Writes unity/Assets/Elsewhere/Resources/Living/living.json and preview/living-worlds/living.js from one
list, so Unity and the web preview draw and move the same animals. Run it after any change.

Everything said or named here is PROPOSED (Claude, 25 Dec 2026), not canon.

A creature part: m colour (sRGB hex), glow 0..1, j joint, at pivot, w body-wave weight, s shapes.
  joints: "" still, wingL, wingR, legA, legB (diagonal pairs), bell (a jellyfish's pulse)
  lead: only the first few of the group have this part (a stag's antlers); 0 means everyone
  w > 0 sways side to side towards the tail (fish), w < 0 up and down (porpoises, mantas)
Shapes (metres; x right, y up, z forward):
  ["e", x,y,z, rx,ry,rz, pitch?]  smooth ellipsoid   ["c", x,y,z, r,h, pitch?, yaw?]  cone from its base
  ["f", [x,y,z], ...]  thin two-sided blade (wings, fins, tails)
No cubes, voxels or pixel textures.
"""
import json, os, sys
HERE = os.path.dirname(os.path.abspath(__file__)); REPO = os.path.dirname(os.path.dirname(HERE))
sys.path.insert(0, os.path.join(REPO, "tools", "haven-data"))
from art import person, add, cloak, brim, staff, P, sph, tor, cone

def e(x, y, z, rx, ry=None, rz=None, pitch=0): return ["e", x, y, z, rx, ry or rx, rz or rx] + ([pitch] if pitch else [])
def c(x, y, z, r, h, pitch=0, yaw=0): return ["c", x, y, z, r, h, pitch, yaw]
def f(*pts): return ["f"] + [list(p) for p in pts]
def part(m, *s, j="", at=(0, 0, 0), glow=0, w=0, lead=0): return {"m": m, "s": list(s), "j": j, "at": list(at), "glow": glow, "w": w, "lead": lead}
def soft(*pts, n=3):
    """A blade with a rounded outline: a smooth curve through the points. The first and last sit on the body, so that edge stays straight."""
    P = [pts[0]] + list(pts) + [pts[-1]]; out = []
    for i in range(1, len(P) - 2):
        for k in range(n):
            t = k / n; out.append([round(.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3), 4) for a, b, c, d in zip(*P[i - 1:i + 3])])
    return ["f"] + out + [list(pts[-1])]
def mirror(shape):
    if shape[0] == "f": return ["f"] + [[-p[0], p[1], p[2]] for p in shape[1:]]
    s = list(shape); s[1] = -s[1]
    if s[0] == "c": s[7] = -s[7]
    return s
def wings(m, at, *s, glow=0):
    """The right wing's shapes, hinged at `at`, and the left as its mirror."""
    return [part(m, *s, j="wingR", at=at, glow=glow), part(m, *[mirror(q) for q in s], j="wingL", at=(-at[0], at[1], at[2]), glow=glow)]
def both(*s): return [q for a in s for q in (a, mirror(a))]

def bird(body, wing, tip, beak, head=None, neck=0.0, belly=None, crest=None, span=1.0):
    """A bird about a metre long before scaling: body, head, beak, fanned tail, two bent wings."""
    hy, hz = .1 + neck * .12, .42 + neck
    out = [part(body, e(0, 0, 0, .15, .15, .4), f((-.03, .02, -.3), (.03, .02, -.3), (.13, .03, -.68), (0, .04, -.74), (-.13, .03, -.68))),
           part(head or body, e(0, hy, hz, .1, .1, .13)),
           part(beak, c(0, hy - .01, hz + .1, .035, .16, 90)),
           part("#120f12", *both(e(.08, hy + .03, hz + .05, .018)))]
    if neck: out.append(part(head or body, e(0, hy * .55, .3 + neck * .5, .065, .065, .1 + neck * .55, -10)))
    if belly: out.append(part(belly, e(0, -.045, .05, .125, .12, .32)))
    if crest: out.append(part(crest, c(0, hy + .06, hz - .05, .025, .2, -55)))
    s = span
    out += wings(wing, (.1, .06, .05), f((0, 0, .17), (.42 * s, .05, .2), (.45 * s, .04, -.16), (0, 0, -.2)))
    out += wings(tip, (.1, .06, .05), f((.42 * s, .05, .2), (.64 * s, .045, .17), (.85 * s, .03, .06), (1.02 * s, .01, -.16), (.88 * s, .02, -.15), (.68 * s, .03, -.19), (.45 * s, .04, -.16)))
    return out

def beast(coat, dark, belly, leg=.55, body=(.2, .22, .52), neck=(.13, .2, .3), head=(.12, .12, .2), snout=.16, ears=.12, tail=None, tail_m=None, rise=38, lift=0):
    """A four-legged animal standing on y = 0, facing +z."""
    y = leg + body[1] * .75; bz = body[2]
    ny, nz = y + body[1] * .55 + neck[1] * .6, bz * .82
    hy, hz = ny + neck[1] * .75 + lift, nz + neck[2] * .55
    out = [part(coat, e(0, y, 0, *body), e(0, y + .02, bz * .5, body[0] * 1.06, body[1] * 1.1, bz * .5), e(0, ny, nz, neck[0], neck[1], neck[2], -rise), e(0, hy, hz, *head)),
           part(belly, e(0, y - body[1] * .35, .02, body[0] * .82, body[1] * .75, bz * .85), e(0, hy - .03, hz + head[2] * .8, head[0] * .55, head[1] * .55, snout)),
           part(dark, e(0, hy - .015, hz + head[2] * .8 + snout * .95, .03, .025, .025), *both(e(head[0] * .8, hy + .04, hz + head[2] * .45, .02))),
           part(coat, *both(c(head[0] * .6, hy + head[1] * .7, hz - .02, .045, ears, -12, 0)))]
    for x, z, j in ((.62, .72, "legA"), (-.62, .72, "legB"), (.62, -.78, "legB"), (-.62, -.78, "legA")):
        px, pz = x * body[0], z * bz
        out.append(part(coat, e(0, -leg * .22, 0, body[0] * .36, leg * .42, body[0] * .42), j=j, at=(px, leg * 1.05, pz)))
        out.append(part(dark, e(0, -leg * .68, .01, body[0] * .16, leg * .38, body[0] * .17), e(0, -leg * 1.0, .03, body[0] * .2, .035, body[0] * .27), j=j, at=(px, leg * 1.05, pz)))
    if tail: out.append(part(tail_m or coat, tail, w=.6))
    return out

def antlers(y, z):
    s = []
    for a, b in (((.05, y, z), (.2, y + .32, z - .12)), ((.2, y + .32, z - .12), (.3, y + .6, z + .02)), ((.12, y + .16, z - .06), (.16, y + .3, z + .16)), ((.2, y + .32, z - .12), (.33, y + .4, z + .1))):
        s += [f(a, (a[0] + .03, a[1], a[2]), (b[0] + .012, b[1], b[2]), b), f(a, (a[0], a[1], a[2] + .03), (b[0], b[1], b[2] + .012), b)]
    return both(*s)

# group: how it lives. "roam" keeps to a home patch and finds a new one when you leave; "escort" travels with you.
#   low/high: height above the ground (or above the chosen level) in metres. range: how far it strays.
#   sky: the layer is measured from the player's height, not from the ground.
#   leave: how far you go before it finds a new home. near: how close counts as meeting it.
C = []
def creature(id, world, name, says, swarm, count, scale, parts, **k):
    d = dict(id=id, world=world, name=name, says=says, swarm=swarm, count=count, scale=scale, parts=parts,
             way="roam", low=0, high=0, range=40, leave=200, near=25, beat=2.0, amp=30, gait="fly", tune={}, sound="", shadows=False, sky=False)
    d.update(k); C.append(d)

creature("skimmer", "wend", "Lantern skimmers", "They leave the water together, all at once, as if somebody counted.", "shoal", 90, 1.0,
    [part("#2f6f86", e(0, 0, 0, .08, .1, .34), w=1), part("#d9f2ea", e(0, -.035, .03, .065, .07, .27), w=1),
     part("#8ff5e0", *both(e(.07, .01, .08, .012, .016, .16)), glow=.9, w=1), part("#120f12", *both(e(.06, .03, .25, .018))),
     part("#5fb7c0", f((0, 0, -.28), (0, .09, -.41), (0, .18, -.54), (0, .08, -.47), (0, 0, -.43), (0, -.09, -.47), (0, -.2, -.55), (0, -.1, -.41)), w=1)]
    + wings("#9be6e6", (.06, .02, .1), soft((0, 0, .06), (.24, .04, .05), (.44, .06, -.08), (.3, .04, -.1), (0, 0, -.08)), glow=.25),
    way="escort", low=.3, high=3.2, range=22, near=30, beat=9, amp=14, tune=dict(slow=4, fast=11, turn=20, space=1.1, see=2.6))
creature("porpoise", "wend", "Wend porpoises", "Seven of them. They only race ships they like.", "pack", 7, 1.35,
    [part("#46586e", e(0, 0, 0, .26, .27, .85), e(0, -.01, .78, .13, .12, .24), w=-1), part("#e6e9ea", e(0, -.09, .12, .21, .2, .66), w=-1),
     part("#46586e", f((0, .2, .14), (0, .38, .02), (0, .5, -.14), (0, .54, -.26), (0, .4, -.2), (0, .2, -.24)), f((0, 0, -.96), (-.18, .01, -1.02), (-.42, .02, -1.1), (-.26, .01, -.9), (-.05, 0, -.76), (.05, 0, -.76), (.26, .01, -.9), (.42, .02, -1.1), (.18, .01, -1.02)), w=-1),
     part("#33425a", *both(f((.2, -.1, .35), (.56, -.26, .02), (.2, -.12, .1))), w=-1), part("#120f12", *both(e(.17, .04, .68, .025)))],
    way="escort", gait="leap", range=20, near=35, beat=1.1, amp=10, tune=dict(slow=1.6, fast=8, space=4), sound="splash")
creature("rime-fox", "pale", "Rime foxes", "They run beside you for the pleasure of it, and stop when you look sad.", "pack", 6, .8,
    beast("#eef0fa", "#3c3850", "#ffffff", leg=.36, body=(.15, .17, .42), neck=(.11, .15, .2), head=(.12, .11, .15), snout=.13, ears=.17,
          tail=e(0, .5, -.68, .1, .11, .34, 14), tail_m="#cfd8f5"),
    way="escort", gait="run", range=16, near=22, beat=2.6, amp=38, tune=dict(slow=1.2, fast=8, space=3), shadows=True)
creature("snow-finch", "pale", "Snow finches", "Seventy small opinions about the weather.", "flock", 70, .42,
    bird("#f4f2fa", "#e2def0", "#4a4560", "#e8a24a", belly="#ffffff"), low=5, high=26, range=60, leave=230, near=30, beat=7, amp=42, sound="songbird")
creature("comet-moth", "skate", "Comet moths", "Drawn to the black hole. Too light for it to bother with.", "flock", 80, .55,
    [part("#e9dcff", e(0, 0, 0, .08, .08, .28), glow=.25), part("#2a1746", *both(e(.05, .05, .25, .03))),
     part("#ffd7f5", *both(f((.03, .06, .26), (.16, .2, .5), (.05, .07, .27))), glow=.6)]
    + wings("#9c6bff", (.05, .03, .02), soft((0, 0, .18), (.28, .05, .36), (.56, .08, .36), (.64, .07, .16), (.42, .03, -.02), (0, 0, -.06)), glow=.55)
    + wings("#4fe3ff", (.05, .03, .02), soft((0, 0, -.02), (.26, 0, -.02), (.4, -.01, -.18), (.32, -.02, -.38), (.2, -.02, -.62), (.13, -.01, -.36), (0, 0, -.2)), glow=.7),
    low=1.5, high=9, range=13, leave=34, near=12, beat=4.5, amp=48, tune=dict(slow=2, fast=8, fear=5, space=1.1, see=3.2))
creature("star-manta", "skate", "Star mantas", "They surf the planets' wakes and never fall off.", "flock", 5, 1.5,
    [part("#1d1840", e(0, 0, 0, .3, .1, .55), w=-1), part("#8ef0ff", e(0, .07, 0, .03, .04, .4), *both(e(.14, .05, .1, .03), e(.1, .06, -.15, .025)), glow=1),
     part("#6a5bd0", f((-.02, 0, -.5), (.02, 0, -.5), (0, .02, -1.7)), glow=.4, w=-1), part("#8ef0ff", *both(e(.16, .02, .5, .03, .03, .1)), glow=.8)]
    + wings("#2b2466", (.2, 0, .02), soft((0, 0, .45), (.4, .03, .4), (.8, .04, .1), (1.18, .02, -.36), (.76, .01, -.22), (.38, 0, -.3), (0, 0, -.42)), glow=.12)
    + wings("#b07bff", (.2, 0, .02), f((.8, .05, .1), (.95, .046, -.05), (1.08, .036, -.21), (1.18, .03, -.36), (1.04, .036, -.23), (.92, .046, -.09)), glow=.9),
    way="escort", low=7, high=13, range=12, near=16, beat=.7, amp=24, tune=dict(slow=1.6, fast=6, space=4, see=9, fear=4))
creature("park-pigeon", "skate-lab", "Skate Lab pigeons", "They have seen every trick and rated none of them.", "flock", 34, .42,
    bird("#7d8794", "#98a2ad", "#4a525e", "#d9b28a", head="#4c6b68", belly="#a3abb4"), low=2.5, high=11, range=15, leave=60, near=14, beat=6.5, amp=46,
    tune=dict(slow=4, fast=10, fear=6), sound="songbird")
creature("starling", "car", "Braes starlings", "Two hundred and forty birds and one thought.", "flock", 240, .34,
    bird("#2a2636", "#3b3350", "#1d1a28", "#d8b24a"), low=14, high=62, range=95, leave=420, near=110, beat=8, amp=40,
    tune=dict(slow=8, fast=20, turn=24, fear=22, space=1.4, see=4), sound="songbird")
creature("red-deer", "car", "Red deer", "The stag pretends he chose the direction.", "herd", 14, 1.25,
    beast("#9a5a34", "#3a2418", "#d9b48c", leg=.74, body=(.18, .23, .56), neck=(.095, .125, .33), head=(.085, .095, .16), snout=.13, ears=.14, rise=58, lift=.2,
          tail=e(0, 1.0, -.56, .04, .08, .05)) + [part("#d8c7a2", *antlers(1.48, .6), lead=2)],
    gait="run", range=45, leave=330, near=60, beat=1.7, amp=34, shadows=True)
creature("grey-wolf", "horse", "Marches wolves", "They will not touch a galloping horse. They are only curious what happens when it stops.", "pack", 9, 1.05,
    beast("#77756f", "#2b2926", "#b9b3a6", leg=.5, body=(.17, .2, .5), neck=(.14, .19, .24), head=(.12, .12, .17), snout=.17, ears=.13,
          tail=e(0, .56, -.72, .07, .07, .28, -24)),
    gait="run", range=50, leave=260, near=35, beat=2.1, amp=36, tune=dict(fast=11), shadows=True)
creature("lapwing", "horse", "Lapwings", "They were here before the war and will be here after it.", "flock", 60, .5,
    bird("#24403a", "#2f5a4c", "#141c1a", "#2a2320", belly="#f1efe6", crest="#141c1a"), low=9, high=30, range=70, leave=280, near=45, beat=4, amp=48, sound="songbird")
creature("cloud-goose", "dragon", "Fleece geese", "Going somewhere warm. Loudly.", "flock", 44, 1.25,
    bird("#8b7f73", "#a3978a", "#3a332e", "#e08a3c", head="#2b2624", neck=.32, belly="#e9e3d8", span=1.25), sky=True, low=-25, high=30, range=190, leave=900, near=110, beat=2.6, amp=34,
    tune=dict(slow=15, fast=30, turn=18, fear=34, space=3.4, see=9), sound="gull")
creature("drakelet", "dragon", "Drakelets", "This year's hatchlings, pretending they are not following you.", "flock", 11, 2.1,
    [part("#5a9e57", e(0, 0, 0, .13, .13, .42), e(0, .1, .48, .075, .07, .22, -18), e(0, .17, .7, .085, .08, .14), w=.5), part("#d8bb82", e(0, -.045, .03, .105, .1, .34), w=.5),
     part("#5a9e57", e(0, 0, -.66, .05, .05, .42), w=1), part("#5f4632", f((0, .02, -1.0), (.12, .02, -1.16), (0, .02, -1.32), (-.12, .02, -1.16)), w=1),
     part("#e9e0cc", *both(c(.045, .22, .64, .018, .15, -50))), part("#ffb03a", *both(e(.066, .19, .76, .02)), glow=.8)]
    + wings("#7fa66a", (.1, .06, .1), f((0, 0, .18), (.5, .1, .3), (1.05, .04, .02), (.86, .02, -.2), (.62, .03, -.12), (.42, .02, -.3), (.24, .02, -.18), (0, 0, -.24))),
    sky=True, way="escort", low=-9, high=14, range=30, near=60, beat=1.8, amp=40, tune=dict(slow=5, fast=16, space=7, see=18, fear=13, turn=22), sound="wingbeat")
creature("shore-gull", "space", "Launch pad gulls", "Not one of them moves for a rocket.", "flock", 46, .62,
    bird("#f2f3f3", "#c5ccd2", "#2b2f36", "#eab23c", belly="#ffffff", span=1.2), low=10, high=48, range=80, leave=700, near=70, beat=2.8, amp=34,
    tune=dict(fear=20), sound="gull")
creature("veil-jelly", "space", "Veil lanterns", "They live where the air gives up. So quiet that the radio goes soft.", "shoal", 48, 9.0,
    [part("#7fe8ff", e(0, .12, 0, .5, .36, .5), j="bell", glow=.35), part("#ffffff", e(0, .14, 0, .2, .17, .2), j="bell", glow=.9),
     part("#c08bff", *[f((x, -.1, z), (x * 1.12, -.1, z * 1.12), (x * .9, -1.5 - .25 * (i % 3), z * .9)) for i, (x, z) in enumerate(((.36, 0), (.18, .31), (-.18, .31), (-.36, 0), (-.18, -.31), (.18, -.31)))], j="bell", glow=.6, w=.8)],
    gait="drift", sky=True, low=-60, high=70, range=170, leave=1800, near=180, beat=.35, amp=16,
    tune=dict(slow=5, fast=26, turn=10, space=24, see=60, fear=60, align=.8))

# ------------------------------------------------------------------ characters: one keeper for each world you visit on foot or stop in
F = []
def folk(id, world, name, role, art, lines): F.append(dict(id=id, world=world, name=name, role=role, art=art, lines=lines))

folk("hanne-lowlight", "pale", "Hanne Lowlight", "Keeps the lamp at the top of the Pale",
    add(person("slate", "wool", hair="wheat", bun=True, tall=.95, armR=(35, 0, 10)), cloak("tomeblue", .42, .06), *staff("darkwood", 1.75, "lantern"),
        P("scarf", "barnred", [tor(0, 1.5, .01, .11, .045)], p="body")),
    ["Mind the first drop. It's only rude the once.", "The foxes were here before the snow was. Ask them. They won't say.",
     "I light the lamp so the mountain knows where I am. It gets worried.", "Down is easy. Everybody's good at down."])
folk("ollo-spindle", "skate", "Ollo Spindle", "Sweeps the smallest planet",
    add(person("tomeplum", "robe", hair="wool", tall=.92, armL=(20, 0, -10), armR=(40, 0, 6)), *brim("tomeplum", .26, .13, .3, "stargold"), *staff("wood", 1.5),
        P("bristles", "wheat", [cone(0, -1.16, .07, .13, .2)], p="armR")),
    ["Once round before breakfast. Twice if I've had a letter.", "Everything rolls downhill here, and there isn't any downhill. Think about that.",
     "The moths are fine. Don't lend them anything.", "If you fall off, fall towards something."])
folk("dot-marrow", "skate-lab", "Dot Marrow", "Feeds the pigeons, judges nobody",
    add(person("tomegreen", "tomegreen", hair="cowwhite", bun=True, tall=.88, armL=(42, 0, -6)), P("bag", "parchment", [sph(0, -.62, .06, .09, .12, .08)], p="armL"),
        P("scarf", "pumpkin", [tor(0, 1.5, .01, .11, .04)], p="body")),
    ["That one's called Regret. That one's also called Regret.", "You nearly had it. They all saw.", "Crumbs?", "I used to skate. The stairs won."])
folk("fergus-tarn", "car", "Fergus Tarn", "Shepherd, and reluctant marshal",
    add(person("tomegreen", "wheat", hair="hide", tall=1.04, hem=.33, armR=(30, 0, 10)), cloak("hide", .43, .1), *staff("wood", 1.8),
        P("cap", "slate", [sph(0, .235, .01, .135, .05, .16)], p="head"), P("beard", "beard", [sph(0, .03, .05, .102, .11, .075)], p="head")),
    ["Second gear for the cattle grid. First if you like your teeth.", "That's no a road, that's a suggestion.",
     "The starlings go up at dusk. Pull over. It's the law, or it should be.", "Lost a ewe to a rally once. She came third."])
folk("isbel-crake", "horse", "Isbel Crake", "Mends drums for both sides",
    add(person("barnred", "hide", hair="castleroof", long_hair=True, tall=.98, armL=(48, 0, -4), armR=(52, 0, 4)),
        P("drum", "parchment", [["lathe", 0, 1.0, .33, 14, [[0, -.1], [.17, -.1], [.185, 0], [.17, .1], [0, .1]]]], p="body"),
        P("rims", "darkwood", [tor(0, 1.1, .33, .17, .015), tor(0, .9, .33, .17, .015)], p="body")),
    ["Both sides pay me. Both sides march in time. You're welcome.", "The wolves keep to the edges. Keep moving and so will you.",
     "They'll want another battle tomorrow. They always say it's the last one.", "Listen for the lapwings. When they stop, duck."])
folk("pim-ashdown", "space", "Pim Ashdown", "Minds the launch pad",
    add(person("iron", "pumpkin", hair="hair", tall=.94, armL=(10, 0, -8), armR=(10, 0, 8)), P("goggles", "gold", [tor(0, .21, .02, .118, .018)], p="head"),
        P("lens", "arcane", [sph(-.045, .225, .125, .034, .034, .02), sph(.045, .225, .125, .034, .034, .02)], p="head")),
    ["Pad's clear. Pad's as clear as the gulls allow.", "Past the Veil there are lanterns. Nobody lit them. Go slow and they'll come and look at you.",
     "I've counted down four hundred times. Never once been asked up.", "If a bit falls off, bring it back. I'll know which bit."])

def main():
    ids = [x["id"] for x in C + F]; assert len(ids) == len(set(ids))
    data = {"creatures": C, "folk": F}
    text = json.dumps(data, separators=(",", ":"), ensure_ascii=False)
    out = os.path.join(REPO, "unity/Assets/Elsewhere/Resources/Living"); os.makedirs(out, exist_ok=True)
    open(os.path.join(out, "living.json"), "w").write(text + "\n")
    # The web page also needs the swatches the characters are painted with.
    import re
    haven = open(os.path.join(REPO, "preview/haven-isle/haven.js")).read()
    palette = json.loads(haven[haven.index("{"):haven.rindex("}") + 1])["palette"]
    used = {p["m"] for q in F for p in q["art"]["parts"]}
    missing = used - set(palette); assert not missing, missing
    open(os.path.join(REPO, "preview/living-worlds/living.js"), "w").write("// Made by tools/living-data/build.py. Don't edit.\nwindow.LIVING = " + text + ";\nwindow.HAVEN = " + json.dumps({"palette": {k: palette[k] for k in sorted(used)}}) + ";\n")
    kit = open(os.path.join(REPO, "preview/haven-isle/kit.js")).read()
    open(os.path.join(REPO, "preview/living-worlds/kit.js"), "w").write("// A copy of ../haven-isle/kit.js, made by tools/living-data/build.py. Edit that one.\n" + kit)
    print(len(C), "creatures,", sum(x["count"] for x in C), "animals,", len(F), "characters")
main()
