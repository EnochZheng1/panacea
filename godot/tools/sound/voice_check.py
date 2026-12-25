#!/usr/bin/env python3
"""Looks at voices, since nobody can listen here: pitch, resonances, breath, roughness, syllables, loudness, and a picture.
Usage: voice_check.py OUT.png a.wav b.wav ..."""
import sys, wave, numpy as np
import matplotlib; matplotlib.use('Agg'); import matplotlib.pyplot as plt

def read(p):
    with wave.open(p) as w: return np.frombuffer(w.readframes(w.getnframes()), '<i2').astype(float) / 32768, w.getframerate()

def frames(x, n, h): return np.lib.stride_tricks.sliding_window_view(np.pad(x, (n // 2, n // 2)), n)[::h]

def pitch(x, sr):
    n = int(sr * .045); h = int(sr * .01); X = frames(x, n, h) * np.hanning(n)
    F = np.fft.rfft(X, 2 * n); ac = np.fft.irfft(np.abs(F) ** 2)[:, :n]
    wac = np.fft.irfft(np.abs(np.fft.rfft(np.hanning(n), 2 * n)) ** 2)[:n]
    ac = ac / (ac[:, :1] + 1e-9) / (wac / wac[0] + 1e-3)
    lo, hi = int(sr / 520), int(sr / 62)
    k = np.argmax(ac[:, lo:hi] - 0.00008 * np.arange(hi - lo), axis=1) + lo
    r = ac[np.arange(len(ac)), k]; e = np.sqrt((X ** 2).mean(1))
    ok = (r > .55) & (e > .15 * np.percentile(e, 95))
    return sr / k, r, ok, e, h / sr

def lpc_formants(x, sr, ok, dt):
    # over the voiced frames: averaged spectrum, smoothed by cepstrum, its first peaks
    n = int(sr * .03); h = int(sr * dt); y = np.append(x[0], x[1:] - .9 * x[:-1])
    X = np.abs(np.fft.rfft(frames(y, n, h) * np.hamming(n), 2048)) + 1e-6
    m = min(len(X), len(ok)); L = np.log(X[:m][ok[:m]]).mean(0)
    c = np.fft.irfft(L); c[22:-22] = 0; S = np.fft.rfft(c).real
    return S

def lufs(path):
    import subprocess, re
    r = subprocess.run(['ffmpeg', '-nostats', '-i', path, '-af', 'ebur128=peak=true', '-f', 'null', '-'], capture_output=True, text=True).stderr
    return float(re.findall(r'I:\s+(-?[\d.]+) LUFS', r)[-1]), float(re.findall(r'Peak:\s+(-?[\d.]+)', r)[-1])

def measure(p):
    x, sr = read(p); f0, r, ok, e, dt = pitch(x, sr)
    if ok.sum() < 3: ok[np.argsort(e)[-5:]] = True  # nothing voiced: only breath
    st = 12 * np.log2(f0[ok] / np.median(f0[ok]))
    good = np.abs(st) < 30
    n = 1024; X = np.abs(np.fft.rfft(frames(x, n, 256) * np.hanning(n))) ** 2; f = np.fft.rfftfreq(n, 1 / sr); P = X.sum(0)
    cen = (P * f).sum() / P.sum(); hi = P[f > 2500].sum() / P.sum()
    # syllables, by the ear: bumps in the loudness
    env = np.convolve(e, np.hanning(9) / np.hanning(9).sum(), 'same'); pk = (env[1:-1] > env[:-2]) & (env[1:-1] >= env[2:]) & (env[1:-1] > .25 * env.max())
    I, T = lufs(p)
    hnr = 10 * np.log10(np.clip(np.median(r[ok]), .01, .999) / (1 - np.clip(np.median(r[ok]), .01, .999)))
    return dict(hz=np.median(f0[ok]), lo=np.percentile(st[good], 7), hi=np.percentile(st[good], 93), voiced=ok.mean(), hnr=hnr, centre=cen, top=10 * np.log10(hi + 1e-9), bumps=pk.sum() / (len(x) / sr), secs=len(x) / sr, lufs=I, peak=T, f0=f0, ok=ok, x=x, sr=sr, dt=dt)

if __name__ == '__main__':
    out, paths = sys.argv[1], sys.argv[2:]
    fig, ax = plt.subplots(len(paths), 1, figsize=(15, 2.5 * len(paths)), squeeze=False)
    print(f"{'voice':28}{'Hz':>6}{'range st':>12}{'voiced':>8}{'HNR dB':>8}{'centre':>8}{'>2.5k dB':>9}{'bumps/s':>8}{'secs':>7}{'LUFS':>7}{'peak':>7}")
    for a, p in zip(ax[:, 0], paths):
        m = measure(p); name = p.split('/')[-1][:-4]
        print(f"{name:28}{m['hz']:6.0f}{m['lo']:6.1f}{m['hi']:+6.1f}{m['voiced']:8.2f}{m['hnr']:8.1f}{m['centre']:8.0f}{m['top']:9.1f}{m['bumps']:8.1f}{m['secs']:7.2f}{m['lufs']:7.1f}{m['peak']:7.1f}")
        a.specgram(m['x'] + 1e-7 * np.random.randn(len(m['x'])), NFFT=256, Fs=m['sr'], noverlap=200, cmap='Greys', vmin=-120, vmax=-45); a.set_ylim(0, 6000)
        t = np.arange(len(m['f0'])) * m['dt']; b = a.twinx(); b.plot(t[m['ok']], m['f0'][m['ok']], '.', color='#0a7d4b', ms=3); b.set_yscale('log'); b.set_ylim(60, 1200); b.set_yticks([80, 160, 320]); b.set_yticklabels(['80', '160', '320'])
        a.set_ylabel('Hz'); a.set_title(f"{name}: {m['hz']:.0f} Hz, {m['hi'] - m['lo']:.1f} semitones, {m['bumps']:.1f} bumps/s, HNR {m['hnr']:.0f} dB", fontsize=9, loc='left')
    plt.tight_layout(); plt.savefig(out, dpi=75)
