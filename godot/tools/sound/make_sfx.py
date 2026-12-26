#!/usr/bin/env python3
"""
All of the sounds: some made here out of sines and noise, some out of other people's recordings that they have given to
everybody (CC0: each one's page is in cc0/<page>/PAGE.json, and in docs/sound-credits.csv). -> assets/sound/*.ogg, and a table.

    make_sfx.py [names...]        a sound is a function; its takes are name_1, name_2 ...   With no names: all, and the credits
    OUT=DIR                       to put them somewhere else first

The rooms with people in them (the saloon, the store, the dispensary, the barn, the boat, the grocery), the two halves of the talk
and the boy with the papers are made out of the game's own voices: voicelab/run.sh crowd and voicelab/run.sh noises make those first.
"""
import csv, json, os, subprocess, sys, tempfile
import numpy as np
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE); sys.path.insert(0, HERE + '/..')
from synth_sounds import SR, t, noise, filt, partials, thump, burst, place, fade, reverb
CC = HERE + '/cc0'; CROWD = os.environ.get('VOICES', tempfile.gettempdir() + '/panacea-voices'); ASSETS = HERE + '/../../assets/sound'; DOCS = HERE + '/../../../docs'
used = set()


# ---------------------------------------------------------------- tools

def read(p, most=None):
    r = subprocess.run(['ffmpeg', '-v', 'error'] + (['-t', str(most)] if most else []) + ['-i', p, '-f', 'f32le', '-ac', '1', '-ar', str(SR), '-'], capture_output=True).stdout
    return np.frombuffer(r, '<f4').astype(float)


def take(page, file, a=0., b=None, lo=40, hi=None, speed=1.):
    """Part of a recording, from its first sound, with the rumble off it. speed below 1 is lower and larger."""
    p = f'{CC}/{page}/{file}'
    # (the .wavs are kept as .flac)
    x = read(p if os.path.exists(p) else p[:-4] + '.flac'); assert len(x), p; used.add((page, file))
    x = x[int(a * SR):int(b * SR) if b else None]
    if speed != 1: x = np.interp(np.arange(0, len(x) - 1, speed), np.arange(len(x)), x)
    x = filt(x, lo, hi)
    e = np.abs(x) > .02 * np.abs(x).max(); i = max(0, np.argmax(e) - 60); j = len(x) - np.argmax(e[::-1])
    return fade(x[i:j + 200], .001, .02)


def old(n): return read(f'{HERE}/old/{n}.flac')            # out of the first game (tools/synth_sounds.py)
def voice(p): return read(f'{CROWD}/{p}.wav')
def seq(d, *at):
    """Puts sounds down one after another: (when, how loud in dB, sound)."""
    x = np.zeros(int(SR * d))
    for w, g, s in at:
        i = int(w * SR); s = s[:len(x) - i]; x[i:i + len(s)] += s * 10 ** (g / 20)
    return x
def lvl(x, w=.05):
    """The loudest twentieth of a second, in dB: what a short sound seems to weigh."""
    n = int(w * SR); c = np.cumsum(np.concatenate([[0], np.pad(x, (0, n)) ** 2])); return 10 * np.log10(np.max(c[n:] - c[:-n]) / n + 1e-12)
def unit(x): return x * 10 ** (-lvl(x) / 20)
def small(x): return reverb(x, .28, .12, bright=3500)                    # the shop
def env(d, a, r): u = t(d); return np.minimum(1, u / a) * np.minimum(1, (d - u) / r)
R = lambda s: np.random.default_rng(s)


def clink(f, d=.5, seed=1, hard=1.):
    """Glass: a few high partials that aren't in tune with each other."""
    r = R(seed); m = np.array([1, 2.32, 3.86, 4.24, 5.9]) * f * (1 + r.uniform(-.02, .02, 5))
    return partials(d, m, np.array([1, .7, .4, .3, .15]) * r.uniform(.6, 1.2, 5), np.array([.16, .09, .05, .05, .03]), seed) + .25 * hard * burst(d, seed, .0015, 3000)
def bell(f, d, seed=1, bright=1.):
    return partials(d, [f, f * 1.003, f * 2.41, f * 3.9, f * 5.35, f * 7.1], [1, .5, .5 * bright, .35 * bright, .2 * bright, .1 * bright], [.55 * d, .5 * d, .3 * d, .18 * d, .1 * d, .06 * d], seed) + .1 * burst(d, seed, .001, 4000)
def bubble(f, d=.06, rise=1.6):
    u = t(d); return np.sin(2 * np.pi * np.cumsum(f * (1 + (rise - 1) * u / d)) / SR) * np.exp(-u / (d * .35)) * np.minimum(1, u / .002)
def glugs(n, f0, f1, every, seed, d=None):
    """Liquid going into a vessel that is filling: each bubble a little higher than the last."""
    r = R(seed); d = d or n * every + .25; x = .10 * filt(noise(d, seed), 500, 3500) * env(d, .04, .18)
    for k in range(n):
        f = f0 + (f1 - f0) * k / max(1, n - 1)
        b = bubble(f * r.uniform(.94, 1.06), .05 + 30 / f, 1.35); i = int((k * every + r.uniform(0, .02)) * SR); x[i:i + len(b)] += b[:len(x) - i] * r.uniform(.7, 1)
    return x
def step(low, hard, seed, heavy=1.):
    """A shoe on boards: heel, and then the rest of it."""
    x = thump(.22, low * 1.5, low, .035) * heavy + .5 * hard * burst(.22, seed, .006, 700, 4500) + .25 * burst(.22, seed + 1, .03, 120, 600)
    y = .45 * thump(.16, low * 1.25, low * .9, .025) + .25 * hard * burst(.16, seed + 2, .008, 500, 3000); place(x, y, .055 + .01 * (seed % 3)); return small(x)
