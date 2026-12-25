#!/usr/bin/env python3
"""
The mix as Godot made it: how loud each bus is, second by second, and what gives way to what. After tools/sound/hear.sh:

    tape_check.py DIR [OUT.png] [name=from-to ...]        the parts of the tape to put a figure to, in seconds

It wants matplotlib for the picture; without it, or without OUT, there are only the figures.
"""
import os, sys, wave
import numpy as np
D = sys.argv[1]; out = next((a for a in sys.argv[2:] if a.endswith('.png')), None); W = [a.split('=') for a in sys.argv[2:] if '=' in a]
def rd(n):
    # (a bus is recorded before its own fader: put the fader on. See Mixer)
    with wave.open(f'{D}/{n}.wav') as w: return np.frombuffer(w.readframes(w.getnframes()), '<i2').reshape(-1, w.getnchannels()).astype(float) / 32768 * 10 ** (dict(voices=-2, music=-6, effects=3).get(n, 0) / 20), w.getframerate()
def kw(x, sr):
    # the ear's own curve, near enough (ITU 1770)
    f = np.fft.rfftfreq(len(x), 1 / sr); g = 1 / (1 + (60 / np.maximum(f, 1)) ** 2); g *= 1 + .58 / (1 + (1500 / np.maximum(f, 1)) ** 4)
    return np.fft.irfft(np.fft.rfft(x, axis=0) * g[:, None], n=len(x), axis=0)
def m(x, sr, w=.4, h=.1):
    p = (kw(x, sr) ** 2).sum(1); c = np.cumsum(np.concatenate([[0], p])); n, k = int(w * sr), int(h * sr); i = np.arange(0, len(p) - n, k); return -.691 + 10 * np.log10((c[i + n] - c[i]) / n + 1e-10), i / sr + w / 2
B = {n: rd(n) for n in ('voices', 'music', 'effects', 'beds', 'master')}; L = {}
for n in B: L[n], t = m(*B[n])
x, sr = B['master']
def mean(n, a, b):
    y = L[n][int(a * 10):int(b * 10)]; return 10 * np.log10((10 ** (y / 10)).mean() + 1e-10) if len(y) else -99
print(f"{len(x) / sr:.1f} s; the whole of it {mean('master', 0, len(x) / sr):.1f} LUFS, peak {20 * np.log10(np.abs(x).max() + 1e-9):.1f} dB; the loudest moment of the effects {L['effects'].max():.1f} at {t[L['effects'].argmax()]:.1f} s")
print(f"{'':26}" + ''.join(f'{n:>9}' for n in B) + '   voice over music, over all the rest')
for w, ab in [('all of it', f'0-{len(x) / sr}')] + W:
    a, b = map(float, ab.split('-')); v = {n: mean(n, a, b) for n in B}; rest = 10 * np.log10(sum(10 ** (v[n] / 10) for n in ('music', 'beds', 'effects')))
    print(f'{w:26}' + ''.join(f'{v[n]:9.1f}' for n in B) + (f"   {v['voices'] - v['music']:.1f}  {v['voices'] - rest:.1f}" if v['voices'] > -50 else ''))
# who's talking when: the stretches of voice, and how far the music is under them
v = L['voices'] > -42; talk = v & (L['music'] > -90)
if talk.any(): print(f"while anybody's talking ({talk.mean():.0%} of it): voice {10 * np.log10((10 ** (L['voices'][talk] / 10)).mean()):.1f}, music {10 * np.log10((10 ** (L['music'][talk] / 10)).mean()):.1f}, places {10 * np.log10((10 ** (L['beds'][talk] / 10)).mean()):.1f}")
if out:
    import matplotlib; matplotlib.use('Agg'); import matplotlib.pyplot as plt
    fig, ax = plt.subplots(2, 1, figsize=(16, 8), sharex=True, height_ratios=(3, 2))
    for n, c in (('master', '#c9c2b0'), ('voices', '#141212'), ('music', '#0a7d4b'), ('effects', '#b4561f'), ('beds', '#8a8a8a')): ax[0].plot(t, np.maximum(L[n], -60), color=c, lw=3 if n == 'master' else 1.6, label='everything' if n == 'master' else n)
    ax[0].set_ylim(-60, -10); ax[0].set_ylabel('loudness, LUFS (0.4 s)'); ax[0].legend(loc='lower left', ncol=5); ax[0].grid(axis='y', alpha=.3)
    ax[1].specgram(x.mean(1) + 1e-6 * np.random.randn(len(x)), NFFT=2048, Fs=sr, noverlap=1500, cmap='Greys', vmin=-130, vmax=-50); ax[1].set_ylim(50, 8000); ax[1].set_yscale('log'); ax[1].set_ylabel('Hz'); ax[1].set_xlabel('seconds')
    plt.tight_layout(); plt.savefig(out, dpi=75)
