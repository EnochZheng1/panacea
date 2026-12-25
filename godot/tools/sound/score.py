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
A line that only has to go along with the tune (a fiddle's long notes, an organ's chords) can be left to p.line and p.pad, which
look for the smoothest one that has no parallels with the parts it's given and doesn't rub against them.

build(piece, ...) plays all of it, sets every stem to its place in the mix, writes assets/music/PIECE-STEM[-state].ogg and says
what it measured. Nothing here is needed at run time.
"""
import tempfile
import os, re, struct, subprocess, sys, wave
import numpy as np

SR = 44100
SF2 = os.environ.get('SF2', '/usr/share/sounds/sf2/FluidR3_GM.sf2')
TPB = 1000
# (the drums are a kit, and each note of it a drum: a bass drum is C2, a snare D2 and E2)
DRUMS = 128
WHISTLE, TREMOLO, BASSOON, OBOE, HARP, TINKLE = 78, 44, 70, 68, 46, 112
PIANO, HONKY, MUSICBOX, REED, ACCORDION, BANJO, FIDDLE, PIZZ, VIOLIN, CELLO, BASS, CORNET, TROMBONE, TUBA, CLARINET, FLUTE, PICCOLO, GLOCK, XYLO, BELLS, WOODBLOCK, TIMPANI, OCARINA = 0, 3, 10, 20, 21, 105, 110, 45, 40, 42, 43, 56, 57, 58, 71, 73, 72, 9, 13, 14, 115, 47, 79
# (nothing damps the comb of a music box, or a bell: they're let ring)
RING = {MUSICBOX: 2.6, GLOCK: 1.6, TINKLE: .6, BELLS: 2.6}
STEP = dict(C=0, D=2, E=4, F=5, G=7, A=9, B=11)


def pitch(name):
    m = re.fullmatch(r'([A-G])([#b]?)(-?\d)', name)
    if not m: raise ValueError(f'no such note: {name}')
    return 12 * (int(m[3]) + 1) + STEP[m[1]] + {'#': 1, 'b': -1, '': 0}[m[2]]


CHORDS = {'': (0, 4, 7), 'm': (0, 3, 7), '7': (0, 4, 7, 10), 'm7': (0, 3, 7, 10), 'maj7': (0, 4, 7, 11), 'm6': (0, 3, 7, 9), '6': (0, 4, 7, 9), 'dim': (0, 3, 6), 'dim7': (0, 3, 6, 9), 'aug': (0, 4, 8), 'sus': (0, 5, 7), '7sus': (0, 5, 7, 10), 'm7b5': (0, 3, 6, 10), 'add9': (0, 2, 4, 7), '7b9': (0, 1, 4, 7, 10)}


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

    def waltz(s, part, low=45, near=57, rest=(), thin=(), bars=None, vel=0):
        """Bass, chord, chord. thin: bass and one chord; rest: only the bass. bars: from, to (counted from 0)."""
        p = s.parts[part]
        for i, h in enumerate(s.harmony):
            if bars and not bars[0] <= i < bars[1]: continue
            pcs, b = chord(h[0])
            bass = min((x for x in range(low - 9, low + 8) if x % 12 == b), key=lambda x: abs(x - low))
            p.notes.append(Note(i * 3, 1.0 if i not in thin else 2.7, bass, p.vel + vel + 6))
            if i in rest: continue
            v = s._voice(pcs, near)
            for beat in ((1, 2) if i not in thin else (1,)):
                if beat == 2 and len(h) > 1: v = s._voice(chord(h[1])[0], near)
                for q in v: p.notes.append(Note(i * 3 + beat, .72, q, p.vel + vel - (8 if beat == 1 else 12)))
            near = int(round(.7 * near + .3 * np.mean(v)))
        p.at = s.bars * s.meter

    def beat(s, part, pattern, low=43, near=57, bars=None, vel=0):
        """Any other accompaniment: for each bar, (beat, what, how long); what is b the bass, f its fifth, c the chord, or 1 2 3 one note of it."""
        p = s.parts[part]
        for i, h in enumerate(s.harmony):
            if bars and not bars[0] <= i < bars[1]: continue
            for at, what, long in pattern:
                pcs, b = chord(h[min(len(h) - 1, int(at * len(h) / s.meter))])
                v = s._voice(pcs, near)
                if what in 'bf':
                    want = b if what == 'b' or (pcs[0] + 7) % 12 not in pcs else (pcs[0] + 7) % 12 if b == pcs[0] else pcs[0]
                    ns = [min((x for x in range(low - 9, low + 8) if x % 12 == want), key=lambda x: abs(x - low + (4 if what == 'f' else 0)))]
                else: ns = v if what == 'c' else [v[int(what) - 1]]
                for q in ns: p.notes.append(Note(i * s.meter + at, long, q, p.vel + vel + (6 if what == 'b' else 0)))
            near = int(round(.7 * near + .3 * np.mean(s._voice(chord(h[0])[0], near))))
        p.at = s.bars * s.meter

    # ---------- lines that go along with another ----------

    def chord_at(s, t):
        h = s.harmony[int(t // s.meter) % s.bars]; b = t % s.meter
        return h[min(len(h) - 1, int(b * len(h) / s.meter + 1e-9))]

    def line(s, part, lo, hi, against=(), bars=None, slots=None, vel=0, hold=3, start=None, rest=(), sevenths=True):
        """One line of chord notes between lo and hi, the smoothest there is. against: parts it mustn't rub on or run parallel with.
        slots: the lengths of its notes in a bar (default one), or a list of those to be taken in turn. hold: how many the same may be tied."""
        p = s.parts[part]; lo, hi = (pitch(x) if isinstance(x, str) else x for x in (lo, hi)); a, b = bars or (0, s.bars)
        turn = slots if slots and isinstance(slots[0], (list, tuple)) else [slots or [s.meter]]
        at = []
        for i in range(a, b):
            t = i * s.meter
            for d in turn[(i - a) % len(turn)]:
                if i not in rest: at.append((t, d))
                t += d
        others = [n for q in against for n in s.parts[q].notes]
        def near(t, d): return [n for n in others if n.t < t + d - .05 and n.t + n.d > t + .05]
        def top(q, t):
            c = [n for n in s.parts[q].notes if n.t <= t + .01 < n.t + n.d]; return max((n.p for n in c), default=None)
        cost = []; mid = (lo + hi) / 2
        for t, d in at:
            pcs, bass = chord(s.chord_at(t)); c = {}
            for x in range(lo, hi + 1):
                k = x % 12
                if k not in pcs: continue
                w = .012 * (x - mid) ** 2 + (.8 if len(pcs) > 3 and k == pcs[3] else 0) + (9 if len(pcs) > 3 and k == pcs[3] and not sevenths else 0)
                for n in near(t, d):
                    lap = min(t + d, n.t + n.d) - max(t, n.t); i = abs(n.p - x) % 12
                    if i in (1, 11): w += 5 * min(1, lap)
                    elif i == 0: w += (1.4 if n.p == x else .5) * min(1, lap)
                    elif i in (2, 10): w += .5 * min(1, lap)
                    elif i in (3, 4, 8, 9): w -= .25 * min(1, lap)
                c[x] = w
            cost.append(c)
        if start: cost[0] = {k: v + 3 * abs(k - pitch(start)) for k, v in cost[0].items()}
        best = [{x: (w, None) for x, w in cost[0].items()}]
        for i in range(1, len(at)):
            t, t0 = at[i][0], at[i - 1][0]; tops = [(top(q, t0), top(q, t)) for q in against]; now = {}
            for x, w in cost[i].items():
                for y, (w0, _) in best[-1].items():
                    j = abs(x - y); m = (.7 if j == 0 else 0 if j <= 2 else .5 if j <= 4 else 1.4 if j <= 7 else 6)
                    for u, v in tops:
                        if u and v and x != y and u != v and (u - y) % 12 == (v - x) % 12 and (v - x) % 12 in (0, 7): m += 7
                    if x not in now or w0 + m + w < now[x][0]: now[x] = (w0 + m + w, y)
            best.append(now)
        x = min(best[-1], key=lambda k: best[-1][k][0]); got = []
        for i in range(len(at) - 1, -1, -1): got.append(x); x = best[i][x][1]
        got.reverse(); same = 0
        for i, ((t, d), x) in enumerate(zip(at, got)):
            if p.notes and i and got[i - 1] == x and same < hold - 1 and abs(at[i - 1][0] + at[i - 1][1] - t) < 1e-6: p.notes[-1].d += d; same += 1; continue
            p.notes.append(Note(t, d * 1.03, x, p.vel + vel)); same = 0
        return got

    def pad(s, part, lo, hi, against=(), voices=2, **k):
        """So many of them, each keeping out of the way of the last: an organ's hand. part, part2 and part3 are made to hold them."""
        done = list(against)
        for v in range(voices):
            q = part if v == 0 else f'{part}{v + 1}'
            if q not in s.parts:
                b = s.parts[part]; s.parts[q] = Part(q, b.stem, b.sound, b.vel, b.pan, b.loose, b.swell)
            s.line(q, lo, hi, against=done, **k); done.append(q)

    # ---------- putting it into seconds ----------

    def clock(s):
        """Beat -> second. Each phrase leans forward and then settles; the whole loop still lasts what it should."""
        total = s.bars * s.meter
        b = np.linspace(0, total, total * 48 + 1)
        u = (b / s.meter % s.phrase) / s.phrase
        slow = 1 - s.rubato * np.sin(np.pi * u) + s.rubato * 1.6 * np.maximum(0, u - .82) / .18
        t = np.concatenate([[0], np.cumsum((slow[1:] + slow[:-1]) / 2 * np.diff(b))])
        t *= s.samples / SR / t[-1]
        return lambda x: np.interp(np.mod(x, total), b, t) + np.floor(np.asarray(x) / total) * t[-1], t[-1]

    @property
    def samples(s):
        # fluidsynth begins a note at a whole block of 64 samples and a whole millisecond. In a loop of so many of both (.64 s of them), the
        # second time through is the first to the last sample, and what's still sounding at the end meets itself at the beginning
        whole = 64 * 441; return max(1, int(round(s.bars * s.meter * 60 / s.bpm * SR / whole))) * whole


