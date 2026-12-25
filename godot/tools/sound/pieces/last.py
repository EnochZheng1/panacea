#!/usr/bin/env python3
"""
1906: the title page's tune again, by a band, on a record: a cornet, a tuba, two clarinets on the off beats, a piccolo that comes in when it's sure. It's the first time
that anybody has paid to have it played, and it's the last. It stops in the middle of a bar, when she turns the bottle round to read it. A, a trio in G, A softly, A.
"""
import os, sys
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..'))
from score import *

p = Piece('last', meter=3, bpm=108, rubato=.008)
A = 'D | D/F# | G | A7 | D/A | E7/G# | A7 | D | D | D/A | Em7/G | A7 | Bm | G | A7 | D |'
p.chords(A + 'G | G/B | D/A | D | A7 | A7/E | D | D7 | G | G#dim7 | D/A | B7/F# | Em | A7 | D | A7 |' + A + A)
T = '''
  A4:1.5 G#4:.5 A4 | F#5:2 E5( | D5:1.5 C#5:.5 D5 | C#5:2 E5( | A4:1.5 G#4:.5 A4 | D5:2 B4( | C#5:1.5 D5:.5 E5 | D5:2.5 r:.5 |
  A4:1.5 G#4:.5 A4 | F#5:2 A5( | G5:1.5 F#5:.5 G5 | E5:2 C#5( | D5:1.5 E5:.5 F#5 | G5 D5( E5( | C#5:1.5 D5:.5 E5 | D5:2.5 r:.5 |'''
B = '''
  B4:1.5 A#4:.5 B4 | G5:2 D5( | F#5:1.5 F5:.5 F#5 | D5:2 A4( | C#5:1.5 B4:.5 C#5 | G5:2 E5( | F#5:1.5 G5:.5 A5 | A5:2 C5( |
  B4:1.5 A#4:.5 B4 | F5:2 D5( | F#5:1.5 F5:.5 F#5 | A5:2 F#5( | G5:1.5 F#5:.5 E5 | C#5:2 E5( | D5:3 | r:3 |'''
p.part('cornet', stem='band', sound=CORNET, vel=70, pan=.1, loose=.012, swell=.12); p.write('cornet', T + B + 'r:3|' * 16 + T, vel=0)
p.part('reed', stem='band', sound=CLARINET, vel=56, pan=-.2, loose=.014, swell=.12); p.write('reed', 'r:3|' * 32 + T + 'r:3|' * 16)
p.part('under', stem='band', sound=CLARINET, vel=44, pan=-.25, loose=.014)
p.line('under', 'A3', 'A4', against=('cornet', 'reed'), slots=[[2, 1], [3]], hold=2)
p.part('tuba', stem='band', sound=TUBA, vel=66, loose=.012); p.beat('tuba', [(0, 'b', .9)], low=38)
p.part('off', stem='band', sound=CLARINET, vel=46, pan=.3, loose=.012); p.beat('off', [(1, 'c', .4), (2, 'c', .4)], near=62)
p.part('kit', stem='band', sound=DRUMS, vel=30, loose=.006, swell=0)
for i in range(64): p.parts['kit'].notes += [Note(i * 3, .1, 36, 40)] + ([] if 32 <= i < 48 else [Note(i * 3 + 1, .1, 38, 22), Note(i * 3 + 2, .1, 38, 22)])
p.part('piccolo', stem='band', sound=PICCOLO, vel=42, pan=.35, loose=.016)
p.write('piccolo', 'r:3|' * 8 + 'r:2 F#5( | A5:2 D6( | B5:2 E6( | C#6:2 A5( | B5:3 | B5:2 G5( | E5:2 G5( | F#5:3 |' + 'r:3|' * 23 + 'r G5:.5 A5:.5 B5:.5 C#6:.5 |' + 'r:3|' * 8
        + 'D6:3~ | A5:2 C#6( | B5:3~ | E6:2 C#6( | F#6:3~ | D6:2 E6( | E6:1.5 F#6:.5 G6 | F#6:3 | F#6:3~ | D6:2 F#6( | E6:3~ | G6:2 E6( | D6:3~ | D6:2 G5( | A5:1.5 B5:.5 C#6 | D6:3 ')

def main():
    # (everything at once, and then the wax)
    return build(p, dict(band=0), 'cornet', 'tuba', ['band'], one=True, together=['cornet', 'reed', 'under', 'tuba', 'off', 'piccolo'], target=-20, after=lambda s, x: record(x * db(-18 - loudness(x * 2)) * 2), curves=dict(band=[(20, -40), (60, 0), (300, 1), (900, 0), (1500, -6), (2600, -10), (6000, -16), (16000, -40)]), sour=())
if __name__ == '__main__': main()