def clop(f, seed):
    """An iron shoe on a stone set."""
    return partials(.16, [f, f * 1.62, f * 2.9, 4100], [1, .5, .2, .12], [.016, .010, .006, .02], seed) + .5 * burst(.16, seed, .004, 600, 5000) + .3 * thump(.16, 150, 90, .03)
def loop(d, seed, *bands):
    """A bed of noise that goes round without a join: (low, high, level, how much it comes and goes)."""
    x = np.zeros(int(SR * d)); tt = t(d)
    for k, (lo, hi, g, w) in enumerate(bands):
        n = filt(noise(d, seed + k), lo, hi, circular=True); n /= np.sqrt((n ** 2).mean())
        r = R(seed + 50 + k); s = 1 + w * sum(np.sin(2 * np.pi * (q + 1) * tt / d + r.uniform(0, 6.28)) * r.uniform(.3, 1) for q in range(5)) / 2.2
        x += g * n * np.clip(s, .05, 3)
    return x
def wrap(d, x, over=1.0):
    """A recording made to go round: its end laid over its beginning."""
    n, o = int(SR * d), int(SR * over); y = x[:n + o].copy()
    if len(y) < n + o: y = np.pad(y, (0, n + o - len(y)))
    u = np.linspace(0, 1, o); y[:o] = y[:o] * np.sqrt(u) + y[n:n + o] * np.sqrt(1 - u); return y[:n]
def strew(x, d, makers, n, seed, lo=-10, hi=0):
    """So many small sounds let fall about a loop."""
    r = R(seed)
    for k in range(n): place(x, makers[r.integers(len(makers))] * 10 ** (r.uniform(lo, hi) / 20), r.uniform(0, d))
    return x
def murmur(d, who, n, seed, hi=900, out=1.):
    """People, through a wall or a good deal of smoke."""
    r = R(seed); x = np.zeros(int(SR * d)); fs = sorted(f for f in os.listdir(CROWD + '/crowd') if f.startswith(who) and not f.startswith('boy'))
    for k in range(n):
        v = read(f'{CROWD}/crowd/{fs[(seed + k * 5) % len(fs)]}'); v = v[int(r.uniform(0, 3) * SR):][:len(x)]; place(x, v * r.uniform(.4, 1), r.uniform(0, d))
    return reverb(filt(x, 140, hi, circular=True), .9, .45, circular=True, bright=1800) * out


# ---------------------------------------------------------------- the sounds: name -> (level in dB, where from, function or list of functions)

RUB, RPG, VEH, QUB, WOOD = '100-cc0-sfx', '80-cc0-rpg-sfx', 'fantasy-accessory-sfx-library', 'liquid-bottle-drink-set', '100-cc0-metal-and-wood-sfx'
S = {}
def add(name, level, *fs): S[name] = (level, fs)

# everywhere
add('page_turn', -30, *[lambda k=k: take('10-book-page-flips', f'book_flip.{k}.ogg', lo=120, hi=7000) for k in (2, 4, 8, 9)])
add('slip', -32, *[lambda k=k: take(RUB, f'paper_0{k}.ogg', lo=150, hi=6500) for k in (1, 2, 4)])
add('go', -27, *[lambda k=k: small(take(WOOD, f'wood_hit_0{k}.ogg', hi=3500)) for k in (7, 8)])
add('refused', -30, lambda: small(seq(.3, (0, 0, thump(.2, 170, 120, .03)), (.09, -5, thump(.2, 150, 105, .03)))))
add('card_over', -29, lambda: take('opening-and-closing-a-map-sounds', 'snd_use_map.wav', b=1.0, lo=120, hi=6000))
add('book_open', -28, lambda: seq(.9, (0, 0, unit(take(RUB, 'wooden_03.ogg', hi=2500))), (.14, -3, unit(take('10-book-page-flips', 'book_flip.6.ogg', lo=120, hi=6000)))))
add('book_shut', -26, lambda: small(seq(.4, (0, 0, thump(.3, 120, 75, .05) + .4 * burst(.3, 5, .02, 200, 2500)))))
add('pencil', -34, *[lambda a=a, b=b: take('pencil-sounds', 'pencil_write.flac', a, b, lo=300, hi=7000) for a, b in ((0, .45), (.45, .95), (.9, 1.42))])
add('pencil_tick', -31, lambda: seq(.3, (0, 0, .7 * filt(noise(.05, 3), 1500, 6000) * env(.05, .01, .02)), (.09, 0, filt(noise(.12, 4), 1300, 6500) * env(.12, .015, .06))))
add('stamp', -20, lambda: small(seq(.5, (0, 0, thump(.3, 140, 70, .05) + .5 * burst(.3, 6, .01, 300, 3000)), (.12, -16, filt(noise(.1, 7), 1500, 6000) * env(.1, .01, .06)))))

# (the ones that were here before, at the weight of the rest)
add('ticket', -31, lambda: old('ticket'))
add('tick', -40, lambda: np.pad(filt(old('tick'), 300, 5000), (0, 800)))
add('page', -30, lambda: old('page'))
add('lever', -20, lambda: old('lever'))
add('slam', -22, lambda: old('slam'))
add('roller', -26, lambda: old('roller'))
add('knell', -19, lambda: old('knell'))

