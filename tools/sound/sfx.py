"""Creature, spell, weather and interface sounds, made in code like the music. SOUNDS are one-shots (Resources/Sfx,
played by name with Sfx.Play; name-1, name-2... are takes of one sound, picked at random). LOOPS are beds
(Resources/Ambience) that join end to start. Run: python3 render_sfx.py"""
import numpy as np
from synth import *

def pad_to(y, n): return np.pad(y, (0, max(0, n - len(y))))[:n]
def add(*parts):
    """(start seconds, sound[, level]) laid over each other."""
    n = max(int(p[0] * SR) + len(p[1]) for p in parts); y = np.zeros(n)
    for p in parts: i = int(p[0] * SR); y[i:i + len(p[1])] += p[1] * (p[2] if len(p) > 2 else 1)
    return y
def curve(sec, *pts):
    """A smooth line through (fraction, value) points."""
    from scipy.interpolate import PchipInterpolator
    n = n_of(sec); return PchipInterpolator([p[0] for p in pts], [p[1] for p in pts])(np.linspace(0, 1, n))
def room(y, sec=1.2, wet=.25, bright=4000):
    ir = reverb_ir(sec, bright)[:, 0]; y = np.pad(y, (0, len(ir))); return (y + wet * fftconvolve(y, ir)[:len(y)] * .7) * env(len(y), 0, .2)
def drift(n, rate, depth): return 1 + depth * np.interp(np.arange(n), np.linspace(0, n, max(4, int(n / SR * rate) + 4)), rng.standard_normal(max(4, int(n / SR * rate) + 4)))

def throat(f, amp, formants, rough=0.0, breath=.1, growl=0.0, growl_hz=28):
    """An animal voice: a buzzing source at f (array), roughened, through a throat (Hz, level, sharpness)."""
    n = len(f); src = saw(f * drift(n, 60, rough), n)
    if growl: src *= 1 - growl * (.5 + .5 * np.sin(TAU * np.cumsum(growl_hz * drift(n, 12, .15)) / SR))
    src = src + noise(n) * breath * 3; y = np.zeros(n)
    for ff, g, q in formants: y += peak(src, ff, q) * g
    return y * amp

# ---------------------------------------------------------------- animals
def crow(big):
    k = .62 if big else 1; out = []; t0 = 0                                       # cock-a-doodle-doooo
    for sec, pts in ((.16, ((0, 430), (.5, 620), (1, 560))), (.13, ((0, 600), (1, 660))), (.3, ((0, 640), (.4, 860), (1, 780))), (1.15 if big else .9, ((0, 800), (.15, 980), (.6, 900), (1, 520)))):
        f = curve(sec, *pts) * k; a = env(len(f), .02, .06 if sec < .5 else .4); out.append((t0, throat(f, a, ((900 * k, 1, 3), (1900 * k, .9, 4), (3300 * k, .5, 4)), .02, .12, .5 if big else .2, 34))); t0 += sec + .025
    return room(np.tanh(add(*out) * (3 if big else 1.6)), 1.4, .2)
def caw():
    sec = .3 + rng.random() * .12; f = curve(sec, (0, 520), (.2, 640), (1, 430)) * (1 + rng.normal(0, .06)); a = env(len(f), .015, .12)
    c = throat(f, a, ((1250, 1, 3), (1900, .7, 4), (2900, .3, 4)), .05, .5, .6, 70); return room(add((0, c), (sec + .14, c * .8)) if rng.random() < .6 else c, 1.8, .3)
def gull():
    out = []; t0 = 0; base = 900 * (1 + rng.normal(0, .08))
    for i in range(rng.integers(2, 5)):
        sec = .42 - i * .05; f = curve(sec, (0, base * .8), (.2, base * 1.35), (1, base * .85)); out.append((t0, throat(f, env(len(f), .03, .15), ((1500, 1, 3), (2600, .8, 4), (4200, .3, 4)), .012, .15, .15, 60) * (1 - i * .12))); t0 += sec + .07
    return room(add(*out), 1.6, .3)
def owl():
    hoot = lambda s, f: sine(curve(s, (0, f * .94), (.3, f), (1, f * .93)), n_of(s)) * env(n_of(s), .06, .14) + bp(noise(n_of(s)), f, f * 2) * env(n_of(s), .06, .14) * .3
    return room(add((0, hoot(.38, 370)), (.75, hoot(.14, 370), .7), (.98, hoot(.14, 372), .7), (1.24, hoot(.75, 368))), 2.6, .5, 2500)
