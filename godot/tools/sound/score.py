#!/usr/bin/env python3
"""
A small language for writing the game's music down, and the way from there to .ogg.

    p = Piece('counter_winter', meter=3, bpm=92)
    p.part('tune', stem='tune', sound=PIANO, vel=62)
    p.write('tune', 'A4:1.5 G#4:.5 A4 | F5:2 E5 | r:3')

One token is a note, a chord or a rest: NAME[:beats][marks]. NAME is A4, G#4, Bb3; [D3 F3 A3] is a chord; r a rest. With no
length it's one beat. Marks: ' short, _ held over into the next, > leaned on, ( softer, ! hard, * rolled, ~ with a turn before it.
Bars are checked: a bar that doesn't add up stops the build. p.harmony gives the chord of every bar, for the checks and for
accompaniments (p.waltz, p.stride, p.pad).

Everything is played as somebody would: a little early and late, louder in the middle of a phrase, by a fixed seed. Loops are
played twice over and the second time is kept, so that whatever is still ringing at the end is ringing at the beginning.
Nothing here is needed at run time.
"""
import os, re, struct, subprocess, sys, wave
import numpy as np

SR = 44100
SF2 = os.environ.get('SF2', '/usr/share/sounds/sf2/FluidR3_GM.sf2')
TPB = 960
PIANO, HONKY, MUSICBOX, REED, ACCORDION, BANJO, FIDDLE, PIZZ, VIOLIN, CELLO, BASS, CORNET, TROMBONE, TUBA, CLARINET, FLUTE, PICCOLO, GLOCK, XYLO, BELLS, WOODBLOCK, TIMPANI, OCARINA = 0, 3, 10, 20, 21, 105, 110, 45, 40, 42, 43, 56, 57, 58, 71, 73, 72, 9, 13, 14, 115, 47, 79
STEP = dict(C=0, D=2, E=4, F=5, G=7, A=9, B=11)


def pitch(name):
    m = re.fullmatch(r'([A-G])([#b]?)(-?\d)', name)
    if not m: raise ValueError(f'no such note: {name}')
    return 12 * (int(m[3]) + 1) + STEP[m[1]] + {'#': 1, 'b': -1, '': 0}[m[2]]


CHORDS = {'': (0, 4, 7), 'm': (0, 3, 7), '7': (0, 4, 7, 10), 'm7': (0, 3, 7, 10), 'maj7': (0, 4, 7, 11), 'm6': (0, 3, 7, 9), '6': (0, 4, 7, 9), 'dim': (0, 3, 6), 'dim7': (0, 3, 6, 9), 'aug': (0, 4, 8), 'sus': (0, 5, 7), '7sus': (0, 5, 7, 10)}


def chord(name):
    """'Gm/Bb' -> the pitch classes, and the bass."""
    top, _, bass = name.partition('/')
    m = re.fullmatch(r'([A-G][#b]?)(.*)', top)
    root = pitch(m[1] + '0') % 12
    return [(root + i) % 12 for i in CHORDS[m[2]]], (pitch(bass + '0') % 12 if bass else root)


class Note:
    __slots__ = ('t', 'd', 'p', 'v', 'mark')
    def __init__(s, t, d, p, v, mark=''): s.t, s.d, s.p, s.v, s.mark = t, d, p, v, mark


class Part:
    def __init__(s, name, stem, sound, vel, pan, loose, swell): s.name, s.stem, s.sound, s.vel, s.pan, s.loose, s.swell, s.notes, s.at = name, stem, sound, vel, pan, loose, swell, [], 0.0


