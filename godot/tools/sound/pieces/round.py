#!/usr/bin/env python3
"""
The round: a jig in G, for a barrow over stones. A fiddle has the tune, a banjo and the horse keep the time, and every door that takes a bottle adds
the instrument it would have: Mr. Weiss's clarinet, the dispensary's harmonium, Kehoe's piano, a trombone for the car barn, a music box at
Mrs. Grady's, a violin in the store, an accordion on the boat, and a penny whistle at Mr. Feeney's. With all eight it's a street band, so each keeps to
a place of its own, high or low, and lets somebody else have the bar now and then. A A' B B' C C' A A', of which C is in E minor.
"""
import os, sys
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..'))
from score import *

p = Piece('round', meter=6, bpm=276, rubato=.01)
A = 'G | G/B | C | Am | G/B | Em | D7 | G | G | G/B | C | Am | G/D | Em | Am D7 | G |'
p.chords(A + '''
  D | D/F# | A7 | A7/E | D | D/F# | E7 A7 | D D7 | C | G/B | Am | G | C | G/B | A7/C# | D7 |
  Em | Em | B7/F# | B7 | Em | Am/C | B7 | Em | G | D | Em | C | G/D | Am/C | D7 | D7/F# |''' + A)
T = '''
  D5:2 C#5 D5:2 B4 | G4:2 B4 D5:3 | E5:2 D#5 E5:2 C5 | A4:2 C5 E5:3 | D5:2 C#5 D5:2 B4 | G4:2 B4 E5:3 | D5:2 C5 A4:2 F#4 | G4:5 r |
  D5:2 C#5 D5:2 B4 | G4:2 B4 D5:3 | E5:2 D#5 E5:2 C5 | A4:2 C5 E5:3 | G5:2 F#5 G5:2 D5 | E5:2 D5 B4:3 | C5:2 E5 D5:2 F#4 | G4:5 r |'''
p.part('tune', sound=FIDDLE, vel=62, pan=.1, loose=.014, swell=.14)
p.write('tune', T + '''
  F#5:2 E5 F#5:2 D5 | A4:2 D5 F#5:3 | G5:2 F#5 G5:2 E5 | C#5:2 E5 G5:3 | F#5:2 E5 F#5:2 A5 | D5:2 F#5 A5:3 | G#5:2 E5 C#5:2 E5 | D5:3 C5:3 |
  E5:2 D#5 E5:2 G5 | D5:2 B4 G4:3 | C5:2 B4 C5:2 E5 | D5:3 B4:3 | E5:2 D#5 E5:2 G5 | D5:2 G5 B5:3 | A5:2 G5 E5:2 C#5 | D5:3 F#5:2 A5 |
  B4:2 A#4 B4:2 E5 | G5:3 E5:3 | F#5:2 E5 D#5:2 F#5 | B4:5 r | B4:2 A#4 B4:2 E5 | A5:3 E5:3 | F#5:2 D#5 B4:2 D#5 | E5:5 r |
  D5:2 C#5 D5:2 G5 | F#5:2 E5 D5:3 | E5:2 D#5 E5:2 G5 | G5:2 E5 C5:3 | B4:2 D5 G5:2 B5 | A5:3 E5:3 | F#5:2 E5 D5:2 C5 | A4:2 B4 C5:3 |''' + T)
p.part('hooves', stem='bed', sound=WOODBLOCK, vel=34, pan=-.1, loose=.008, swell=.05)
# (clip, clop: two feet and then the other two)
for i in range(64):
    for b, x, v in ((0, 74, 4), (2, 69, -6), (3, 72, 0), (5, 67, -8)):
        if not (32 <= i < 40 and b in (2, 5)): p.parts['hooves'].notes.append(Note(i * 6 + b, .3, x, 34 + v))
p.part('left', stem='bed', sound=BANJO, vel=52, pan=-.2, loose=.01, swell=.1)
JIG = [(0, 'b', 1.8), (2, 'c', .8), (3, 'f', 1.8), (5, 'c', .8)]
p.beat('left', JIG, low=43, near=59, bars=(0, 32)); p.beat('left', [(0, 'b', 2.8), (2, '1', .8), (3, '3', 1), (4, '2', 1), (5, '1', 1)], low=43, near=60, bars=(32, 40), vel=-6); p.beat('left', JIG, low=43, near=59, bars=(40, 64))