def cluck():
    out = []; t0 = 0
    for i in range(rng.integers(2, 5)):
        last = rng.random() < .3; s = .2 if last else .07; f = curve(s, (0, 420), (.35, 760 if last else 560), (1, 380)); out.append((t0, throat(f, env(len(f), .006, s * .6), ((900, 1, 3), (1700, .9, 3), (3000, .4, 3)), .04, .3, .3, 90))); t0 += s + .06 + rng.random() * .09
    return add(*out)
def cheep():
    out = []; t0 = 0
    for i in range(3): s = .09; f = curve(s, (0, 3100), (.4, 4300), (1, 2900)); out.append((t0, (sine(f, len(f)) + .3 * sine(f * 2, len(f))) * env(len(f), .01, .05))); t0 += .13 + rng.random() * .06
    return add(*out)
def moo(small=False):
    k = 1.7 if small else 1; s = 1.1 if small else 1.7 + rng.random() * .4
    f = curve(s, (0, 105 * k), (.25, 150 * k), (.7, 142 * k), (1, 92 * k)); return room(throat(f, env(len(f), .12, .35), ((280 * k, 1.3, 3), (650 * k, 1, 4), (1500, .3, 4), (2500, .1, 4)), .012, .15), 1, .15)
def songbird():
    out = []; t0 = 0; b = 2600 + rng.random() * 2200
    for i in range(rng.integers(3, 9)):
        s = .05 + rng.random() * .12; f = curve(s, (0, b * (1 + rng.normal(0, .15))), (.5, b * (1 + rng.normal(0, .25))), (1, b * (1 + rng.normal(0, .15)))); out.append((t0, sine(f, len(f)) * env(len(f), .012, .03) * (.5 + .5 * rng.random()))); t0 += s + .03 + rng.random() * .09
    return room(add(*out), 1.4, .35, 6000)
def dragon_roar(far=False):
    s = 3.0; f = curve(s, (0, 62), (.18, 118), (.5, 96), (1, 44)); a = env(len(f), .2, 1.3)
    y = throat(f, a, ((190, 1.2, 2), (430, 1.1, 2.5), (950, .8, 3), (1900, .35, 3)), .06, .45, .75, 24) + throat(f * 1.51, a, ((330, .7, 2), (1300, .5, 3)), .08, .3, .6, 31) * .6
    y = np.tanh(y * 2.2) + lp(noise(len(f)), 90) * a * 3; return room(lp(y, 700, 1) if far else y, 3.5, .7 if far else .35, 2200)
def wingbeat():
    n = n_of(.8); return (lp(noise(n), 320) * 2.4 + bp(noise(n), 400, 1400) * .4) * curve(.8, (0, 0), (.22, 1), (.4, .5), (1, 0)) ** 1.4 + sine(curve(.8, (0, 70), (1, 34)), n) * curve(.8, (0, 0), (.2, .6), (.6, .1), (1, 0))
def whale():
    parts = []; t0 = 0
    for i in range(3):
        s = 1.4 + rng.random() * 1.6; b = 120 + rng.random() * 160; f = curve(s, (0, b), (.3 + rng.random() * .2, b * (1.3 + rng.random())), (.7, b * (.9 + rng.random() * .5)), (1, b * .7)); n = len(f)
        parts.append((t0, (sine(f, n) + .5 * sine(f * 2, n) + .25 * sine(f * 3.01, n) + throat(f, np.ones(n), ((500, .3, 3),), .02, .1)) * env(n, .35, .6) * .5)); t0 += s * .8
    return room(lp(add(*parts), 1500), 6, 1.2, 1500)
def kraken():
    s = 3.2; f = curve(s, (0, 38), (.3, 58), (.6, 46), (1, 30)); n = len(f); a = env(n, .5, 1.2)
    bubbles = sum(pad_to(np.concatenate([np.zeros(k), bubble(120 + rng.random() * 260, .12)]), n) for k in rng.integers(0, n - 9000, 26)); return room(np.tanh(throat(f, a, ((90, 1.5, 2), (240, 1.1, 3), (520, .5, 4)), .1, .5, .8, 13) * 2.5) + bubbles * .3, 4, .6, 1200)
