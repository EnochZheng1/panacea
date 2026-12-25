#!/usr/bin/env python3
"""
What it all came to: the tune as a hymn, in D minor, on a reed organ, and nobody singing. Four parts, as in the book. The second strain is in the
major, and gets as far as it can. Two strains, one more time the first, and an Amen (G minor to D major). Stems: tune (the top line), bed (the other three).
"""
import os, sys
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..'))
from score import *

p = Piece('reckoning', meter=4, bpm=60, rubato=.03)
p.chords('''
  Dm | Gm/Bb | Dm/A | A7/C# | Bb | F/A | Gm6 A7 | Dm |
  F | C/E | Dm | Am/C | Bb F/A | Gm/Bb C7 | F | A7/C# |
  Dm | Gm/Bb | Dm/A | A7/C# | Bb | Gm/Bb Dm/A | A7 | Dm | Gm/D | D ''')
p.part('tune', sound=REED, vel=56, loose=.012, swell=.12)
p.write('tune', '''
  A4:1.5_ G#4:.5_ A4_ F4_ | D5:2_ Bb4:2 | A4:1.5_ G4:.5_ F4_ D4_ | E4:4 | F4:1.5_ E4:.5_ F4_ D4_ | C5:2_ A4:2 | Bb4_ G4_ E4_ C#4_ | D4:3.5 r:.5 |
  C5:1.5_ B4:.5_ C5_ A4_ | G4:2_ C5:2 | A4:1.5_ G4:.5_ F4_ A4_ | C5:2_ E5:2 | D5_ Bb4_ A4_ F4_ | G4:2_ E4:2_ | F4:3.5 r:.5 | E4:2_ A4:2 |
  A4:1.5_ G#4:.5_ A4_ F4_ | D5:2_ Bb4:2 | A4:1.5_ G4:.5_ F4_ D4_ | E4:4 | D5:1.5_ C5:.5_ Bb4_ F4_ | G4:2_ F4:2_ | E4:2_ C#4:2_ | D4:3.5 r:.5 | D4:4_ | D4:4 ''')
p.part('bass', stem='bed', sound=REED, vel=46, loose=.012, swell=.12)
for i, h in enumerate(p.harmony):
    for k, c in enumerate(h):
        d = p.meter / len(h); b = chord(c)[1]; x = min((x for x in range(38, 54) if x % 12 == b), key=lambda x: abs(x - 45)); p.parts['bass'].notes.append(Note(i * 4 + k * d, d * (.94 if (i + 1) % 4 == 0 else 1.02), x, 46))
p.part('inner', stem='bed', sound=REED, vel=42, loose=.012, swell=.12)
p.pad('inner', 'D3', 'E4', against=('tune', 'bass'), voices=2, hold=1, slots=[[2, 2]])

HEARD = ['bed', 'tune']
def main():
    reed = [(20, -40), (70, -4), (130, 0), (700, 0), (1600, -5), (3000, -12), (6000, -26), (14000, -50)]
    return build(p, dict(tune=0, bed=-2), 'tune', 'bass', HEARD, mono=('bed', 'tune'), target=-23, curves=dict(tune=reed, bed=reed), wets=dict(tune=.3, bed=.3))
if __name__ == '__main__': main()