def door(n, sound, vel, pan, **k): return p.part(n, sound=sound, vel=vel, pan=pan, **k)
door('weiss', CLARINET, 50, -.35, loose=.02)
p.line('weiss', 'B3', 'A4', against=('tune', 'left'), slots=[[3, 3], [3, 2, 1], [3, 3], [6]], hold=2)
for n in p.parts['weiss'].notes:
    if n.d > 2.5 and int(n.t // 6) % 4 == 1: n.mark = '~'
door('dispensary', REED, 40, 0, loose=.03, swell=.2)
p.pad('dispensary', 'G3', 'E4', against=('left', 'tune'), voices=2)
door('kehoe', HONKY, 50, .45)
p.beat('kehoe', [(2, 'c', .5), (5, 'c', .5)], near=71, bars=(0, 32)); p.beat('kehoe', [(2, 'c', .4), (3, '1', .5), (4, '2', .5), (5, '3', .5)], near=71, bars=(40, 64))
door('cars', TROMBONE, 56, .3, loose=.02)
for i in range(64):
    if i % 8 in (3, 7) or 36 <= i < 40: continue
    pcs, b = chord(p.chord_at(i * 6)); lo = min((x for x in range(43, 58) if x % 12 == b), key=lambda x: abs(x - 49)); up = min((x for x in range(43, 62) if x % 12 in pcs and x != lo), key=lambda x: abs(x - lo - 5))
    p.parts['cars'].notes += [Note(i * 6, 2.7, lo, 60), Note(i * 6 + 3, 2.4, up, 52)]
door('grady', MUSICBOX, 44, -.5, loose=.004, swell=0)
for i in range(0, 64, 2):
    pcs, _ = chord(p.chord_at(i * 6 + 6)); v = [x for x in range(84, 97) if x % 12 in pcs][:3]
    for k, x in enumerate((v[2], v[0], v[1])): p.parts['grady'].notes.append(Note(i * 6 + 6 + (0, 2, 3)[k], 1, x, 44 - 5 * k))
door('store', VIOLIN, 40, -.25, loose=.02)
p.line('store', 'F#5', 'D6', against=('tune', 'left'), bars=(0, 64), slots=[[6]], hold=2)
door('ship', ACCORDION, 44, -.45, loose=.015)
for i in range(64):
    pcs, _ = chord(p.chord_at(i * 6)); v = p._voice(pcs, 56)[:2]
    for x in v: p.parts['ship'].notes += [Note(i * 6, 2.6, x, 46), Note(i * 6 + 3, 2.0, x, 38)]
door('feeney', WHISTLE, 40, .5, loose=.016, swell=.1)
# he can't leave a tune alone: every fourth bar he runs up to it, and the second time round he has all of it
p.write('feeney', 'r:6 | r:6 | r:6 | A5 B5 C6 B5 A5 E5 | r:6 | r:6 | r:6 | G5 A5 B5 D6:3 |' * 2 + 'r:6 | r:6 | r:6 | C#6 B5 A5 G5:3 | r:6 | r:6 | r:6 | F#5 G5 A5 D6:3 | r:6 | r:6 | r:6 | B5 A5 G5 D6:3 | r:6 | r:6 | r:6 | A5 B5 C6 D6:3 |' + 'r:6|' * 16)
p.write('feeney', T, up=12, vel=-4)

HEARD = ['bed', 'tune']
DOORS = ['weiss', 'dispensary', 'kehoe', 'cars', 'grady', 'store', 'ship', 'feeney']
def main():
    soft = [(20, -40), (100, -3), (250, 0), (1200, 0), (2500, -5), (5000, -12), (9000, -26), (16000, -50)]
    r = build(p, dict(tune=0, bed=-5, weiss=-6, dispensary=-9, kehoe=-8, cars=-7, grady=-12, store=-9, ship=-9, feeney=-9), 'tune', 'left', HEARD, mono=('bed', 'tune', 'dispensary', 'weiss', 'cars', 'kehoe', 'store', 'feeney', 'ship', 'grady'),
              together=['tune', 'left'] + [q for q in p.parts if q.rstrip('23') in DOORS], curves={k: soft for k in ('tune', 'bed', 'kehoe', 'cars', 'store', 'ship', 'feeney', 'dispensary')} | dict(weiss=MELLOW, grady=[(20, -60), (900, -3), (2500, 0), (6000, -10), (14000, -40)]))
    x = sum(r['back'].values()); print(f'   with all eight doors {loudness(x):.1f} LUFS, peak {20 * np.log10(np.abs(x).max()):.1f}')
    return r
if __name__ == '__main__': main()