def bubble(f, d=.1): n = n_of(d); t = tt(n); return np.sin(TAU * np.cumsum(f * (1 + 6 * t)) / SR) * np.exp(-t * 32) * env(n, .003, .02)
def horse():
    s = 1.5; n = n_of(s); f = curve(s, (0, 700), (.12, 1150), (.5, 820), (1, 380)); w = 1 + .1 * np.sin(TAU * np.cumsum(np.linspace(13, 8, n)) / SR); return room(throat(f * w, env(n, .04, .5) * (.7 + .3 * w), ((900, 1, 3), (1900, .9, 3), (3200, .5, 3)), .04, .5, .3, 40), 1.2, .15)

# ---------------------------------------------------------------- the sixteen creatures you can face (Resources/Haven/haven.json)
def stone(sec=1.2, f=180):
    n = n_of(sec); g = np.zeros(n); k = 0
    while k < n: g[k] = rng.random() ** 2; k += int(SR * (.004 + rng.random() * .018))
    return sum(peak(lfilter([1], [1, -.9], g), ff, 9) * a for ff, a in ((f, 3), (f * 2.3, 2), (f * 4.1, 1.4), (f * 7, .8))) * env(n, .15, .3) * drift(n, 7, .3)
def rustle(sec=.9): n = n_of(sec); return bp(noise(n), 1500, 6500, 2) * np.clip(drift(n, 26, .9) - .5, 0, 2) * env(n, .1, .3)
def chainlinks(k=9, sec=1.0): return add(*[(rng.random() * sec, modal(1500 + rng.random() * 2600, [(1, 1, .3), (1.47, .7, .22), (2.09, .5, .16), (3.3, .3, .1)], .4 + rng.random() * .6, .4)) for _ in range(k)])
def groan(f=52, sec=2.2): fr = curve(sec, (0, f), (.4, f * 1.35), (1, f * .8)); return throat(fr, env(len(fr), .4, .8), ((f * 2.2, 1.4, 3), (330, 1, 4), (700, .4, 4)), .05, .3, .6, 11)
def breathy(sec=1.5, lo=500, hi=2200, down=True):
    n = n_of(sec); k = np.linspace(0, 1, n); k = k if down else 1 - k; return (bp(noise(n), lo * 1.6, hi * 1.5) * (1 - k) + bp(noise(n), lo * .6, hi * .6) * k) * env(n, sec * .35, sec * .5) * 2
