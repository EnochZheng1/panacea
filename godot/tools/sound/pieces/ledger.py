#!/usr/bin/env python3
"""
The years, 1888 to 1905: one march in B flat, all of a length, played three ways and faded one into the next as they go by. On the piano upstairs; by a
band in a park (1894), when everybody has seen the advertisement; and as a rag (1900), when nobody remembers what it advertised.
A A' B, a trio in E flat, A A'. Stems: bed (the left hand, which is the same in every year), y1888, ?y1894, ?y1900.
"""
import os, sys
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..'))
from score import *

p = Piece('ledger', meter=2, bpm=92, rubato=.004)
A = 'Bb | Bb/D | Eb | Cm/Eb | Bb/F | Gm | F7 | Bb | Bb | Bb/D | Eb | C7/E | Bb/F | G7 | C7 F7 | Bb |'
p.chords(A + '''
  F7 | F7/A | Bb | Bb/D | F7/C | F7 | Bb | D7 | Gm | D7/F# | Gm/F | Eb | C7/E | C7 | F7 | F7 |
  Eb | Eb/G | Bb7/F | Bb7 | Bb7 | Bb7/D | Eb | Eb | Eb | Eb7/G | Ab | Adim7 | Eb/Bb | C7 | F7/C | F7 |''' + A)
T = '''
  F5:.75 E5:.25 F5:.5 D5:.5 | Bb4:.5 D5:.5 F5( | G5:.75 F#5:.25 G5:.5 Eb5:.5 | C5:.5 Eb5:.5 G5( | F5:.75 E5:.25 F5:.5 D5:.5 | Bb4:.5 D5:.5 G5( | F5:.5 Eb5:.5 C5:.5 A4:.5 | Bb4:1.5 r:.5 |
  F5:.75 E5:.25 F5:.5 D5:.5 | Bb4:.5 D5:.5 F5( | G5:.75 F#5:.25 G5:.5 Bb5:.5 | G5:.5 E5:.5 C5( | D5:.75 C#5:.25 D5:.5 F5:.5 | D5:.5 B4:.5 G4( | C5:.5 E5:.5 F5:.5 A4:.5 | Bb4:.5 D5:.25 C5:.25 Bb4:.5 r:.5 |'''
TUNE = T + '''
  C5:.75 B4:.25 C5:.5 A4:.5 | F4:.5 A4:.5 C5( | D5:.75 C#5:.25 D5:.5 Bb4:.5 | F4:.5 Bb4:.5 D5( | Eb5:.75 D5:.25 Eb5:.5 C5:.5 | A4:.5 C5:.5 F5( | D5:.5 C5:.5 Bb4 | A4:.5 C5:.5 F#5( |
  G5:.75 F#5:.25 G5:.5 D5:.5 | F#5:.5 D5:.5 A4( | Bb4:.75 A4:.25 Bb4:.5 D5:.5 | G4:.5 Bb4:.5 Eb5( | E5:.75 D#5:.25 E5:.5 G5:.5 | Bb5:.5 G5:.5 E5( | F5:.5 Eb5:.5 C5:.5 A4:.5 | F5:.5 Eb5:.5 D5:.5 C5:.5 |
  Bb4:1.5_( A4:.5( | Bb4( G5( | F5:1.5_( E5:.5( | F5( D5( | Ab5:1.5_( G5:.5( | F5( D5( | Eb5:1.5_( D5:.5( | Eb5( r | Bb4:1.5_( A4:.5( | Bb4( Db5( | C5:1.5_( B4:.5( | C5( Eb5( | G5:1.5_ F5:.5 | E5 C5 | A4:.5 C5:.5 F5:.5 Eb5:.5 | A4:.5 C5:.5 Eb5 |''' + T