# the shop
add('door_bell', -27, *[lambda s=s: small(seq(1.9, *[(w, g, bell(f, 1.2, s + i, .9)) for i, (w, g, f) in enumerate(((0, 0, 2093), (.11 + .01 * s, -4, 2110), (.21, -7, 2093), (.34 + .02 * s, -10, 2101), (.50, -15, 2093)))])) for s in (1, 2, 3)])
add('door_open', -27, lambda: seq(1.0, (0, -4, unit(take(WOOD, 'lock_open_01.ogg', b=.35))), (.14, 0, unit(take('door-open-door-close-set', 'qubodup-DoorOpen07.flac', hi=5000)))))
add('door_shut', -24, *[lambda k=k: take('door-open-door-close-set', f'qubodup-DoorClose{k}.flac', hi=5000) for k in ('06', '09')])
add('door_gust', -34, lambda: filt(noise(1.6, 9), 180, 1400) * env(1.6, .25, 1.1) * (1 + .4 * np.sin(2 * np.pi * 2.1 * t(1.6))))
add('bolt', -24, lambda: seq(.9, (0, 0, unit(take(VEH, 'keyhole-lockbox-turn-01.wav', hi=6000))), (.42, 1, unit(take(RUB, 'metal_03.ogg')))))
add('shutter', -20, lambda: reverb(seq(1.4, *[(i * .055, -8 + i * .5, burst(.12, 20 + i, .012, 250, 3500)) for i in range(14)], (.80, 2, thump(.4, 110, 60, .09) + .4 * burst(.4, 44, .03, 200, 2500))), .5, .2))
add('steps_boots', -30, *[lambda s=s: step(78 + 3 * s, .8, 10 + s, 1.2) for s in range(4)])
add('steps_shoes', -34, *[lambda s=s: step(128 + 6 * s, 1.1, 30 + s, .6) for s in range(4)])
add('steps_boy', -35, *[lambda s=s: step(150 + 8 * s, .9, 50 + s, .5) for s in range(4)])
add('steps_snow', -33, *[lambda f=f: take('4-dry-snow-steps', f, lo=150, hi=6000) for f in sorted(f for f in os.listdir(CC + '/4-dry-snow-steps') if f != 'PAGE.json')[:4]])
add('stick', -29, *[lambda s=s: small(partials(.12, [310 + 20 * s, 820], [1, .5], [.02, .008], s) + .4 * burst(.12, s, .003, 800, 5000)) for s in range(2)])
add('coin', -30, *[lambda k=k: small(take(RPG, f'item_coins_0{k}.ogg', b=.4, lo=300)) for k in (1, 2, 3)])
add('coins', -28, lambda: small(take(RPG, 'item_coins_04.ogg', lo=300)))
add('till', -24, lambda: old('till'))
add('till_shut', -25, lambda: small(seq(.6, (0, -6, filt(noise(.16, 11), 300, 1800) * env(.16, .1, .03)), (.15, 0, thump(.25, 170, 100, .04) + .5 * burst(.25, 12, .01, 500, 4000)), (.16, -8, unit(take(RPG, 'item_coins_02.ogg', b=.3, lo=300))))))
add('banknote', -34, lambda: take('various-paper-sound-effects', 'Paper_Sound_-_1.mp3', lo=200, hi=7000))
add('bottle_down', -26, *[lambda f=f: small(clink(f, .4, int(f), .5) * .5 + thump(.4, 240, 170, .03)) for f in (1450, 1560, 1380)])
add('bottle_clink', -31, *[lambda f=f: small(clink(f, .6, int(f))) for f in (2150, 2390)])
add('bottles_run', -27, lambda: small(seq(1.6, *[(i * .125 + .01 * (i % 3), -i * .3, clink(1500 + 70 * ((i * 5) % 7), .35, i)) for i in range(9)])))
add('cork_in', -27, lambda: small(seq(.6, (0, -6, unit(take(VEH, 'vial-glass-round-cork-twist-02.wav', hi=5000))), (.26, 0, thump(.12, 420, 300, .018) + .3 * burst(.12, 13, .003, 800, 4000)))))
add('cork_out', -24, *[lambda f=f: small(seq(.4, (0, -9, filt(noise(.12, 14), 700, 3500) * env(.12, .1, .015)), (.12, 0, bubble(f, .07, 1.9) + .35 * burst(.07, 15, .003, 900, 6000)))) for f in (420, 480, 390)])
add('swig', -30, lambda: seq(1.5, (0, 0, glugs(4, 330, 420, .24, 16)), (1.12, -8, filt(noise(.3, 17), 500, 2600) * env(.3, .05, .2))))
add('chair', -31, *[lambda k=k: small(take(WOOD, f'wood_squeak_0{k}.ogg', hi=4000, speed=.75)) for k in (1, 2)])
add('stove_door', -27, lambda: small(seq(.8, (0, 0, unit(take(RUB, 'metal_06.ogg'))), (.4, 0, unit(take(RUB, 'metal_01.ogg'))))))
add('tea', -31, lambda: seq(2.0, (0, 0, glugs(16, 520, 980, .055, 18, 1.2)), (1.25, -2, clink(2600, .5, 19)), (1.5, -8, clink(2750, .4, 20))))
add('cloth', -34, lambda: take('rpg-sound-pack', 'cloth.wav', lo=100, hi=4000))
add('clock_strike', -29, lambda: reverb(seq(3.6, (0, 0, bell(523, 1.8, 21, .5)), (1.4, 0, bell(523, 1.8, 21, .5))), .5, .2))
# (his strikes two, whatever it is. This is once, for whoever is counting: nine of them, 1.6 s apart, on Christmas Eve)
add('clock_stroke', -27, lambda: reverb(seq(3.0, (0, 0, partials(2.8, [349, 351, 731, 1160, 1702, 2390], [1, .6, .5, .35, .18, .08], [.75, .7, .45, .25, .12, .05], 24) + .35 * burst(2.8, 24, .004, 500, 3000))), .5, .18))
add('clock_wind', -33, lambda: small(take('clock-wind-sounds', 'multiwind1.wav', lo=200)))
add('rattle', -32, lambda: small(seq(.9, *[(i * .13, -2 * (i % 2), burst(.09, 60 + i, .012, 1800, 8000)) for i in range(6)])))
add('snort', -26, lambda: reverb(seq(1.1, (0, 0, filt(noise(.55, 22), 120, 1300) * env(.55, .05, .35) * (.6 + .4 * np.sign(np.sin(2 * np.pi * 26 * t(.55))))), (.7, -10, filt(noise(.3, 23), 200, 900) * env(.3, .08, .2))), .3, .15))
add('taken_down', -26, lambda: seq(.9, (0, -7, unit(take('pencil-sounds', 'pencil_write.flac', 0, .6, lo=300, hi=7000))), (.55, 0, unit(partials(.25, [2370, 3610, 5230], [1, .6, .4], [.05, .03, .02], 3) + .5 * partials(.25, [410, 830], [1, .4], [.02, .01])))))
add('feeney', -28, lambda: small(seq(1.4, *[(i * .33, -3 * i, step(120, .8, 70 + i, .8)) for i in range(4)])))