class Piece:
    def __init__(s, name, meter, bpm, seed=1885, phrase=4, rubato=.03):
        s.name, s.meter, s.bpm, s.phrase, s.rubato, s.parts, s.harmony, s.seed = name, meter, bpm, phrase, rubato, {}, [], seed

    def part(s, name, stem=None, sound=PIANO, vel=64, pan=0., loose=.012, swell=.16): s.parts[name] = Part(name, stem or name, sound, vel, pan, loose, swell); return s.parts[name]

    def chords(s, text): s.harmony += [b.split() for b in text.replace('\n', ' ').split('|') if b.strip()]

    @property
    def bars(s): return len(s.harmony)

    def write(s, part, text, up=0, vel=0):
        p = s.parts[part]
        for bar in [b for b in text.replace('\n', ' ').split('|') if b.strip()]:
            at = 0.0
            for tok in re.findall(r'\[[^\]]+\]\S*|\S+', bar):
                m = re.fullmatch(r"(\[[^\]]+\]|r|[A-G][#b]?-?\d)(?::([\d.]+))?([\'_>(!*~]*)", tok)
                if not m: raise ValueError(f'{s.name}/{part}, bar {int(p.at / s.meter) + 1}: {tok}')
                beats = float(m[2] or 1)
                if m[1] != 'r':
                    names = m[1].strip('[]').split()
                    for k, n in enumerate(names):
                        v = p.vel + vel + 9 * m[3].count('>') + 18 * m[3].count('!') - 9 * m[3].count('(')
                        long = .5 if "'" in m[3] else 1.06 if '_' in m[3] else .93
                        d = k * .035 * s.bpm / 60 if '*' in m[3] else 0
                        if '~' in m[3] and k == 0:
                            for q, g in enumerate((2, 0)): p.notes.append(Note(p.at + at - .16 + q * .08, .08, pitch(n) + up + g, v - 14))
                        p.notes.append(Note(p.at + at + d, beats * long - d, pitch(n) + up, v, m[3]))
                at += beats
            if abs(at - s.meter) > 1e-6: raise ValueError(f'{s.name}/{part}, bar {int(p.at / s.meter) + 1} has {at} beats, not {s.meter}: {bar.strip()}')
            p.at += s.meter

    # ---------- accompaniments, out of the harmony ----------

    def _voice(s, pcs, near, n=3):
        """The notes of a chord nearest to where the hand is already."""
        best = None
        cand = [p for p in range(near - 9, near + 10) if p % 12 in pcs]
        for i in range(len(cand)):
            v = cand[i:i + n]
            if len(v) < n: break
            c = abs(np.mean(v) - near) + (0 if len({x % 12 for x in v}) == n else 4)
            if best is None or c < best[0]: best = (c, v)
        return best[1]

    def waltz(s, part, low=45, near=57, rest=(), thin=()):
        p = s.parts[part]
        for i, h in enumerate(s.harmony):
            pcs, b = chord(h[0])
            bass = min((x for x in range(low - 9, low + 8) if x % 12 == b), key=lambda x: abs(x - low))
            p.notes.append(Note(i * 3, 1.0 if i not in thin else 2.7, bass, p.vel + 6))
            if i in rest: continue
            v = s._voice(pcs, near)
            for beat in ((1, 2) if i not in thin else (1,)):
                if beat == 2 and len(h) > 1: v = s._voice(chord(h[1])[0], near)
                for q in v: p.notes.append(Note(i * 3 + beat, .72, q, p.vel - (8 if beat == 1 else 12)))
            near = int(round(.7 * near + .3 * np.mean(v)))
        p.at = s.bars * s.meter

    def beat(s, part, pattern, low=43, near=57):
        """Any other accompaniment: for each bar, (beat, what, how long); what is b the bass, f its fifth, c the chord, or 1 2 3 one note of it."""
        p = s.parts[part]
        for i, h in enumerate(s.harmony):
            for at, what, long in pattern:
                pcs, b = chord(h[min(len(h) - 1, int(at * len(h) / s.meter))])
                v = s._voice(pcs, near)
                if what in 'bf':
                    want = b if what == 'b' or (pcs[0] + 7) % 12 not in pcs else (pcs[0] + 7) % 12 if b == pcs[0] else pcs[0]
                    ns = [min((x for x in range(low - 9, low + 8) if x % 12 == want), key=lambda x: abs(x - low + (4 if what == 'f' else 0)))]
                else: ns = v if what == 'c' else [v[int(what) - 1]]
                for q in ns: p.notes.append(Note(i * s.meter + at, long, q, p.vel + (6 if what == 'b' else 0)))
            near = int(round(.7 * near + .3 * np.mean(s._voice(chord(h[0])[0], near))))
        p.at = s.bars * s.meter

    # ---------- putting it into seconds ----------

    def clock(s):
        """Beat -> second. Each phrase leans forward and then settles; the whole loop still lasts what it should."""
        total = s.bars * s.meter
        b = np.linspace(0, total, total * 48 + 1)
        u = (b / s.meter % s.phrase) / s.phrase
        slow = 1 - s.rubato * np.sin(np.pi * u) + s.rubato * 1.6 * np.maximum(0, u - .82) / .18
        t = np.concatenate([[0], np.cumsum((slow[1:] + slow[:-1]) / 2 * np.diff(b))])
        t *= total * 60 / s.bpm / t[-1]
        return lambda x: np.interp(np.mod(x, total), b, t) + np.floor(np.asarray(x) / total) * t[-1], t[-1]

    @property
    def samples(s): return int(round(s.bars * s.meter * 60 / s.bpm * SR))


