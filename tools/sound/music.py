"""Every piece of music in Elsewhere that is not already made live by its world. Original tunes, written as notes.
One melody, the Elsewhere theme (THEME below), runs through the title, the island, the castle and several realms,
so the worlds belong to each other. Run render.py to turn these into sound files.
Each function returns (Track, finished stereo mix). Bars: | is only for reading."""
import numpy as np
from synth import *

THEME_A = "A4:1 D5:2 | E5:1 F5:2 | A5:2 G5:1 | E5:3 | F5:1 D5:2 | C5:1 E5:2 | D5:3 | -:3"
CHORD_A = "Dm:3 Bb:3 F:3 C:3 Bb:3 Am:3 Dm:6"
THEME_A2 = "A4:1 D5:2 | E5:1 F5:2 | A5:2 C6:1 | Bb5:2 A5:1 | G5:1 E5:2 | C5:1 E5:2 | D5:3 | -:3"
CHORD_A2 = "Dm:3 Bb:3 F:3 Gm:3 C:3 Am:3 Dm:6"
THEME_B = "F5:1 A5:2 | G5:1 E5:2 | F5:1 D5:2 | C5:3 | D5:1 F5:2 | E5:1 C5:2 | A4:3 | C#5:3"
CHORD_B = "F:3 C:3 Dm:3 Am:3 Bb:3 C:3 F:3 A:3"

# ---------------------------------------------------------------- ways to accompany
def arp(T, bus, inst, spans, order, step=.5, lo=50, hi=74, vol=.5, pan=0.0, hold=1.0, spread=0.0):
    """Broken chords: order lists chord notes by number (0 = lowest), None = rest."""
    for s, d, c in spans:
        v = voice(chord(c)[1], lo, lo + 11); v = [n for k in range(3) for n in [x + 12 * k for x in v]]; v = [x for x in v if x <= hi]
        k = 0
        while k * step < d - 1e-6:
            o = order[k % len(order)]
            if o is not None: T.play(bus, inst, s + k * step, v[o % len(v)], step * hold, vol * (1.12 if k % len(order) == 0 else .92), pan + spread * np.sin(k * 1.7))
            k += 1
def block(T, bus, inst, spans, lo=52, hi=70, vol=.5, width=.5, legato=1.0):
    for s, d, c in spans:
        v = voice(chord(c)[1], lo, hi)
        for i, m in enumerate(v): T.play(bus, inst, s, m, d, vol, width * (i / max(1, len(v) - 1) * 2 - 1), legato=legato)
def stabs(T, bus, inst, spans, at, beats=.4, lo=52, hi=70, vol=.6, width=.4, every=4):
    for s, d, c in spans:
        v = voice(chord(c)[1], lo, hi)
        for bar in range(int(np.ceil(d / every))):
            for a in at:
                if bar * every + a < d:
                    for i, m in enumerate(v): T.play(bus, inst, s + bar * every + a, m, beats, vol, width * (i / max(1, len(v) - 1) * 2 - 1))
def roots(T, bus, inst, spans, at=(0,), beats=1.0, octave=-0, vol=.7, every=4, fifth=()):
    for s, d, c in spans:
        b = chord(c)[0] + 12 * octave
        for bar in range(int(np.ceil(d / every))):
            for a in at:
                if bar * every + a < d - 1e-6: T.play(bus, inst, s + bar * every + a, b + (7 if a in fifth else 0), min(beats, d - bar * every - a), vol)
def drums(T, bus, start, bars, per, hits, step=.25, pan=0.0, vol=1.0):
    """hits: {drum function: 'x..o'}: X loud, x normal, o soft, one letter a step."""
    for fn, pat in hits.items():
        for b in range(bars):
            for i, ch in enumerate(pat):
                if ch in 'Xxo' and i * step < per: T.put(bus, start + b * per + i * step, fn({'X': 1, 'x': .72, 'o': .34}[ch] * (1 + rng.normal(0, .06))), pan, vol, abs(rng.normal(0, .003)))

# ================================================================ HOME
def title():
    """The Elsewhere theme, plainly: celesta, then cello, then everyone."""
    T = Track('title', 78, 96, room=3.6, bright=4500)
    ch = T.harmony(0, CHORD_A + ' ' + CHORD_A2 + ' ' + CHORD_B + ' ' + CHORD_A2)
    T.melody('lead', celesta, 0, THEME_A, .7); T.melody('cello', cello, 24, THEME_A2, .75, up=-12)
    T.melody('lead', celesta, 48, THEME_B, .55, .2); T.melody('high', strings, 48, THEME_B, .7)
    T.melody('high', strings, 72, THEME_A2, .85); T.melody('cello', cello, 72, THEME_A2, .7, up=-12); T.melody('lead', celesta, 72, THEME_A2, .5, .2, up=12)
    arp(T, 'harp', harp, ch, [0, 2, 3, 4, 3, 2], .5, 50, 76, .5, -.25, 1.6)
    block(T, 'str', strings_soft, ch[8:], 53, 69, .55); block(T, 'choir', choir_oo, ch[14:], 57, 72, .5)
    roots(T, 'bass', bassbow, ch[8:], (0,), 3, vol=.7, every=3)
    for b in (47, 71): T.put('perc', b - 1, swell(.6, 1.6))
    T.put('perc', 72, cymbal(.5)); T.put('perc', 72, taiko(.6)); T.put('perc', 48, taiko(.45))
    return T, T.mix(dict(lead=-2, cello=0, high=0, harp=-7, str=-10, choir=-11, bass=-8, perc=-12), dict(lead=.5, cello=.35, high=.35, harp=.35, str=.4, choir=.6, bass=.15, perc=.4))

def haven_day():
    """Haven Isle in the sun: the theme in the major, on whistle and harp, as a walking waltz."""
    T = Track('haven-day', 112, 144, room=1.7, bright=6500)
    a = "A4:1 D5:2 | E5:1 F#5:2 | A5:2 G5:1 | E5:3 | F#5:1 D5:2 | C#5:1 E5:2 | D5:3 | -:1 A4:1 B4:1"
    a2 = "A4:1 D5:2 | E5:1 F#5:2 | A5:2 B5:1 | A5:2 F#5:1 | G5:1 E5:2 | C#5:1 E5:2 | D5:3 | -:3"
    b = "B4:1 D5:1 G5:1 | F#5:2 D5:1 | E5:1 C#5:1 A4:1 | D5:3 | B4:1 D5:1 G5:1 | A5:2 F#5:1 | E5:3 | -:1 E5:1 G5:1"
    c = "F#5:1.5 G5:.5 A5:1 | B5:2 A5:1 | G5:1.5 F#5:.5 E5:1 | F#5:3 | D5:1.5 E5:.5 F#5:1 | G5:1 E5:2 | D5:3 | -:3"
    ca, ca2 = "D:3 Bm:3 D:3 A:3 G:3 A:3 D:6", "D:3 Bm:3 G:3 D:3 G:3 A:3 D:6"
    cb, cc = "G:3 D:3 A:3 D:3 G:3 D:3 A:6", "D:3 G:3 A:3 D:3 Bm:3 A:3 D:6"
    ch = T.harmony(0, ' '.join([ca, ca2, cb, ca2, cc, ca2]))
    T.melody('lead', whistle, 0, a, .7); T.melody('lead', whistle, 24, a2, .75)
    T.melody('fid', fiddle, 48, b, .7); T.melody('lead', whistle, 72, a2, .75); T.melody('fid', fiddle, 72, "F#4:3 | D4:3 | G4:3 | F#4:3 | B4:3 | A4:3 | F#4:6", .45, .2)
    T.melody('fid', fiddle, 96, c, .7); T.melody('lead', whistle, 120, a2, .7); T.melody('fid', fiddle, 120, a2, .5, .25, up=-12)
    arp(T, 'harp', harp, ch, [0, 2, 3, 4, 3, 2], .5, 50, 74, .5, -.3, 1.4)
    stabs(T, 'gtr', guitar, ch[7:], (1, 2), .9, 55, 72, .4, .3, 3)
    roots(T, 'bass', pizz, ch, (0,), 1.5, vol=.8, every=3); block(T, 'str', strings_soft, ch[14:], 55, 69, .4)
    drums(T, 'perc', 48, 32, 3, {bodhran: 'x...o.', shaker: 'o.xoxo'}, .5)
    return T, T.mix(dict(lead=0, fid=-1, harp=-6, gtr=-11, bass=-7, str=-13, perc=-13), dict(lead=.35, fid=.25, harp=.3, gtr=.15, bass=.1, str=.4, perc=.12))

