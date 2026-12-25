#!/usr/bin/env python3
"""The mix as Godot made it: how loud each bus is through the scene, second by second, and what gives way to what. tape_check.py DIR OUT.png"""
import sys, wave, numpy as np
import matplotlib; matplotlib.use('Agg'); import matplotlib.pyplot as plt
D, out = sys.argv[1:3]
def rd(n):
    # (a bus is recorded before its own fader: put the fader on)
    with wave.open(f'{D}/{n}.wav') as w: return np.frombuffer(w.readframes(w.getnframes()), '<i2').reshape(-1, w.getnchannels()).astype(float) / 32768 * 10 ** (dict(voices=-2, music=-6).get(n, 0) / 20), w.getframerate()
def kw(x, sr):
    # the ear's own curve, near enough (ITU 1770)
    f = np.fft.rfftfreq(len(x), 1 / sr); g = 1 / (1 + (60 / np.maximum(f, 1)) ** 2); g *= 1 + .58 / (1 + (1500 / np.maximum(f, 1)) ** 4)
    return np.fft.irfft(np.fft.rfft(x, axis=0) * g[:, None], n=len(x), axis=0)
def m(x, sr, w=.4, h=.1):
    p = (kw(x, sr) ** 2).sum(1); c = np.cumsum(np.concatenate([[0], p])); n, k = int(w * sr), int(h * sr); i = np.arange(0, len(p) - n, k); return -.691 + 10 * np.log10((c[i + n] - c[i]) / n + 1e-10), i / sr + w / 2
B = {n: rd(n) for n in ('voices', 'music', 'effects', 'beds', 'master')}
fig, ax = plt.subplots(2, 1, figsize=(16, 8), sharex=True, height_ratios=(3, 2)); L = {}
for n, c, s in (('voices', '#141212', '-'), ('music', '#0a7d4b', '-'), ('effects', '#b4561f', '-'), ('beds', '#8a8a8a', '-')):
    y, t = m(*B[n]); L[n] = y; ax[0].plot(t, np.maximum(y, -60), color=c, lw=1.6, label=n)
x, sr = B['master']; y, t = m(x, sr); L['master'] = y; ax[0].plot(t, np.maximum(y, -60), color='#c9c2b0', lw=3, zorder=0, label='everything')
ax[0].set_ylim(-60, -12); ax[0].set_ylabel('loudness, LUFS (0.4 s)'); ax[0].legend(loc='lower left', ncol=5); ax[0].grid(axis='y', alpha=.3)
ax[1].specgram(x.mean(1) + 1e-6 * np.random.randn(len(x)), NFFT=2048, Fs=sr, noverlap=1500, cmap='Greys', vmin=-130, vmax=-50); ax[1].set_ylim(50, 6000); ax[1].set_yscale('log'); ax[1].set_ylabel('Hz'); ax[1].set_xlabel('seconds')
plt.tight_layout(); plt.savefig(out, dpi=75)
def at(n, a, b, q=50): return np.percentile(L[n][int(a * 10):int(b * 10)], q)
print(f"tape: {len(x) / sr:.1f} s; peak of the whole {20 * np.log10(np.abs(x).max()):.1f} dBFS")
W = [('music alone', 3, 8), ('Kraus talking', 14.5, 19.5), ('three seconds after he has done', 23.4, 24.6), ('going well', 39, 44), ('after a death', 58, 67), ('over the join of the loop', 68, 72)] if 'tape2' not in D else [('the back room', 1, 4), ('Kraus talking', 14, 19), ('all of it', 1, 60)]
for w, a, b in W:
    print(f'{w:32}' + '  '.join(f'{n} {at(n, a, b):6.1f}' for n in ('voices', 'music', 'beds', 'effects', 'master')))
print('voice over music while he talks: %.1f LU; voice over everything else: %.1f LU' % (at('voices', 14.5, 19.5) - at('music', 14.5, 19.5), at('voices', 14.5, 19.5) - 10 * np.log10(sum(10 ** (at(n, 14.5, 19.5) / 10) for n in ('music', 'beds', 'effects')))))
print('loudest moment of the effects: %.1f LUFS' % L['effects'].max())
