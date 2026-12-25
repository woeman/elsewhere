"""Renders sfx.py: one-shots to Resources/Sfx (mono, peak -1.5 dB), beds to Resources/Ambience (stereo loops).
python3 render_sfx.py [name ...] [--draft DIR]"""
import os, sys, zlib
import numpy as np
import synth, sfx
from synth import SR, loudness, master, hp
from render import OUT, write

def job(kind, key, take, out):
    synth.rng = sfx.rng = np.random.default_rng(zlib.crc32(f'{key}/{take}'.encode()))
    if kind == 'sound':
        fn, takes = sfx.SOUNDS[key]; y = hp(np.asarray(fn(), float), 28); y -= y.mean()
        loud = np.nonzero(np.abs(y) > np.abs(y).max() * .003)[0]; y = y[loud[0]:loud[-1] + 1]          # trim the silence
        k = min(len(y) // 4, 400); y[-k:] *= np.linspace(1, 0, k); y = y / np.abs(y).max() * .84
        path = os.path.join(out, 'Sfx', key + (f'-{take + 1}' if takes > 1 else '') + '.ogg'); write(path, y, .3)
    else:
        fn, lufs = sfx.LOOPS[key]; y = master(fn(), lufs); path = os.path.join(out, 'Ambience', key + '.ogg'); write(path, y, .2)
    w = 2048; p = np.abs(np.fft.rfft(y if y.ndim == 1 else y[:, 0])) ** 2; c = (p * np.fft.rfftfreq(len(y), 1 / SR)).sum() / p.sum()
    seam = '' if y.ndim == 1 else f'  seam {np.abs(y[0] - y[-1]).max():.4f} (typical step {np.abs(np.diff(y[:, 0])).mean():.4f})  {loudness(y):.0f} LUFS'
    return f"{os.path.basename(path)[:-4]:28s} {len(y)/SR:5.2f}s  centre {c:5.0f} Hz  {os.path.getsize(path)/1e3:4.0f} kB  ok {np.isfinite(y).all()}{seam}"

if __name__ == '__main__':
    args = sys.argv[1:]; out = OUT
    if '--draft' in args: i = args.index('--draft'); out = args[i + 1]; del args[i:i + 2]
    jobs = [('sound', k, t, out) for k, (_, n) in sfx.SOUNDS.items() for t in range(n)] + [('loop', k, 0, out) for k in sfx.LOOPS]
    jobs = [j for j in jobs if not args or any(a in j[1] for a in args)]
    from multiprocessing import Pool
    with Pool(4) as p:
        for line in p.starmap(job, jobs, 1): print(line)