def haven_night():
    """The island and its castle after dark: cello, low harp, a music box somewhere it shouldn't be."""
    T = Track('haven-night', 72, 96, room=4.6, bright=3600, pre=.03)
    ch = T.harmony(0, "Dm:3 Dm:3 Bb:3 Bb:3 Gm:3 Gm:3 A:3 A:3 " + CHORD_A + " " + CHORD_B + " Dm:3 Gm:3 Bb:3 Gm:3 Eb:3 A:3 Dm:6")
    T.melody('cello', cello, 24, THEME_A, .75, up=-12)
    T.melody('box', musicbox, 0, "-:3 | D6:1 A5:1 F5:1 | -:3 | D6:1 Bb5:1 F5:1 | -:3 | Bb5:1 G5:1 D5:1 | -:3 | C#6:1 A5:1 E5:1", .4, .35)
    T.melody('high', strings_soft, 48, THEME_B, .6); T.melody('box', musicbox, 51, "-:21 ", .3)
    T.melody('cello', cello, 72, "A4:1 D5:2 | Bb4:3 | F4:1 D5:2 | Bb4:2 A4:1 | G4:3 | E4:1 C#5:2 | D5:3 | -:3", .75, up=-12)
    T.melody('box', musicbox, 72, "-:3 | G5:1 Bb5:2 | -:3 | D6:1 Bb5:2 | G5:1 Eb6:2 | C#6:3 | A5:1 F5:1 D5:1 | A4:1 F4:1 D4:1", .35, .35)
    arp(T, 'harp', harp, ch, [0, 2, 3], 1, 45, 66, .5, -.3, 2.2)
    block(T, 'choir', choir_mm, ch, 50, 65, .5, .6); roots(T, 'bass', bassbow, ch, (0,), 3, vol=.6, every=3)
    for b in (0, 24, 48, 72): T.play('bell', bell, b, midi('D3'), 4, .5, .4)
    return T, T.mix(dict(cello=0, box=-8, high=-3, harp=-7, choir=-11, bass=-8, bell=-13), dict(cello=.4, box=.8, high=.5, harp=.45, choir=.6, bass=.2, bell=.9))