# ---------- how far the piano has gone out ----------

class Tuning:
    """What nobody has paid to have seen to. level 0: tuned last spring. 1: a year ago. 2: not since."""
    def __init__(s, level=0, sour=(69,), seed=7):
        # (3: the pieces that have only two states have this for their second, between the one and the other)
        s.level = level; r = np.random.default_rng(seed)
        sd = (1.5, 7, 15, 10)[level]
        s.cents = {p: float(np.clip(r.normal(0, sd), -2.2 * sd, 2.2 * sd)) for p in range(128)}
        # it goes flat, on the whole, and more in the middle, where it's played
        for p in range(128): s.cents[p] -= (0, 3, 8, 5)[level] * np.exp(-((p - 64) / 14) ** 2)
        for p in sour: s.cents[p] = (0, -16, -34, -24)[level]
        # the two strings of one note, against each other
        s.beat = {p: abs(float(r.normal((0, 5, 11, 7.5)[level], (0.4, 2, 4, 3)[level]))) for p in range(128)}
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
                early = float(np.clip(q.normal(0, p.loose), -2 * p.loose, 2 * p.loose))
                # (nobody is early on the first note of it, or the loop would begin with the end of an attack)
                t0 = clock(n.t + k * piece.bars * piece.meter) + (abs(early) if n.t < .1 else early); t1 = clock(n.t + n.d + k * piece.bars * piece.meter)
                t1 = max(t1, t0 + RING.get(p.sound, 0))
                todo.append((max(0, t0), t1, n.p, int(np.clip(v, 8, 122)), p))
    todo.sort(key=lambda x: x[0])
    for t0, t1, p, v, part in todo:
        piano = part.sound in (PIANO, HONKY)
        out = tuning.cents[p] if piano else 0
        strings = [(out, v)]
        if piano and tuning.level: strings = [(out - tuning.beat[p] / 2, int(v * .8)), (out + tuning.beat[p] / 2, int(v * .72))]
        if piano and tuning.level >= 2 and p in tuning.sour: strings = [(a, int(b * .8)) for a, b in strings]
        if part.sound == DRUMS:
            ev += [(t0, 2, bytes([0x99, p, max(1, v)])), (max(t1, t0 + .05), 1, bytes([0x89, p, 0]))]; continue
        for cents, vv in strings:
            c = min(chans, key=lambda c: (free[c] > t0, free[c]))
            if prog.get(c) != (part.sound, part.pan):
                ev += [(t0 - .004, 0, bytes([0xC0 | c, part.sound])), (t0 - .004, 0, bytes([0xB0 | c, 10, int(64 + 63 * part.pan)]))]; prog[c] = (part.sound, part.pan)
            b = bend(cents)
            ev += [(t0 - .003, 1, bytes([0xE0 | c, b & 127, b >> 7])), (t0, 2, bytes([0x90 | c, p, max(1, vv)])), (max(t1, t0 + .05), 1, bytes([0x80 | c, p, 0]))]
            free[c] = t1 + .35
    ev.sort(key=lambda e: (e[0], e[1]))
    tick = lambda t: int(round(max(0, t) * TPB * 2))            # 120 to the minute: 2000 ticks to a second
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


