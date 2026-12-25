"""Islanders and creatures as plain shape lists, so Unity (Haven/ArtKit.cs) and the web preview draw the same thing.

A figure is {"height", "anim", "parts": [...]}. A part is a pivot with one material:
  n name, p parent part (or none), at [x,y,z], rot [x,y,z] degrees, m swatch in Mats.cs, s shapes.
Shapes (x right, y up, z forward; figures face +z):
  ["sphere",x,y,z,rx,ry,rz]  ["cone",x,y,z,r,h]  ["taper",x,y,z,r0,r1,h]
  ["torus",x,y,z,R,r]  ["beam",ax,ay,az,bx,by,bz,width,thick]  ["lathe",x,y,z,sides,[[r,y],...]]
No cubes, voxels or pixel textures.
"""
import math, random

def P(n, m, s, at=(0, 0, 0), p=None, rot=None):
    d = {"n": n, "m": m, "s": s}
    if any(at): d["at"] = [round(v, 3) for v in at]
    if p: d["p"] = p
    if rot: d["rot"] = list(rot)
    return d

def sph(x, y, z, rx, ry=None, rz=None):
    return ["sphere"] + [round(v, 3) for v in (x, y, z, rx, rx if ry is None else ry, rx if rz is None else rz)]
def cone(x, y, z, r, h): return ["cone"] + [round(v, 3) for v in (x, y, z, r, h)]
def tap(x, y, z, r0, r1, h): return ["taper"] + [round(v, 3) for v in (x, y, z, r0, r1, h)]
def tor(x, y, z, R, r): return ["torus"] + [round(v, 3) for v in (x, y, z, R, r)]
def beam(a, b, w, t=None): return ["beam"] + [round(v, 3) for v in (*a, *b, w, w if t is None else t)]
def lathe(x, y, z, prof, n=14): return ["lathe", x, y, z, n, [[round(r, 3), round(h, 3)] for r, h in prof]]

def eyes(m, y, z, gap, r, parent="head"):
    return P("eyes", m, [sph(-gap, y, z, r), sph(gap, y, z, r)], p=parent)

# ------------------------------------------------------------------ people

def person(robe, top, sleeve=None, hair="hair", skin="skin", hem=0.31, armL=(8, 0, -9), armR=(8, 0, 9), tall=1.0,
           bun=False, long_hair=False, bald=False, belt="darkwood"):
    """A robed figure: skirt or coat to the ground, torso, head on a pivot, two arms that swing from the shoulder."""
    sleeve = sleeve or top
    parts = [
        P("body", robe, [lathe(0, 0, 0, [(0, .03), (hem, .03), (hem * .97, .12), (hem * .78, .5), (.19, .88), (.175, .98), (0, .99)])]),
        P("boots", "hide", [sph(-.1, .05, hem - .06, .07, .06, .12), sph(.1, .05, hem - .06, .07, .06, .12)], p="body"),
        P("torso", top, [lathe(0, 0, 0, [(0, .93), (.18, .93), (.2, 1.1), (.225, 1.34), (.17, 1.47), (.075, 1.53), (0, 1.54)])], p="body"),
        P("belt", belt, [tor(0, .97, 0, .185, .028)], p="body"),
        P("head", skin, [tap(0, -.05, 0, .055, .05, .1), sph(0, .14, .01, .108, .135, .118), sph(0, .125, .128, .022, .034, .03),
                         sph(-.108, .135, 0, .02, .035, .025), sph(.108, .135, 0, .02, .035, .025)], at=(0, 1.53, 0), p="body"),
        eyes("pupil", .165, .112, .042, .0155),
        P("mouth", "mouth", [sph(0, .068, .112, .026, .007, .012)], p="head"),
    ]
    if not bald:
        cap = [sph(0, .2, -.025, .121, .105, .125)]
        if long_hair: cap += [sph(-.1, .06, -.035, .042, .19, .07), sph(.1, .06, -.035, .042, .19, .07), sph(0, 0, -.09, .115, .25, .05)]
        if bun: cap += [sph(0, .27, -.11, .062)]
        parts.append(P("hair", hair, cap, p="head"))
        parts.append(P("brows", hair, [beam((-.066, .2, .114), (-.022, .194, .124), .014), beam((.022, .194, .124), (.066, .2, .114), .014)], p="head"))
    for n, side, rot in (("armL", -1, armL), ("armR", 1, armR)):
        parts.append(P(n, sleeve, [sph(0, 0, 0, .078), tap(0, -.52, 0, .068, .07, .52)], at=(side * .215, 1.4, 0), p="body", rot=rot))
        parts.append(P("hand" + n[-1], skin, [sph(0, -.565, .01, .042, .06, .04)], p=n))
    fig = {"height": round(1.8 * tall, 2), "scale": tall, "anim": "person", "parts": parts}
    return fig

def add(fig, *parts): fig["parts"] += parts; return fig

def cloak(m, hem=.4, drop=.12, collar=True):
    s = []
    n = 9
    for i in range(n):
        a0, a1 = [math.pi * (1.08 + .84 * k / n) for k in (i, i + 1)]
        t = (math.cos(a0) * .21, 1.46, math.sin(a0) * .17); b = (math.cos(a0) * hem, drop, math.sin(a0) * hem * .9)
        t2 = (math.cos(a1) * .21, 1.46, math.sin(a1) * .17); b2 = (math.cos(a1) * hem, drop, math.sin(a1) * hem * .9)
        mt = [(p + q) / 2 for p, q in zip(t, t2)]; mb = [(p + q) / 2 for p, q in zip(b, b2)]
        s.append(beam(mt, mb, math.dist(b, b2) * (1.02 if i % 2 else .9), .03))
    if collar: s.append(tor(0, 1.47, -.01, .15, .045))
    return P("cloak", m, s, p="body")