# in the evening, by one lamp
add('paste', -31, *[lambda s=s: small(seq(1.5, *[(.42 * i, -1.5 * i, filt(noise(.34, 300 + i + 5 * s), 300, 2600) * env(.34, .06, .16)) for i in range(2)], (.95, 1, thump(.2, 170, 110, .03) + .5 * burst(.2, 306 + s, .03, 200, 2200)))) for s in range(2)])
add('wash', -30, lambda: small(seq(2.4, (0, -3, glugs(12, 300, 520, .07, 310, 1.2)), *[(.5 + .31 * i, -5 - i, filt(noise(.24, 311 + i), 500, 3000) * env(.24, .08, .1)) for i in range(4)], (1.75, -4, clink(1620, .4, 312)), (2.05, -8, clink(1480, .3, 313)))))
# a board let down on its two chains
add('board', -27, lambda: small(seq(1.5, *[(i * .062, -7 + .3 * i, burst(.05, 320 + i, .004, 1400, 6000) + .4 * partials(.05, [2100, 3300], [1, .5], [.012, .008], 330 + i)) for i in range(11)], (.74, 2, thump(.3, 150, 95, .05) + .4 * burst(.3, 331, .012, 300, 2600)), (.95, -12, unit(take(WOOD, 'wood_squeak_02.ogg', hi=3000, speed=.8))))))

# the back room
add('pour_spirit', -29, *[lambda s=s: glugs(9, 620, 980, .045, 80 + s) for s in range(3)])
add('pour_syrup', -28, *[lambda s=s: glugs(4, 230, 330, .15, 84 + s) for s in range(2)])
add('pour_drops', -31, *[lambda s=s: small(seq(.9, *[(i * .17 + .02 * (i % 2), -i, bubble(1150 + 60 * i + 25 * s, .05, 1.5)) for i in range(5)])) for s in range(2)])
add('herb', -33, *[lambda k=k: take(VEH, f'wood-bowl-drop-grain-0{k}.wav', b=.9, lo=250, hi=7000) for k in (2, 3)])
add('root', -31, lambda: small(take(VEH, 'wood-bowl-drop-nuts-05.wav', b=.8, lo=200, hi=6000)))
add('pour_back', -32, lambda: glugs(8, 900, 560, .05, 90))
add('glass_full', -30, lambda: small(clink(1900, .8, 91)))
add('crate', -26, *[lambda k=k: small(seq(.9, (0, 0, unit(take(WOOD, f'wood_falling_0{k}.ogg', hi=4000))), (.05, -9, unit(take(VEH, 'vials-glass-rattle-01.wav', lo=800))))) for k in (4, 5)])

# the copy desk and the press
add('slug', -28, *[lambda s=s: reverb(partials(.3, np.array([2370, 3610, 5230, 7020]) * (1 + .035 * s), [1, .6, .4, .25], [.07, .045, .03, .02], 3 + s) + .6 * partials(.3, [410 - 15 * s, 830], [1, .4], [.02, .01]) + .7 * burst(.3, 3 + s, .003, 2000), .25, .15) for s in range(4)])
add('slug_out', -31, lambda: small(seq(.3, (0, 0, filt(noise(.09, 24), 1500, 6000) * env(.09, .07, .01)), (.09, -3, partials(.2, [2700, 4200], [1, .5], [.03, .02], 4)))))
add('quoin', -26, lambda: small(seq(.9, *[(i * .16, -2 + i, unit(take(VEH, 'keyhole-lockbox-turn-02.wav', b=.14, hi=6000))) for i in range(3)], (.55, 2, thump(.2, 200, 140, .03)))))
add('sheet', -28, *[lambda k=k: seq(.7, (0, 0, unit(take('10-book-page-flips', f'book_flip.{k}.ogg', b=.4, lo=150, hi=6000))), (.3, -4, burst(.25, 81, .03, hi=700))) for k in (1, 5, 7)])
add('paper_lands', -25, lambda: seq(1.0, (0, -2, unit(take('various-paper-sound-effects', 'Paper_Sound_-_3.mp3', lo=150))), (.35, 0, thump(.3, 130, 80, .05) + .8 * burst(.3, 25, .03, 150, 2500))))
add('newsboy', -31, lambda: reverb(filt(voice('crowd/boy-extra'), 400, 2600), 1.4, .55, bright=2000), lambda: reverb(filt(voice('crowd/boy-extra2'), 400, 2600), 1.4, .55, bright=2000))

# the round
add('hooves', -30, *[lambda s=s: seq(1.3, *[(w + .012 * s, g, clop(f * (1 + .03 * s), 100 + s * 4 + i)) for i, (w, g, f) in enumerate(((0, 0, 980), (.27, -3, 1120), (.56, -1, 940), (.84, -4, 1160)))]) for s in range(3)])
add('barrow', -31, lambda: seq(2.2, (0, 0, filt(noise(2.2, 26), 90, 1600) * env(2.2, .3, .6) * (.55 + .45 * np.abs(np.sin(2 * np.pi * 3.1 * t(2.2))))), *[(i * .32, -4, burst(.1, 110 + i, .008, 400, 3000)) for i in range(6)], (.2, -9, unit(take(VEH, 'vials-glass-rattle-01.wav', lo=900))), (1.2, -11, unit(take(VEH, 'vials-glass-rattle-02.wav', lo=900)))))
add('knock', -26, lambda: small(seq(.9, *[(w, g, thump(.15, 210, 150, .025) + .4 * burst(.15, 27 + i, .005, 400, 3000)) for i, (w, g) in enumerate(((0, 0), (.19, -1), (.40, 0)))])))
add('map', -29, lambda: take('opening-and-closing-a-map-sounds', 'snd_use_map.wav', lo=120, hi=6500))
add('token', -27, *[lambda k=k: small(take(WOOD, f'wood_hammer_0{k}.ogg', hi=3000)) for k in (1, 2)])

