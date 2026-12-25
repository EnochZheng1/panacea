#!/usr/bin/env python3
"""
A piece, to look at, since nobody can listen all day: its notes (each part a colour), and what comes out, from the .ogg files in assets/music.

    look.py PIECE OUT.png [from-to in seconds]          wants matplotlib; prints each stem's loudness and where its sound is
"""
import importlib, os, subprocess, sys
import numpy as np
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path[:0] = [HERE, HERE + '/pieces']
from score import *
import matplotlib; matplotlib.use('Agg'); import matplotlib.pyplot as plt
name, out = sys.argv[1:3]; mod = importlib.import_module(name); p = mod.p; clock, T = p.clock()
a, b = map(float, sys.argv[3].split('-')) if len(sys.argv) > 3 else (0, T)
src = os.environ.get('OUT', ASSETS)
def load(f):
    r = subprocess.run(['ffmpeg', '-v', 'error', '-i', f, '-f', 'f32le', '-ac', '2', '-ar', str(SR), '-'], capture_output=True).stdout; return np.frombuffer(r, '<f4').reshape(-1, 2).astype(float)
fs = sorted(f for f in os.listdir(src) if f.endswith('.ogg') and (f == name + '.ogg' or f.startswith(name + '-')))
S = {f[:-4]: load(f'{src}/{f}') for f in fs}
print(f"{'':28}   LUFS   under 120  300   1k   3.4k  above, dB of its own")
for n, x in S.items(): print(f'{n:28} {loudness(x):6.1f}      ' + ' '.join(f'{v:5.0f}' for v in bands(x)))
heard = [n for n in S if len(S) == 1 or '-' in n and n.split('-')[1] in getattr(mod, 'HEARD', []) and not n.endswith(('-1', '-2'))]
x = sum(S[n] for n in heard).mean(1)
fig, ax = plt.subplots(2, 1, figsize=(18, 10), sharex=True, height_ratios=(1, 1))
cs = plt.cm.tab10.colors; done = set()
for k, (q, part) in enumerate(p.parts.items()):
    for n in part.notes:
        t0, t1 = float(clock(n.t)), float(clock(n.t + n.d))
        if t1 < a or t0 > b: continue
        ax[0].plot([t0, t1], [n.p, n.p], color=cs[k % 10], lw=1 + n.v / 24, solid_capstyle='butt', label=None if q in done else q); done.add(q)
for i in range(p.bars + 1):
    t = float(clock(i * p.meter))
    if a <= t <= b:
        ax[0].axvline(t, color='#ccc', lw=.5, zorder=0)
        if i < p.bars: ax[0].text(t, ax[0].get_ylim()[0], ' ' + ' '.join(p.harmony[i]), fontsize=7, rotation=90, va='bottom')
ax[0].legend(ncol=10, fontsize=8, loc='upper left'); ax[0].set_ylabel('note'); ax[0].set_xlim(a, b)
ax[1].specgram(x + 1e-7 * np.random.randn(len(x)), NFFT=4096, Fs=SR, noverlap=3072, cmap='Greys', vmin=-140, vmax=-55); ax[1].set_ylim(40, 8000); ax[1].set_yscale('log'); ax[1].set_ylabel('Hz')
plt.tight_layout(); plt.savefig(out, dpi=65)