def brim(m, r, crown=.13, h=.14, band=None):
    out = [P("hat", m, [lathe(0, 0, 0, [(0, .235), (r, .2), (r * 1.01, .222), (crown * 1.05, .262), (crown, .262 + h * .8), (crown * .6, .262 + h), (0, .27 + h)], 18)], p="head")]
    if band: out.append(P("hatband", band, [tor(0, .275, 0, crown * 1.04, .014)], p="head"))
    return out

def staff(m, h=1.7, knob=None, hand="armR"):
    s = [beam((0, -.6 - .55, .07), (0, h - 1.15, .07), .035)]
    out = [P("staff", m, s, p=hand, rot=None)]
    if knob: out.append(P("knob", knob, [sph(0, h - 1.1, .07, .05)], p=hand))
    return out

ISLANDERS = {}
ISLANDERS["elowen-shore"] = add(person("slate", "slate", hair="wool", long_hair=True, tall=1.06, armR=(28, 0, 12), belt="rope"),
    cloak("castleroof", .42, .06),
    P("rope", "rope", [tor(0, -.66, .03, .12, .022), tor(.01, -.69, .035, .11, .02)], p="armR"),
    P("gull", "cowwhite", [sph(-.24, 1.56, -.01, .05, .055, .09), sph(-.24, 1.625, .06, .035)], p="body"),
    P("gullbeak", "beak", [["cone", -.24, 1.615, .085, .012, .03]], p="body"),
    P("gullwing", "iron", [sph(-.285, 1.565, -.03, .014, .035, .075), sph(-.195, 1.565, -.03, .014, .035, .075)], p="body"))
ISLANDERS["bram-hiveward"] = add(person("wheat", "parchment", hair="hide", tall=1.03, hem=.34, armL=(30, 0, -14), armR=(30, 0, 14)),
    *brim("wheat", .33, .13, .12, "darkwood"),
    P("veil", "cobweb", [["lathe", 0, 0, 0, 18, [[.23, -.02], [.27, .1], [.285, .215]]]], p="head"),
    P("gloves", "hide", [sph(0, -.56, .01, .055, .075, .052)], p="armL"),
    P("gloves2", "hide", [sph(0, -.56, .01, .055, .075, .052)], p="armR"),
    P("beard", "beard", [sph(0, .035, .07, .085, .1, .07)], p="head"),
    P("bees", "sunhead", [sph(-.35, 1.5, .25, .018), sph(.4, 1.62, .1, .018), sph(.2, 1.85, .3, .018), sph(-.28, 1.2, .35, .018), sph(.36, 1.15, .32, .018)], p="body"))
ISLANDERS["captain-biddy"] = add(person("tomeblue", "tomeblue", hair="castleroof", bun=True, tall=.9, armL=(4, 0, -4), armR=(4, 0, 4), belt="darkwood"),
    P("buttons", "gold", [sph(x, y, .205 + (y - 1.0) * .05, .017) for x in (-.06, .06) for y in (1.06, 1.17, 1.28)], p="body"),
    P("epaulettes", "gold", [sph(-.215, 1.455, 0, .085, .03, .07), sph(.215, 1.455, 0, .085, .03, .07)], p="body"),
    P("feather", "cowwhite", [["sphere", .125, .27, -.03, .012, .12, .035]], p="head"),
    P("tassels", "wheat", [cone(.11, -.05, .01, .02, .06)], p="body"))
ISLANDERS["nessa-low"] = add(person("dress", "dress", hair="hair", long_hair=True, tall=.97, armL=(38, 0, -8), armR=(38, 0, 8)),
    P("apron", "hide", [beam((0, 1.36, .222), (0, 1.0, .212), .22, .02), beam((0, .98, .2), (0, .2, .315), .34, .02)], p="body"),
    P("scarf", "lavender", [sph(0, .215, -.03, .13, .1, .13)], p="head"),
    P("pail", "iron", [tap(0, -.86, .04, .08, .11, .18), tor(0, -.68, .04, .11, .01)], p="armL"),
    P("milk", "apron", [["taper", 0, -.7, .04, .095, .1, .012]], p="armL"))
ISLANDERS["torren-plank"] = add(person("darkwood", "castleroof", sleeve="skin", hair="hide", hem=.24, tall=1.02, armL=(35, 0, -5), armR=(55, 0, 8), belt="rope"),
    P("rolled", "castleroof", [tor(0, -.12, 0, .07, .025)], p="armL"), P("rolled2", "castleroof", [tor(0, -.12, 0, .07, .025)], p="armR"),
    P("cap", "tomeblue", [sph(0, .235, -.015, .128, .075, .13), tor(0, .215, -.01, .122, .02)], p="head"),
    P("stubble", "hide", [sph(0, .055, .055, .08, .06, .07)], p="head"),
    P("mallet", "wood", [beam((0, -.6, -.12), (0, -.6, .26), .035)], p="armR"),
    P("mallethead", "darkwood", [["taper", 0, -.68, .28, .06, .06, .16]], p="armR"))