# the post
add('sack', -25, lambda: seq(2.0, (0, 0, unit(take('rpg-sound-pack', 'cloth-heavy.wav'))), *[(.15 + .09 * i, -6 - .6 * i, unit(take(RUB, f'paper_0{1 + i % 4}.ogg', lo=200))) for i in range(12)]))
add('slit', -29, lambda: take('various-paper-sound-effects', 'Paper_Ripped_-_1.mp3', lo=250, hi=7500))
add('unfold', -31, lambda: take('various-paper-sound-effects', 'Paper_Sound_-_2.mp3', lo=200, hi=7000))
add('match', -30, lambda: seq(1.2, (0, 0, filt(noise(.35, 28), 1800, 9000) * env(.35, .06, .25)), (.12, -7, filt(noise(1.0, 29), 200, 1500) * env(1.0, .08, .8))))
add('lamp_out', -32, lambda: seq(.6, (0, 0, filt(noise(.28, 31), 300, 1800) * env(.28, .03, .2)), (.25, -8, clink(1700, .3, 32, .2))))
add('pigeonhole', -30, *[lambda k=k: small(seq(.4, (0, 0, unit(take(RUB, f'paper_0{k}.ogg', b=.22, lo=200))), (.13, -2, thump(.15, 230, 170, .02)))) for k in (1, 2, 4)])
add('pen', -36, *[lambda s=s: seq(1.1, *[(i * .13 + .02 * ((i * s) % 3), -3 * ((i + s) % 2), filt(noise(.1, 120 + i + 9 * s), 2200, 7500) * env(.1, .02, .05)) for i in range(7)]) for s in (1, 2)])
add('postmark', -23, lambda: small(seq(.7, (0, -8, thump(.15, 160, 100, .02)), (.22, 0, thump(.25, 150, 80, .04) + .5 * burst(.25, 33, .01, 400, 3500)))))
add('scale_pan', -31, lambda: small(seq(1.3, (0, 0, bell(1240, 1.1, 34, .7)), (.16, -9, bell(1252, .9, 35, .6)))))
add('powder', -35, *[lambda s=s: seq(.5, *[(i * .09, -i, filt(noise(.05, 130 + i + 5 * s), 2500, 9000) * env(.05, .008, .03)) for i in range(4)]) for s in range(2)])
add('paper_fold', -33, lambda: take(RUB, 'paper_04.ogg', lo=300, hi=8000))
add('quarters', -26, lambda: small(take(VEH, 'metal-pot-drop-nuts-03.wav', lo=500, speed=1.35)))
add('train_far', -36, lambda: reverb(filt(sum(np.sin(2 * np.pi * np.cumsum(f * (1 - .03 * np.maximum(0, t(2.2) - 1.7))) / SR) for f in (311, 370, 466, 554)) * env(2.2, .12, .5) * (1 + .05 * noise(2.2, 36)), 200, 1400), 2.6, .7, bright=1300))

# Christmas, the reckoning, the years, the end
add('sleigh', -33, *[lambda s=s: seq(1.8, *[(i * .16, -2 * (i % 2), sum(bell(f, .25, 140 + i + j, .8) for j, f in enumerate((3100, 3390, 3720)))) for i in range(9)]) for s in (1,)])
add('string', -31, lambda: seq(.7, (0, 0, filt(noise(.25, 37), 900, 4500) * env(.25, .2, .03)), (.3, -3, filt(noise(.15, 38), 900, 5000) * env(.15, .1, .02))))
add('burn', -25, lambda: seq(3.5, (0, 0, filt(noise(3.5, 39), 90, 900) * env(3.5, .5, 2.2)), *[(.3 + 2.4 * R(40 + i).random(), -8 - 8 * R(60 + i).random(), burst(.05, 150 + i, .003, 1500, 9000)) for i in range(34)]))
add('chalk', -31, *[lambda s=s: small(.6 * filt(noise(.16, 160 + s), 1400, 7000) * env(.16, .01, .05) + .5 * burst(.16, 164 + s, .003, 900, 5000)) for s in range(4)])
add('brush', -33, lambda: filt(noise(.7, 41), 500, 3800) * env(.7, .15, .3) * (.6 + .4 * np.sin(2 * np.pi * 2.6 * t(.7))))
add('needle', -31, lambda: seq(2.2, (0, 0, burst(.2, 42, .02, 200, 3000)), (.1, -12, filt(noise(2.1, 43), 700, 5000) * env(2.1, .1, .2)), *[(.2 + .23 * i, -9 - 3 * (i % 3), burst(.03, 170 + i, .001, 1500, 8000)) for i in range(8)]))
add('motor', -34, lambda: reverb(seq(3.2, *[(i * .085, -3 * abs(i - 18) / 6, thump(.09, 95, 60, .02) + .4 * burst(.09, 190 + i, .012, 120, 1500)) for i in range(36)]), .5, .25))
add('telephone', -31, lambda: reverb(seq(1.6, *[(i * .05, -3 * (i % 2), bell(1760 if i % 2 else 1975, .3, i, .8)) for i in range(20)]), .3, .15))

def honk(d, f):
    u = t(d); w = f * (1 + .035 * np.exp(-u * 22) - .05 * np.maximum(0, u - d + .08) / .08); a = 2 * np.pi * np.cumsum(w) / SR
    return filt(sum(np.sin(k * a + k) / k ** .7 for k in range(1, 16)) * (1 + .12 * noise(d, 310)), 330, 2300) * env(d, .012, .05)
add('horn', -27, lambda: small(seq(.85, (0, -1, honk(.17, 211)), (.27, 0, honk(.36, 211)))))