def yelp(f=500): fr = curve(.22, (0, f), (.3, f * 1.5), (1, f * .8)); return throat(fr, env(len(fr), .01, .1), ((900, 1, 3), (1800, .7, 3)), .03, .2)
CREATURES = {
    'small-herdling': lambda: moo(True), 'guard-fledgling': lambda: add((0, cheep()), (.45, cluck(), .7)),
    'hive-drone': lambda: (lambda n: throat(curve(1.4, (0, 150), (.3, 215), (.6, 180), (1, 240)), env(n, .15, .4), ((400, 1, 2), (1100, .8, 2), (2400, .4, 2)), .03, .02, .35, 90))(n_of(1.4)),
    'yard-shadow': lambda: room(breathy(1.6, 300, 1500) + pad_to(lp(cluck()[::-1], 900) * .5, n_of(1.6)), 2, .6, 1800),
    'tide-lurker': lambda: add(*[(i * .09 + rng.random() * .05, bubble(180 + rng.random() * 420, .14)) for i in range(11)], (0, stone(.7, 420), .25)),
    'gull-choir': lambda: (lambda ns: room(add(*[(i * .02, throat(curve(1.3, (0, f * .9), (.2, f), (.8, f * 1.01), (1, f * .85)), env(n_of(1.3), .08, .4), ((1400, 1, 3), (2600, .7, 4)), .008, .1)) for i, f in enumerate(ns)]), 2, .5))((587, 740, 880)),
    'net-wraith': lambda: room(breathy(1.9, 250, 900) + sine(curve(1.9, (0, 210), (.5, 300), (1, 190)), n_of(1.9)) * env(n_of(1.9), .6, .8) * .25, 3, .8, 1800),
    'cove-maw': lambda: room(groan(48) + pad_to(stone(1.8, 110), n_of(2.2)) * .5, 3, .5, 1500), 'ledge-watcher': lambda: room(stone(1.3, 210), 1.8, .4),
    'ivy-crawler': lambda: add((0, rustle(1.1)), (.2, creak(.5, 340), .35)), 'cliff-choir': lambda: (lambda f: room(add(*[(.12 * i, sine(curve(.7, (0, f * r * .97), (.2, f * r), (1, f * r * .99)), n_of(.7)) * env(n_of(.7), .05, .3)) for i, r in enumerate((1, 1.189, 1.498, 1.782))]), 2.5, .7))(1320),
    'drop-maw': lambda: room(groan(38, 2.6) + pad_to(stone(2.2, 80), n_of(2.6)) * .7, 3.5, .6, 1200),
    'cellar-drip': lambda: room(add((0, bubble(900, .12)), (.42, bubble(1150, .12)), (.6, bubble(760, .14)), (1.15, bubble(1300, .1))), 3, 1.0, 5000),
    'barrel-shift': lambda: room(add((0, wood(1, 180)), (.05, stone(.8, 130), .5), (.5, wood(.8, 210)), (.78, wood(1, 160)), (.8, taiko(.6, 80, .3))), 1.4, .4), 'chain-rattle': lambda: room(chainlinks(12, .9), 2, .4),
    'root-mouth': lambda: room(add((0, creak(1.1, 150)), (.3, groan(60, 1.4), .7), (.5, rustle(.6), .3)), 2.4, .5, 2000),
}
def creak(sec=.8, f=260):
    n = n_of(sec); g = np.zeros(n); k = 0; r = 40 + rng.random() * 30
    while k < n: g[int(k)] = 1; k += SR / (r * (1 + .8 * np.sin(np.pi * k / n)) * (1 + rng.normal(0, .06)))
    return sum(peak(g, f * m, 14) * a for m, a in ((1, 30), (2.4, 24), (3.9, 16), (6.1, 9))) * env(n, .06, .2)

# ---------------------------------------------------------------- spells and battle
def fire_cast(): n = n_of(.7); return (bp(noise(n), 200, 1200) * curve(.7, (0, 0), (.12, 1.6), (.4, .7), (1, 0)) * drift(n, 40, .25) + sine(curve(.7, (0, 90), (.15, 190), (1, 60)), n) * curve(.7, (0, 0), (.1, .7), (.5, .15), (1, 0)))
def crackle(sec, rate, lo=1500):
    n = n_of(sec); g = np.zeros(n); k = rng.integers(0, n, int(sec * rate)); g[k] = rng.random(len(k)) ** 4 * 3; return hp(lfilter([1], [1, -.75], g), lo)
def fire_burst(): n = n_of(1.2); t = tt(n); return room(np.tanh((lp(noise(n), 700) * np.exp(-t * 6) * 5 + sine(curve(1.2, (0, 120), (.2, 48), (1, 34)), n) * np.exp(-t * 5) * 1.3 + bp(noise(n), 700, 4000) * np.exp(-t * 14) * 2)) + crackle(1.2, 90) * np.exp(-t * 2.5), 1.6, .3, 2500)
def sparkle(notes, gap=.06, inst=celesta, v=.6): return room(add(*[(i * gap, inst(hz(midi(x)), 1, v)) for i, x in enumerate(notes.split())]), 2, .5, 6000)
def ward(): n = n_of(1.3); return room((sine(np.full(n, 220.), n) + .7 * sine(np.full(n, 331.), n) + .5 * sine(np.full(n, 442.), n)) * curve(1.3, (0, 0), (.08, 1), (.3, .5), (1, 0)) * .4 + bp(noise(n), 1500, 5000) * curve(1.3, (0, 0), (.06, .5), (.25, .08), (1, 0)), 2, .5)
def ward_hit(): return room(add((0, bell(330, 1, .8)), (0, taiko(.6, 110, .3)), (.01, glass(1244, 1, .4))), 1.6, .4)
def thud(f=80, crack=.4): return add((0, taiko(1, f, .45)), (0, snare(crack, 150, .12)))
def hinder(): return room(add((0, sparkle('E5 D#5 C5 A4 G#4 E4', .07, glass, .6)[:n_of(1.6)]), (0, breathy(1.1, 300, 1200), .6)), 1.5, .4)
def heal(): return sparkle('G4 C5 E5 G5', .07, vibes, .6)
def kindness(): return room(add(*[(i * .16, choir_oo(hz(midi(x)), .7, .7)) for i, x in enumerate(('A4', 'D5', 'F#5'))], (.3, sparkle('A5 D6', .1), .4)), 2.4, .5)
def chicken(): return add((0, fire_cast()[:n_of(.3)], .5), (.12, sparkle('C5 E5 G#5 C6', .035, marimba, .8), .8), (.3, cluck()))
def drain(): n = n_of(1.1); return room(sine(curve(1.1, (0, 700), (1, 90)), n) * env(n, .1, .4) * .4 + breathy(1.1, 400, 2600, True) * .8, 2, .5, 2000)
def chime_line(line, inst=celesta, low=None, sec=.13): 
    parts = [(i * sec, inst(hz(midi(x)), .5, .75)) for i, x in enumerate(line.split()) if x != '-']
    if low: parts += [(t, strings(hz(midi(x)), .9, .6), .5) for t, x in low]
    return room(add(*parts), 2, .35, 6000)