ISLANDERS["vesper-grange"] = add(person("obsidian", "obsidian", hair="snowstone", skin="snowstone", tall=1.1, hem=.35, armR=(24, 0, 14), belt="iron"),
    P("collar", "obsidian", [["lathe", 0, 1.44, 0, 14, [[.12, 0], [.17, .06], [.2, .2]]]], p="body"),
    P("lining", "tomeplum", [["lathe", 0, 1.445, 0, 14, [[.11, 0], [.155, .06], [.185, .19]]]], p="body"),
    *staff("darkwood", 1.75),
    P("rake", "iron", [beam((-.2, -1.12, .07), (.2, -1.12, .07), .03)] + [["cone", -.18 + i * .09, -1.2, .07, .014, .07] for i in range(5)], p="armR"),
    P("ivy", "vine", [sph(.12 * math.cos(i * 1.7) * 1.6, 1.35 - i * .14, .2 + .01 * i, .035, .03, .02) for i in range(6)], p="body"))
ISLANDERS["lira-net"] = add(person("sunhead", "sunhead", hair="hair", long_hair=True, tall=.99, armL=(48, 0, -14), armR=(20, 0, 18), belt="rope"),
    *brim("sunhead", .29, .125, .09),
    P("net", "rope", [beam((-.2 + i * .08, -.5, .02), (-.24 + i * .1, -1.0, .06), .012) for i in range(6)] + [tor(-.0, -.62 - .11 * i, .04, .17 + .02 * i, .008) for i in range(4)], p="armL"),
    P("catch", "snowstone", [sph(-.05, -.85, .07, .022, .05, .015), sph(.07, -.93, .06, .022, .05, .015)], p="armL"))
ISLANDERS["moth-wren"] = add(person("leaf", "fern", hair="darkwood", bun=True, tall=.92, armL=(42, 0, -6), armR=(42, 0, 6)),
    cloak("gmoss", .34, .55),
    P("basket", "wheat", [["taper", .0, -.78, .05, .1, .15, .14], tor(0, -.64, .05, .15, .014), beam((-.14, -.64, .05), (-.05, -.5, .05), .015), beam((.14, -.64, .05), (.05, -.5, .05), .015)], p="armL"),
    P("herbs", "birchleaf", [sph(-.05, -.62, .05, .06), sph(.05, -.61, .08, .055), sph(.02, -.6, .0, .05)], p="armL"),
    P("moths", "apron", [q for x, y, z in ((.3, 1.75, .15), (-.32, 1.6, .2), (.12, 1.98, .05), (-.15, 1.9, -.12)) for q in (sph(x - .022, y, z, .024, .006, .016), sph(x + .022, y, z, .024, .006, .016))], p="body"))
ISLANDERS["quill-drift"] = add(person("wheat", "parchment", hair="darkwood", tall=1.04, hem=.36, armR=(20, 0, 12), belt="hide"),
    cloak("hide", .41, .08),
    *staff("darkwood", 1.95, "cowwhite"),
    P("marks", "cowwhite", [tor(0, -.95 + .22 * i, .07, .022, .009) for i in range(7)], p="armR"),
    *brim("hide", .22, .12, .1, "cowwhite"))

# ------------------------------------------------------------------ creatures

CREATURES = {}

def legs(m, xs, zs, top, r=.05):
    return [["taper", x, 0, z, r * .85, r, top] for x in xs for z in zs]

CREATURES["small-herdling"] = {"height": 1.0, "anim": "hop", "parts": [
    P("body", "cowwhite", [sph(0, .56, -.02, .29, .26, .45)]),
    P("patch", "cowpatch", [sph(-.17, .63, .14, .15, .16, .16), sph(.19, .6, -.2, .13, .17, .18), sph(0, .76, -.26, .14, .07, .13)], p="body"),
    P("legs", "cowwhite", legs("", (-.15, .15), (-.27, .24), .4), p="body"),
    P("hooves", "pupil", [["taper", x, 0, z, .058, .05, .08] for x in (-.15, .15) for z in (-.27, .24)], p="body"),
    P("head", "cowwhite", [sph(0, .06, .08, .155, .16, .18), sph(-.2, .1, .04, .09, .035, .05), sph(.2, .1, .04, .09, .035, .05)], at=(0, .78, .42), p="body"),
    P("muzzle", "blush", [sph(0, -.01, .23, .11, .08, .07)], p="head"),
    P("nostrils", "pupil", [sph(-.04, 0, .295, .015), sph(.04, 0, .295, .015)], p="head"),
    P("horns", "bone", [cone(-.09, .18, .06, .032, .11), cone(.09, .18, .06, .032, .11)], p="head"),
    P("tuft", "cowpatch", [sph(0, .2, .12, .07, .05, .06)], p="head"),
    eyes("pupil", .1, .215, .075, .026),
    P("shine", "cowwhite", [sph(-.069, .11, .236, .008), sph(.081, .11, .236, .008)], p="head"),
    P("bell", "gold", [["lathe", 0, .4, .5, 10, [[0, 0], [.065, 0], [.045, .07], [0, .09]]]], p="body"),
    P("tail", "cowwhite", [beam((0, 0, 0), (0, -.32, -.1), .025), sph(0, -.36, -.11, .04, .07, .04)], at=(0, .68, -.45), p="body")]}