# what the game is keeping count of
add('up', -31, lambda: seq(.4, (0, 0, clink(1568, .35, 44, .2)), (.07, -1, clink(2093, .35, 45, .2))))
add('down', -31, lambda: small(seq(.4, (0, 0, partials(.3, [330, 660], [1, .3], [.06, .03], 46)), (.09, 0, partials(.3, [262, 524], [1, .3], [.08, .03], 47)))))
add('warning', -27, lambda: small(seq(.8, (0, 0, clink(980, .6, 48)), (.20, -2, clink(980, .6, 48)))))
add('goal', -24, lambda: seq(1.6, (0, -3, old('till') * 4), (.3, 0, unit(thump(.25, 140, 70, .05) + .5 * burst(.25, 49, .01, 300, 3000)))))

# what the page itself does, and what the strip along the top of it does
add('card', -30, *[lambda k=k: small(take(WOOD, f'wood_hit_0{k}.ogg', hi=2600, speed=1.25)) for k in (3, 4)])
add('deal', -34, *[lambda s=s: seq(.2, (0, -4, filt(noise(.07, 200 + s), 1200, 6000) * env(.07, .05, .01)), (.065, 0, burst(.08, 204 + s, .006, 300, 3500))) for s in range(3)])
add('slide', -32, lambda: small(seq(.4, (0, 0, filt(noise(.26, 207), 250, 1500) * env(.26, .03, .12) * np.linspace(1, .4, int(.26 * SR))), (.24, -9, clink(1500, .15, 208, .2)))))
add('shuffle', -36, *[lambda s=s: seq(.5, (0, 0, filt(noise(.14, 210 + s), 200, 2200) * env(.14, .04, .07)), (.22, -3, filt(noise(.12, 214 + s), 180, 1800) * env(.12, .03, .06))) for s in range(3)])
add('leaf', -28, lambda: seq(.8, (0, 0, unit(take('various-paper-sound-effects', 'Paper_Ripped_-_1.mp3', lo=200, hi=6000, speed=.8))), (.5, -8, unit(take(RUB, 'paper_01.ogg', lo=200)))))
add('flats', -29, *[lambda s=s: reverb(seq(.6, (0, -3, filt(noise(.3, 220 + s), 90, 900) * env(.3, .06, .1)), (.28, 0, thump(.2, 130, 85, .035) + .3 * burst(.2, 223 + s, .01, 200, 1800))), .35, .2) for s in range(2)])
add('corks', -27, lambda: small(seq(1.0, *[(i * .055, -5 + i * .35, thump(.09, 420 + 9 * i, 310, .014) + .25 * burst(.09, 230 + i, .003, 800, 4000)) for i in range(14)])))
add('crank', -30, lambda: small(seq(.9, *[(i * .075, -2 * (i % 2), burst(.05, 250 + i, .003, 900, 5000) + .5 * partials(.05, [1450, 2300], [1, .5], [.01, .006], i)) for i in range(9)], (.72, 0, bell(1650, .5, 260, .6) * .5))))
add('nickels', -24, lambda: small(seq(2.2, (0, 0, unit(take(VEH, 'metal-pot-drop-nuts-02.wav', lo=600, speed=1.5))), (.25, -2, unit(take(RPG, 'item_coins_04.ogg', lo=300))), (.8, -5, unit(take(RPG, 'item_coins_02.ogg', lo=300))))))
add('name_up', -31, lambda: seq(.6, (0, 0, clink(1318, .45, 270, .15)), (.08, -1, clink(1568, .45, 271, .15)), (.16, -1, clink(1976, .45, 272, .15))))
add('name_down', -31, lambda: small(seq(.6, (0, 0, partials(.35, [392, 784], [1, .3], [.08, .03], 273)), (.10, 0, partials(.35, [330, 660], [1, .3], [.08, .03], 274)), (.20, 0, partials(.35, [277, 554], [1, .3], [.10, .03], 275)))))
def whisper(up):
    x = murmur(1.1, 'she', 7, 31, 2600); x = filt(x, 500, 3000); return x * env(1.1, .75 if up else .06, .2 if up else .95)
add('talk_up', -33, lambda: whisper(True))
add('talk_down', -35, lambda: whisper(False))
add('heart', -31, lambda: seq(.6, (0, 0, thump(.2, 92, 62, .05)), (.17, -3, thump(.2, 84, 56, .05))))
add('fills', -29, lambda: small(seq(.5, (0, 0, thump(.3, 150, 110, .07) + .4 * partials(.3, [220, 440], [1, .3], [.09, .04], 276)))))
add('struck_out', -27, lambda: small(seq(.4, (0, -8, filt(noise(.09, 277), 900, 4500) * env(.09, .02, .03)), (.10, 0, thump(.25, 125, 80, .045)))))
add('mark', -26, lambda: small(seq(1.6, (0, 0, bell(1319, 1.4, 278, .8)))))

# ---------------------------------------------------------------- beds: they go round, and are measured in LUFS

B = {}
def bed(name, level, f): B[name] = (level, f)
def tick(k): return .5 * (partials(.08, [2650, 4100] if k % 2 else [2240, 3500], [1, .4], [.012, .007], 150 + k) + .4 * burst(.08, 160 + k, .003, 1500))
def clock(x, d, g=0.):
    for k in range(int(d)): place(x, tick(k) * 10 ** (g / 20), k + .25)
    return x
FIRE = lambda d: wrap(d, take('fireplace-sound-loop', 'fire.wav', lo=60, hi=5000))
def stove(x, d, g): x += FIRE(d) * 10 ** (g / 20) * 6; return x
def street(d, seed, busy=1.):
    x = loop(d, seed, (60, 350, .05, .5), (350, 1400, .012, .7)); r = R(seed)
    for k in range(int(2 * busy)):
        at = r.uniform(0, d); n = r.integers(9, 15); g = r.uniform(.05, .11) * busy
        for i in range(n): place(x, clop(900 + 60 * (i % 4) + 25 * k, 200 + i) * g * np.sin(np.pi * (i + 1) / (n + 1)), at + i * .29)
        place(x, filt(noise(n * .29, seed + k), 80, 700) * env(n * .29, 1.2, 1.2) * g * .6, at)
    return filt(x, 40, 2600, circular=True)