# ---------- how far the piano has gone out ----------

class Tuning:
    """What nobody has paid to have seen to. level 0: tuned last spring. 1: a year ago. 2: not since."""
    def __init__(s, level=0, sour=(69,), seed=7):
        s.level = level; r = np.random.default_rng(seed)
        sd = (1.5, 7, 15)[level]
        s.cents = {p: float(np.clip(r.normal(0, sd), -2.2 * sd, 2.2 * sd)) for p in range(128)}
        # it goes flat, on the whole, and more in the middle, where it's played
        for p in range(128): s.cents[p] -= (0, 3, 8)[level] * np.exp(-((p - 64) / 14) ** 2)
        for p in sour: s.cents[p] = (0, -16, -34)[level]
        # the two strings of one note, against each other
        s.beat = {p: abs(float(r.normal((0, 5, 11)[level], (0.4, 2, 4)[level]))) for p in range(128)}
        s.sour = set(sour)


def midi(piece, parts, passes, tuning, path):
    """One stem. Every note has a channel to itself, so that every note can be out by as much as it is."""
    clock, _ = piece.clock(); r = np.random.default_rng(piece.seed + sum(map(ord, parts[0].stem)))
    ev = []
    chans = [c for c in range(16) if c != 9]
    free = {c: -1. for c in chans}; prog = {}
    def bend(c): return max(0, min(16383, int(8192 + c / 200 * 8192)))
    todo = []
    for k in range(passes):
        for p in parts:
            # (the same looseness on every pass, or the loop wouldn't meet itself)
            q = np.random.default_rng(piece.seed + sum(map(ord, p.name)))
            for n in p.notes:
                u = (n.t / piece.meter % piece.phrase) / piece.phrase
                v = n.v * (1 + p.swell * (np.sin(np.pi * min(1, u * 1.1)) - .55)) + q.normal(0, 2.2)
                t0 = clock(n.t + k * piece.bars * piece.meter) + float(np.clip(q.normal(0, p.loose), -2 * p.loose, 2 * p.loose)); t1 = clock(n.t + n.d + k * piece.bars * piece.meter)
                todo.append((max(0, t0), t1, n.p, int(np.clip(v, 8, 122)), p))
    todo.sort(key=lambda x: x[0])
    for t0, t1, p, v, part in todo:
        piano = part.sound in (PIANO, HONKY)
        out = tuning.cents[p] if piano else 0
        strings = [(out, v)]
        if piano and tuning.level: strings = [(out - tuning.beat[p] / 2, int(v * .8)), (out + tuning.beat[p] / 2, int(v * .72))]
        if piano and tuning.level == 2 and p in tuning.sour: strings = [(a, int(b * .8)) for a, b in strings]
        for cents, vv in strings:
            c = min(chans, key=lambda c: (free[c] > t0, free[c]))
            if prog.get(c) != (part.sound, part.pan):
                ev += [(t0 - .004, 0, bytes([0xC0 | c, part.sound])), (t0 - .004, 0, bytes([0xB0 | c, 10, int(64 + 63 * part.pan)]))]; prog[c] = (part.sound, part.pan)
            b = bend(cents)
            ev += [(t0 - .003, 1, bytes([0xE0 | c, b & 127, b >> 7])), (t0, 2, bytes([0x90 | c, p, max(1, vv)])), (max(t1, t0 + .05), 1, bytes([0x80 | c, p, 0]))]
            free[c] = t1 + .35
    ev.sort(key=lambda e: (e[0], e[1]))
    tick = lambda t: int(round(max(0, t) * TPB * 2))            # 120 to the minute: 1920 ticks to a second
    body = b'\x00\xff\x51\x03' + (500000).to_bytes(3, 'big'); last = 0
    def var(n):
        o = [n & 127]; n >>= 7
        while n: o.insert(0, n & 127 | 128); n >>= 7
        return bytes(o)
    for t, _, m in ev: body += var(tick(t) - last) + m; last = tick(t)
    body += var(TPB * 6) + b'\xff\x2f\x00'
    with open(path, 'wb') as f: f.write(b'MThd' + struct.pack('>IHHH', 6, 0, 1, TPB) + b'MTrk' + struct.pack('>I', len(body)) + body)