CREATURES["guard-fledgling"] = {"height": .95, "anim": "hop", "parts": [
    P("body", "sunhead", [sph(0, .42, 0, .27, .28, .27), sph(0, .36, -.22, .1, .08, .12)]),
    P("belly", "wheat", [sph(0, .37, .1, .2, .2, .19)], p="body"),
    P("legs", "beak", [["taper", x, 0, 0, .02, .02, .2] for x in (-.1, .1)] + [beam((x, .02, 0), (x + dx, .015, .12), .022) for x in (-.1, .1) for dx in (-.05, 0, .05)], p="body"),
    P("wingL", "wheat", [sph(-.03, -.08, 0, .05, .13, .13)], at=(-.25, .5, 0), p="body"),
    P("wingR", "wheat", [sph(.03, -.08, 0, .05, .13, .13)], at=(.25, .5, 0), p="body"),
    P("head", "sunhead", [sph(0, .1, .02, .17, .16, .165)], at=(0, .64, .04), p="body"),
    P("beak", "beak", [["sphere", 0, .08, .19, .045, .028, .07]], p="head"),
    eyes("pupil", .13, .145, .075, .025),
    P("brows", "pupil", [beam((-.12, .2, .13), (-.04, .165, .165), .018), beam((.04, .165, .165), (.12, .2, .13), .018)], p="head"),
    P("helm", "iron", [["lathe", 0, .16, 0, 14, [[.185, 0], [.19, .02], [.16, .09], [.08, .135], [0, .145]]], tor(0, .17, 0, .185, .014)], p="head"),
    P("plume", "crimson", [sph(0, .33 + .03 * math.sin(i * .9), .07 - i * .05, .02, .055, .04) for i in range(5)], p="head")]}

CREATURES["hive-drone"] = {"height": 1.0, "anim": "float", "parts": [
    P("body", "sunhead", [sph(0, .72, -.12, .2, .19, .33), sph(0, .75, .18, .19, .18, .17)]),
    P("stripes", "pupil", [sph(0, .72, z, r, r * .96, .035) for z, r in ((-.3, .175), (-.17, .203), (-.03, .2))] + [cone(0, .7, -.47, .03, .0001)], p="body"),
    P("fluff", "wheat", [sph(0, .78, .17, .17, .165, .13)], p="body"),
    P("sting", "pupil", [beam((0, .72, -.42), (0, .7, -.6), .03)], p="body"),
    P("head", "pupil", [sph(0, 0, .06, .14, .135, .12), beam((-.05, .1, .1), (-.12, .27, .2), .015), beam((.05, .1, .1), (.12, .27, .2), .015), sph(-.12, .28, .2, .025), sph(.12, .28, .2, .025)], at=(0, .77, .32), p="body"),
    eyes("fairygold", .03, .13, .085, .045),
    P("wingL", "cobweb", [sph(-.24, .03, -.04, .24, .008, .12), sph(-.17, .03, -.2, .16, .008, .08)], at=(-.08, .92, .05), p="body"),
    P("wingR", "cobweb", [sph(.24, .03, -.04, .24, .008, .12), sph(.17, .03, -.2, .16, .008, .08)], at=(.08, .92, .05), p="body"),
    P("legs", "pupil", [beam((s * .1, .6, z), (s * .17, .47, z + .03), .016) for s in (-1, 1) for z in (-.05, .08, .2)], p="body")]}

CREATURES["yard-shadow"] = {"height": 1.35, "anim": "sway", "parts": [
    P("pool", "voidwell", [["lathe", 0, 0, 0, 18, [[0, 0], [.72, .005], [.6, .03], [.3, .07], [0, .1]]]] + [["sphere", .62 * math.cos(a), .015, .62 * math.sin(a), .22, .014, .12] for a in (0.4, 1.7, 2.9, 4.2, 5.3)]),
    P("body", "voidwell", [["lathe", 0, 0, 0, 12, [[.42, .03], [.26, .25], [.25, .5], [.2, .75], [.1, .95], [0, 1.0]]], sph(0, .52, -.18, .2, .26, .26)]),
    P("tail", "voidwell", [beam((0, .5, -.25), (x, .95 - abs(x) * .5, -.62), .07, .02) for x in (-.26, -.13, 0, .13, .26)], p="body"),
    P("wingL", "voidwell", [beam((0, 0, 0), (-.4, -.14 - i * .12, -.06 * i), .1, .018) for i in range(4)], at=(-.2, .72, 0), p="body"),
    P("wingR", "voidwell", [beam((0, 0, 0), (.4, -.14 - i * .12, -.06 * i), .1, .018) for i in range(4)], at=(.2, .72, 0), p="body"),
    P("head", "voidwell", [sph(0, .06, .02, .14, .15, .15)] + [sph(0, .21 - abs(i - 1) * .02, .08 - i * .07, .02, .075, .035) for i in range(4)], at=(0, 1.0, .05), p="body"),
    P("jaw", "voidwell", [["sphere", 0, .05, .2, .045, .03, .1]], p="head"),
    eyes("angryeye", .1, .12, .07, .026)]}

CREATURES["tide-lurker"] = {"height": .8, "anim": "sway", "parts": [
    P("body", "lagoon", [["lathe", 0, 0, 0, 20, [[0, 0], [.85, .02], [.95, .1], [.8, .24], [.45, .4], [0, .46]]]]),
    P("rim", "gmoss", [sph(.88 * math.cos(i * .628), .09, .88 * math.sin(i * .628), .15, .05, .12) for i in range(10)], p="body"),
    P("barnacles", "bone", [["taper", .5 * math.cos(a) * k, .3 + (1 - k) * .1, .5 * math.sin(a) * k, .065, .035, .1] for a, k in ((3.6, 1), (4.3, 1.2), (5.2, .9), (5.9, 1.15), (4.8, .5), (0.2, 1.2), (2.9, 1.25))], p="body"),
    P("mouth", "voidwell", [["sphere", 0, .1, .86, .3, .035, .08]], p="body"),
    P("head", "lagoon", [sph(x, .02 + y, z, .085) for x, y, z in ((-.42, 0, .02), (-.22, .09, .1), (0, .13, .12), (.22, .09, .1), (.42, 0, .02))], at=(0, .32, .42), p="body"),
    P("eyes", "glowcap", [sph(x, .04 + y, z + .06, .05) for x, y, z in ((-.42, 0, .02), (-.22, .09, .1), (0, .13, .12), (.22, .09, .1), (.42, 0, .02))], p="head"),
    P("pupils", "pupil", [["sphere", x, .04 + y, z + .105, .012, .032, .012] for x, y, z in ((-.42, 0, .02), (-.22, .09, .1), (0, .13, .12), (.22, .09, .1), (.42, 0, .02))], p="head")]}

