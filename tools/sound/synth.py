"""Elsewhere's instruments and effects, all made from arithmetic (numpy and scipy): no samples, no outside
recordings, so everything rendered with this is the project's own. Every instrument is a function
(freq, seconds, velocity) -> mono array. Track lays notes out in time on a circular buffer, so whatever
rings past the end is folded back onto the start and the finished music loops without a seam."""
import re
import numpy as np
from scipy.signal import lfilter, butter, sosfilt, fftconvolve

SR = 44100
rng = np.random.default_rng(7)
TAU = 2 * np.pi

# ---------------------------------------------------------------- notes
STEP = {'C': 0, 'D': 2, 'E': 4, 'F': 5, 'G': 7, 'A': 9, 'B': 11}

def midi(name):
    m = re.fullmatch(r'([A-G])([#b]*)(-?\d)', name)
    if not m: raise ValueError(name)
    return STEP[m[1]] + m[2].count('#') - m[2].count('b') + 12 * (int(m[3]) + 1)

def hz(m): return 440.0 * 2 ** ((m - 69) / 12)

QUAL = {'': (0, 4, 7), 'm': (0, 3, 7), '5': (0, 7), 'sus2': (0, 2, 7), 'sus4': (0, 5, 7), '7': (0, 4, 7, 10), 'm7': (0, 3, 7, 10),
        'maj7': (0, 4, 7, 11), 'm9': (0, 3, 7, 10, 14), 'maj9': (0, 4, 7, 11, 14), 'add9': (0, 4, 7, 14), 'madd9': (0, 3, 7, 14),
        '6': (0, 4, 7, 9), 'm6': (0, 3, 7, 9), 'dim': (0, 3, 6), '9': (0, 4, 7, 10, 14), 'maj7#11': (0, 4, 7, 11, 18), 'aug': (0, 4, 8)}

def chord(name, octave=3):
    """'Dm7/F' -> (bass midi, [midi notes from the root up])."""
    top, _, low = name.partition('/')
    m = re.fullmatch(r'([A-G][#b]?)(.*)', top)
    root = midi(m[1] + str(octave))
    return midi((low or m[1]) + str(octave - 1)), [root + i for i in QUAL[m[2]]]

def voice(notes, lo, hi):
    """Fold chord notes into a range, so chords move smoothly rather than jumping about."""
    out = []
    for n in notes:
        while n < lo: n += 12
        while n > hi: n -= 12
        if n not in out: out.append(n)
    return sorted(out)

def tune(text):
    """'D5:1 E5:.5 -:1 | F5:2' -> [(midi or None, beats)]. Bars (|) are only for reading."""
    out = []
    for tok in text.replace('|', ' ').split():
        n, _, b = tok.partition(':')
        out.append((None if n == '-' else midi(n), float(b or 1)))
    return out

# ---------------------------------------------------------------- small parts
def n_of(sec): return max(1, int(sec * SR))
def tt(n): return np.arange(n) / SR
def noise(n): return rng.standard_normal(n) * 0.33

def filt(x, kind, f, order=2):
    f = np.clip(np.asarray(f, float), 15, SR * 0.45)
    return sosfilt(butter(order, f, kind, fs=SR, output='sos'), x, axis=0)
def lp(x, f, o=2): return filt(x, 'low', f, o)
def hp(x, f, o=2): return filt(x, 'high', f, o)
def bp(x, a, b, o=1): return filt(x, 'band', (a, b), o)

def peak(x, f, q, gain_db=None):
    """A resonance at f. With gain_db it boosts (peaking EQ); without, it is a band-pass."""
    w = TAU * min(f, SR * 0.45) / SR; al = np.sin(w) / (2 * q)
    if gain_db is None: b, a = [al, 0, -al], [1 + al, -2 * np.cos(w), 1 - al]
    else:
        A = 10 ** (gain_db / 40)
        b, a = [1 + al * A, -2 * np.cos(w), 1 - al * A], [1 + al / A, -2 * np.cos(w), 1 - al / A]
    return lfilter(np.array(b) / a[0], np.array(a) / a[0], x, axis=0)