def shop(d, seed, busy): return clock(street(d, seed, busy), d, -21)
def winter(d=24):
    x = clock(loop(d, 300, (70, 240, .030, .5), (250, 700, .010, .9), (1500, 3500, .0022, 1.)), d, -20); return stove(x, d, -6)
def windy(d=24):
    # March and October: it leans on the door, and lets go
    x = clock(loop(d, 480, (70, 260, .040, .9), (260, 900, .022, 1.5), (1300, 3000, .0035, 1.7)), d, -20); x += street(d, 481, .5) * .5; r = R(14)
    for k in range(5): place(x, small(thump(.16, 120, 85, .03) + .2 * burst(.16, 482 + k, .01, 200, 1500)) * r.uniform(.02, .05), r.uniform(0, d))
    return stove(x, d, -10)
def snowed(d=24):
    # Mulberry street under snow, from the pavement: hardly anything has an edge to it
    x = loop(d, 490, (60, 220, .022, .6), (220, 620, .008, 1.1), (2500, 5000, .0010, 1.)); r = R(15)
    for q, at in enumerate((2.5, 14.)):
        n = 11; y = np.zeros(int(SR * 6))
        for i in range(n): place(y, thump(.14, 150, 90, .022) * .10 * np.sin(np.pi * (i + 1) / (n + 1)), .2 + i * .46)
        for i in range(n * 2): place(y, sum(bell(f, .22, 500 + i + j, .6) for j, f in enumerate((3100, 3390, 3720))) * .0035 * np.sin(np.pi * (i + 1) / (2 * n + 1)), .1 + i * .23)
        place(x, filt(y, 60, 2600 if q else 3400), at)
    return filt(x, 40, 5000, circular=True)
def rain(d=20): return clock(wrap(d, take('rain-loopable', '3.mp3', lo=150, hi=6000)) * .55 + street(d, 310, .4) * .7, d, -18)
def summer(d=24):
    x = shop(d, 320, 1.6); r = R(5)
    for k in range(3):                                          # a fly
        n = 1.6 + k * .5; u = t(n); f = 178 + 14 * np.sin(2 * np.pi * .9 * u + k) + 10 * np.sin(2 * np.pi * 3.3 * u)
        place(x, sum(np.sin(2 * np.pi * q * np.cumsum(f) / SR) / q for q in range(1, 7)) * env(n, .5, .5) * .009, 3 + 7 * k)
    return x
def spring(d=24):
    x = shop(d, 330, 1.2); r = R(6)
    for k in range(26):                                         # sparrows
        f = r.uniform(3300, 4600); n = r.uniform(.05, .09); u = t(n); place(x, np.sin(2 * np.pi * np.cumsum(f * (1 + .25 * np.sin(np.pi * u / n))) / SR) * env(n, .01, .03) * .010 * r.uniform(.3, 1), r.uniform(0, d))
    return x
def still(d=16):
    x = loop(d, 340, (90, 420, .02, .5), (900, 2600, .003, .8)); r = R(7); at = .4
    while at < d - .3: place(x, bubble(r.uniform(500, 760), .06, 1.4) * .05, at); at += r.uniform(.45, 1.0)
    return stove(x, d, -4)
def composing(d=20):
    x = clock(loop(d, 350, (60, 260, .035, .3), (300, 900, .006, .5)), d, -22); return strew(x, d, [partials(.1, [2370 * q, 3610 * q], [1, .5], [.03, .02], int(q * 9)) * .02 for q in (.94, 1, 1.06)], 34, 8)
def saloon(d=24): return strew(murmur(d, 'he', 14, 3, 1200) * 1.1 + loop(d, 360, (60, 300, .02, .3)), d, [clink(f, .4, int(f)) * .05 for f in (1500, 1800, 2200)] + [thump(.2, 200, 140, .03) * .1], 16, 9)
def store(d=24): return strew(murmur(d, 'she', 10, 4, 1100) * .7 + loop(d, 370, (120, 600, .010, .5)), d, [step(130, 1.1, 40 + k, .5) * .06 for k in range(4)] + [bell(1760, .5, 3) * .015], 18, 10)
def barn(d=20):
    x = loop(d, 380, (60, 300, .03, .5)); x += murmur(d, 'he', 5, 6, 800) * .5; r = R(11)
    for k in range(9): place(x, clop(520 + 40 * (k % 3), 240 + k) * .14, r.uniform(0, d))
    place(x, S['snort'][1][0]() * .10, 5.5); place(x, S['snort'][1][0]() * .06, 14.2); return x
def quiet(d=20):                                               # Mrs. Grady's. There are eleven of them in the room
    x = clock(loop(d, 390, (60, 220, .012, .4)), d, -17); r = R(12)
    for k in range(10): n = 1.5; place(x, filt(noise(n, 400 + k), 900, 3200) * env(n, .6, .8) * .0035, k * 2 + r.uniform(0, .5))
    return x
def ship(d=20):
    x = loop(d, 400, (35, 130, .09, .3), (200, 900, .02, 1.)); r = R(13)
    for k in range(int(d / .8)): place(x, thump(.35, 62, 44, .10) * .16, k * .8)
    for k in range(4): place(x, take(WOOD, 'wood_squeak_01.ogg', hi=2500, speed=.35) * .035, 2 + 5 * k)
    return x + murmur(d, 'he', 8, 9, 600) * .4
def queue(d=24):
    x = murmur(d, 'she', 8, 12, 900) * .5 + loop(d, 410, (80, 400, .015, .4)); c = [read(f'{CROWD}/noises/{n}.wav') for n in ('marino-coughs', 'kraus-cough', 'infant-fuss')]
    for k, (n, at) in enumerate(((0, 3), (1, 9.5), (2, 14), (1, 19))): place(x, reverb(filt(c[n], 150, 2500), .7, .4) * .10, at)
    return x