def gull(n, x, y, z, s=1.0):
    return [
        P(n, "cowwhite", [sph(0, 0, 0, .1 * s, .1 * s, .2 * s), sph(0, .11 * s, .17 * s, .075 * s)], at=(x, y, z)),
        P(n + "beak", "beak", [["sphere", 0, .1 * s, .27 * s, .018 * s, .018 * s, .06 * s]], p=n),
        P(n + "eye", "pupil", [sph(-.05 * s, .13 * s, .22 * s, .015 * s), sph(.05 * s, .13 * s, .22 * s, .015 * s)], p=n),
        P(n + "tail", "iron", [["sphere", 0, .01, -.22 * s, .05 * s, .012, .09 * s]], p=n),
        P(n + "wingL", "castleroof", [sph(-.2 * s, 0, -.02, .22 * s, .014, .085 * s)], at=(-.07 * s, .05 * s, 0), p=n),
        P(n + "wingR", "castleroof", [sph(.2 * s, 0, -.02, .22 * s, .014, .085 * s)], at=(.07 * s, .05 * s, 0), p=n)]
CREATURES["gull-choir"] = {"height": 1.6, "anim": "flock", "parts": gull("g1", 0, 1.35, .1, 1.25) + gull("g2", -.6, .95, -.1, 1.1) + gull("g3", .6, .95, -.1, 1.1)}

_r = random.Random(7)
_net = []
for i in range(14):
    a = i / 14 * math.tau
    _net += [beam((.1 * math.cos(a), 1.5, .08 * math.sin(a)), (.34 * math.cos(a), 1.0, .28 * math.sin(a)), .02), beam((.34 * math.cos(a), 1.0, .28 * math.sin(a)), (.5 * math.cos(a + .12), .12 + .1 * (i % 3), .42 * math.sin(a + .12)), .02)]
CREATURES["net-wraith"] = {"height": 1.6, "anim": "float", "parts": [
    P("body", "rope", _net + [tor(0, y, 0, R, .013) for y, R in ((1.3, .2), (1.08, .3), (.84, .36), (.6, .41), (.36, .45))]),
    P("core", "voidwell", [["lathe", 0, 0, 0, 12, [[0, .3], [.3, .45], [.26, .95], [.1, 1.4], [0, 1.45]]]], p="body"),
    P("silver", "starlight", [["sphere", _r.uniform(-.27, .27), _r.uniform(.4, 1.1), _r.uniform(.1, .3), .018, .05, .018] for _ in range(11)], p="body"),
    P("floats", "barnred", [sph(.42 * math.cos(a), .38, .38 * math.sin(a), .06) for a in (.3, 1.5, 2.7, 3.9, 5.1)], p="body"),
    P("head", "rope", [sph(0, .05, 0, .13, .12, .12), tor(0, .12, 0, .1, .02)], at=(0, 1.44, 0), p="body"),
    eyes("fairyteal", .06, .11, .055, .032),
    P("wingL", "rope", [beam((0, 0, 0), (-.42, -.3, .2), .03), beam((-.42, -.3, .2), (-.5, -.62, .28), .022), beam((-.42, -.3, .2), (-.36, -.62, .32), .022)], at=(-.18, 1.2, 0), p="body"),
    P("wingR", "rope", [beam((0, 0, 0), (.42, -.3, .2), .03), beam((.42, -.3, .2), (.5, -.62, .28), .022), beam((.42, -.3, .2), (.36, -.62, .32), .022)], at=(.18, 1.2, 0), p="body")]}

CREATURES["cove-maw"] = {"height": 1.5, "anim": "maw", "parts": [
    P("body", "basalt", [["sphere", -.78, .35, -.1, .4, .55, .5], ["sphere", .8, .32, -.12, .42, .5, .5], ["sphere", 0, .1, -.45, .8, .5, .35], ["sphere", 0, .02, .15, .8, .16, .5]]),
    P("throat", "voidwell", [["sphere", 0, .48, -.1, .62, .42, .32]], p="body"),
    P("glimmer", "fairyteal", [sph(-.12, .5, .2, .03), sph(.12, .5, .2, .03)], p="body"),
    P("teeth", "snowstone", [cone(x, .12, .42 - abs(x) * .35, .085, .24 - abs(x) * .1) for x in (-.5, -.3, -.1, .1, .3, .5)], p="body"),
    P("jaw", "basalt", [["sphere", 0, .22, .28, .88, .3, .56], ["sphere", -.4, .42, .1, .35, .22, .35], ["sphere", .35, .45, .05, .38, .2, .35]], at=(0, .8, -.4), p="body"),
    P("fangs", "snowstone", [["lathe", x, -.2 + abs(x) * .12, .74 - abs(x) * .4, 6, [[0, 0], [.085, .22]]] for x in (-.42, -.21, 0, .21, .42)], p="jaw"),
    P("weed", "vine", [beam((x, .1, .6 - abs(x) * .3), (x * 1.1, -.12 - (i % 2) * .1, .68 - abs(x) * .3), .04, .015) for i, x in enumerate((-.62, -.3, .1, .5, .7))], p="jaw"),
    P("eyes", "glowcap", [sph(-.32, .38, .62, .085), sph(.32, .38, .62, .085)], p="jaw"),
    P("pupils", "pupil", [["sphere", -.32, .38, .695, .02, .055, .02], ["sphere", .32, .38, .695, .02, .055, .02]], p="jaw")]}

