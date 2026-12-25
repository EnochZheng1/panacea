#!/usr/bin/env python3
"""
Kehoe's, on a Sunday: a piano that beer has been in. A verse that somebody sings by himself, and a chorus, in octaves, that they all know. They have words to it.
Verse, chorus, verse, chorus, in D; the second chorus goes wrong in the thirteenth bar, as it always does.
"""
import os, sys
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..'))
from score import *

p = Piece('saloon', meter=3, bpm=138, rubato=.02)
V = 'G | D | A7 | D | G | D/A | E7 | A7 | G | D/F# | A7/C# | D | Bm | Em A7 | D | A7 |'
C = 'D | D/F# | G | A7 | D/A | E7/G# | A7 | D | D | D7/F# | G | G#dim7 | D/A | E7 A7 | D | D |'
p.chords(V + C + V + C.replace('D/A | E7 A7 | D | D |', 'D/A | Bb7 A7 | D | D |'))
VT = '''
  B4 D5 G5 | F#5:2_ D5( | E5:1.5 D5:.5 C#5 | D5:3 | B4 D5 G5 | F#5:2_ A5 | G#5:1.5 F#5:.5 E5 | A5:3 |
  B5:1.5 A5:.5 G5 | A5:2_ F#5( | E5:1.5 D5:.5 C#5 | D5:3 | F#5 E5 D5 | G5:1.5 F#5:.5 E5 | D5:3_ | D5' r:2 |'''
CT = '''
  [A4 A5]:1.5 [G#4 G#5]:.5 [A4 A5] | [F#4 F#5]:2 [E4 E5]( | [D4 D5]:1.5 [C#4 C#5]:.5 [D4 D5] | [C#4 C#5]:2 [E4 E5] |
  [A4 A5]:1.5 [G#4 G#5]:.5 [A4 A5] | [D5 D6]:2 [B4 B5] | [C#5 C#6]:1.5 [B4 B5]:.5 [G4 G5] | [F#4 F#5]:3 |
  [A4 A5]:1.5 [G#4 G#5]:.5 [A4 A5] | [C5 C6]:2 [A4 A5] | [B4 B5]:1.5 [A#4 A#5]:.5 [B4 B5] | [D5 D6]:2! [B4 B5] | [A4 A5]:1.5> [G#4 G#5]:.5 [A4 A5] | %s | [D4 D5]:3 | r:3 |'''
p.part('right', sound=HONKY, vel=70, pan=.1, loose=.02, swell=.14)
p.write('right', VT, vel=-6); p.write('right', CT % '[G#4 G#5] [F#4 F#5] [E4 E5]'); p.write('right', VT, vel=-6); p.write('right', CT % '[Ab4 Ab5] [F4 F5] [E4 E5]')
p.part('left', sound=HONKY, vel=60, pan=-.1, loose=.016, swell=.1)
p.waltz('left', low=41, near=57, thin=(15, 47)); p.at = 0
def main():
    bar = [(20, -40), (80, -8), (160, 0), (900, 0), (2200, -3), (4000, -9), (8000, -24), (16000, -50)]
    # (a room with people standing in it, and the lid down)
    return build(p, dict(right=0, left=-3), 'right', 'left', ['right', 'left'], one=True, target=-20, curves=dict(right=bar, left=bar), wets=dict(right=.3, left=.3), sour=(69, 74, 66, 57))
if __name__ == '__main__': main()