# (FluidR3's clarinet and cornet are all third harmonic: this is one across a room, that can be lived with)
MELLOW = [(20, -40), (60, -14), (110, -2), (250, 0), (800, 0), (1300, -5), (2000, -9), (3500, -13), (6000, -20), (9000, -30), (16000, -50)]
UPSTAIRS = [(20, -40), (60, -14), (110, -2), (250, 0), (900, 0), (1800, -2.5), (3200, -4), (6000, -8), (9000, -18), (16000, -50)]


def render(piece, out, stems=None, level=0, curve=UPSTAIRS, wet=.16, width=.6, gain=1., loop=True, sour=(69,)):
    """Every stem of a piece, all exactly as long as each other. Returns {stem: samples}."""
    os.makedirs(out, exist_ok=True); tune = Tuning(level, sour); res = {}
    names = stems or list(dict.fromkeys(p.stem for p in piece.parts.values()))
    for s in names:
        parts = [p for p in piece.parts.values() if p.stem == s]
        m = f'{out}/{piece.name}-{s}-{level}.mid'
        midi(piece, parts, 2 if loop else 1, tune, m)
        x = play(m); os.remove(m); n = piece.samples
        x = np.pad(x[:(2 if loop else 1) * n + 2 * SR], ((0, max(0, (2 if loop else 1) * n + 2 * SR - len(x))), (0, 0)))
        mid = x.mean(1, keepdims=True); x = mid + width * (x - mid)
        y = room(shape(x, curve), wet=wet)
        res[s] = (y[n:2 * n] if loop else y[:n + int(1.5 * SR)]) * gain
    return res