def play(mid, gain=.5):
    """fluidsynth, dry; the room is put on here."""
    out = mid[:-4] + '.f32.wav'
    subprocess.run(['fluidsynth', '-ni', '-q', '-R', '0', '-C', '0', '-g', str(gain), '-r', str(SR), '-O', 's16', '-T', 'wav', '-F', out, SF2, mid], check=True, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
    with wave.open(out) as w: x = np.frombuffer(w.readframes(w.getnframes()), '<i2').astype(np.float64).reshape(-1, 2) / 32768
    os.remove(out)
    return x


def fast(n):
    # a length that is quick to transform
    while True:
        m = n
        for q in (2, 3, 5):
            while m % q == 0: m //= q
        if m == 1: return n
        n += 1


def shape(x, curve):
    """An equaliser drawn as (Hz, dB) points, over the whole of it at once."""
    n = fast(len(x) + 64); f = np.fft.rfftfreq(n, 1 / SR); hz, db = zip(*curve)
    g = 10 ** (np.interp(np.log2(np.maximum(f, 10)), np.log2(hz), db) / 20)
    return np.fft.irfft(np.fft.rfft(x, n, axis=0) * g[:, None], n=n, axis=0)[:len(x)]


def room(x, seconds=.55, wet=.16, dark=3200, seed=3):
    n = int(SR * seconds); r = np.random.default_rng(seed); t = np.arange(n) / SR
    ir = r.standard_normal((n, 2)) * np.exp(-6.9 * t / seconds)[:, None]
    ir[:, 1] = .6 * ir[:, 0] + .8 * ir[:, 1]
    ir = shape(ir, [(20, -30), (150, -6), (400, 0), (dark, -3), (dark * 2.5, -24), (20000, -60)]); ir[:int(.007 * SR)] = 0
    ir /= np.sqrt((ir ** 2).sum(0)); m = fast(len(x) + n)
    y = np.fft.irfft(np.fft.rfft(x, m, axis=0) * np.fft.rfft(ir, m, axis=0), m, axis=0)[:len(x)]
    return (1 - wet) * x + wet * y


UPSTAIRS = [(20, -40), (60, -14), (110, -2), (250, 0), (900, 0), (1800, -2.5), (3200, -4), (6000, -8), (9000, -18), (16000, -50)]


def render(piece, out, stems=None, level=0, curve=UPSTAIRS, wet=.16, width=.6, gain=1., loop=True):
    """Every stem of a piece, all exactly as long as each other. Returns {stem: samples}."""
    os.makedirs(out, exist_ok=True); tune = Tuning(level); res = {}
    names = stems or list(dict.fromkeys(p.stem for p in piece.parts.values()))
    for s in names:
        parts = [p for p in piece.parts.values() if p.stem == s]
        m = f'{out}/{piece.name}-{s}-{level}.mid'
        midi(piece, parts, 2 if loop else 1, tune, m)
        x = play(m); n = piece.samples
        x = np.pad(x[:(2 if loop else 1) * n + 2 * SR], ((0, max(0, (2 if loop else 1) * n + 2 * SR - len(x))), (0, 0)))
        mid = x.mean(1, keepdims=True); x = mid + width * (x - mid)
        y = room(shape(x, curve), wet=wet)
        res[s] = (y[n:2 * n] if loop else y[:n + int(1.5 * SR)]) * gain
    return res


def save(x, path, q=3, mono=False):
    x = np.clip(x, -1, 1); x = x.mean(1, keepdims=True) if mono else x
    w = path[:-4] + '.wav'
    with wave.open(w, 'wb') as f: f.setnchannels(x.shape[1]); f.setsampwidth(2); f.setframerate(SR); f.writeframes((x * 32767).round().astype('<i2').tobytes())
    if path.endswith('.ogg'):
        subprocess.run(['oggenc', '-Q', '-q', str(q), '-o', path, w], check=True); os.remove(w)
    return os.path.getsize(path)


def record(x, seed=1906, worn=1.):
    """A phonograph: no bottom, no top, a slow wander in the pitch, and a needle."""
    n = len(x); u = np.arange(n) / SR; T = n / SR
    k = max(1, round(1.25 * T)); w = np.cumsum(1 + worn * .0042 * np.sin(2 * np.pi * k * u / T)); w *= (n - 1) / w[-1]
    y = np.stack([np.interp(w, np.arange(n), x[:, c]) for c in (0, 1)], 1).mean(1, keepdims=True)
    y = shape(np.repeat(np.tanh(2.2 * y) / 2.2, 2, 1), [(20, -60), (180, -24), (320, -3), (900, 0), (1600, 3), (2600, 0), (3600, -14), (6000, -40), (20000, -80)])
    r = np.random.default_rng(seed); h = np.zeros(n); at = r.integers(0, n, int(T * 14 * worn)); h[at] = r.standard_normal(len(at)) * r.uniform(.1, 1, len(at)) ** 3
    h = shape(np.repeat((h * .5 + r.standard_normal(n) * .0035 * worn)[:, None], 2, 1), [(20, -40), (600, -6), (1500, 0), (4000, 0), (8000, -12), (20000, -40)])
    return y * 1.6 + h


def loudness(x):
    """LUFS, by ffmpeg."""
    w = '/tmp/_loud%d.wav' % os.getpid(); save(x, w)
    r = subprocess.run(['ffmpeg', '-nostats', '-i', w, '-af', 'ebur128', '-f', 'null', '-'], capture_output=True, text=True).stderr; os.remove(w)
    return float(re.findall(r'I:\s+(-?[\d.]+) LUFS', r)[-1])


# ---------- reading it over, since nobody can listen ----------

def proofread(piece, tune, bass=None):
    """What a teacher would ring in pencil: wrong notes on the beat, the same fifths twice, jumps, the compass."""
    say = []; notes = sorted(piece.parts[tune].notes, key=lambda n: n.t)
    on = off = 0; jumps = []
    for a, b in zip(notes, notes[1:]):
        if abs(b.p - a.p) > 9: jumps.append((int(a.t // piece.meter) + 1, b.p - a.p))
    for n in notes:
        bar = int(n.t // piece.meter); beat = n.t - bar * piece.meter; h = piece.harmony[bar]
        pcs, _ = chord(h[min(len(h) - 1, int(beat * len(h) / piece.meter))] if len(h) > 1 else h[0])
        if n.p % 12 in pcs: on += n.d
        else:
            off += n.d
            if beat == 0 and n.d > .8: say.append(f'bar {bar + 1}: the tune comes down on a note that is not in {h[0]}')
    if bass:
        low = {}
        for n in piece.parts[bass].notes:
            k = int(n.t // piece.meter)
            if n.t % piece.meter == 0 and (k not in low or n.p < low[k]): low[k] = n.p
        top = {int(n.t // piece.meter): n.p for n in reversed(notes) if n.t % piece.meter == 0}
        many = {k: sum(1 for n in notes if n.t // piece.meter == k) for k in range(piece.bars)}
        for k in range(piece.bars - 1):
            if all(q in low and q in top for q in (k, k + 1)):
                a, b = (top[k] - low[k]) % 12, (top[k + 1] - low[k + 1]) % 12
                if many.get(k, 0) < 4 and a == b and a in (0, 7) and low[k] != low[k + 1] and top[k] != top[k + 1]: say.append(f'bars {k + 1}-{k + 2}: parallel {"fifths" if a == 7 else "octaves"} between the tune and the bass')
    print(f'{piece.name}: {piece.bars} bars, {piece.samples / SR:.2f} s; the tune is in the harmony {on / (on + off):.0%} of the time, from {min(n.p for n in notes)} to {max(n.p for n in notes)}, jumps over a sixth at bars {jumps}')
    for x in say: print('  ', x)
    return say