def battle_start(): return room(add((0, taiko(1, 60)), (0, strings(hz(50), .35, 1)), (0, strings(hz(57), .35, 1)), (.3, taiko(.9, 72)), (.45, taiko(1, 54, 1.4)), (.45, brass(hz(50), .8, 1, .02)), (.45, brass(hz(57), .8, .9, .02)), (.45, brass(hz(63), .8, .8, .02)), (.45, cymbal(.6, 1.6))), 2, .4)
def battle_won(): return room(add(*[(t, brass(hz(midi(x)), d, .85, .03)) for t, x, d in ((0, 'A4', .16), (.18, 'D5', .16), (.36, 'E5', .16), (.54, 'F#5', 1.1), (.54, 'A4', 1.1), (.54, 'D4', 1.1))], (.54, taiko(.9, 60)), (.54, cymbal(.6, 2)), (.6, sparkle('D6 F#6 A6', .06), .5)), 2, .4)
def battle_friend(): return room(add(*[(t, flute(hz(midi(x)), d, .8)) for t, x, d in ((0, 'A4', .22), (.24, 'D5', .4), (.66, 'E5', .22), (.9, 'F#5', 1.0))], *[(.9, strings_soft(hz(midi(x)), .9, .5)) for x in ('D4', 'A4', 'D5')], *[(.12 * i, harp(hz(midi(x)), .6, .6)) for i, x in enumerate('D4 F#4 A4 D5 F#5 A5 D6'.split())]), 2.2, .4)
def battle_lost(): return room(add(*[(t, bassoon(hz(midi(x)), d, .9)) for t, x, d in ((0, 'D4', .26), (.32, 'C#4', .26), (.64, 'C4', .26), (.96, 'B3', .9))], (.96, taiko(.6, 50, 1))), 1.8, .35)

# ---------------------------------------------------------------- doors, water, weather, interface
def portal_open(): n = n_of(2.6); s = sum(sine(curve(2.6, (0, f * .5), (.5, f), (1, f)), n) for f in (147, 220, 294, 441)); return room((s * .22 + bp(noise(n), 300, 2500) * .7) * curve(2.6, (0, 0), (.45, 1), (.7, .5), (1, 0)), 3, .6)
def portal_through(): n = n_of(1.8); return room(bp(noise(n), 250, 3500) * curve(1.8, (0, 0), (.3, 1.5), (.5, .5), (1, 0)) + sine(curve(1.8, (0, 80), (.3, 600), (1, 60)), n) * curve(1.8, (0, 0), (.3, .6), (1, 0)), 3, .7)
def thunder(near):
    s = 6.5; n = n_of(s); t = tt(n); roll = lp(noise(n), 160 if near else 95, 2) * 9 * np.clip(drift(n, 5, .55), .1, 2.4) * np.exp(-t * (.75 if near else .55)) * np.clip(t / (.01 if near else .5), 0, 1)
    crack = bp(noise(n), 400, 6000) * np.exp(-t * 11) * np.clip(drift(n, 60, .7), 0, 3) * 2 if near else 0; return np.tanh(room(roll + crack, 4, .5, 900))[:n_of(8)]