def save(x, path, q=3, mono=False):
    x = np.clip(x, -1, 1); x = x.mean(1, keepdims=True) if mono else x
    # (never beside the .ogg: the game would take it for another sound)
    w = path if path.endswith('.wav') else os.path.join(tempfile.gettempdir(), f'panacea{os.getpid()}-{os.path.basename(path)[:-4]}.wav')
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
    w = tempfile.gettempdir() + '/_loud%d.wav' % os.getpid(); save(x, w)
    r = subprocess.run(['ffmpeg', '-nostats', '-i', w, '-af', 'ebur128', '-f', 'null', '-'], capture_output=True, text=True).stderr; os.remove(w)
    return float(re.findall(r'I:\s+(-?[\d.]+) LUFS', r)[-1])


# ---------- reading it over, since nobody can listen ----------

def proofread(piece, tune, bass=None):
    """What a teacher would ring in pencil: wrong notes on the beat, the same fifths twice, jumps, the compass."""
    say = []; notes = sorted(piece.parts[tune].notes, key=lambda n: (n.t, -n.p))
    notes = [n for k, n in enumerate(notes) if k == 0 or n.t - notes[k - 1].t > .02]            # (the top of it, where it's in octaves)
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


def clashes(piece, parts, least=.42):
    """Where two of the parts that are heard together rub: a semitone or its inversions, for longer than a passing note (in seconds), that the chord hasn't asked for."""
    out = []; ns = [(q, n) for q in parts for n in piece.parts[q].notes]; ns.sort(key=lambda x: x[1].t)
    for i, (q, a) in enumerate(ns):
        for w, b in ns[i + 1:]:
            if b.t >= a.t + a.d - .05: break
            if q == w: continue
            lap = (min(a.t + a.d, b.t + b.d) - b.t) * 60 / piece.bpm
            if abs(a.p - b.p) % 12 not in (1, 11) or lap < least: continue
            pcs, bass = chord(piece.chord_at(b.t + .01)); pcs = set(pcs) | {bass}
            if a.p % 12 in pcs and b.p % 12 in pcs: continue
            out.append(f'bar {int(b.t // piece.meter) + 1}: {q} {a.p} against {w} {b.p} for {lap:.1f} s')
    return out


ASSETS = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../assets/music')
db = lambda x: 10 ** (x / 20)

