#!/usr/bin/env python3
"""
The counter, March to May: the same waltz with the window up an inch, in F major. The jingle climbs where it fell in the winter; there's one
sour chord (B flat minor, bar 28), where the year remembers. A A' B A'' and eight bars at the end in which the piano only
keeps time and a flute in the street has the tune. Stems: bed and tune (the piano upstairs), window (the flute), fair (fiddle, clarinet), shade (organ, cello).
"""
import os, sys
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..'))
from score import *

p = Piece('counter_spring', meter=3, bpm=100, rubato=.035)
p.chords('''
  F | F/A | Bb | Gm/Bb | F/C | G7/B | C7 | F |
  F | F7 | Bb | C7/Bb | Am | Dm | G7 | C7 |
  Bb | Bb/D | F/C | F/A | Gm | C7/E | F | C7 |
  F | F/A | Bb | Bbm/Db | F/C | D7 | Gm C7 | F |
  F | Bb/F | F | C7/G | F/A | Bb | C7sus | C7 ''')

p.part('left', stem='bed', sound=PIANO, vel=43, pan=-.12)
p.waltz('left', low=41, near=57, thin=(7, 15, 23, 31, 37, 38, 39))
p.part('right', stem='tune', sound=PIANO, vel=62, pan=.12, loose=.014, swell=.2)
p.write('right', '''
  C5:1.5_ B4:.5 C5 | A5:2_ G5( | F5:1.5_ E5:.5 F5 | D5:2_ Bb4( | C5:1.5_ B4:.5 C5 | F5:2_ D5( | E5:1.5_ F5:.5 G5 | F5:2 r |
  C5:1.5_ B4:.5 C5 | A5:2_ C6( | Bb5:1.5_ A5:.5 Bb5 | G5:2_ E5( | A5:1.5_ G5:.5 E5 | F5:2_ D5( | B4:1.5_ D5:.5 F5( | E5:2 C5( |
  F5:1.5_ E5:.5 F5 | Bb5:2>_ F5( | A5:1.5_ G5:.5 F5 | C5:2_ F5( | G5:1.5_ F#5:.5 G5 | Bb5:2>_ G5( | A5 G5( F5( | E5:2_ r |
  C5:1.5_ B4:.5 C5 | A5:2_ G5( | F5:1.5_ E5:.5 F5 | Db5:2_ F5( | A5:1.5>_ G#5:.5 A5 | F#5:2_ D5( | Bb4 G5_ E5( | F5:3 |
  r:3 | r:3 | r:3 | r:3 | C5:1.5_( B4:.5( C5( | D5:2( Bb4( | G4:2( Bb4( | E4:2( r ''')
p.part('thumb', stem='tune', sound=PIANO, vel=42, pan=.06)
p.write('thumb', '''
  r F4 A4 | r C5:2 | r Bb4:2 | r G4:2 | r F4 A4 | r B4 G4 | r Bb4 G4 | r A4 F4 |
  r F4 A4 | r F5 C5 | r F5 D5 | r Bb4:2 | r C5:2 | r A4 F4 | r F4 G4 | r G4 Bb4 |
  r Bb4 D5 | r D5 F5 | r C5:2 | r A4 F4 | r Bb4 D5 | r E5 C5 | r C5:2 | r G4 Bb4 |
  r F4 A4 | r C5:2 | r Bb4:2 | r Bb4 F4 | r C5 F5 | r A4:2 | r D4:2 | r A4 C5 |
  r:3 | r:3 | r:3 | r:3 | r F4 A4 | r F4:2 | r:3 | r Bb3 G3 ''')

p.part('flute', stem='window', sound=FLUTE, vel=48, pan=-.45, loose=.02, swell=.12)
p.write('flute', '''
  r:3 | r:3 | r:3 | r:3 | r:3 | r:3 | r:3 | r C6:.5 D6:.5 C6( |
  r:3 | r:3 | r:3 | r:3 | r:3 | r:3 | r:3 | r r:.5 G5:.5 Bb5:.5 C6:.5 |
  D6:3_( | D6:2_( r | r:3 | r:3 | r:3 | r:3 | r F6:.5( E6:.5( C6( | r:3 |
  r:3 | r:3 | r:3 | r:3 | r:3 | r:3 | r:3 | r A5:.5 C6:.5 F6( |
  C6:1.5_ B5:.5_ C6 | F6:2_ D6( | C6:1.5_ A5:.5_ F5 | G5:2_ Bb5( | A5:3( | r:3 | r:3 | r:3 ''')

p.part('fiddle', stem='fair', sound=VIOLIN, vel=42, pan=-.35, loose=.02)
p.line('fiddle', 'G4', 'F5', against=('right', 'left'), bars=(8, 32), slots=[[3], [2, 1], [3], [2, 1]], hold=2)
p.part('clarinet', stem='fair', sound=CLARINET, vel=38, pan=.35, loose=.02)
p.beat('clarinet', [(1, '1', .5), (2, '3', .5)], near=62, bars=(8, 32))
p.part('organ', stem='shade', sound=REED, vel=40, loose=.03, swell=.3)
p.pad('organ', 'E3', 'D4', against=('left', 'right'), voices=2)
p.part('cello', stem='shade', sound=CELLO, vel=46, pan=-.2, loose=.03, swell=.3)
p.write('cello', 'r:3 | r:3 | r:3 | Bb3:3_ | A3:3 | r:3 | r:3 | r:3 | r:3 | r:3 | r:3 | Bb3:3_ | A3:3_ | F3:3 | r:3 | r:3 |'
        'r:3 | r:3 | r:3 | r:3 | r:3 | Bb3:3_ | A3:3 | r:3 | r:3 | r:3 | Bb3:3_ | Db4:3_ | C4:3_ | C4:3 | Bb3:3_ | A3:3 | r:3 | r:3 | r:3 | Bb3:3_ | A3:3_ | F3:3 | r:3 | r:3')

HEARD = ['bed', 'tune', 'window']
SEASON = dict(tune=0, bed=-4.5, window=-9, fair=-7, shade=-6)
CURVES = dict(window=[(20, -60), (400, -4), (900, 0), (2000, -5), (4000, -12), (8000, -26), (16000, -50)], fair=MELLOW, shade=[(20, -40), (60, -8), (110, 0), (600, 0), (1500, -7), (3000, -14), (8000, -40)])
def main():
    return build(p, SEASON, 'right', 'left', HEARD, states=('bed', 'tune'), mono=('bed', 'tune', 'shade'), together=['right', 'left', 'flute', 'fiddle', 'clarinet'], curves=CURVES, wets=dict(window=.3, fair=.2, shade=.2))
if __name__ == '__main__': main()