def env(n, a, r, curve=1.0):
    """Fade in over a seconds, hold, fade out over the last r seconds."""
    e = np.ones(n); na, nr = min(n, n_of(a)), min(n, n_of(r))
    e[:na] *= np.sin(np.linspace(0, np.pi / 2, na)) ** curve
    e[-nr:] *= np.cos(np.linspace(0, np.pi / 2, nr)) ** 2
    return e

def saw(f, n, ph=None):
    """Band-limited saw; f may be an array (glides, vibrato)."""
    f = np.broadcast_to(np.asarray(f, float), n)
    p = (np.cumsum(f) / SR + (rng.random() if ph is None else ph)) % 1.0
    d = f / SR
    y = 2 * p - 1
    a = p < d; t = p[a] / d[a]; y[a] -= t + t - t * t - 1
    b = p > 1 - d; t = (p[b] - 1) / d[b]; y[b] -= t * t + t + t + 1
    return y

def square(f, n, w=0.5):
    f = np.broadcast_to(np.asarray(f, float), n); ph = rng.random()
    return (saw(f, n, ph) - saw(f, n, ph + w)) * 0.7

def sine(f, n, ph=0.0): return np.sin(TAU * (np.cumsum(np.broadcast_to(np.asarray(f, float), n)) / SR + ph))