def bands(x):
    n = 8192; m = x.mean(1); m = np.pad(m, (0, max(0, n - len(m)))); w = np.lib.stride_tricks.sliding_window_view(m, n)[::n // 2] * np.hanning(n); P = (np.abs(np.fft.rfft(w)) ** 2).mean(0); f = np.fft.rfftfreq(n, 1 / SR)
    return [10 * np.log10(P[(f >= a) & (f < b)].sum() / P.sum() + 1e-9) for a, b in ((20, 120), (120, 300), (300, 1000), (1000, 3400), (3400, 16000))]


def build(piece, levels, tune, bass, heard, states=(), mono=(), together=None, target=-20., loop=True, curves={}, wets={}, widths={}, after=None, sour=(69,), q=1, one=False, out=None, note=''):
    """All of a piece into assets/music. levels: each stem's loudness while it sounds, in LU beside the tune. states: the stems that are the piano upstairs, played again
    out of tune (written as -0 and -1). heard: what's heard when nobody's talking: that's set to target, and everything else goes with it.
    one: a single file, of everything. after: something done to each stem's sound. Says what it found, and doesn't write what's wrong."""
    out = out or os.environ.get('OUT', ASSETS); os.makedirs(out, exist_ok=True); tmp = tempfile.mkdtemp()
    for a in piece.parts.values(): assert a.at == 0 or abs(a.at - piece.bars * piece.meter) < 1e-6, f'{piece.name}/{a.name} is {a.at / piece.meter} bars, not {piece.bars}'
    ringed = proofread(piece, tune, bass) if tune else []
    on = together or [p.name for p in piece.parts.values() if p.stem in heard]
    rub = clashes(piece, on)
    for x in rub: print('   rubs:', x)
    got = {}
    for lv in (0, 3) if states else (0,):
        for s in [s for s in levels if lv == 0 or s in states]:
            x = render(piece, tmp, [s], level=lv, loop=loop, sour=sour, curve=curves.get(s, UPSTAIRS), wet=wets.get(s, .16), width=widths.get(s, .6))[s]
            if after: x = after(s, x)
            if s in mono: x = np.repeat(x.mean(1, keepdims=True), 2, 1)
            got[s + ('' if s not in states else '-0' if lv == 0 else '-1')] = x * db(-24 + levels[s] - loudness(x * 2)) * 2
    first = lambda s: s + '-0' if s in states else s
    up = db(target - loudness(sum(got[first(s)] for s in heard)))
    size = 0; lens = set(); files = {}
    if one: files[piece.name] = (sum(got.values()), False)
    else:
        for n, x in got.items(): files[f'{piece.name}-{n}'] = (x, n.split('-')[0] in mono)
    for n, (x, m) in files.items(): size += save(x * up, f'{out}/{n}.ogg', q=q, mono=m)
    # read back from what's shipped
    back = {}
    for n in files:
        ch = int(subprocess.run(['ffprobe', '-v', 'error', '-show_entries', 'stream=channels', '-of', 'csv=p=0', f'{out}/{n}.ogg'], capture_output=True, text=True).stdout)
        y = np.frombuffer(subprocess.run(['ffmpeg', '-v', 'error', '-i', f'{out}/{n}.ogg', '-f', 'f32le', '-ar', str(SR), '-'], capture_output=True).stdout, '<f4').reshape(-1, ch).astype(float)
        back[n] = np.repeat(y, 2, 1) if ch == 1 else y; lens.add(len(y))
    all_ = back[piece.name] if one else sum(back[f'{piece.name}-{first(s)}'] for s in heard)
    m = all_.mean(1); j = np.concatenate([m[-SR // 2:], m[:SR // 2]]); rms = lambda y: 10 * np.log10((y ** 2).mean() + 1e-12)
    bump = np.abs(np.diff(np.diff(j)))[SR // 2 - 40:SR // 2 + 40].max() / np.abs(np.diff(np.diff(m))).max()
    say = f'   {len(m) / SR:.1f} s, {size / 1e6:.2f} MB, samples {sorted(lens)}; nobody talking {loudness(all_):.1f} LUFS, peak {20 * np.log10(np.abs(all_).max()):.1f}'
    if loop: say += f'; at the join {rms(j[:SR // 2]):.0f} | {rms(j[SR // 2:]):.0f} dB, {bump:.2f} of the sharpest attack in it'
    print(say); print('   dB of it under 120, 300, 1k, 3.4k, above: ' + ' '.join(f'{v:.0f}' for v in bands(all_)))
    if not one:
        L = {n: loudness(y) for n, y in back.items()}; print('   ' + ', '.join(f'{n[len(piece.name) + 1:]} {v:.1f}' for n, v in L.items()))
    if note: print('   ' + note)
    assert len(lens) == 1, 'the stems are not of one length'
    return dict(ringed=ringed, rubs=rub, back=back, piece=piece)