CREATURES["ledge-watcher"] = {"height": 1.3, "anim": "sway", "parts": [
    P("body", "cliff", [["sphere", 0, .4, 0, .42, .42, .38], ["sphere", 0, .72, -.06, .36, .3, .3], ["sphere", -.24, .17, .26, .16, .18, .26], ["sphere", .24, .17, .26, .16, .18, .26]]),
    P("rope", "rope", [tor(0, .52, 0, .42, .035), tor(0, .58, 0, .415, .03), beam((.28, .5, .32), (.36, .05, .44), .04), tor(.4, .04, .46, .1, .025)], p="body"),
    P("moss", "gmoss", [["sphere", -.18, .96, -.08, .18, .06, .14], ["sphere", .25, .8, -.12, .13, .07, .13]], p="body"),
    P("head", "cliff", [["sphere", 0, .1, .04, .22, .22, .21], ["sphere", 0, .22, .06, .25, .08, .22], ["sphere", 0, .06, .24, .05, .09, .06]], at=(0, .92, .16), p="body"),
    P("sockets", "voidwell", [sph(-.09, .12, .2, .055), sph(.09, .12, .2, .055)], p="head"),
    eyes("lantern", .12, .24, .09, .024),
    P("armL", "cliff", [["taper", 0, -.44, 0, .1, .11, .46], ["sphere", 0, -.48, .04, .12, .09, .14]], at=(-.4, .72, .08), p="body", rot=(-18, 0, -8)),
    P("armR", "cliff", [["taper", 0, -.44, 0, .1, .11, .46], ["sphere", 0, -.48, .04, .12, .09, .14]], at=(.4, .72, .08), p="body", rot=(-18, 0, 8))]}

_v = []; _lv = []; _r = random.Random(3)
for i in range(9):
    a = i / 9 * math.tau; pts = [(.08 * math.cos(a), .03, .08 * math.sin(a))]
    for k in range(1, 5): pts.append(((.12 + .13 * k) * math.cos(a + k * .22) * (1 if k < 4 else 1.05), .03 + [.32, .62, .55, .15][k - 1] * (1 if i % 2 else .8), (.12 + .13 * k) * math.sin(a + k * .22)))
    for p, q in zip(pts, pts[1:]):
        _v.append(beam(p, q, .05))
        _lv.append(["sphere", q[0], q[1] + .03, q[2], .1, .022, .075])
        _lv.append(["sphere", (p[0] + q[0]) / 2 + .05, (p[1] + q[1]) / 2 + .02, (p[2] + q[2]) / 2, .075, .02, .06])
_lv = [[s[0]] + [round(v, 3) for v in s[1:]] for s in _lv]
CREATURES["ivy-crawler"] = {"height": 1.2, "anim": "sway", "parts": [
    P("body", "bark", _v), P("leaves", "vine", _lv, p="body"),
    P("head", "vine", [beam((0, -.4, -.06), (0, 0, 0), .07), ["sphere", 0, .02, 0, .16, .1, .13]], at=(0, .92, .16), p="body"),
    P("petals", "apron", [["sphere", .13 * math.cos(a), .05 + .13 * math.sin(a), .1, .085, .085, .02] for a in [k * math.tau / 7 for k in range(7)]], p="head"),
    P("eyes", "fairyrose", [["sphere", 0, .05, .115, .07, .07, .035]], p="head"),
    P("pupils", "pupil", [["sphere", 0, .05, .145, .016, .045, .012]], p="head"),
    P("buds", "apron", [["sphere", x + dx, y, z, .035, .05, .02] for x, y, z in ((-.42, .52, .2), (.45, .48, .18), (-.2, .66, .32), (.28, .7, .1)) for dx in (-.03, .03)], p="body"),
    P("budeyes", "fairyrose", [sph(x, y, z + .025, .026) for x, y, z in ((-.42, .52, .2), (.45, .48, .18), (-.2, .66, .32), (.28, .7, .1))], p="body")]}

def chick(n, x, y, z, s):
    return [P(n, "cowwhite", [sph(0, 0, 0, .1 * s, .105 * s, .11 * s), sph(0, .1 * s, .06 * s, .07 * s)], at=(x, y, z)),
            P(n + "beak", "beak", [["sphere", 0, .09 * s, .14 * s, .018 * s, .02 * s, .04 * s]], p=n),
            P(n + "eye", "pupil", [sph(-.035 * s, .12 * s, .115 * s, .014 * s), sph(.035 * s, .12 * s, .115 * s, .014 * s)], p=n)]
CREATURES["cliff-choir"] = {"height": 1.6, "anim": "flock", "parts": [
    P("rock", "cliff", [["sphere", 0, .5, -.25, .72, .72, .4], ["sphere", -.35, 1.05, -.3, .42, .45, .32], ["sphere", .38, .92, -.32, .4, .5, .3], ["sphere", 0, .05, 0, .85, .15, .5]]),
    P("cracks", "voidwell", [["sphere", x, y, z, .15, .13, .06] for x, y, z in ((-.38, .5, .08), (0, .75, .12), (.4, .55, .06), (-.28, 1.12, .0), (.3, 1.08, -.03))], p="rock"),
    P("straw", "wheat", [["sphere", x, y - .1, z + .06, .15, .035, .08] for x, y, z in ((-.38, .5, .08), (0, .75, .12), (.4, .55, .06), (-.28, 1.12, .0), (.3, 1.08, -.03))], p="rock")]
    + chick("g1", 0, .74, .22, 1.15) + chick("g2", -.38, .49, .18, 1) + chick("g3", .4, .54, .16, 1) + chick("g4", -.28, 1.11, .1, .95) + chick("g5", .3, 1.07, .07, .95)}