def big_splash(): n = n_of(2.6); t = tt(n); return room(lp(noise(n), 1400) * np.exp(-t * 3.2) * np.clip(t / .03, 0, 1) * 4 + hp(noise(n), 2500) * np.exp(-t * 2.2) * np.clip(t / .15, 0, 1) * .8 + sine(curve(2.6, (0, 95), (.2, 40), (1, 30)), n) * np.exp(-t * 5), 2, .3)
def page(): n = n_of(.34); return bp(noise(n), 900, 5500, 2) * curve(.34, (0, 0), (.2, .7), (.4, .25), (.7, 1), (1, 0)) * drift(n, 50, .3)
def drip(): return room(bubble(700 + rng.random() * 900, .1), 3.2, 1.1, 5000)

SOUNDS = {
    'rooster': (lambda: crow(True), 1), 'crow': (caw, 3), 'gull': (gull, 3), 'owl': (owl, 1), 'cluck': (cluck, 3), 'moo': (moo, 2), 'songbird': (songbird, 5),
    'dragon': (lambda: dragon_roar(), 1), 'dragon-far': (lambda: dragon_roar(True), 1), 'wingbeat': (wingbeat, 1), 'whale': (whale, 2), 'kraken': (kraken, 1), 'horse': (horse, 1),
    **{'creature-' + k: (v, 1) for k, v in CREATURES.items()},
    'fire-cast': (fire_cast, 2), 'fire-burst': (fire_burst, 2), 'ward': (ward, 1), 'ward-hit': (ward_hit, 1), 'kindness': (kindness, 1), 'chicken': (chicken, 1), 'hinder': (hinder, 1), 'heal': (heal, 1), 'drain': (drain, 1),
    'hit': (lambda: thud(), 2), 'hit-heavy': (lambda: room(thud(52, .8), 1.5, .3), 1), 'battle-start': (battle_start, 1), 'battle-won': (battle_won, 1), 'battle-friend': (battle_friend, 1), 'battle-lost': (battle_lost, 1),
    'portal-open': (portal_open, 1), 'portal-through': (portal_through, 1), 'thunder': (lambda: thunder(True), 2), 'thunder-far': (lambda: thunder(False), 2), 'big-splash': (big_splash, 2), 'drip': (drip, 3), 'creak': (lambda: room(creak(1.1, 170), 1, .2), 3),
    'page': (page, 1), 'found': (lambda: chime_line('A4 D5 E5 F#5'), 1), 'favour-step': (lambda: chime_line('D5 A5'), 1), 'favour-done': (lambda: chime_line('A4 D5 E5 F#5 A5 - D6', celesta, ((.52, 'D4'), (.52, 'A4'), (.52, 'F#4'))), 1),
}

# ---------------------------------------------------------------- beds: noise shaped as a whole circle, so the end meets the start
def ring(sec, shape):
    """Noise with a given spectrum (Hz -> level), with no beginning or end."""
    n = n_of(sec); f = np.fft.rfftfreq(n, 1 / SR); y = np.fft.irfft(np.fft.rfft(rng.standard_normal(n)) * shape(np.maximum(f, 1)), n); return y / y.std()
def slow(sec, cycles, lo, hi):
    """Several slow waves that all close within the loop, between lo and hi."""
    t = np.arange(n_of(sec)) / n_of(sec); y = sum(np.sin(TAU * (c * t + rng.random())) / (i + 1) for i, c in enumerate(cycles)); y = (y - y.min()) / (y.max() - y.min()); return lo + (hi - lo) * y
def band(lo, hi, slope=1.0): return lambda f: 1 / (1 + (lo / f) ** 4) ** .5 / (1 + (f / hi) ** 4) ** .5 * f ** (-slope / 2)
def sprinkle(y, sounds, count, level):
    """Drops short sounds round the loop, wrapping past the end."""
    for _ in range(count):
        s = sounds[rng.integers(len(sounds))]; i = rng.integers(len(y)); k = np.arange(i, i + len(s)) % len(y); np.add.at(y, k, s * level * (.4 + .6 * rng.random()))
    return y
def wide(fn): return np.stack([fn(), fn()], 1)
def bed_wind(): g = slow(24, (2, 3, 7), .25, 1)[:, None]; return wide(lambda: ring(24, band(120, 600))) * g + wide(lambda: ring(24, band(500, 1400))) * g ** 3 * .35
def bed_howl():
    g = slow(24, (2, 5, 9), .2, 1)[:, None]; y = wide(lambda: ring(24, band(100, 500))) * g
    for f in (310, 465, 620): y += wide(lambda: ring(24, lambda x: np.exp(-((x - f) / 14) ** 2))) * slow(24, (1, 3, 4), 0, 1)[:, None] ** 3 * .5
    return y