p.part('march', stem='y1888', sound=PIANO, vel=62, pan=.1, loose=.01, swell=.1); p.write('march', TUNE)
p.part('left', stem='bed', sound=PIANO, vel=46, pan=-.12, loose=.008, swell=.08)
MARCH = [(0, 'b', .45), (.5, 'c', .3), (1, 'f', .45), (1.5, 'c', .3)]
p.beat('left', MARCH, low=43, near=58, bars=(0, 32)); p.beat('left', [(0, 'b', .9), (1, 'c', .6)], low=43, near=58, bars=(32, 46), vel=-4); p.beat('left', MARCH, low=43, near=58, bars=(46, 64))

# the band: a cornet out in front, a trombone that slides about below, clarinets off the beat, and the rest on it
p.part('cornet', stem='y1894', sound=CORNET, vel=64, pan=.05, loose=.012, swell=.1); p.write('cornet', TUNE)
p.part('bone', stem='y1894', sound=TROMBONE, vel=50, pan=-.3, loose=.016)
p.line('bone', 'Bb2', 'A3', against=('cornet', 'left'), slots=[[1, 1], [2], [1, 1], [2]], hold=2)
p.part('tuba', stem='y1894', sound=TUBA, vel=62, loose=.01); p.beat('tuba', [(0, 'b', .5), (1, 'f', .5)], low=36)
p.part('horns', stem='y1894', sound=CLARINET, vel=36, pan=.3, loose=.01); p.beat('horns', [(.5, 'c', .25), (1.5, 'c', .25)], near=65)
p.part('kit', stem='y1894', sound=DRUMS, vel=34, loose=.004, swell=0)
for i in range(64):
    soft = 10 if 32 <= i < 48 else 0
    p.parts['kit'].notes += [Note(i * 2 + b, .1, x, v - soft) for b, x, v in ((0, 36, 44), (.5, 38, 26), (1, 36, 34), (1.5, 38, 30)) + (((1.75, 38, 20),) if i % 4 == 3 else ())]

# the rag: the same notes, with the weight in the wrong places
p.part('rag', stem='y1900', sound=HONKY, vel=60, pan=.1, loose=.008, swell=.06)
mv = sorted(p.parts['march'].notes, key=lambda n: n.t)
def m(t): return [n for n in mv if n.t <= t + .01][-1].p
def under(x, t):
    pcs, _ = chord(p.chord_at(t)); return max(q for q in range(x - 12, x - 2) if q % 12 in pcs)
for i in range(64):
    b = i * 2; q = [m(b), m(b + .5), m(b + 1), m(b + 1.5)]; k = under(q[0], b); k2 = under(q[2], b + 1)
    kind = 'end' if i in (7, 15, 39, 63) else 'abacabbd'[i % 8]
    ns = dict(a=[(0, .25, q[0]), (.25, .5, k), (.75, .25, q[0]), (1, .5, q[2]), (1.5, .5, q[3])], b=[(0, .25, q[0]), (.25, .5, q[1]), (.75, .5, q[2]), (1.25, .25, k2), (1.5, .5, q[3])],
              c=[(0, .5, q[0]), (.5, .25, k), (.75, .75, q[2])], d=[(0, .25, k), (.25, .25, q[0]), (.5, .25, q[1]), (.75, .75, q[2]), (1.5, .5, q[3])], end=[(0, .25, q[0]), (.25, .5, k), (.75, .5, q[0])])[kind]
    for at, d, x in ns:
        p.parts['rag'].notes.append(Note(b + at, d * .9, x, 60 + (8 if at in (0, .75) else 0)))
        if at in (0, .75) and 74 > x: p.parts['rag'].notes.append(Note(b + at, d * .9, x + 12, 46))

HEARD = ['bed', 'y1888']
def main():
    band = [(20, -40), (45, -5), (90, 0), (900, 0), (1600, -4), (3000, -9), (6000, -18), (12000, -38), (16000, -50)]
    return build(p, dict(y1888=0, bed=-4.5, y1894=1, y1900=0), 'march', 'left', HEARD, mono=('bed', 'y1888', 'y1900'), curves=dict(y1894=band, y1900=[(20, -40), (100, -3), (250, 0), (1000, 0), (2200, -4), (4000, -9), (8000, -20), (16000, -50)]), wets=dict(y1894=.28, y1900=.2), sour=())
if __name__ == '__main__': main()
