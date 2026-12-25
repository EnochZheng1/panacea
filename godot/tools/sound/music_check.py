#!/usr/bin/env python3
"""Reads the stems back from the .ogg files that would be shipped, mixes them as the game would, and measures. music_check.py DIR NAME OUT.png"""
import sys, subprocess, re, numpy as np, os
import matplotlib; matplotlib.use('Agg'); import matplotlib.pyplot as plt
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '../music'))
from score import save, SR, pitch
D, name, out = sys.argv[1:4]
def load(s):
    # (a mono file goes to both sides at full, as it does in Godot; ffmpeg would take 3 dB off it)
    ch = int(subprocess.run(['ffprobe', '-v', 'error', '-show_entries', 'stream=channels', '-of', 'csv=p=0', f'{D}/{name}-{s}.ogg'], capture_output=True, text=True).stdout)
    r = subprocess.run(['ffmpeg', '-v', 'error', '-i', f'{D}/{name}-{s}.ogg', '-f', 'f32le', '-ar', str(SR), '-'], capture_output=True).stdout
    x = np.frombuffer(r, '<f4').reshape(-1, ch).astype(float)
    return np.repeat(x, 2, 1) if ch == 1 else x
S = {s: load(s) for s in ('bed-0', 'tune-0', 'bed-1', 'tune-1', 'bed-2', 'tune-2', 'frost', 'fair', 'shade')}
print('samples in each stem, decoded:', sorted({len(x) for x in S.values()}))
db = lambda x: 10 ** (x / 20)
def mix(**k): return sum(S[s.replace('_', '-')] * db(v) for s, v in k.items())
M = {
 'nobody talking': mix(bed_0=0, tune_0=0, frost=0),
 'somebody talking': mix(bed_0=-4),
 'going well': mix(bed_0=0, tune_0=0, frost=0, fair=0),
 'going badly': mix(bed_1=0, tune_1=-3, shade=0),
 'after a death': mix(bed_1=-2, shade=1),
 'six dead': mix(bed_2=0, tune_2=0, shade=-3, frost=-4),
}
def lufs(x):
    p = f'{D}/_t.wav'; save(x, p)
    r = subprocess.run(['ffmpeg', '-nostats', '-i', p, '-af', 'ebur128=peak=true', '-f', 'null', '-'], capture_output=True, text=True).stderr; os.remove(p)
    return [float(re.findall(q, r)[-1]) for q in (r'I:\s+(-?[\d.]+) LUFS', r'LRA:\s+(-?[\d.]+) LU', r'Peak:\s+(-?[\d.]+)')]
def bands(x):
    n = 8192; w = np.lib.stride_tricks.sliding_window_view(x.mean(1), n)[::n // 2] * np.hanning(n); P = (np.abs(np.fft.rfft(w)) ** 2).mean(0); f = np.fft.rfftfreq(n, 1 / SR)
    return [10 * np.log10(P[(f >= a) & (f < b)].sum() / P.sum() + 1e-9) for a, b in ((20, 120), (120, 300), (300, 1000), (1000, 3400), (3400, 16000))]
print(f"{'':20}{'LUFS':>7}{'LRA':>6}{'peak':>7}   share of the energy, dB:  <120  120-300  300-1k  1k-3.4k  >3.4k      seam: step  bump")
fig, ax = plt.subplots(len(M), 1, figsize=(16, 2.2 * len(M)))
for a, (k, x) in zip(ax, M.items()):
    I, L, T = lufs(x); b = bands(x); m = x.mean(1)
    step = abs(m[0] - m[-1]); usual = np.abs(np.diff(m)).max()
    j = np.concatenate([m[-SR:], m[:SR]]); e = lambda y: 10 * np.log10((y ** 2).mean() + 1e-12)
    # how much brighter it is over the join than it ever is elsewhere: a click would be
    hi = np.diff(np.diff(j)); q = np.abs(np.diff(np.diff(m))); bump = np.abs(hi[SR - 40:SR + 40]).max() / np.percentile(q, 99.9)
    print(f"{k:20}{I:7.1f}{L:6.1f}{T:7.1f}{'':28}" + ''.join(f'{v:8.1f}' for v in b) + f"{step / usual:14.2f}{bump:7.2f}")
    a.specgram(np.concatenate([m, m[:SR * 8]]), NFFT=4096, Fs=SR, noverlap=3000, cmap='Greys', vmin=-150, vmax=-55); a.set_ylim(30, 5000); a.set_yscale('log'); a.axvline(len(m) / SR, color='#0a7d4b', lw=1); a.set_title(f'{k}: {I:.1f} LUFS, range {L:.1f}, peak {T:.1f} dB   (the line is where it goes round)', fontsize=9, loc='left')
plt.tight_layout(); plt.savefig(out, dpi=65)
# is the piano as far out as it was put? every A4 that is held, measured
from counter_winter import p
clock, _ = p.clock()
for lv in (0, 1, 2):
    x = S[f'tune-{lv}'].mean(1); got = []; beats = []
    for n in p.parts['right'].notes:
        if n.p != 69 or n.d < .85: continue
        i = int(clock(n.t) * SR) + 2500; y = x[i:i + 15000]
        if len(y) < 15000: continue
        F = np.abs(np.fft.rfft(y * np.hanning(len(y)), 2 ** 19)); f = np.fft.rfftfreq(2 ** 19, 1 / SR); w = (f > 415) & (f < 466); got.append(1200 * np.log2(f[w][np.argmax(F[w])] / 440))
    print(f'piano {lv}: the A that the tune begins on is {np.median(got):+.1f} cents out ({len(got)} of them)')