def vib(f, n, rate=5.2, cents=14, delay=0.25):
    t = tt(n)
    depth = np.clip((t - delay) / 0.4, 0, 1) * cents
    drift = np.cumsum(rng.standard_normal(n // 512 + 2)) * 0.7
    drift = np.interp(np.arange(n), np.arange(len(drift)) * 512, drift - drift.mean())
    return f * 2 ** ((depth * np.sin(TAU * rate * t + rng.random() * 6) + np.clip(drift, -5, 5)) / 1200)

# ---------------------------------------------------------------- plucked and struck
def pluck(f, s, v, bright=0.5, ring=2.5, body=True, pos=0.18):
    """Karplus-Strong string. ring = seconds to fade by 60 dB; bright 0..1."""
    n = n_of(min(ring, s + 0.8) + 0.05)
    per = SR / f - 0.5; N = int(per); fr = per - N
    ex = np.zeros(n); burst = lp(noise(N + 2) * 3, 700 + 9000 * bright * (0.5 + 0.5 * v), 1)
    k = max(1, int(N * pos)); burst = burst - np.roll(burst, k)      # where along the string it is plucked
    ex[:N + 2] = burst - burst.mean()
    g = 10 ** (-3 / (f * ring))
    den = np.zeros(N + 3); den[0] = 1
    den[N] -= g * 0.5 * (1 - fr); den[N + 1] -= g * 0.5; den[N + 2] -= g * 0.5 * fr
    y = lfilter([1], den, ex)
    if body: y = y + 0.5 * peak(y, 190, 1.5) + 0.35 * peak(y, 420, 2)
    rel = max(0.03, min(0.8, ring * 0.4)); m = min(n, n_of(s + rel)); y = y[:m] * env(m, 0.0005, rel)
    return y / (np.abs(y).max() + 1e-9) * v

def harp(f, s, v): return pluck(f, s + 1.2, v, 0.32, 3.4 if f < 500 else 2.2)
def lute(f, s, v): return pluck(f, s, v, 0.75, 1.5, pos=0.1)
def guitar(f, s, v): return pluck(f, s, v, 0.6, 3.0, pos=0.14)
def muted(f, s, v): return pluck(f, min(s, .12), v, 0.35, 0.35)
def pizz(f, s, v):
    y = lp(pluck(f, 0.12, v, 0.3, 0.45, pos=0.3), 2600, 1); return y * 1.1

def modal(f, parts, v, strike=0.0):
    """Sum of decaying partials: (ratio, level, seconds to -60 dB)."""
    n = n_of(max(p[2] for p in parts)); t = tt(n); y = np.zeros(n)
    for r, a, d in parts:
        if f * r < SR * 0.45: y += a * np.sin(TAU * f * r * t + rng.random() * 0.3) * np.exp(-6.9 * t / d)
    if strike: m = n_of(0.02); y[:m] += hp(noise(m), 2000) * strike * np.linspace(1, 0, m) ** 2
    y *= env(n, 0.001, 0.05)
    return y / sum(p[1] for p in parts) * v

def celesta(f, s, v): return modal(f, [(1, 1, 2.2), (2.0, .28, 1.4), (4.01, .22, .7), (6.3, .05, .3)], v, .1)
def musicbox(f, s, v): return modal(f, [(1, 1, 1.9), (2.76, .14, .7), (5.4, .16, .4), (8.9, .05, .2)], v, .18)
def bell(f, s, v): return modal(f, [(.5, .5, 6), (1, .8, 5), (1.19, .5, 4), (1.5, .3, 3), (2, .7, 3), (2.52, .25, 2), (3.01, .2, 1.4), (4.1, .15, 1)], v, .05)
def glass(f, s, v): return modal(f, [(1, 1, 3.5), (2.32, .12, 2), (4.25, .08, 1.2), (6.6, .03, .6)], v)
def marimba(f, s, v): return modal(f, [(1, 1, .8), (3.93, .3, .2), (9.2, .06, .07)], v, .15)
def vibes(f, s, v):
    y = modal(f, [(1, 1, 3.2), (3.99, .16, .9), (10, .02, .2)], v); return y * (1 + 0.18 * np.sin(TAU * 4.6 * tt(len(y))))

def rhodes(f, s, v):
    n = n_of(s + .35); t = tt(n)
    m = np.sin(TAU * f * t) * (0.9 * v + .25) * np.exp(-t * 2.2) + np.sin(TAU * f * 14 * t) * .12 * v * np.exp(-t * 18)
    y = np.sin(TAU * f * t + m) + .22 * np.sin(TAU * f * 2 * t) * np.exp(-t * 3)
    y *= np.exp(-t * .9) * env(n, .003, .3)
    return np.tanh(y * 1.1) * .75 * v

def piano(f, s, v):
    n = n_of(s + .5); t = tt(n); y = np.zeros(n); B = 0.0004
    for k in range(1, 14):
        fk = f * k * np.sqrt(1 + B * k * k)
        if fk > 9000: break
        a = np.exp(-k * (.55 - .3 * v)) * (1 + .4 * np.sin(k * 2.1)); d = 3.2 / (1 + .28 * k) * (220 / f) ** .4
        for det in (-.35, .4): y += a * np.sin(TAU * (fk + det * .5) * t + rng.random() * 6) * np.exp(-3.4 * t / d)
    m = n_of(.03); y[:m] += lp(noise(m), 900) * np.linspace(1, 0, m) * .6
    y *= env(n, .002, .45); return y / (np.abs(y).max() + 1e-9) * v

# ---------------------------------------------------------------- held
def ensemble(f, s, v, voices=6, spread=11, a=.18, r=.5, cut=2600, edge=0.0):
    """A string section: several players, each slightly off, with their own vibrato."""
    n = n_of(s + r); y = np.zeros(n)
    for i in range(voices):
        c = spread * (i / (voices - 1) * 2 - 1) if voices > 1 else 0
        y += saw(vib(f * 2 ** (c / 1200), n, 4.8 + rng.random(), 9 + rng.random() * 6), n)
    y /= np.sqrt(voices) * 1.6
    y = lp(y, min(cut * (.6 + .6 * v), 9000), 2); y = y + .35 * peak(y, 300, 1.2) + .25 * peak(y, 1100, 1.6) + edge * bp(noise(n), 2500, 6000) * .3
    return hp(y, f * .6) * env(n, a, r) * v * .62

def strings(f, s, v): return ensemble(f, s, v)
def strings_soft(f, s, v): return ensemble(f, s, v, a=.7, r=1.1, cut=1700)
def spicc(f, s, v): return ensemble(f, min(s, .11), v, 5, 9, a=.008, r=.1, cut=4200, edge=.25) * 1.3
def tremolo(f, s, v):
    y = ensemble(f, s, v, 5, 14, a=.3, r=.5, cut=3200); return y * (.6 + .4 * np.abs(np.sin(TAU * 6.5 * tt(len(y)))))

def solo(f, s, v, cut=3400, a=.07, r=.16, vibc=22, form=((280, 2, 5), (460, 3, 4), (1000, 2, 4), (2600, 2, 5)), hair=.02, glide=0):
    """One bowed string (cello, fiddle): saw, bow noise and the box's resonances."""
    n = n_of(s + r); fv = vib(f, n, 5.4, vibc, .22)
    if glide: fv = fv * 2 ** (glide * np.exp(-tt(n) * 22) / 12)
    y = saw(fv, n) * .5 + bp(noise(n), 1500, 5000) * hair * 6
    for ff, q, g in form: y = peak(y, ff, q, g)
    y = lp(y, cut * (.7 + .5 * v), 2) * env(n, a, r)
    return hp(y, f * .7) * v * .42
def cello(f, s, v): return solo(f, s, v, 2100, .1, .25, 20, ((140, 2, 5), (230, 2.5, 5), (600, 2, 2), (1300, 2, 3)))
def fiddle(f, s, v): return solo(f, s, v, 5200, .025, .09, 16, hair=.035, glide=-.35)
def bassbow(f, s, v): return solo(f, s, v, 900, .12, .3, 10, ((90, 1.5, 4), (200, 2, 4)))

def flute(f, s, v, breath=.09, vibc=16, a=.05):
    n = n_of(s + .14); fv = vib(f, n, 5, vibc, .28) * 2 ** (-.5 * np.exp(-tt(n) * 40) / 12)
    p = np.cumsum(fv) / SR; tr = 1 + .1 * np.sin(TAU * 5 * tt(n)) * np.clip(tt(n) / .6, 0, 1)
    y = np.sin(TAU * p) + .32 * v * np.sin(TAU * 2 * p + .4) + .12 * v * np.sin(TAU * 3 * p + 1) + .03 * np.sin(TAU * 4 * p)
    y = y * tr + peak(noise(n), f, 6) * breath * 9 + bp(noise(n), 2500, 7000) * breath * .5
    m = n_of(.05); y[:m] += bp(noise(m), f, f * 4) * np.linspace(1, 0, m) * breath * 8
    return y * env(n, a, .12) * v * .55
def whistle(f, s, v): return flute(f, s, v, .05, 13, .02)
def lowflute(f, s, v): return flute(f, s, v, .2, 20, .1)

def reed(f, s, v):
    """Accordion / musette reeds."""
    n = n_of(s + .06); y = saw(f * .995, n) * .5 + square(f, n) * .35 + saw(f * 1.006, n) * .5
    return lp(y, 3200, 1) * env(n, .03, .06) * v * .4
def pipes(f, s, v):
    """A chanter: bright, steady, and never gets quieter."""
    n = n_of(s + .015); y = saw(f, n) + .35 * square(f * 1.003, n)
    return lp(peak(peak(y, 1250, 1.4, 9), 2900, 2, 6), 5200) * env(n, .008, .015) * v * .13
def bassoon(f, s, v):
    n = n_of(s + .05); y = square(vib(f, n, 5, 8), n, .22)
    for ff, g in ((440, 9), (1150, 5), (2300, 2)): y = peak(y, ff, 2.5, g)
    return lp(y, 2400) * env(n, .018, .05) * v * .24

def brass(f, s, v, a=.07, bite=1.0):
    n = n_of(s + .18); t = tt(n); y = np.zeros(n)
    for c in (-6, 0, 7): y += saw(vib(f * 2 ** (c / 1200), n, 5, 7, .4), n)
    e = np.clip(t / (a * 1.6), 0, 1) * (.75 + .25 * np.exp(-t * 3))
    dark, lit = lp(y, 420 + f, 2), lp(y, 1100 + f * 3 * v * bite, 2)
    return (dark * (1 - e * v) + lit * e * v) * env(n, a, .18) * v * .3
def horn(f, s, v): return brass(f, s, v, .1, .45) * 1.25

VOWEL = {'ah': ((730, 1), (1090, .55), (2440, .2), (3400, .1)), 'oo': ((320, 1), (800, .25), (2240, .04)), 'oh': ((480, 1), (840, .5), (2500, .1)), 'mm': ((250, 1), (900, .06))}
def choir(f, s, v, vowel='ah', a=.5, r=.9, voices=7):
    n = n_of(s + r); y = np.zeros(n)
    for i in range(voices): y += saw(vib(f * 2 ** (rng.normal(0, 9) / 1200), n, 4.6 + rng.random() * 1.2, 18, .1), n)
    y = y / np.sqrt(voices) + noise(n) * .12
    out = sum(peak(y, ff, 6 if ff > 600 else 4) * g for ff, g in VOWEL[vowel])
    return hp(out, f * .8) * env(n, a, r) * v * .75
def choir_oo(f, s, v): return choir(f, s, v, 'oo') * 1.3
def choir_oh(f, s, v): return choir(f, s, v, 'oh', .12, .5)
def choir_mm(f, s, v): return choir(f, s, v, 'mm', .9, 1.4) * 1.4

def pad(f, s, v, cut=1400, a=1.2, r=1.8):
    n = n_of(s + r); t = tt(n); y = sum(saw(f * 2 ** (c / 1200) * (1 + .0008 * np.sin(TAU * .17 * t + c)), n) for c in (-9, -3, 4, 10))
    k = .5 + .5 * np.sin(TAU * t / 9 + rng.random() * 6)
    y = lp(y, cut * .55) * (1 - k) + lp(y, cut * 1.3) * k
    return y * env(n, a, r) * v * .2
def warm(f, s, v): return pad(f, s, v, 700, 1.5, 2.2) * 1.3
def organ(f, s, v):
    n = n_of(s + .12); t = tt(n); y = sum(a * np.sin(TAU * f * h * t + h) for h, a in ((.5, .5), (1, 1), (2, .7), (3, .3), (4, .4), (6, .15), (8, .2)) if f * h < 12000)
    return (y * .25 + bp(noise(n), f, f * 3) * .03) * env(n, .04, .12) * v
def sub(f, s, v):
    n = n_of(s + .06); return np.tanh((sine(f, n) + .12 * sine(2 * f, n)) * 1.2) * env(n, .008, .06) * v * .8
def bass(f, s, v, cut=900):
    n = n_of(s + .06); y = saw(f, n) * .5 + square(f, n, .4) * .4; t = tt(n); e = np.exp(-t * 7)
    return (lp(y, cut * 2.4) * e + lp(y, cut * .6) * (1 - e) + .7 * sine(f, n)) * env(n, .004, .06) * v * .5
def lead(f, s, v):
    n = n_of(s + .2); fv = vib(f, n, 5.5, 16, .3); y = square(fv, n, .32) + saw(fv * 1.004, n)
    return lp(y, 2600 * (.6 + .6 * v)) * env(n, .015, .2) * v * .28
def fuzz(f, s, v):
    n = n_of(s + .12); y = pluck(f, s, 1, .8, 4, False); y = np.pad(y, (0, max(0, n - len(y))))[:n]
    y = np.tanh(hp(y, 120) * 14); return lp(peak(y, 850, .8, 5), 3400) * env(n, .003, .12) * v * .3

# ---------------------------------------------------------------- drums (freq is ignored or tunes the drum)
def kick(v=1, f=48, d=.32, click=.4):
    n = n_of(d); t = tt(n); y = np.sin(TAU * np.cumsum(f + f * 3.2 * np.exp(-t * 38)) / SR) * np.exp(-t * 5.5 / d * .8)
    m = n_of(.006); y[:m] += hp(noise(m), 1500) * click; return np.tanh(y * 1.5) * .8 * v * env(n, .0005, .03)
def snare(v=1, tone=190, d=.2):
    n = n_of(d); t = tt(n); return (np.sin(TAU * tone * t) * np.exp(-t * 26) * .5 + bp(noise(n), 1200, 8500) * np.exp(-t * 20) * 1.9) * v * env(n, .0005, .02)
def brush(v=1):
    n = n_of(.22); t = tt(n); return bp(noise(n), 1800, 7000) * np.exp(-t * 15) * np.clip(t / .015, 0, 1) * v * .9
def hat(v=1, d=.05): n = n_of(d); return hp(noise(n), 7000) * np.exp(-tt(n) * 5 / d) * v * .8
def shaker(v=1): n = n_of(.09); return bp(noise(n), 5000, 11000) * np.sin(np.linspace(0, np.pi, n)) ** 2 * v * .8
def clap(v=1):
    n = n_of(.25); y = np.zeros(n)
    for o in (0, .011, .023): k = n_of(o); y[k:] += bp(noise(n - k), 900, 4500) * np.exp(-tt(n - k) * (24 if o > .02 else 90))
    return y * v * 1.1
def taiko(v=1, f=62, d=1.1):
    n = n_of(d); t = tt(n); y = np.sin(TAU * np.cumsum(f * (1 + .5 * np.exp(-t * 26))) / SR) * np.exp(-t * 5 / d) + .35 * np.sin(TAU * f * 1.6 * t) * np.exp(-t * 11)
    return (y + lp(noise(n), 900) * np.exp(-t * 30) * 1.4) * v * .75 * env(n, .001, .05)
def frame(v=1, f=92): return taiko(v, f, .55)
def bodhran(v=1, f=110): return taiko(v, f, .28) * .9
def rim(v=1): return modal(820, [(1, 1, .06), (2.3, .6, .04)], v, .8)
def wood(v=1, f=620): return modal(f, [(1, 1, .09), (2.6, .4, .05)], v, .3)
def tick(v=1, f=2600): return modal(f, [(1, 1, .05), (2.15, .5, .03), (4.7, .3, .02)], v, .5)
def cymbal(v=1, d=2.6):
    n = n_of(d); t = tt(n); y = hp(noise(n), 3500); y += .4 * sum(np.sin(TAU * f * t + f) for f in (3187, 4321, 5417, 6733, 7919)) * .3
    return y * np.exp(-t * 4.6 / d) * v * .5 * env(n, .002, .2)
def swell(v=1, d=2.0): return cymbal(v, d)[::-1].copy()

# ---------------------------------------------------------------- effects (on stereo arrays, circular so loops stay seamless)
def reverb_ir(sec, bright=5000, pre=.018, seed=3):
    r = np.random.default_rng(seed); n = n_of(sec); t = tt(n)[:, None]
    ir = r.standard_normal((n, 2)) * np.exp(-6.9 * t / sec)
    late = lp(ir, bright * .35, 1); k = np.clip(t / sec * 2.2, 0, 1)      # the high end dies away first
    ir = lp(ir, bright, 1) * (1 - k) + late * k
    ir[:n_of(.012)] *= np.linspace(0, 1, n_of(.012))[:, None]
    ir = hp(np.vstack([np.zeros((n_of(pre), 2)), ir]), 160)
    return ir / np.sqrt((ir ** 2).sum(0).mean())

def circ_conv(x, ir):
    n = len(x); y = np.empty_like(x)
    if len(ir) > n: ir = ir[:n]
    for c in range(2): y[:, c] = np.fft.irfft(np.fft.rfft(x[:, c]) * np.fft.rfft(ir[:, c], n), n)
    return y

def circular(fn, x, warm_up=2.0):
    k = min(len(x), n_of(warm_up)); return fn(np.vstack([x[-k:], x]))[k:]

def echo(x, sec, fb=.4, cut=2500, taps=7):
    y = np.zeros_like(x); d = x
    for i in range(1, taps + 1):
        d = circular(lambda z: lp(z, cut, 1), d) * fb
        y += np.roll(d if i % 2 == 0 else d[:, ::-1], int(sec * SR) * i, axis=0)
    return y

def wobble(x, rate, ms, cents_shape=None):
    """Tape wow or chorus: a slowly moving delay. rate is snapped so it loops."""
    n = len(x); cyc = max(1, round(rate * n / SR)); t = np.arange(n); out = np.empty_like(x)
    for c in range(2):
        pos = (t - ms * SR / 1000 * (1 + np.sin(TAU * cyc * t / n + c * 1.6))) % n
        i = pos.astype(int); f = pos - i; out[:, c] = x[i % n, c] * (1 - f) + x[(i + 1) % n, c] * f
    return out

def pumped(x, beat_sec, depth=.5, offset=0):
    """Sidechain: duck on each beat."""
    p = ((np.arange(len(x)) / SR - offset) % beat_sec) / beat_sec
    return x * (1 - depth * np.exp(-p * 5) * np.clip(p / .02, 0, 1))[:, None]

class Track:
    """A loop of so many beats. Parts are written to named buses, each with its own reverb send and level."""
    def __init__(self, name, bpm, beats, room=2.6, bright=5000, swing=0.0, pre=.018, tail=0.0):
        self.name, self.bpm, self.beats, self.swing = name, bpm, beats, swing
        self.n = int(round((beats * 60 / bpm + tail) * SR));   # tail: a piece that ends and rings out rather than looping
        self.buses = {}; self.sung = []; self.chords = []
        self.ir = reverb_ir(room, bright, pre)
    def sec(self, b): return b * 60 / self.bpm
    def bus(self, name):
        if name not in self.buses: self.buses[name] = np.zeros((self.n, 2))
        return self.buses[name]
    def put(self, bus, beat, y, pan=0.0, vol=1.0, late=0.0):
        b = self.bus(bus)
        if self.swing and abs(beat * 2 % 1 - .5) < .01: beat += self.swing          # late off-sixteenths
        i = int((self.sec(beat) + late) * SR) % self.n
        y = np.asarray(y)[:self.n]; a = (pan + 1) * np.pi / 4; st = y[:, None] * np.array([np.cos(a), np.sin(a)]) * vol * 1.41
        k = min(len(y), self.n - i); b[i:i + k] += st[:k]
        if k < len(y): b[:len(y) - k] += st[k:]
    def play(self, bus, inst, beat, m, beats, vol=.7, pan=0.0, human=.006, legato=1.0):
        self.put(bus, beat, inst(hz(m), self.sec(beats) * legato, float(np.clip(vol * (1 + rng.normal(0, .05)), .02, 1))), pan, 1.0, max(-.004, rng.normal(0, human)))
    def melody(self, bus, inst, start, text, vol=.7, pan=0.0, up=0, legato=.98, check=True):
        b = start
        for m, d in tune(text):
            if m is not None:
                accent = 1.08 if abs(b % 1) < .01 else .94
                self.play(bus, inst, b, m + up, d, vol * accent, pan, legato=legato)
                if check: self.sung.append((b % self.beats, m + up, d))
            b += d
        return b
    def harmony(self, start, text):
        """'Dm:4 Bb:4' -> spans [(start beat, beats, name)], remembered for the wrong-note check."""
        out, b = [], start
        for tok in text.replace('|', ' ').split():
            c, _, d = tok.partition(':'); out.append((b, float(d or 4), c)); b += float(d or 4)
        self.chords += [(s % self.beats, d, c) for s, d, c in out]
        return out
    def mix(self, levels, sends=None, fx=None):
        """levels: bus -> how loud it should sound in dB next to the lead (0). Each bus is measured while it is
        actually playing, weighted the way ears are, and set to that level, so the balance is by number, not luck.
        sends: bus -> reverb amount. fx: bus -> function on the whole stereo bus."""
        out = np.zeros((self.n, 2)); wet = np.zeros((self.n, 2))
        for k, x in self.buses.items():
            if fx and k in fx: x = fx[k](x)
            x = x * 10 ** ((levels.get(k, -8) - 20 - heard(x)) / 20)
            out += x; wet += x * (sends or {}).get(k, .2)
        return out + circ_conv(wet, self.ir)

def heard(x):
    """Loudness in dB of the parts of x that are playing (top 40% of 200 ms slices), with bass and extreme top discounted."""
    y = hp(peak(x, 2200, .6, 4), 110, 1); w = n_of(.2); m = len(y) // w
    p = np.sort((y[:m * w] ** 2).reshape(m, -1).mean(1))[::-1]; p = p[p > p[0] * 1e-3] if p[0] > 0 else p
    return 10 * np.log10(p[:max(1, int(len(p) * .4))].mean() + 1e-12)

# ---------------------------------------------------------------- finishing
def loudness(x):
    import pyloudnorm
    return pyloudnorm.Meter(SR).integrated_loudness(np.vstack([x, x[:SR]]))

def master(x, lufs=-18.0, ceiling=.84, low=30):
    x = circular(lambda z: hp(z, low), x)
    for _ in range(3):
        x = x * 10 ** ((lufs - loudness(x)) / 20)
        knee = ceiling * .6; a = np.abs(x)                # a soft knee: only the loudest peaks are rounded over
        x = np.where(a > knee, np.sign(x) * (knee + (ceiling - knee) * np.tanh((a - knee) / (ceiling - knee))), x)
    return x