def bed_shore():
    n = n_of(28); t = np.arange(n) / n; y = np.zeros((n, 2))
    for k in range(4):
        p = (t - (k + rng.normal(0, .05)) / 4) % 1 * 4; e = np.where(p < .35, (p / .35) ** 2, np.exp(-(p - .35) * 2.6)) * (p < 3); y += (wide(lambda: ring(28, band(90, 900))) * e[:, None] + wide(lambda: ring(28, band(1500, 7000, .5))) * (np.roll(e, int(.02 * n)) ** 1.5)[:, None] * .5) * (.8 + rng.random() * .4)
    return y + wide(lambda: ring(28, band(60, 400))) * .15
def bed_sea(): g = slow(24, (4, 6, 11), .4, 1)[:, None]; return wide(lambda: ring(24, band(60, 500, 1.4))) * g + wide(lambda: ring(24, band(900, 5000, .6))) * g ** 3 * .22
def bed_rain(): y = wide(lambda: ring(16, band(700, 9000, .3))) * .8 + wide(lambda: ring(16, band(150, 700))) * .25; d = [bubble(900 + rng.random() * 2500, .03) for _ in range(30)]; [sprinkle(y[:, c], d, 900, 1.2) for c in (0, 1)]; return y
def bed_storm(): return bed_rain_long(24) * .7 + bed_howl() * .8 + bed_sea() * .7
def bed_rain_long(sec): return wide(lambda: ring(sec, band(500, 8000, .4))) * slow(sec, (2, 5), .6, 1)[:, None]
def bed_night():
    y = wide(lambda: ring(24, band(100, 500))) * .12; n = len(y); t = tt(n)
    for i, (f, r) in enumerate(((4100, 2.0), (4430, 2.5), (3760, 1.5), (4900, 3.0))):       # crickets; every rate closes in 24 s
        p = (t * r + i * .3) % 1; chirp = np.sin(TAU * f * t) * (p < .42) * np.sin(np.pi * np.clip(p / .42, 0, 1)) * (.5 + .5 * np.sin(TAU * 32 * t)) * slow(24, (1, 2, 5), .1, 1); a = rng.random(); y += np.stack([chirp * (1 - a), chirp * a], 1) * .22
    return y
def bed_day(): y = wide(lambda: ring(30, band(200, 900))) * slow(30, (2, 3, 5), .06, .16)[:, None]; b = [songbird() for _ in range(8)]; [sprinkle(y[:, c], b, 9, .28) for c in (0, 1)]; return y
def bed_cave(): y = wide(lambda: ring(30, band(40, 160, 2))) * slow(30, (1, 3), .3, .5)[:, None]; d = [drip() for _ in range(6)]; [sprinkle(y[:, c], d, 8, 1.1) for c in (0, 1)]; return y
def bed_fire():
    y = wide(lambda: ring(16, band(80, 500, 1.2))) * slow(16, (5, 9, 14), .3, .7)[:, None]; p = [crackle(.05, 60, 900)[:n_of(.05)] + bubble(300, .02)[0] for _ in range(20)]; [sprinkle(y[:, c], p, 170, 2.2) for c in (0, 1)]; return y
def bed_ship(): y = bed_sea() * .8; c = [creak(.7 + rng.random() * .7, 130 + rng.random() * 120) for _ in range(6)]; s = [bubble(200 + rng.random() * 300, .15) for _ in range(6)]; [(sprinkle(y[:, k], [x / np.abs(x).max() for x in c], 5, .5), sprinkle(y[:, k], s, 14, .4)) for k in (0, 1)]; return y
LOOPS = {'wind': (bed_wind, -30), 'howl': (bed_howl, -28), 'shore': (bed_shore, -28), 'sea': (bed_sea, -28), 'ship': (bed_ship, -27), 'rain': (bed_rain, -27), 'storm': (bed_storm, -22), 'night': (bed_night, -34), 'day': (bed_day, -32), 'cave': (bed_cave, -30), 'fire': (bed_fire, -30)}