def haven_dream():
    """The psychedelic look: the theme melted. Tape-worn electric piano in D lydian, backwards bells."""
    T = Track('haven-dream', 80, 112, room=4.0, swing=.05)
    ch = T.harmony(0, ("Dmaj9:4 E/D:4 Bm9:4 Gmaj7#11:4 " * 7).strip())
    m1 = "A4:1 D5:2 E5:1 | G#5:3 F#5:1 | A5:2 F#5:1 D5:1 | C#5:4"; m2 = "F#5:1.5 E5:.5 D5:2 | B4:2 E5:2 | D5:1 F#5:2 A5:1 | B5:4"
    T.melody('lead', flute, 16, m1, .6); T.melody('lead', flute, 32, m2, .65); T.melody('gl', lead, 64, m1, .55); T.melody('gl', lead, 80, m2, .55); T.melody('lead', flute, 80, m2, .5, .2, up=-12)
    arp(T, 'rh', rhodes, ch, [0, 2, 4, 3, 5, 3, 4, 2], .5, 50, 78, .5, 0, 1.8, .5); block(T, 'pad', pad, ch, 54, 71, .5, .8)
    roots(T, 'bass', sub, ch[4:], (0, 2.5), 1.4, vol=.7)
    for b in range(0, 112, 8):
        y = glass(hz(midi(['A5', 'F#6', 'E6', 'B5'][b // 8 % 4])), 1, .6); T.put('rev', b + 4, y[::-1].copy(), .6 * np.sin(b))
    drums(T, 'perc', 16, 22, 4, {frame: 'x.....o...x..o..', shaker: '..o...o...o...o.', rim: '....o.......o..o'})
    return T, T.mix(dict(lead=0, gl=-2, rh=-5, pad=-9, bass=-6, rev=-11, perc=-12), dict(lead=.6, gl=.5, rh=.3, pad=.4, rev=.7, bass=0, perc=.2),
                    dict(rh=lambda x: wobble(x, .55, 5), pad=lambda x: wobble(x, .2, 9), lead=lambda x: x + echo(x, .5625, .4), gl=lambda x: x + echo(x, .375, .45)))

def feast():
    """The great hall at supper: a jig in G for fiddle, whistle, lute and feet. Beats are eighths in threes (6/8)."""
    T = Track('feast', 354, 384, room=1.3, bright=5500)          # beat = one eighth; bar = 6
    A = "G4:2 B4:1 D5:2 B4:1 | C5:2 B4:1 A4:3 | G4:2 B4:1 D5:2 G5:1 | F#5:2 E5:1 D5:3 | E5:2 G5:1 E5:2 C5:1 | D5:2 B4:1 G4:3 | A4:2 B4:1 C5:2 A4:1 | G4:3 G4:3"
    B = "D5:2 E5:1 F5:2 D5:1 | E5:2 D5:1 C5:3 | D5:2 E5:1 F5:2 A5:1 | G5:3 D5:3 | G5:2 F5:1 E5:2 C5:1 | D5:2 B4:1 G4:3 | A4:2 C5:1 B4:2 A4:1 | G4:6"
    C = "G5:3 D5:3 | E5:2 D5:1 B4:3 | C5:3 E5:3 | D5:6 | G5:3 B5:3 | A5:2 G5:1 E5:3 | F#5:2 E5:1 D5:2 A4:1 | G4:6"
    ca, cb, cc = "G:6 Am:6 G:6 D:6 C:6 G:6 D:6 G:6", "Dm:6 C:6 Dm:6 G:6 C:6 G:6 D:6 G:6", "G:6 Em:6 C:6 G:6 G:6 Am:6 D:6 G:6"
    ch = T.harmony(0, ' '.join([ca, ca, cb, cb, cc, cc, ca, cb]))
    for i, (m, who) in enumerate([(A, 'f'), (A, 'fw'), (B, 'l'), (B, 'fl'), (C, 'w'), (C, 'fw'), (A, 'fwl'), (B, 'fwl')]):
        if 'f' in who: T.melody('fid', fiddle, i * 48, m, .75, -.15, legato=.86)
        if 'w' in who: T.melody('wh', whistle, i * 48, m, .7, .25, up=12 if i != 4 else 0, legato=.9)
        if 'l' in who: T.melody('lute', lute, i * 48, m, .75, .1)
    stabs(T, 'strum', guitar, ch, (0, 2, 3, 5), .9, 55, 71, .45, .35, 6); roots(T, 'bass', pizz, ch, (0, 3), 2, vol=.8, every=6, fifth=(3,))
    drums(T, 'perc', 48, 56, 6, {bodhran: 'X.ox.o'}, 1); drums(T, 'feet', 144, 40, 6, {lambda v: frame(v, 70): '...x..', clap: '...o..'}, 1)
    return T, T.mix(dict(fid=0, wh=-4, lute=-2, strum=-9, bass=-7, perc=-10, feet=-13), dict(fid=.25, wh=.3, lute=.2, strum=.15, bass=.08, perc=.15, feet=.25))

def dungeon():
    """Under the hall: almost nothing. A drone that leans, voices that don't resolve, the theme forgotten halfway."""
    T = Track('dungeon', 50, 72, room=6.5, bright=2200, pre=.05)
    for b, n, d in [(0, 'D2', 20), (18, 'C#2', 14), (30, 'D2', 20), (48, 'Eb2', 12), (58, 'D2', 14)]: T.play('low', warm, b, midi(n), d, .8); T.play('low', bassbow, b, midi(n), d, .5, .3)
    for b, ns, d in [(6, 'D3 A3', 8), (16, 'D3 Eb3 A3', 8), (28, 'C#3 G3 Bb3', 7), (42, 'D3 F3 A3', 8), (52, 'Eb3 G3 D4', 7), (62, 'D3 A3', 8)]:
        for i, x in enumerate(ns.split()): T.play('voc', choir_mm, b, midi(x), d, .6, -.6 + .6 * i)
    T.melody('box', musicbox, 12, "A4:1 D5:2 -:1 E5:1 F5:3", .5, .5, check=False); T.melody('box', musicbox, 44, "A4:1 D5:2 -:2 E5:1 Eb5:4", .5, -.5, check=False)
    for b in (3, 24, 37, 57, 69):
        y = bp(noise(n_of(4)), 180, 900) * np.sin(np.linspace(0, np.pi, n_of(4))) ** 3; T.put('air', b, y, .8 * np.sin(b * 2))
    for b in (0, 36): T.put('hit', b, taiko(.6, 38, 2.5))
    return T, T.mix(dict(low=-2, voc=-4, box=-5, air=-14, hit=-7), dict(low=.25, voc=.8, box=1.0, air=.8, hit=.7))

def battle():
    """A creature takes offence. Half menace, half mischief: bassoon and pizzicato against drums and brass."""
    T = Track('battle', 138, 160, room=1.8, bright=6000)
    r1, r2 = "Dm:4 Dm:4 Bb:4 A:4 " * 2, "Gm:4 Dm:4 Eb:4 A:4 " * 2
    ch = T.harmony(0, r1 + r1 + r2 + r1 + r2.replace('Eb', 'Bb'))
    sneaky = "D3:.5 -:.5 F3:.5 -:.5 A3:.5 G#3:.5 A3:.5 -:.5 | D3:.5 -:.5 F3:.5 -:.5 E3:.5 F3:.5 D3:.5 -:.5 | Bb2:.5 -:.5 D3:.5 -:.5 F3:.5 E3:.5 F3:.5 -:.5 | A2:.5 -:.5 C#3:.5 E3:.5 G3:.5 E3:.5 C#3:.5 A2:.5"
    for s in (0, 16, 96, 112): T.melody('bsn', bassoon, s, sneaky, .8, -.2, legato=.7, check=False)
    fight = "D5:1.5 E5:.5 F5:1 D5:1 | A5:3 G5:1 | F5:1.5 E5:.5 D5:1 F5:1 | E5:2 C#5:2 | D5:1.5 E5:.5 F5:1 A5:1 | D6:3 A5:1 | Bb5:1.5 A5:.5 F5:1 D5:1 | C#5:4"
    turn = "Bb4:1 D5:1 G5:2 | F5:1 E5:1 D5:2 | Eb5:1 G5:1 Bb5:2 | A5:3 G5:1 | Bb5:1 A5:1 G5:2 | A5:1 F5:1 D5:2 | G5:1 F5:1 Eb5:2 | E5:2 C#5:2"
    T.melody('br', brass, 32, fight, .8, legato=.9); T.melody('hi', strings, 64, turn, .8); T.melody('br', horn, 64, turn, .55, .2, up=-12)
    T.melody('br', brass, 96, fight, .85, legato=.9); T.melody('hi', strings, 96, fight, .6, .2, up=12)
    T.melody('hi', strings, 128, turn.replace('Eb5:1 G5:1 Bb5:2', 'D5:1 F5:1 Bb5:2').replace('Eb5:2', 'D5:2'), .85); T.melody('br', horn, 128, "D4:4 | A4:4 | F4:4 | E4:4 | Bb4:4 | A4:4 | F4:4 | A4:2 C#5:2", .7)
    arp(T, 'ost', spicc, ch, [0, 0, 2, 0, 3, 0, 2, 1], .5, 50, 68, .6, .3); arp(T, 'pz', pizz, ch[:16], [None, 3, None, 4, None, 3, 2, 4], .5, 55, 76, .7, -.35)
    roots(T, 'bass', bassbow, ch[8:], (0,), 3.6, vol=.8); roots(T, 'pump', bass, ch[8:], (0, 1.5, 3), .8, vol=.7)
    lo = lambda v: taiko(v, 58, .8); mid = lambda v: taiko(v, 96, .4)
    drums(T, 'perc', 0, 8, 4, {lo: 'x.......x.......', wood: '..o...o...o.o...'}); drums(T, 'perc', 32, 31, 4, {lo: 'X..x..x.X..x....', mid: '....x..o....x.oo', snare: '....o.......x...', shaker: 'o.o.o.o.o.o.o.o.'})
    drums(T, 'perc', 156, 1, 4, {mid: 'x.x.xxxxXXXXXXXX'})
    for b in (32, 64, 96, 128): T.put('cym', b, cymbal(.7)); T.put('cym', b - 2, swell(.5, .85))
    return T, T.mix(dict(bsn=-2, br=0, hi=-1, ost=-8, pz=-7, bass=-9, pump=-9, perc=-4, cym=-13), dict(bsn=.2, br=.35, hi=.35, ost=.2, pz=.25, bass=.1, pump=.05, perc=.22, cym=.3))

# ================================================================ SEA AND STARS
def sail():
    """Home waters under sail: a rowing-song of a tune over a long drone, frame drum on the stroke. 6/8, beat = eighth."""
    T = Track('sail', 252, 288, room=2.4, bright=5200)
    A = "D4:3 A4:2 G4:1 | F4:2 G4:1 A4:3 | C5:2 B4:1 A4:2 G4:1 | A4:6 | D5:3 C5:2 A4:1 | B4:2 G4:1 A4:3 | F4:2 G4:1 E4:2 C4:1 | D4:6"
    B = "D5:3 F5:2 E5:1 | D5:2 C5:1 A4:3 | C5:2 D5:1 E5:2 C5:1 | D5:6 | F5:2 E5:1 D5:2 C5:1 | B4:2 A4:1 G4:3 | A4:2 C5:1 E4:2 G4:1 | D4:6"
    ca, cb = "Dm:6 F:6 C:6 Am:6 Dm:6 G:6 F:3 C:3 Dm:6", "Dm:6 Am:6 C:6 Dm:6 F:6 G:6 Am:6 Dm:6"
    ch = T.harmony(0, ' '.join([ca, ca, cb, ca, cb, cb]))
    T.melody('lead', lowflute, 0, A, .7); T.melody('fid', fiddle, 48, A, .7, up=0); T.melody('lead', lowflute, 96, B, .75)
    T.melody('fid', fiddle, 144, A, .7); T.melody('men', choir_oh, 144, A, .6, up=-12); T.melody('fid', fiddle, 192, B, .75); T.melody('lead', whistle, 240, B, .7); T.melody('men', choir_oh, 240, B, .65, up=-12)
    for b in range(0, 288, 24): T.play('dr', bassbow, b, midi('D2'), 26, .7); T.play('dr', cello, b, midi('A2'), 26, .4, .3)
    arp(T, 'lyre', lute, ch, [0, None, 2, 3, None, 2], 1, 50, 70, .55, -.35, 2); block(T, 'str', strings_soft, ch[27:], 53, 67, .4)
    drums(T, 'perc', 48, 40, 6, {lambda v: frame(v, 74): 'X..o.o', shaker: '..o..x'}, 1)
    return T, T.mix(dict(lead=0, fid=-1, men=-4, dr=-9, lyre=-7, str=-12, perc=-7), dict(lead=.4, fid=.3, men=.5, dr=.15, lyre=.25, str=.4, perc=.2))

def deep():
    """The Howling Deep: five beats to the bar, so the deck is never where your foot expects."""
    T = Track('deep', 104, 140, room=3.0, bright=4000)
    ch = T.harmony(0, "Dm:5 Dm:5 Eb:5 Dm:5 Dm:5 Dm:5 Cm:5 Dm:5 Gm:5 Bb:5 Eb:5 Dm:5 Gm:5 Bb:5 Cm:5 A:5 Dm:5 Dm:5 Eb:5 Dm:5 Bb:5 Gm:5 Eb:5 A:5 Dm:5 Eb:5 Cm:5 Dm:5")
    T.melody('br', horn, 20, "D4:3 F4:2 | A4:5 | G4:3 Eb4:2 | D4:5", .85); T.melody('hi', tremolo, 40, "G4:2 Bb4:1 D5:2 | F5:3 D5:2 | Eb5:3 G5:2 | F5:5 | G5:2 F5:1 D5:2 | Bb4:3 D5:2 | C5:2 Eb5:1 G5:2 | E5:3 C#5:2", .8)
    T.melody('br', brass, 80, "D4:2 F4:1 A4:2 | D5:5 | Eb5:3 Bb4:2 | A4:5 | Bb4:2 D5:1 F5:2 | G5:3 D5:2 | Eb5:3 G5:2 | E5:5", .85); T.melody('vo', choir, 120, "A4:5 | Bb4:5 | G4:5 | A4:5", .8)
    block(T, 'vo', choir_oh, ch[8:24], 50, 65, .45, .7); arp(T, 'ost', spicc, ch, [0, 0, 2, 0, 0, 3, 0, 2, 1, 0], .5, 38, 58, .7, .2)
    roots(T, 'bass', bassbow, ch, (0,), 5, vol=.9, every=5)
    lo = lambda v: taiko(v, 50, 1.3); mid = lambda v: taiko(v, 82, .5)
    drums(T, 'perc', 0, 28, 5, {lo: 'X..x..X...', mid: '...o...xo.'}, .5); drums(T, 'perc', 80, 8, 5, {mid: 'x.xxo.x.xx'}, .5)
    for b in (0, 40, 80, 120): T.put('cym', b, cymbal(.8, 3.5)); T.put('cym', b - 3, swell(.7, 1.7))
    return T, T.mix(dict(br=0, hi=-2, vo=-5, ost=-7, bass=-7, perc=-2, cym=-11), dict(br=.4, hi=.4, vo=.6, ost=.2, bass=.15, perc=.3, cym=.4))

def cove():
    """The Drowned Cove: fog, wrecks, a piano someone left below the waterline."""
    T = Track('cove', 58, 80, room=6.0, bright=3000, pre=.04)
    ch = T.harmony(0, "Am9:8 Fmaj7:8 Dm9:8 Em7:8 Am9:8 Fmaj7:8 Dm9:8 Em7:8 Fmaj7:8 Em7:8")
    T.melody('pno', piano, 0, "E5:3 C5:1 B4:4 | -:2 A4:1 C5:1 E5:4 | D5:3 F5:1 E5:4 | -:2 D5:1 B4:5 | E5:2 G5:2 B4:4 | A4:3 E5:1 C5:4 | F5:2 E5:2 A4:4 | -:1 G4:3 B4:4 | A4:2 C5:2 E5:4 | D5:4 B4:4", .55)
    block(T, 'pad', warm, ch, 48, 64, .6, .7); block(T, 'gl', choir_oo, ch[2:], 60, 74, .35, .8); roots(T, 'bass', bassbow, ch, (0,), 8, vol=.6, every=8)
    for i, b in enumerate(range(5, 80, 7)): T.play('ice', glass, b, [81, 88, 84, 79, 83, 76][i % 6] if ch[b // 8][2][:1] != 'D' else 81, 2, .4, .8 * np.sin(b))
    for b in (14, 47): f = np.interp(tt(n_of(4.5)), [0, 1.2, 2.6, 4.5], [165, 247, 220, 147]); T.put('call', b, sine(f, n_of(4.5)) * env(n_of(4.5), 1, 1.8) * .5 + sine(f * 2, n_of(4.5)) * env(n_of(4.5), 1.4, 2) * .12, -.5)
    return T, T.mix(dict(pno=0, pad=-7, gl=-12, bass=-10, ice=-12, call=-10), dict(pno=.6, pad=.4, gl=.8, bass=.2, ice=1.0, call=1.2), dict(pno=lambda x: wobble(lp(x, 2600, 1), .35, 4)))

def lumen():
    """The Lumen Sea: bubbles in sequence, everything glowing, a tune the mushrooms already know."""
    T = Track('lumen', 112, 192, room=3.2, bright=7000)
    ch = T.harmony(0, "Amaj9:8 B/A:8 F#m9:8 Dmaj7#11:8 " * 6)
    bub = lambda f, s, v: (lambda n: sine(f * (1 + .5 * np.exp(-tt(n) * 60)), n) * np.exp(-tt(n) * 9) * env(n, .003, .03) * v)(n_of(.32))
    arp(T, 'bub', bub, ch, [0, 3, 2, 5, 4, 6, 3, 5], .25, 57, 88, .6, 0, 1, .7); arp(T, 'mar', marimba, ch[8:], [0, None, 2, 3, None, 4, 2, None], .5, 57, 80, .6, -.3)
    m = "C#5:3 E5:1 G#5:4 | F#5:3 D#5:1 B4:4 | A4:2 C#5:2 E5:4 | F#5:4 G#5:4"; m2 = "E5:2 B5:2 G#5:4 | F#5:2 B5:2 D#5:4 | C#5:2 E5:2 A5:4 | A5:2 G#5:2 F#5:4"
    T.melody('lead', lead, 32, m, .6); T.melody('lead', flute, 64, m2, .7); T.melody('lead', lead, 128, m, .6); T.melody('oct', vibes, 128, m, .5, .3, up=12); T.melody('lead', flute, 160, m2, .7); T.melody('oct', vibes, 96, m2, .55)
    block(T, 'pad', pad, ch, 56, 73, .5, .8); roots(T, 'bass', bass, ch[4:], (0, 1.5, 3), .9, vol=.7)
    drums(T, 'perc', 32, 40, 4, {kick: 'x.......x.......', shaker: 'o.xoo.xoo.xoo.xo', rim: '....o..o....o...'})
    return T, T.mix(dict(bub=-7, mar=-8, lead=0, oct=-6, pad=-9, bass=-6, perc=-10), dict(bub=.4, mar=.3, lead=.45, oct=.6, pad=.4, bass=.03, perc=.15),
                    dict(bub=lambda x: x + echo(x, .4018, .5, 5000), lead=lambda x: x + echo(x, .4018, .35), pad=lambda x: pumped(wobble(x, .25, 8), 60 / 112 * 2, .4)))

def drift():
    """Space above Haven Isle: no beat at all. Slow chords, a far voice, light arriving late."""
    T = Track('drift', 60, 96, room=7.5, bright=4200, pre=.04)
    ch = T.harmony(0, "Ebmaj9:12 Cm9:12 Abmaj7:12 Bbsus4:12 Ebmaj9:12 Gm7:12 Abmaj7#11:12 Bb6:12")
    block(T, 'pad', pad, ch, 51, 70, .6, .9); roots(T, 'sub', warm, ch, (0,), 12, vol=.6, every=12)
    T.melody('voc', choir_oo, 12, "G4:6 Bb4:6 | C5:8 Eb5:4 | F5:12 | G5:6 D5:6 | Bb4:8 D5:4 | C5:6 G5:6 | F5:12", .6)
    for i, (b, d, c) in enumerate(ch):
        v = voice(chord(c)[1], 75, 91)
        for k in range(5): T.play('star', glass, b + [1, 3.5, 4.25, 7, 10][k], v[(k * 2 + i) % len(v)], 2, .35 + .1 * (k == 0), .9 * np.sin(b + k * 2))
    T.melody('far', celesta, 60, "D5:1 G5:2 A5:1 Bb5:2 -:6 | -:12 | D5:1 G5:2 F5:1 D5:2", .4, .4)
    return T, T.mix(dict(pad=-4, sub=-11, voc=-2, star=-10, far=-7), dict(pad=.4, sub=0, voc=1.0, star=1.0, far=1.0), dict(star=lambda x: x + echo(x, .75, .55)))

# ================================================================ THE WELKIN: one piece, four heights. All four play together; the game fades between them.
WELKIN = "Dadd9:4 A/C#:4 Bm7:4 G:4 D:4 A:4 Em7:4 G:4 Bm:4 G:4 D:4 A:4 Bm:4 G:4 Asus4:4 A:4 D:4 A/C#:4 Bm7:4 G:4 D:4 F#m:4 G:4 A:4 G:4 A:4 Bm:4 D/F#:4 G:4 A:4 D:8"
W1 = "A4:1 D5:2 E5:1 | F#5:3 E5:1 | D5:2 B4:2 | D5:4 | A4:1 D5:2 F#5:1 | A5:3 E5:1 | G5:2 E5:2 | D5:4"
W2 = "F#5:3 D5:1 | B5:3 A5:1 | A5:2 F#5:2 | E5:4 | F#5:3 D5:1 | G5:2 B5:2 | A5:4 | E5:2 C#5:2"
W3 = "A5:1 D5:2 E5:1 | F#5:1 E5:3 | D5:2 F#5:2 | B5:4 | A5:2 F#5:2 | C#5:2 F#5:2 | G5:2 B5:2 | A5:4"
W4 = "B5:3 G5:1 | A5:3 E5:1 | D5:2 F#5:2 | A5:4 | G5:2 B5:2 | A5:2 C#5:2 | D5:8"
def _welkin(name, room, bright): T = Track(name, 84, 128, room, bright); return T, T.harmony(0, WELKIN)
def welkin_sea():
    """Low over the water: full gallop of strings and horns."""
    T, ch = _welkin('welkin-sea', 2.6, 5500)
    T.melody('horn', horn, 0, W1, .8); T.melody('hi', strings, 32, W2, .85); T.melody('horn', horn, 64, W3, .8, up=-12); T.melody('hi', strings, 64, W3, .7); T.melody('hi', strings, 96, W4, .9); T.melody('horn', brass, 96, W4, .7, up=-12)
    arp(T, 'ost', spicc, ch, [0, 2, 3, 2, 4, 2, 3, 2], .25, 50, 74, .55, .25); arp(T, 'harp', harp, ch, [0, 1, 2, 3, 4, 5, 4, 2], .5, 50, 80, .5, -.35, 1.5)
    block(T, 'str', strings_soft, ch, 54, 69, .5); roots(T, 'bass', bassbow, ch, (0,), 4, vol=.8)
    drums(T, 'perc', 0, 32, 4, {lambda v: taiko(v, 60, .9): 'x.....x.x.......', lambda v: frame(v, 100): '....o.o.....o.oo', shaker: 'o.o.o.o.o.o.o.o.'})
    for b in (0, 32, 64, 96): T.put('cym', b, cymbal(.7, 3)); T.put('cym', b - 2, swell(.6, 1.4))
    return T, T.mix(dict(horn=-1, hi=0, ost=-9, harp=-9, str=-10, bass=-8, perc=-6, cym=-13), dict(horn=.4, hi=.35, ost=.2, harp=.3, str=.4, bass=.1, perc=.25, cym=.4))
def welkin_cloud():
    """Inside the grey: the same tune heard through wool."""
    T, ch = _welkin('welkin-cloud', 5.5, 2400)
    for i, w in enumerate((W1, W2, W3, W4)): T.melody('rh', rhodes, i * 32, w, .45, up=-12 if i else 0)
    block(T, 'pad', warm, ch, 50, 66, .7, .8); arp(T, 'harp', harp, ch, [0, None, 2, None, 3, None, 4, None], .5, 50, 74, .4, -.4, 3); roots(T, 'bass', sub, ch, (0,), 3.8, vol=.6)
    return T, T.mix(dict(rh=-3, pad=-3, harp=-8, bass=-9), dict(rh=.8, pad=.4, harp=.7, bass=0), dict(rh=lambda x: wobble(x, .4, 5), harp=lambda x: lp(x, 1500, 1)))
def welkin_above():
    """Out over the Fleece: choir, high strings, sun."""
    T, ch = _welkin('welkin-above', 5.0, 6000)
    T.melody('fl', flute, 0, W1, .7); T.melody('voc', choir, 32, W2, .8); T.melody('fl', flute, 64, W3, .7); T.melody('voc', choir, 64, W3, .5, up=-12); T.melody('voc', choir, 96, W4, .85); T.melody('hi', strings_soft, 96, W4, .6)
    block(T, 'str', strings_soft, ch, 62, 78, .5, .8); block(T, 'pad', pad, ch, 50, 66, .5, .7); arp(T, 'harp', harp, ch, [0, 2, 3, 4, 5, 4, 3, 2], .5, 50, 81, .5, -.3, 2, .3); roots(T, 'bass', bassbow, ch, (0,), 4, vol=.6)
    for i, (b, d, c) in enumerate(ch): T.play('gl', celesta, b + 2, voice(chord(c)[1], 78, 90)[i % 3], 2, .4, .6 * np.sin(i * 2))
    return T, T.mix(dict(fl=0, voc=0, hi=-5, str=-9, pad=-9, harp=-7, bass=-11, gl=-11), dict(fl=.6, voc=.6, hi=.5, str=.5, pad=.3, harp=.4, bass=.15, gl=.9))
def welkin_edge():
    """Where the air gives out: glass, one voice, a very long way down."""
    T, ch = _welkin('welkin-edge', 8.0, 5000)
    for i, w in enumerate((W1, W3)): T.melody('gl', glass, i * 64, w, .5, .3, up=12 if i == 0 else 0)
    T.melody('voc', choir_oo, 32, W2, .55); T.melody('voc', choir_oo, 96, W4, .55)
    block(T, 'pad', pad, ch, 57, 74, .5, .9); roots(T, 'sub', sub, ch, (0,), 3.9, vol=.5)
    return T, T.mix(dict(gl=-2, voc=-3, pad=-6, sub=-10), dict(gl=1.0, voc=1.1, pad=.5, sub=0), dict(gl=lambda x: x + echo(x, .7143, .5, 6000)))

# ================================================================ THE BRAES (driving)
def braes_road():
    """Long Road North: rolling house at 122 with a chanter hook, for open road and low sun."""
    T = Track('braes-road', 122, 256, room=2.4, bright=6500, tail=3.5)
    p = "Bm7:4 G:4 D:4 A:4 "; ch = T.harmony(0, p * 16)
    hook = "F#5:1.5 E5:.5 D5:1 B4:1 | D5:1.5 E5:.5 G5:2 | F#5:1.5 E5:.5 D5:1 A4:1 | C#5:1 E5:1 A4:2"; hook2 = "B5:1.5 A5:.5 F#5:2 | G5:1 B5:1 D5:2 | A5:1.5 F#5:.5 D5:2 | E5:1 C#5:1 E5:2"
    T.melody('pno', piano, 16, hook, .6, check=True); T.melody('pno', piano, 32, hook, .6); T.melody('pipe', pipes, 64, hook, .8); T.melody('pipe', pipes, 80, hook2, .8)
    T.melody('ld', lead, 96, hook, .7); T.melody('ld', lead, 112, hook2, .7); T.melody('pno', piano, 144, hook2, .5); T.melody('pipe', pipes, 192, hook, .8); T.melody('ld', lead, 192, hook, .55, .2); T.melody('pipe', pipes, 208, hook2, .8); T.melody('ld', lead, 208, hook2, .55, .2); T.melody('pno', piano, 224, hook, .6)
    stabs(T, 'keys', piano, ch, (.0, .75, 1.5, 2.5, 3.25), .4, 57, 74, .55, .4); block(T, 'pad', pad, ch, 54, 71, .5, .8); arp(T, 'arp', muted, ch[8:], [0, 3, 2, 4, 3, 5, 2, 4], .25, 57, 85, .6, .3, 1, .3)
    roots(T, 'bass', bass, ch[8:32], (.5, 1.5, 2.5, 3.5), .42, vol=.8); roots(T, 'bass', bass, ch[40:60], (.5, 1.5, 2.5, 3.5), .42, vol=.8); roots(T, 'bass', bass, ch[32:40], (0,), 3.6, vol=.6)
    four, tops = {kick: 'X...X...X...X...'}, {hat: '..x...x...x...x.', shaker: 'o.ooo.ooo.ooo.oo', clap: '....x.......x...'}
    drums(T, 'kick', 32, 24, 4, four); drums(T, 'kick', 160, 20, 4, four); drums(T, 'tops', 32, 24, 4, tops); drums(T, 'tops', 160, 20, 4, tops); drums(T, 'tops', 128, 8, 4, {shaker: 'o.o.o.o.o.o.o.o.'})
    for b in (32, 64, 96, 160, 192): T.put('cym', b, cymbal(.7)); T.put('cym', b - 4, swell(.6, 1.9))
    beat = 60 / 122
    return T, T.mix(dict(pno=-1, pipe=0, ld=-2, keys=-7, pad=-9, arp=-9, bass=-5, kick=-3, tops=-9, cym=-13), dict(pno=.35, pipe=.35, ld=.35, keys=.2, pad=.3, arp=.3, bass=0, kick=.02, tops=.08, cym=.3),
                    dict(pad=lambda x: pumped(x, beat, .65), keys=lambda x: pumped(x, beat, .45), arp=lambda x: pumped(x + echo(x, beat * .75, .4), beat, .4), ld=lambda x: x + echo(x, beat * .75, .3)))

def braes_rally():
    """Loose Surface: breakbeat at 140, fuzz bass and palm-muted guitar, for sideways."""
    T = Track('braes-rally', 140, 256, room=1.6, bright=6500, swing=.02, tail=3.5)
    ch = T.harmony(0, "Em:4 Em:4 G:4 D:4 " * 4 + "C:4 G:4 D:4 Em:4 " * 4 + "Em:4 Em:4 G:4 D:4 " * 4 + "C:4 G:4 D:4 Em:4 " * 4)
    m = "B4:1 E5:1.5 D5:.5 B4:1 | G5:2 F#5:1 E5:1 | D5:1.5 E5:.5 B4:2 | A4:1 D5:1 F#5:2"; c = "E5:1.5 F#5:.5 G5:2 | D5:1.5 E5:.5 B4:2 | A4:1 D5:1 F#5:2 | E5:3 -:1"; c2 = "G5:1.5 F#5:.5 E5:2 | B5:1.5 A5:.5 G5:2 | F#5:1 A5:1 D5:2 | E5:3 -:1"
    for s, w, i, b in [(16, m, guitar, 'gt'), (48, m, lead, 'ld'), (64, c, lead, 'ld'), (80, c2, lead, 'ld'), (96, c, lead, 'ld'), (112, c2, lead, 'ld'), (144, m, guitar, 'gt'), (176, m, lead, 'ld'), (192, c, lead, 'ld'), (208, c2, lead, 'ld'), (224, c, lead, 'ld'), (240, c2, lead, 'ld')]: T.melody(b, i, s, w, .75)
    for s, d, n in ch:
        r = chord(n)[0]
        for k, x in enumerate('x.x.xx.x.x.xx.x.'):
            if x == 'x': T.play('fz', fuzz, s + k * .25, r + (12 if k in (5, 12) else 0), .2, .7)
    arp(T, 'mt', muted, ch, [0, 0, 3, 0, 2, 0, 3, 4], .5, 52, 76, .7, -.45); stabs(T, 'ch', guitar, ch[16:32] + ch[48:], (0, 1.5, 3), 1.3, 55, 72, .6, .6); block(T, 'pad', strings_soft, ch[16:32] + ch[48:], 55, 71, .5, .7)
    brk = {kick: 'X.x.......X..x..', snare: '....X..o.o..X..o', hat: 'x.x.x.x.x.x.x.x.'}; drums(T, 'dr', 32, 24, 4, brk); drums(T, 'dr', 144, 27, 4, brk); drums(T, 'dr', 0, 8, 4, {hat: 'x.o.x.o.x.o.x.oo', kick: 'x.........x.....'}); drums(T, 'dr', 252, 1, 4, {snare: 'x.x.x.xxxxxxXXXX'})
    for b in (32, 64, 96, 144, 192, 224): T.put('cym', b, cymbal(.8)); T.put('cym', b - 2, swell(.6, .85))
    return T, T.mix(dict(gt=0, ld=0, fz=-5, mt=-8, ch=-8, pad=-11, dr=-2, cym=-12), dict(gt=.3, ld=.3, fz=.03, mt=.15, ch=.2, pad=.4, dr=.1, cym=.2), dict(ld=lambda x: x + echo(x, 60 / 140 * .75, .3), dr=lambda x: np.tanh(x * 1.3) / 1.1))

# ================================================================ THE ORRERY (skating planets)
def orrery_push():
    """Low Gravity: dusty 88 bpm break, phased electric piano, a bass that takes its time."""
    T = Track('orrery-push', 88, 128, room=2.2, bright=4800, swing=.045, tail=3.5)
    ch = T.harmony(0, "Cm9:4 Cm9:4 Abmaj7:4 Gm7:4 " * 4 + "Fm9:4 Gm7:4 Abmaj7:4 Bb6:4 " * 2 + "Cm9:4 Cm9:4 Abmaj7:4 Gm7:4 " * 2)
    m = "-:1 G5:.5 F5:.5 Eb5:1 C5:1 | D5:2 Bb4:1 G4:1 | -:1 C5:.5 Eb5:.5 G5:2 | F5:1 D5:3"; w = "Ab5:1.5 G5:.5 F5:2 | D5:1 F5:1 Bb5:2 | G5:1.5 Eb5:.5 C5:2 | D5:1 F5:1 G5:2"
    T.melody('vb', vibes, 16, m, .65); T.melody('ld', lead, 32, m, .55); T.melody('vb', vibes, 48, m, .6); T.melody('ld', lead, 64, w, .6); T.melody('ld', lead, 80, w, .6); T.melody('vb', vibes, 80, w, .45, .3, up=-12); T.melody('vb', vibes, 96, m, .65); T.melody('fl', flute, 112, m, .6)
    stabs(T, 'rh', rhodes, ch, (0, 1.75, 2.5), 1.2, 53, 70, .55, .5)
    for s, d, n in ch:
        r = chord(n)[0]
        for a, o, l, v in ((0, 0, 1.2, .9), (1.75, 0, .4, .6), (2.5, 7, .6, .7), (3.25, 12, .4, .6)): T.play('bs', bass, s + a, r + o, l, v)
    drums(T, 'dr', 0, 32, 4, {kick: 'X......x..X.....', snare: '....X..o.o..X...', hat: 'x.x.x.x.x.xxx.x.'}); drums(T, 'dr', 60, 1, 4, {snare: '..........o.xxxX'})
    crackle = np.zeros(T.n)
    for i in rng.integers(0, T.n - 90, 700): crackle[i:i + 60] += noise(60) * np.exp(-np.arange(60) / 9) * rng.random() ** 3
    T.put('vinyl', 0, bp(crackle, 700, 7000)); block(T, 'pad', pad, ch, 55, 70, .4, .9)
    return T, T.mix(dict(vb=-1, ld=-1, fl=0, rh=-6, bs=-4, dr=-3, vinyl=-24, pad=-12), dict(vb=.4, ld=.4, fl=.4, rh=.2, bs=0, dr=.1, vinyl=0, pad=.4), dict(rh=lambda x: x * .6 + .7 * wobble(x, .3, 3.5), vb=lambda x: x + echo(x, 60 / 88 * .75, .4), ld=lambda x: x + echo(x, 60 / 88 * .75, .4)))

def orrery_orbit():
    """Black Sun Line: psychedelic surf guitar over a motorik beat, for carrying speed off a planet."""
    T = Track('orrery-orbit', 150, 256, room=3.0, bright=6500, tail=3.5)
    ch = T.harmony(0, "Em:8 Em:8 D:8 Em:8 " * 2 + "Am:8 Em:8 C:8 B:8 " * 2 + "Em:8 Em:8 D:8 Em:8 " * 2 + "Am:8 Em:8 C:8 B:8 " * 2)
    m = "E4:2 G4:1 A4:1 B4:4 | D5:2 B4:1 A4:1 B4:4 | A4:2 F#4:1 D4:1 A4:4 | G4:2 F#4:2 E4:4"; w = "C5:2 E5:2 A5:4 | G5:2 E5:2 B4:4 | C5:2 G5:2 E5:4 | D#5:2 F#5:2 B5:4"
    trem = lambda f, s, v: (lambda y: y * (.55 + .45 * np.sin(TAU * 6.2 * tt(len(y)))))(guitar(f, s, v))
    T.melody('gt', trem, 32, m, .8); T.melody('gt', trem, 64, w, .8); T.melody('gt', trem, 96, w, .8); T.melody('ld', lead, 96, w, .5, .3); T.melody('sit', lute, 128, m, .7, up=12); T.melody('gt', trem, 160, m, .8); T.melody('ld', lead, 192, w, .65); T.melody('gt', trem, 224, w, .8); T.melody('ld', lead, 224, w, .5, .3)
    for s, d, n in ch:
        r = chord(n)[0]
        for k in range(int(d * 2)): T.play('bs', bass, s + k * .5, r + (12 if k % 8 == 6 else 0), .42, .8 if k % 2 == 0 else .6)
    arp(T, 'og', organ, ch, [0, 2, 3, 2, 4, 2, 3, 2], .5, 55, 79, .5, .35, .8); block(T, 'pad', pad, ch, 52, 69, .5, .9)
    drums(T, 'dr', 0, 64, 4, {kick: 'X...x.x.X...x...', hat: 'x.x.x.x.x.x.x.x.'}); drums(T, 'dr', 32, 56, 4, {snare: '....X.......X...'}); drums(T, 'dr', 124, 1, 4, {snare: '....X...xxxxXXXX'}); drums(T, 'dr', 252, 1, 4, {snare: '....X...xxxxXXXX'})
    for b in (0, 64, 128, 192): T.put('cym', b, cymbal(.8)); T.put('cym', b - 4, swell(.6, 1.5))
    q = 60 / 150
    return T, T.mix(dict(gt=0, ld=-2, sit=-1, bs=-4, og=-9, pad=-10, dr=-4, cym=-12), dict(gt=.6, ld=.4, sit=.4, bs=0, og=.2, pad=.4, dr=.08, cym=.3), dict(gt=lambda x: x + echo(x, q * .75, .4), og=lambda x: .6 * x + .6 * wobble(x, .25, 3), pad=lambda x: .6 * x + .6 * wobble(x, .15, 5)))

# ================================================================ THE CASTLE'S REALMS (each tuned to the drone its world already has)
def garden():
    """The Garden of Sleeping Gods: wooden bars, breath, a low flute, and something enormous asleep under the D."""
    T = Track('garden', 60, 96, room=5.5, bright=3200, pre=.035)
    ch = T.harmony(0, "Dm9:12 Bbmaj7:6 Gm7:6 Dm9:12 Am7:6 Bbmaj7:6 Gm7:12 Dm9:6 Am7:6 Bbmaj7:12 Dm9:12")
    T.melody('fl', lowflute, 12, "F5:2 D5:4 | Bb4:2 D5:4 | -:3 A4:2 F4:1 | A4:6 | C5:2 E5:4 | D5:3 F5:3 | G5:4 F5:2 | D5:6 | F5:3 A4:3 | G4:2 C5:4 | D5:6 | F5:2 D5:4", .65)
    arp(T, 'mar', marimba, ch, [0, None, 3, None, 2, 4, None, 3, None, 5, None, 2], .5, 50, 76, .5, 0, 1, .6); block(T, 'voc', choir_mm, ch, 50, 65, .6, .7)
    for b in range(0, 96, 12): T.play('god', bassbow, b, midi('D2'), 8, .9); T.put('god', b + 6, taiko(.35, 36, 2.4))
    for i, b in enumerate(np.arange(4, 96, 5.5)): T.play('spore', celesta, b, [86, 81, 89, 84, 93][i % 5], 1, .3, .9 * np.sin(i * 2.4))
    return T, T.mix(dict(fl=0, mar=-6, voc=-8, god=-7, spore=-13), dict(fl=.6, mar=.4, voc=.6, god=.4, spore=1.0))

def express():
    """The Funeral Express: a waltz for mourners who are enjoying the ride. The brushes are the rails."""
    T = Track('express', 138, 192, room=2.4, bright=4200)
    A = "D5:2 A4:1 | F5:2 E5:1 | D5:1 C#5:1 D5:1 | A4:3 | Bb4:2 D5:1 | G5:2 F5:1 | E5:1 C#5:1 E5:1 | D5:3"; ca = "Dm:3 Dm:3 A:3 F:3 Gm:3 Gm:3 A:3 Dm:3"
    B = "F5:2 A5:1 | G5:2 E5:1 | F5:1 E5:1 D5:1 | C5:3 | Bb4:2 D5:1 | A4:2 D5:1 | E5:1 F5:1 G5:1 | C#5:3"; cb = "F:3 C:3 Dm:3 F:3 Gm:3 Dm:3 A:6"
    ch = T.harmony(0, ' '.join([ca, ca, cb, ca, CHORD_A2, cb, ca, ca]))
    T.melody('ce', cello, 24, A, .8, up=-12); T.melody('fid', fiddle, 48, B, .7); T.melody('fid', fiddle, 72, A, .7); T.melody('ce', cello, 72, "F4:3 | A4:3 | E4:3 | C4:3 | D4:3 | Bb3:3 | C#4:3 | D4:3", .6, up=0)
    T.melody('org', organ, 96, THEME_A2, .7); T.melody('fid', fiddle, 120, B, .7); T.melody('org', organ, 120, B, .4, up=-12); T.melody('ce', cello, 144, A, .8, up=-12); T.melody('fid', fiddle, 144, A, .65); T.melody('box', musicbox, 0, A, .4, .4); T.melody('box', musicbox, 168, A, .5, .4)
    stabs(T, 'oom', reed, ch, (1, 2), .55, 53, 69, .6, .3, 3); roots(T, 'bass', pizz, ch, (0,), 1.5, vol=.9, every=3); roots(T, 'low', organ, ch[7:], (0,), 2.9, vol=.4, every=3)
    drums(T, 'rail', 0, 64, 3, {brush: 'xo..xo.xo.x.', rim: 'o..........o'}); drums(T, 'rail', 24, 56, 3, {lambda v: frame(v, 64): 'x.....o.....'})
    for b in range(0, 192, 24): T.play('bell', bell, b, midi('D4'), 3, .5, -.4)
    return T, T.mix(dict(ce=0, fid=-1, org=-3, box=-7, oom=-10, bass=-6, low=-12, rail=-11, bell=-14), dict(ce=.35, fid=.3, org=.4, box=.6, oom=.2, bass=.15, low=.3, rail=.12, bell=.8))

def cathedral():
    """The Drowned Cathedral: a hymn sung underwater. Its bells are D, F, A and C, so the hymn leaves them room."""
    T = Track('cathedral', 54, 96, room=8.0, bright=2600, pre=.05)
    ch = T.harmony(0, "Dm:6 F:6 Am:6 Dm:6 Bbmaj7:6 F:6 C:6 Dm:6 F:6 C:6 Bbmaj7:6 Am:6 Dm:6 Bb:6 Am7:6 Dm:6")
    hymn = "A4:4 F4:2 | C5:4 A4:2 | E5:4 C5:2 | D5:6 | F5:4 D5:2 | C5:4 A4:2 | G4:4 C5:2 | D5:6 | A5:4 F5:2 | G5:4 E5:2 | F5:4 D5:2 | E5:6 | D5:4 A4:2 | F5:4 D5:2 | E5:4 C5:2 | D5:6"
    T.melody('sop', choir, 0, hymn, .7); block(T, 'low', choir_oo, ch, 50, 65, .6, .8); roots(T, 'org', organ, ch, (0,), 5.8, vol=.6, every=6); block(T, 'orgh', organ, ch[4:12], 57, 72, .3, .5)
    for i, b in enumerate((3, 15, 21, 33, 45, 57, 69, 75, 87)): T.play('bell', bell, b, midi(['D5', 'A4', 'F5', 'C5'][i % 4]), 3, .4, .7 * np.sin(i * 2))
    return T, T.mix(dict(sop=0, low=-6, org=-9, orgh=-13, bell=-13), dict(sop=.8, low=.7, org=.4, orgh=.7, bell=1.2), dict(sop=lambda x: wobble(lp(x, 3000, 1), .3, 4), low=lambda x: wobble(x, .22, 5)))

def clockwork():
    """The Clockwork Orchard: everything on the tick (two a second, like its trees), in A, wound tight and slowly running down."""
    T = Track('clockwork', 120, 192, room=2.0, bright=6500)
    ca, cb = "Aadd9:3 E:3 F#m:3 D:3 A:3 Bm:3 E:3 A:3", "D:3 A:3 E:3 F#m:3 D:3 A:3 E:6"; ch = T.harmony(0, ' '.join([ca, ca, cb, ca, cb, cb, ca, ca]))
    A = "E5:1 A5:1 C#6:1 | B5:2 G#5:1 | A5:1 F#5:1 C#5:1 | D5:3 | E5:1 A5:1 C#6:1 | D6:2 B5:1 | G#5:1 B5:1 E5:1 | A5:3"; B = "F#5:1.5 A5:.5 D6:1 | C#6:2 A5:1 | B5:1 G#5:1 E5:1 | A5:3 | F#5:1.5 A5:.5 D6:1 | E6:2 C#6:1 | B5:3 | -:1 E5:1 G#5:1"
    T.melody('box', musicbox, 0, A, .7); T.melody('box', musicbox, 24, A, .7); T.melody('cel', celesta, 48, B, .7, .2); T.melody('box', musicbox, 72, A, .7); T.melody('fl', flute, 72, "C#5:3 | E5:3 | F#5:3 | F#5:3 | E5:3 | D5:3 | B4:3 | C#5:3", .5, -.2)
    T.melody('ce', cello, 96, B, .75, up=-24); T.melody('cel', celesta, 120, B, .7, .2); T.melody('ce', cello, 120, B, .5, up=-24); T.melody('box', musicbox, 144, A, .7); T.melody('fl', flute, 144, A, .5, -.2, up=-12); T.melody('box', musicbox, 168, A, .55)
    arp(T, 'pz', pizz, ch, [0, 3, 2, 4, 2, 3], .5, 52, 76, .6, -.3); roots(T, 'bass', pizz, ch, (0,), 1.5, vol=.8, every=3); block(T, 'str', strings_soft, ch[15:], 57, 71, .4, .6)
    drums(T, 'tick', 0, 64, 3, {tick: 'x.o.x.o.x.o.'}); drums(T, 'tick', 48, 48, 3, {lambda v: wood(v, 900): 'x...o.o.....', lambda v: tick(v, 1700): '..o...o..oo.'}, pan=.4)
    return T, T.mix(dict(box=0, cel=0, fl=-4, ce=-2, pz=-7, bass=-8, str=-12, tick=-12), dict(box=.35, cel=.4, fl=.4, ce=.3, pz=.2, bass=.1, str=.4, tick=.2))

# file (under Resources) -> piece, loudness
PIECES = {
    'Music/title': (title, -18), 'Music/haven-day': (haven_day, -19), 'Music/haven-night': (haven_night, -20), 'Music/haven-dream': (haven_dream, -19),
    'Music/feast': (feast, -18), 'Music/dungeon': (dungeon, -22), 'Music/battle': (battle, -16.5), 'Music/sail': (sail, -18), 'Music/deep': (deep, -16.5),
    'Music/cove': (cove, -20), 'Music/lumen': (lumen, -18), 'Music/drift': (drift, -21),
    'Welkin/Music/sea': (welkin_sea, -17), 'Welkin/Music/cloud': (welkin_cloud, -20), 'Welkin/Music/above': (welkin_above, -18), 'Welkin/Music/edge': (welkin_edge, -21),
    'Car/Music/long-road-north': (braes_road, -16), 'Car/Music/loose-surface': (braes_rally, -16), 'Skate/Music/low-gravity': (orrery_push, -16.5), 'Skate/Music/black-sun-line': (orrery_orbit, -16.5),
    'Music/garden': (garden, -20), 'Music/express': (express, -19), 'Music/cathedral': (cathedral, -20), 'Music/clockwork': (clockwork, -19),
}