CREATURES["drop-maw"] = {"height": 1.7, "anim": "maw2", "parts": [
    P("body", "basalt", [["sphere", 0, .04, 0, 1.0, .12, .7], ["sphere", 0, .5, -.4, .6, .7, .2]]),
    P("throat", "voidwell", [["sphere", 0, .72, -.12, .3, .72, .22]], p="body"),
    P("glimmer", "glowcap", [["sphere", 0, .85, .09, .02, .22, .02]], p="body"),
    P("jawL", "cliff", [["sphere", -.3, .4, 0, .36, .5, .4], ["sphere", -.26, .95, -.05, .3, .5, .34], ["sphere", -.12, 1.42, -.1, .22, .22, .24]], at=(-.14, 0, 0), p="body"),
    P("jawR", "cliff", [["sphere", .3, .42, 0, .38, .5, .42], ["sphere", .28, .98, -.06, .3, .48, .34], ["sphere", .13, 1.4, -.1, .24, .22, .24]], at=(.14, 0, 0), p="body"),
    P("teethL", "bone", [["sphere", .02, y, .2, .11, .045, .1] for y in (.25, .47, .69, .91, 1.13)], p="jawL"),
    P("teethR", "bone", [["sphere", -.02, y, .2, .11, .045, .1] for y in (.36, .58, .8, 1.02, 1.24)], p="jawR"),
    P("eyeL", "lantern", [["sphere", -.33, 1.12, .24, .06, .04, .04]], p="jawL"), P("eyeR", "lantern", [["sphere", .34, 1.12, .24, .06, .04, .04]], p="jawR")]}

CREATURES["cellar-drip"] = {"height": 1.4, "anim": "float", "parts": [
    P("body", "lagoon", [["lathe", 0, 0, 0, 18, [[0, .32], [.2, .36], [.32, .5], [.34, .66], [.26, .86], [.13, 1.08], [.045, 1.28], [0, 1.42]]]]),
    P("shine", "dew", [["sphere", -.13, .82, .2, .035, .09, .03], ["sphere", -.17, .66, .27, .025, .03, .02]], p="body"),
    P("head", "lagoon", [sph(0, 0, .02, .05)], at=(0, .64, .24), p="body"),
    P("whites", "cowwhite", [["sphere", -.1, .02, .06, .062, .075, .035], ["sphere", .1, .02, .06, .062, .075, .035]], p="head"),
    eyes("pupil", .015, .09, .095, .03),
    P("mouth", "voidwell", [["sphere", 0, -.12, .06, .035, .045, .025]], p="head"),
    P("drops", "lagoon", [["lathe", x, y, z, 8, [[0, 0], [.04, .035], [.03, .08], [0, .14]]] for x, y, z in ((-.46, .7, .1), (.45, .95, -.05), (.38, .4, .22), (-.33, .28, -.2))], p="body"),
    P("puddle", "lagoon", [["lathe", 0, 0, 0, 18, [[0, 0], [.5, .004], [.4, .02], [0, .03]]]])]}

CREATURES["barrel-shift"] = {"height": 1.25, "anim": "hop", "parts": [
    P("body", "wood", [["lathe", 0, 0, 0, 16, [[0, .06], [.34, .06], [.43, .35], [.45, .6], [.43, .85], [.34, 1.14], [.31, 1.14], [.3, 1.08], [0, 1.08]]]]),
    P("hoops", "iron", [tor(0, .2, 0, .39, .022), tor(0, .42, 0, .445, .022), tor(0, .8, 0, .445, .022), tor(0, 1.02, 0, .385, .022)], p="body"),
    P("mouth", "voidwell", [["sphere", 0, .5, .42, .21, .085, .06]], p="body"),
    P("teeth", "bone", [["cone", x, .43, .455, .03, .07] for x in (-.13, -.04, .05, .14)] , p="body"),
    P("head", "darkwood", [["lathe", 0, 0, 0, 16, [[0, 0], [.33, 0], [.33, .05], [0, .07]]], ["taper", 0, .06, 0, .06, .045, .1]], at=(0, 1.15, 0), p="body"),
    P("sockets", "voidwell", [["sphere", -.14, .7, .405, .085, .075, .05], ["sphere", .14, .7, .405, .085, .075, .05]], p="body"),
    P("eyes", "fairygold", [sph(-.14, .7, .45, .032), sph(.14, .7, .45, .032)], p="body"),
    P("wine", "tomered", [["sphere", 0, .36, .455, .02, .08, .015], ["lathe", 0, 0, .5, 12, [[0, 0], [.2, .004], [0, .015]]]], p="body")]}

_links = [P("body", "iron", [sph(0, 1.62, 0, .07)])]
_prev = "body"
for i in range(7):
    _links.append(P("link%d" % i, "iron" if i < 6 else "fireball", [["torus", 0, 0, 0, .1 + .012 * i, .028]], at=((0, 1.5, 0) if i == 0 else (0, 0, .165 + .012 * i) if i > 1 else (0, 0, .17)), p=_prev,
                    rot=((90, 0, 0) if i == 0 else (0, 0, 90))))
    _prev = "link%d" % i
CREATURES["chain-rattle"] = {"height": 1.75, "anim": "chain", "parts": _links + [
    P("beam", "darkwood", [beam((-.6, 1.72, 0), (.6, 1.72, 0), .16)]),
    P("eyes", "fireball", [sph(-.07, 1.63, .06, .025), sph(.07, 1.63, .06, .025)], p="body"),
    P("arms", "iron", [tor(-.28, 1.45 - i * .13, 0, .06, .018) for i in range(5)] + [tor(.28, 1.45 - i * .13, 0, .06, .018) for i in range(5)])]}

