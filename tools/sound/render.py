"""Renders the music to unity/Assets/Elsewhere/Resources and checks it. python3 render.py [name ...]
Needs numpy, scipy, soundfile, pyloudnorm. --draft DIR writes there instead. See README.md."""
import os, sys, zlib
import numpy as np, soundfile as sf
import synth
from synth import SR, chord, loudness, master, tt
import music

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, '../../unity/Assets/Elsewhere/Resources')

def wrong_notes(T):
    """Tune notes that hold for a beat or more a semitone above a note of the chord under them, or that belong to no
    chord for two beats: the usual reasons a line sounds wrong."""
    out = []
    for b, m, d in T.sung:
        on = [c for s, l, c in T.chords if s - 1e-6 <= b < s + l - 1e-6]
        if not on or d * 60 / T.bpm < .45: continue
        low, tones = chord(on[0]); pc = {t % 12 for t in tones} | {low % 12}
        if m % 12 in pc: continue
        if (m - 1) % 12 in pc: out.append((b, m, d, on[0], 'clash'))
    return out

def write(path, x, quality=.3):
    os.makedirs(os.path.dirname(path), exist_ok=True)
    with sf.SoundFile(path, 'w', SR, x.shape[1] if x.ndim > 1 else 1, format='OGG', subtype='VORBIS', compression_level=1 - quality) as f:
        for i in range(0, len(x), 4096): f.write(x[i:i + 4096])      # whole-array writes overflow libsndfile's stack

def one(key, out):
    fn, lufs = music.PIECES[key]
    synth.rng = music.rng = np.random.default_rng(zlib.crc32(key.encode()))   # the same file every time
    T, x = fn(); x = master(x, lufs); path = os.path.join(out, key + '.ogg'); write(path, x)
    y, _ = sf.read(path); w = int(.4 * SR); lv = [20 * np.log10(np.sqrt((x[i:i + w] ** 2).mean()) + 1e-9) for i in range(0, len(x) - w, w)]
    seam = np.abs(y[0] - y[-1]).max(); step = np.percentile(np.abs(np.diff(y[:, 0])), 99.9)
    bad = wrong_notes(T)
    print(f"{key:28s} {len(x)/SR:5.1f}s {os.path.getsize(path)/1e6:4.2f}MB  {loudness(x):6.1f} LUFS  peak {np.abs(y).max():.2f}  quietest {min(lv):5.0f} dB  seam {seam:.3f} (step {step:.3f})  same length {len(y) == len(x)}" + ''.join(f"\n    wrong note? beat {b:g} {m} for {d:g} over {c}: {why}" for b, m, d, c, why in bad), flush=True)

if __name__ == '__main__':
    args = sys.argv[1:]; out = OUT
    if '--draft' in args: i = args.index('--draft'); out = args[i + 1]; del args[i:i + 2]
    keys = [k for k in music.PIECES if not args or any(a in k for a in args)]
    from multiprocessing import Pool
    with Pool(min(4, len(keys))) as p: p.starmap(one, [(k, out) for k in keys], 1)