def night(d=24): return clock(loop(d, 420, (60, 200, .010, .5), (2500, 6000, .0022, .15)), d, -16)
def blizzard(d=24): return loop(d, 430, (90, 320, .05, .9), (320, 800, .035, 1.3), (900, 1500, .008, 1.6))
def presses(d=8): return np.tile(old('press_loop'), 2)[:int(d * SR)]
def street06(d=24):
    x = street(d, 440, 1.); m = S['motor'][1][0](); place(x, filt(m, 60, 1800) * .12, 4); place(x, filt(m, 60, 1500) * .07, 16)
    for k, w in enumerate((10, 10.35)): place(x, partials(.8, [784, 1970, 3120], [1, .4, .2], [.3, .15, .08], 5) * .015, w)     # an electric car's gong
    return clock(x, d, -22)
for n, l, f in (('shop_winter', -41, winter), ('shop_spring', -40, spring), ('shop_summer', -39, summer), ('shop_rain', -40, rain), ('shop_wind', -40, windy), ('street_snow', -41, snowed), ('back_room', -40, still), ('composing', -41, composing), ('press_room', -24, presses), ('map_street', -38, lambda: street(24, 450, 2.2)), ('saloon', -34, saloon), ('store', -36, store), ('car_barn', -37, barn), ('grady', -45, quiet), ('ship', -35, ship), ('dispensary', -37, queue), ('grocery', -39, lambda: shop(24, 460, 1.8) + murmur(24, 'she', 3, 20, 1000) * .25), ('post_night', -44, night), ('shop_night', -46, lambda: clock(loop(24, 470, (60, 200, .008, .6), (300, 900, .0025, 1.2)), 24, -17)), ('blizzard', -35, blizzard), ('shop_1906', -39, street06)): bed(n, l, f)


# ---------------------------------------------------------------- writing them down

OTHERS = [('FluidR3_GM.sf2', 'Frank Wen', 'MIT (docs/fluidr3-licence.txt)', 'https://packages.debian.org/fluid-soundfont-gm', 'all the music: every instrument'),
          ('counter_december', 'Franz Gruber, 1818 (“Stille Nacht”)', 'public domain', '', 'the tune; the setting is ours')]

def main():
    import wave
    out = os.environ.get('OUT', ASSETS); os.makedirs(out, exist_ok=True); names = sys.argv[1:] or list(S) + list(B); rows = []; by = {}
    def ogg(x, n, q=3):
        w = f'{tempfile.gettempdir()}/panacea-{n}.wav'
        with wave.open(w, 'wb') as f: f.setnchannels(1); f.setsampwidth(2); f.setframerate(SR); f.writeframes((np.clip(x, -.89, .89) * 32767).round().astype('<i2').tobytes())
        subprocess.run(['oggenc', '-Q', '-q', str(q), '-o', f'{out}/{n}.ogg', w], check=True); os.remove(w); return os.path.getsize(f'{out}/{n}.ogg')
    from score import loudness
    for n in names:
        used.clear()
        if n in S:
            level, fs = S[n]; size = 0; peak = -99; lens = []
            for k, f in enumerate(fs):
                x = f(); assert np.isfinite(x).all() and len(x) > 200, n; x = fade(x, .001, min(.04, len(x) / SR / 4)); x = x * 10 ** ((level - lvl(x)) / 20)
                x = filt(x, 35); m = np.abs(x).max()
                top = min(.7, 10 ** ((level + 15) / 20))
                if m > top: x = np.tanh(x / top) * top                                  # (a click keeps its weight and loses its point)
                size += ogg(x, n + (f'_{k + 1}' if len(fs) > 1 else '')); peak = max(peak, 20 * np.log10(np.abs(x).max())); lens.append(len(x) / SR)
            rows.append((n, len(fs), max(lens), level, peak, size, '; '.join(sorted({p for p, _ in used})) or 'made here'))
        else:
            level, f = B[n]; x = f(); d = np.repeat(x[:, None], 2, 1); m = np.abs(d).max(); g = 10 ** ((-26 - loudness(d * .5 / m)) / 20) * .5 / m        # (every bed is -26 LUFS in the file; the game plays it at its level + 26)
            x = x * g; m = np.abs(x).max()
            if m > .9: x = np.tanh(x / .9) * .9
            seam = abs(x[0] - x[-1]) / (np.percentile(np.abs(np.diff(x)), 99.9) + 1e-9); rows.append((n + ' (loop)', 1, len(x) / SR, level, 20 * np.log10(np.abs(x).max()), ogg(x, 'bed_' + n, 2), ('; '.join(sorted({p for p, _ in used})) or 'made here') + f'  [join {seam:.2f}]'))
        by[n] = sorted(used); print('%-18s x%d %6.2fs %6.0f dB  peak %6.1f  %5.0f kB  %s' % (rows[-1][0], rows[-1][1], rows[-1][2], rows[-1][3], rows[-1][4], rows[-1][5] / 1000, rows[-1][6]), flush=True)
    print(len(rows), 'sounds', sum(r[1] for r in rows), 'files', f'{sum(r[5] for r in rows) / 1e6:.2f} MB')
    if len(sys.argv) == 1:
        with open(DOCS + '/sound-credits.csv', 'w', newline='') as f:
            w = csv.writer(f); w.writerow(('file', 'by', 'licence', 'page', 'used in')); all_ = {}
            for n, u in by.items():
                for p in u: all_.setdefault(p, []).append(n)
            for (p, file), ns in sorted(all_.items()): j = json.load(open(f'{CC}/{p}/PAGE.json')); w.writerow((file, j['by'], ' '.join(j['licence']) if 'CC0' not in j['licence'] else 'CC0', j['page'], ' '.join(ns)))
            for f, by, lic, page, u in OTHERS: w.writerow((f, by, lic, page, u))
if __name__ == '__main__': main()