_rt = []; _r = random.Random(12)
for i in range(16):
    a = i / 16 * math.tau; c, s = math.cos(a), math.sin(a)
    p0 = (c * .3, .72 + s * .3, .12); p1 = (c * .55, .72 + s * .52, .05 + _r.uniform(-.05, .1)); p2 = (c * _r.uniform(.8, .95), max(.03, .72 + s * _r.uniform(.72, .85)), -.12); p3 = (p2[0] * 1.12, max(.02, p2[1] - .2), .1)
    _rt += [beam(p0, p1, .1), beam(p1, p2, .075), beam(p2, p3, .045)]
CREATURES["root-mouth"] = {"height": 1.6, "anim": "maw", "parts": [
    P("body", "stalk", _rt), P("soil", "gearth", [["sphere", 0, .5, -.28, .8, .75, .18], ["sphere", 0, .03, 0, .85, .09, .5]], p="body"),
    P("throat", "voidwell", [["sphere", 0, .72, .04, .34, .34, .12]], p="body"),
    P("teeth", "bonewhite", [["lathe", x, .4 + abs(x) * .35, .17, 6, [[.05, 0], [0, .16]]] for x in (-.2, -.07, .07, .2)], p="body"),
    P("jaw", "stalk", [beam((-.36, 0, .16), (-.12, .1, .22), .1), beam((-.12, .1, .22), (.12, .1, .22), .1), beam((.12, .1, .22), (.36, 0, .16), .1)], at=(0, .92, 0), p="body"),
    P("fangs", "bonewhite", [["lathe", x, -.1 - abs(x) * .3, .22, 6, [[0, 0], [.045, .17]]] for x in (-.2, -.07, .07, .2)], p="jaw"),
    P("eyes", "glowcap", [sph(-.3, .22, .2, .05), sph(.3, .22, .2, .05), sph(0, .33, .18, .04)], p="jaw")]}

# Redmorn already stands in the Unity island (four times life size). The web map has no model of him, so it draws this.
REDMORN = {"height": 1.75, "scale": 3.4, "anim": "sway", "parts": [
    P("body", "barnred", [sph(0, .72, -.02, .3, .34, .42), sph(0, .98, .16, .19, .3, .19)]),
    P("breast", "obsidian", [sph(0, .62, .1, .25, .27, .3)], p="body"),
    P("legs", "beak", [["taper", x, 0, 0, .03, .035, .42] for x in (-.13, .13)] + [beam((x, .03, 0), (x + dx, .02, dz), .035) for x in (-.13, .13) for dx, dz in ((-.08, .18), (0, .22), (.08, .18), (0, -.12))], p="body"),
    P("tail", "obsidian", [beam((x * .5, .85, -.3), (x, 1.32 - abs(x) * .7, -.72), .09, .02) for x in (-.2, -.1, 0, .1, .2)] + [beam((x, 1.32 - abs(x) * .7, -.72), (x * 1.3, 1.05 - abs(x) * .9, -.98), .08, .02) for x in (-.2, -.1, 0, .1, .2)], p="body"),
    P("wingL", "hide", [sph(-.03, -.12, -.06, .06, .2, .3)], at=(-.28, .86, 0), p="body"),
    P("wingR", "hide", [sph(.03, -.12, -.06, .06, .2, .3)], at=(.28, .86, 0), p="body"),
    P("head", "barnred", [sph(0, .12, .02, .13, .15, .15)], at=(0, 1.24, .2), p="body"),
    P("beak", "beak", [["sphere", 0, .1, .19, .04, .035, .09]], p="head"),
    P("comb", "crimson", [sph(0, .27 + .03 * math.sin(i * 1.1 + .4), .11 - i * .06, .025, .075, .045) for i in range(5)] + [sph(0, -.03, .14, .03, .075, .035)], p="head"),
    eyes("sunhead", .16, .11, .085, .028),
    P("pupils", "pupil", [sph(-.094, .16, .132, .013), sph(.094, .16, .132, .013)], p="head"),
    P("brows", "obsidian", [beam((-.13, .225, .1), (-.05, .185, .155), .022), beam((.05, .185, .155), (.13, .225, .1), .022)], p="head")]}

# Friends from other worlds (build.py COMPANIONS).
COMPANIONS = {"fray-rook": {"height": .5, "anim": "float", "parts": [
    P("body", "obsidian", [sph(0, .2, 0, .085, .08, .17), beam((0, .2, -.12), (0, .18, -.34), .1, .02)]),
    P("head", "obsidian", [sph(0, .03, .03, .06, .058, .068)], at=(0, .27, .14), p="body"),
    P("beak", "iron", [beam((0, .025, .08), (0, .005, .17), .028, .026)], p="head"),
    P("eyes", "fairygold", [sph(-.048, .045, .055, .011), sph(.048, .045, .055, .011)], p="head"),
    P("wingL", "obsidian", [beam((0, 0, 0), (-.3, .02, -.05), .17, .015), beam((-.28, .02, -.06), (-.46, 0, -.14), .1, .012)], at=(-.06, .23, .02), p="body"),
    P("wingR", "obsidian", [beam((0, 0, 0), (.3, .02, -.05), .17, .015), beam((.28, .02, -.06), (.46, 0, -.14), .1, .012)], at=(.06, .23, .02), p="body"),
    P("pennant", "banner", [beam((0, .13, .05), (0, .02, .02), .05, .012)], p="body"),
]}}
