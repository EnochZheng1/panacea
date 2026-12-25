#!/usr/bin/env python3
"""
The copy desk: a schottische in C, set in ten-point. A banjo keeps the time and a clarinet reads the proofs.

A A' B B' and then a trio in F, softly, where the banjo only picks and the clarinet stops being clever; A A' again. Stems: bed (banjo), tune; and
puff, a cornet and a tuba, which come in when the promise is a bold one or it's half the page.
"""
import os, sys
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..'))
from score import *

p = Piece('copy_desk', meter=2, bpm=104, rubato=.012)
A = 'C | C | F | Dm | C | Am | G7 | C | C | C/E | F | D7/F# | C/G | A7 | D7 G7 | C |'
p.chords(A + '''
  G7 | G7/B | C | C/E | G7 | D7/F# | G | G7 | G7 | G7/B | C | E7/G# | Am | D7 | G7 | C |
  F | F/A | C7/G | C7 | C7 | C7/E | F | F | F | F7/A | Bb | Bdim7 | F/C | D7 | G7 | G7 |''' + A)

p.part('tune', sound=CLARINET, vel=56, loose=.009, swell=.12)
T = '''
  G5:.75 F#5:.25 G5:.5' E5:.5' | C5:.5' E5:.5' G5( | A5:.75 G#5:.25 A5:.5' F5:.5' | D5:.5' F5:.5' A5( |
  G5:.75 F#5:.25 G5:.5' E5:.5' | C5:.5' E5:.5' A5( | G5:.5' F5:.5' D5:.5' B4:.5' | C5' r |
  G5:.75 F#5:.25 G5:.5' E5:.5' | C5:.5' E5:.5' G5( | A5:.75 G#5:.25 A5:.5' C6:.5' | A5:.5' F#5:.5' D5( |
  E5:.75 D#5:.25 E5:.5' G5:.5' | E5:.5' C#5:.5' A4( | D5:.5' F#5:.5' G5:.5' B4:.5' | C5:.5' E5:.25 D5:.25 C5:.5' r:.5 |'''
p.write('tune', T + '''
  D5:.75 C#5:.25 D5:.5' B4:.5' | G4:.5' B4:.5' D5( | E5:.75 D#5:.25 E5:.5' C5:.5' | G4:.5' C5:.5' E5( |
  F5:.75 E5:.25 F5:.5' D5:.5' | F#5:.5' E5:.5' D5:.5' C5:.5' | B4:.5' D5:.5' G5( | G5:.5' F5:.25 D5:.25 B4:.5' r:.5 |
  D5:.75 C#5:.25 D5:.5' B4:.5' | G4:.5' B4:.5' D5( | E5:.75 D#5:.25 E5:.5' C5:.5' | B4:.5' E5:.5' G#5( |
  A5:.75 G#5:.25 A5:.5' E5:.5' | F#5:.5' A5:.5' D5( | F5:.5' D5:.5' B4:.5' G4:.5' | C5:.5' r:1.5 |''')
p.write('tune', '''
  C5:1.5_ B4:.5_ | C5_ A4( | Bb4:1.5_ A4:.5_ | Bb4_ G4( | E4:1.5_ F4:.5_ | G4_ Bb4_ | A4:2_ | A4 r |
  C5:1.5_ B4:.5_ | C5_ Eb5_ | D5:1.5_ C#5:.5_ | D5_ F5_ | A5:1.5_ G5:.5_ | F#5_ D5( | F5:.5' D5:.5' B4:.5' G4:.5' | G4:.5' A4:.5' B4:.5' D5:.5' |''', vel=-8)
p.write('tune', T)

p.part('banjo', stem='bed', sound=BANJO, vel=58, pan=-.22, loose=.006, swell=.08)
MARCH = [(0, 'b', .45), (.5, 'c', .3), (1, 'f', .45), (1.5, 'c', .3)]
for a, b in ((0, 32), (48, 64)): p.beat('banjo', MARCH, low=48, near=60, bars=(a, b))
p.beat('banjo', [(0, 'b', .8), (.5, '1', .5), (1, '3', .6), (1.5, '2', .5)], low=48, near=62, bars=(32, 46), vel=-9)
p.beat('banjo', MARCH, low=48, near=60, bars=(46, 48), vel=-3)

p.part('cornet', stem='puff', sound=CORNET, vel=62, pan=.3, loose=.012)
C1 = '''
  r:2 | r:.5 G4:.5' C5:.5' E5:.5' | r:2 | r:.5 F4:.5' A4:.5' D5:.5' | r:2 | r:.5 E4:.5' A4:.5' C5:.5' | B4:.5' B4:.5' D5:.5' F5:.5' | E5' r |
  r:2 | r:.5 G4:.5' C5:.5' E5:.5' | r:2 | r:.5 F#4:.5' A4:.5' D5:.5' | r:2 | r:.5 E4:.5' A4:.5' C#5:.5' | A4:.5' D5:.5' D5:.5' F5:.5' | E5> r |'''
p.write('cornet', C1 + '''
  r:2 | r:.5 D4:.5' G4:.5' B4:.5' | r:2 | r:.5 E4:.5' G4:.5' C5:.5' | r:2 | A4:.5' A4:.5' F#4:.5' A4:.5' | G4:.5' B4:.5' D5 | r:2 |
  r:2 | r:.5 D4:.5' G4:.5' B4:.5' | r:2 | r:.5 E4:.5' G#4:.5' B4:.5' | C5:.5' r:.5 C5:.5' r:.5 | A4:.5' C5:.5' F#4 | B4:.5' B4:.5' G4:.5' D4:.5' | E4:.5' r:1.5 |
  A4:1.5_ G#4:.5_ | A4_ F4( | r:2 | r:2 | r:2 | r:2 | C4:1_ F4 | A4 r | r:2 | r:2 | F4:2_ | Ab4:2_ | F4:1_ A4 | C5:1 A4 | r:2 | r:1 G4:.5' B4:.5' |''' + C1)
p.part('tuba', stem='puff', sound=TUBA, vel=66, pan=0, loose=.01)
p.beat('tuba', [(0, 'b', .5), (1, 'f', .5)], low=36, bars=(0, 32)); p.beat('tuba', [(0, 'b', 1.2)], low=36, bars=(32, 48), vel=-10); p.beat('tuba', [(0, 'b', .5), (1, 'f', .5)], low=36, bars=(48, 64))

HEARD = ['bed', 'tune']
def main():
    return build(p, dict(tune=0, bed=-3.5, puff=-3), 'tune', 'banjo', HEARD, together=['tune', 'banjo', 'cornet', 'tuba'], mono=('bed', 'tune'), target=-21.5,
                 curves=dict(tune=MELLOW, puff=[(20, -40), (45, -6), (90, 0), (900, 0), (1800, -5), (3000, -11), (6000, -20), (12000, -40)]))
if __name__ == '__main__': main()
