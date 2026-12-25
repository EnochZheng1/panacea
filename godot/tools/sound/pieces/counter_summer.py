#!/usr/bin/env python3
"""
The counter, June to August, and the window's open: a barrel organ on the corner of Mulberry street, in C major. It isn't upstairs, and it isn't
anybody playing: pipes, no louder in one place than another, and a crank that goes round a little unevenly. A A' in C, B B' in F, and
four bars while the man changes hands. Stems: bed (the organ's left side), tune, fair (fiddle, clarinet), shade (organ, cello).
"""
import os, sys
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..'))
from score import *

p = Piece('counter_summer', meter=3, bpm=80, rubato=.012)
p.chords('''
  C | C | G7 | G7/D | G7 | G7/B | C | C |
  C | C7/E | F | F#dim7 | C/G | A7 | D7 | G7 |
  F | F/A | C | C/E | G7 | G7/B | C | C7 |
  F | F#dim7 | C/G | A7 | D7/F# | G7 | C | C |
  C | G7/D | C/E | G7 | C | G7/D | C/E | G7 ''')
p.part('pipes', stem='tune', sound=OCARINA, vel=66, pan=-.3, loose=.003, swell=0)
T = '''
  G4:1.5 F#4:.5 G4 | E5:3 | D5:1.5 C#5:.5 D5 | B4:3 | G4:1.5 F#4:.5 G4 | F5:2 D5 | E5:1.5 D#5:.5 E5 | C5:3 |
  G4:1.5 F#4:.5 G4 | E5:2 C5 | A4:1.5 G#4:.5 A4 | Eb5:2 C5 | E5:1.5 D#5:.5 E5 | G5:2 E5 | F#5:1.5 E5:.5 D5 | B4:2 D5 |
  C5:1.5 B4:.5 C5 | A5:3 | G5:1.5 F#5:.5 G5 | E5:3 | D5:1.5 C#5:.5 D5 | F5:2 B4 | C5:1.5 D5:.5 E5 | E5:2 C5 |
  A5:1.5 G#5:.5 A5 | C6:2 A5 | G5:1.5 F#5:.5 G5 | E5:2 C#5 | D5:1.5 E5:.5 F#5 | F5 D5 B4 | C5:3 | r:3 |
  r:3 | r:3 | r:3 | r:3 | C5:.5' E5:.5' G5:2 | F5:.5' D5:.5' B4:2 | C5:.5' E5:.5' C6:2 | B5:3 '''
p.write('pipes', T)
# the rank an octave up, and the one that's breathing down its neck
p.part('small', stem='tune', sound=PICCOLO, vel=34, pan=-.3, loose=.003, swell=0); p.write('small', T, up=12)
p.part('reeds', stem='tune', sound=REED, vel=30, pan=-.3, loose=.003, swell=0); p.write('reeds', T)
p.part('left', stem='bed', sound=ACCORDION, vel=46, pan=-.3, loose=.004, swell=0)
p.waltz('left', low=48, near=60, thin=(31,))
p.part('low', stem='bed', sound=REED, vel=44, pan=-.3, loose=.004, swell=0)
for i, h in enumerate(p.harmony): p.parts['low'].notes.append(Note(i * 3, .9, min((x for x in range(39, 54) if x % 12 == chord(h[0])[1]), key=lambda x: abs(x - 45)), 44))

p.part('fiddle', stem='fair', sound=VIOLIN, vel=42, pan=.35, loose=.02)
p.line('fiddle', 'E4', 'D5', against=('pipes', 'left'), bars=(8, 32), slots=[[3], [2, 1], [3], [2, 1]], hold=2)
p.part('clarinet', stem='fair', sound=CLARINET, vel=38, pan=.45, loose=.02)
p.beat('clarinet', [(1, '1', .5), (2, '3', .5)], near=60, bars=(8, 32))
p.part('organ', stem='shade', sound=REED, vel=40, loose=.03, swell=.3)
p.pad('organ', 'E3', 'D4', against=('left', 'pipes'), voices=2)
p.part('cello', stem='shade', sound=CELLO, vel=46, pan=-.2, loose=.03, swell=.3)
p.line('cello', 'C3', 'Bb3', against=('pipes', 'organ'), bars=(2, 38), hold=2, rest=(4, 5, 12, 13, 20, 21, 28, 36))

HEARD = ['bed', 'tune']
# (down on the corner, and round it: not much under 200 or over 3,000)
CORNER = [(20, -60), (90, -14), (200, -3), (400, 0), (1400, -2), (2600, -7), (4000, -14), (7000, -28), (14000, -55)]
def main():
    from counter_spring import CURVES
    return build(p, dict(tune=0, bed=-5, fair=-7, shade=-6), 'pipes', 'left', HEARD, mono=('shade',), together=['pipes', 'left', 'fiddle', 'clarinet'], target=-21, curves=dict(CURVES, bed=CORNER, tune=CORNER), wets=dict(bed=.32, tune=.32, fair=.2, shade=.2))
if __name__ == '__main__':
    sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); main()
