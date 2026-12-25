#!/usr/bin/env python3
"""
Every piece as it's heard in the game, mixed out of what's shipped, as .mp3: listen.py DIR [pieces]
Those that change with how things stand are given as they'd be at their best and at their worst, too.
"""
import os, re, subprocess, sys
import numpy as np
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path[:0] = [HERE]
from score import *
out = sys.argv[1]; os.makedirs(out, exist_ok=True); only = sys.argv[2:]
def load(n):
    r = subprocess.run(['ffmpeg', '-v', 'error', '-i', f'{ASSETS}/{n}.ogg', '-f', 'f32le', '-ar', str(SR), '-'], capture_output=True).stdout
    ch = int(subprocess.run(['ffprobe', '-v', 'error', '-show_entries', 'stream=channels', '-of', 'csv=p=0', f'{ASSETS}/{n}.ogg'], capture_output=True, text=True).stdout)
    x = np.frombuffer(r, '<f4').reshape(-1, ch).astype(float); return np.repeat(x, 2, 1) if ch == 1 else x
def mix(p, **stems): return sum(load(f"{p}-{re.sub(r'_n(\d)$', r'-\1', s)}" if s != 'one' else p) * db(v) for s, v in stems.items())
W = lambda p, b='bed_n0', t='tune_n0', **k: mix(p, **{b: 0, t: 0}, **k)
def out_of(p, *more): return lambda: mix(p, **{**dict(bed_n1=0, tune_n1=-3, shade=0), **{m: 0 for m in more}})
DOORS = 'weiss dispensary kehoe cars grady store ship feeney'.split()
LIST = [
 ('01-title', lambda: load('title')),
 ('02-back-room', lambda: mix('back_room', bed=0, tune=0, glass=0)), ('02-back-room-with-laudanum-and-coca', lambda: mix('back_room', bed=0, tune=0, glass=0, opium=-4, coca=-4)),
 ('03-counter-winter', lambda: W('counter_winter', frost=0)), ('03-counter-winter-going-well', lambda: W('counter_winter', frost=0, fair=0)), ('03-counter-winter-somebody-is-dying', out_of('counter_winter', 'frost')),
 ('04-copy-desk', lambda: mix('copy_desk', bed=0, tune=0)), ('04-copy-desk-a-bold-promise', lambda: mix('copy_desk', bed=0, tune=0, puff=0)),
 ('05-counter-spring', lambda: W('counter_spring', window=0)), ('05-counter-spring-going-well', lambda: W('counter_spring', window=0, fair=0)),
 ('06-counter-summer', lambda: mix('counter_summer', bed=0, tune=0)), ('06-counter-summer-going-well', lambda: mix('counter_summer', bed=0, tune=0, fair=0)),
 ('07-counter-autumn', lambda: W('counter_autumn', rain=0)), ('07-counter-autumn-after-a-death-nobody-plays-the-tune', lambda: mix('counter_autumn', bed_n1=0, shade=0)),
 ('08-counter-december-an-honest-year', lambda: mix('counter_december', bed_n0=0, right_note=0, sleigh=0)), ('08-counter-december-any-other', lambda: mix('counter_december', bed_n1=0, wrong_note=0, sleigh=0)),
 ('09-round', lambda: mix('round', bed=0, tune=0)), ('09-round-three-doors', lambda: mix('round', bed=0, tune=0, weiss=0, kehoe=0, cars=0)), ('09-round-all-eight', lambda: mix('round', bed=0, tune=0, **{d: 0 for d in DOORS})),
 ('10-saloon', lambda: load('saloon')), ('11-post', lambda: mix('post', bed=0, tune=0)), ('11-post-the-sack-and-the-rack', lambda: mix('post', bed=0, tune=0, sack=0, rack=0)), ('12-lamp', lambda: mix('lamp', bed=0, tune=0)), ('13-reckoning', lambda: mix('reckoning', bed=0, tune=0)),
 ('14-ledger-1888', lambda: mix('ledger', bed=0, y1888=0)), ('14-ledger-1894', lambda: mix('ledger', bed=0, y1894=0)), ('14-ledger-1900', lambda: mix('ledger', bed=0, y1900=0)),
 ('15-label', lambda: load('label')), ('16-last-1906', lambda: load('last')), ('17-names', lambda: load('names-tune-1')),
 ('18-five-phrases-good-goal-year-tuttle-tuttle-paid', lambda: np.concatenate([np.concatenate([load('sting_' + s), np.zeros((SR, 2))]) for s in ('good', 'goal', 'year', 'tuttle', 'tuttle_paid')])),
]
for n, f in LIST:
    if only and not any(o in n for o in only): continue
    x = f(); t = f'{out}/{n}.wav'; save(x, t); subprocess.run(['ffmpeg', '-v', 'error', '-y', '-i', t, '-c:a', 'libmp3lame', '-b:a', '128k', f'{out}/{n}.mp3'], check=True); os.remove(t); print(f'{n}.mp3  {len(x) / SR:.0f} s', flush=True)
